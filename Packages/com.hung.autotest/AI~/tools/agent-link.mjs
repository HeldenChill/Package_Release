#!/usr/bin/env node
// PC side of the com.hung.autotest agent link: talks to the running game, plays scenario files, guards the save.
// No dependencies. See AI~/playbooks/agent-link.md.
import net from 'node:net';
import fs from 'node:fs';
import path from 'node:path';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { pathToFileURL } from 'node:url';

const exec = promisify(execFile);
const sleep = ms => new Promise(done => setTimeout(done, ms));
export const PORT = 17817;

export class NotResponding extends Error {}

/** One connection, one request at a time, one JSON line each way. */
export class Link {
  static connect(port = PORT, { graceMs = 10000 } = {}) {
    return new Promise((done, fail) => {
      const socket = net.connect(port, '127.0.0.1');
      socket.once('error', fail);
      socket.once('connect', () => { socket.off('error', fail); done(new Link(socket, graceMs)); });
    });
  }

  constructor(socket, graceMs) {
    this.socket = socket;
    this.graceMs = graceMs;
    this.next = 0;
    this.waiting = new Map();
    this.closed = false;
    let buffer = '';
    socket.setEncoding('utf8');
    socket.on('data', chunk => {
      buffer += chunk;
      let end;
      while ((end = buffer.indexOf('\n')) >= 0) {
        const line = buffer.slice(0, end);
        buffer = buffer.slice(end + 1);
        if (!line.trim()) continue;
        const response = JSON.parse(line);
        this.waiting.get(response.id)?.done(response);
      }
    });
    const drop = () => {
      this.closed = true;
      for (const w of this.waiting.values()) w.fail(new NotResponding('game not responding: connection closed'));
    };
    socket.on('error', drop);
    socket.on('close', drop);
  }

  request(cmd, name = '', args = undefined, timeout = 30, id = `${process.pid}-${Date.now()}-${++this.next}`) {
    if (this.closed) return Promise.reject(new NotResponding('game not responding: connection closed'));
    return new Promise((resolve, reject) => {
      const finish = action => value => { clearTimeout(timer); this.waiting.delete(id); action(value); };
      const w = { done: finish(resolve), fail: finish(reject) };
      const timer = setTimeout(() => w.fail(new NotResponding(`game not responding: no answer to ${cmd} ${name}`)), timeout * 1000 + this.graceMs);
      this.waiting.set(id, w);
      this.socket.write(JSON.stringify({ id, cmd, name, args: args === undefined ? '' : JSON.stringify(args), timeout }) + '\n');
    });
  }

  close() { this.socket.destroy(); }
}

const parse = text => { try { return JSON.parse(text); } catch { return text || undefined; } };

function levelNumbers(range) {
  const [from, to = from] = String(range).split('-').map(Number);
  if (!(from >= 1 && to >= from)) throw new Error(`bad level range '${range}'`);
  return Array.from({ length: to - from + 1 }, (_, i) => from + i);
}

const withLevel = (steps, level) =>
  JSON.parse(JSON.stringify(steps), (_, value) => (value === '$level' ? level : value === '$next' ? level + 1 : value));

/**
 * Plays one scenario. The first failure outside a level loop ends it and leaves the run open, so the game can be inspected.
 * options: link, ads ('fake' | 'real'), testDeviceConfirmed, levels, ignoreLogs, shot(name), closeAd(kind), measure(), coveredMs, pollMs, log.
 */
export async function runScenario(scenario, options) {
  const { link, ads = 'fake', ignoreLogs = [], shot, closeAd, measure, coveredMs = 600000, pollMs = 500, log = () => {} } = options;
  if (ads !== 'fake' && ads !== 'real') throw new Error(`--ads must be fake or real, not '${ads}'`);
  if (ads === 'real' && !options.testDeviceConfirmed)
    throw new Error('Real ads need --test-device-confirmed: the owner added this phone as a test device.');

  const report = { scenario: scenario.name, ads, status: 'passed', startedAt: new Date().toISOString(), steps: [], levels: { passed: [], failed: [] } };
  const wanted = options.levels ? new Set(levelNumbers(options.levels)) : null;
  const loops = scenario.steps.filter(step => step.levels);
  if (wanted && !loops.some(step => levelNumbers(step.levels).some(n => wanted.has(n))))
    throw new Error(`--levels ${options.levels}: this scenario has no level in that range.`);
  let paused = null;   // a command whose answer waits behind an ad

  /** Waits for an answer held back by an ad or another app. The game's own clock stands still meanwhile, so this time is free. */
  const settle = async (response, timeout) => {
    const until = Date.now() + coveredMs;
    while (response.status === 'paused') {
      if (Date.now() > until) throw new NotResponding(`the game was covered for more than ${Math.round(coveredMs / 60000)} min`);
      await sleep(pollMs);
      response = await link.request('wait', '', undefined, timeout, response.id);
    }
    return response;
  };

  const newErrors = async () => {
    const response = await settle(await link.request('logs', '', undefined, 5), 30);
    return (parse(response.data)?.errors ?? []).filter(e => !ignoreLogs.some(pattern => new RegExp(pattern).test(e)));
  };

  const play = async (step, next) => {
    if (step.waitForRealAds) {   // seconds; lets the game's own minimum time between ads run out
      if (ads === 'real') await sleep(step.waitForRealAds * 1000);
      return { status: 'passed', message: '' };
    }
    if (step.measure) {
      if (!measure) return { status: 'passed', message: 'not measured: only on a phone' };
      try { return { status: 'passed', message: '', perf: await measure() }; }
      catch (e) { return { status: 'failed', message: e.message }; }
    }
    if (step.ad) {
      if (ads === 'fake') return { status: 'passed', message: 'fake ad' };
      const problem = await closeAd(step.ad, link);
      if (problem) return { status: 'failed', message: problem };
      const pending = paused;
      paused = null;
      return pending ? settle(pending.response, pending.timeout) : { status: 'passed', message: '' };
    }
    const cmd = step.do ? 'do' : step.check ? 'check' : null;
    if (!cmd) return { status: 'error', message: 'unknown step ' + JSON.stringify(step) };
    const timeout = step.timeout ?? 30;
    const response = await link.request(cmd, step[cmd], step.args, timeout);
    if (response.status !== 'paused') return response;
    if (ads === 'real' && next?.ad) { paused = { response, timeout }; return { status: 'passed', message: 'an ad covers the game' }; }
    return settle(response, timeout);
  };

  /** True when all steps passed. */
  const playAll = async (steps, level) => {
    for (let i = 0; i < steps.length; i++) {
      const step = steps[i];
      if (step.levels) {
        for (const n of levelNumbers(step.levels).filter(n => !wanted || wanted.has(n))) {
          const good = await playAll(withLevel(step.steps, n), n);
          (good ? report.levels.passed : report.levels.failed).push(n);
          log(`level ${n}: ${good ? 'passed' : 'FAILED'}`);
          if (!good && step.onFail !== 'next') return false;
        }
        continue;
      }
      const started = Date.now();
      const line = { step: step.do ?? step.check ?? (step.ad ? `ad ${step.ad}` : step.measure ? `measure ${step.measure}` : 'waitForRealAds'), level, note: step.note };
      report.steps.push(line);
      let response;
      try {
        response = await play(step, steps[i + 1]);
        const errors = paused ? [] : await newErrors();
        if (errors.length) response = { ...response, status: response.status === 'passed' ? 'failed' : response.status, message: [response.message, ...errors].filter(Boolean).join('\n') };
      } catch (e) {
        if (!(e instanceof NotResponding)) throw e;
        Object.assign(line, { status: 'failed', message: e.message, ms: Date.now() - started, shot: await shot?.(line.step) });
        throw e;
      }
      Object.assign(line, { status: response.status, message: response.message, ms: Date.now() - started, perf: response.perf });
      if (response.perf) log(`${line.step}${level === undefined ? '' : ` (level ${level})`}: ${Object.entries(response.perf).map(([k, v]) => `${k}=${v}`).join(' ')}`);
      if (level === undefined || response.status !== 'passed') log(`${line.status}  ${line.step}${response.status === 'passed' ? '' : '  ' + line.message}`);
      if (response.status !== 'passed') {
        line.snapshot = parse(response.data);
        line.shot = await shot?.(`${level ?? ''}${line.step}`);
        return false;
      }
    }
    return true;
  };

  const command = async (cmd, args) => {
    const response = await settle(await link.request(cmd, '', args, 30), 30);
    if (response.status !== 'passed') throw new Error(`${cmd}: ${response.message}`);
  };

  try {
    await command('begin', { ...scenario.begin, adMode: ads });
    await newErrors();   // errors from before the run are not this run's
    const good = await playAll(scenario.steps);
    if (!good || report.levels.failed.length) report.status = 'failed';
    if (good) await command('end');
  } catch (e) {
    if (!(e instanceof NotResponding)) throw e;
    report.status = 'failed';
    report.message = e.message;
  }
  report.finishedAt = new Date().toISOString();
  return report;
}

/** Closes a real ad without ever touching it: screenshot, let it play, Back. Returns the problem, or undefined when the game runs again. */
export function adCloser({ shot, settleMs = 3000, watchMs = 35000, closeMs = 6000, pollMs = 500 }) {
  return async (kind, link) => {
    const covered = async () => !!parse((await link.request('ping', '', undefined, 5)).data)?.paused;
    const becomes = async wanted => {
      const until = Date.now() + closeMs;
      do {
        if (await covered() === wanted) return true;
        await sleep(pollMs);
      } while (Date.now() < until);
      return false;
    };
    if (!await becomes(true)) return `no ad covers the game (${kind})`;
    await sleep(settleMs);   // the ad fades in from black
    await shot(`ad-${kind}`);
    await sleep(watchMs);
    const back = await link.request('back', '', undefined, 5);   // the game presses Back in its own app; some phones refuse adb's key
    if (back.status !== 'passed') return `Back was not pressed: ${back.message}`;
    if (await becomes(false)) {
      await sleep(settleMs);
      if (!await covered()) return undefined;   // some ads come back
    }
    await shot(`ad-${kind}-open`);
    return `the ${kind} ad still covers the game; close it by hand, never tap the ad itself`;
  };
}

/** Load of the game on a phone over 5 s, by adb only, so it costs the game nothing and works in any build. */
export function phonePerf(adb, appId) {
  const script = `P=$(pidof ${appId}); cpu() { echo "@cpu $(cut -d' ' -f1 /proc/uptime) $(cat /proc/$P/stat)"; }; dumpsys SurfaceFlinger --timestats -clear -enable >/dev/null; cpu; sleep 5; cpu; `
    + `dumpsys SurfaceFlinger --timestats -dump -maxlayers 6; dumpsys SurfaceFlinger --timestats -disable >/dev/null; `
    + `dumpsys meminfo $P; echo "@threads $(ls /proc/$P/task | wc -l)"; `
    + `ps -A -o RSS,NAME | grep webview | grep sandboxed | while read r n; do echo "@webview $r"; done; dumpsys battery | grep temperature`;
  return async () => readPerf(await adb('shell', script), appId);
}

/** cpuPercent: 100 is one full core. slow50ms: frames that took 50 ms or more. webviewMb: all WebView renderers on the phone. */
export function readPerf(text, appId) {
  const layer = text.split('layerName = ').find(part => part.startsWith(`SurfaceView[${appId}`));
  if (!layer) throw new Error('no frames: the game is not running or the screen is off');
  const number = (pattern, from = text) => { const m = pattern.exec(from); return m ? Number(m[1]) : undefined; };
  const mb = kb => (kb === undefined ? undefined : Math.round(kb / 1024));
  const frames = /present2present histogram is as below:\s*\n(.*)/.exec(layer)?.[1] ?? '';
  const slow = [...frames.matchAll(/(\d+)ms=(\d+)/g)].filter(m => Number(m[1]) >= 50).reduce((sum, m) => sum + Number(m[2]), 0);
  const cpu = [...text.matchAll(/^@cpu ([\d.]+) .*\) \S (.*)$/gm)].map(m => {
    const fields = m[2].split(' ');   // after the state; fields 14 and 15 of /proc/pid/stat are utime and stime, 100 per second
    return { at: Number(m[1]), used: (Number(fields[10]) + Number(fields[11])) / 100 };
  });
  return {
    fps: number(/averageFPS = ([\d.]+)/, layer),
    frames: number(/totalFrames = (\d+)/, layer),
    dropped: number(/droppedFrames = (\d+)/, layer),
    slow50ms: slow,
    cpuPercent: cpu.length === 2 ? Math.round((cpu[1].used - cpu[0].used) / (cpu[1].at - cpu[0].at) * 100) : undefined,
    memoryMb: mb(number(/TOTAL PSS:\s+(\d+)/)),
    nativeMb: mb(number(/Native Heap:\s+(\d+)/)),
    graphicsMb: mb(number(/Graphics:\s+(\d+)/)),
    threads: number(/@threads (\d+)/),
    webviewMb: mb([...text.matchAll(/@webview (\d+)/g)].reduce((sum, m) => sum + Number(m[1]), 0)),
    temperature: number(/temperature: (\d+)/) / 10,
  };
}

/** True only when the ad SDK itself logged that it serves test ads. */
export const adsAreTest = (log, line) => !!line && log.includes(line);

/** The game a command talks to: the named one, or the only one started. */
export function chooseTarget(started, named) {
  if (named && !started.includes(named)) throw new Error(`${named} is not started`);
  if (!named && started.length > 1) throw new Error('Editor and phone are both open: add --on editor or --on phone.');
  return named ?? started[0] ?? '';
}

/** start, run, stop; stop also runs when run throws. */
export async function job({ start, run, stop }) {
  await start();
  try { return await run(); }
  finally { await stop(); }
}

const filesUnder = (root, sub = '') => fs.readdirSync(path.join(root, sub), { withFileTypes: true })
  .flatMap(e => (e.isDirectory() ? filesUnder(root, path.posix.join(sub, e.name)) : [path.posix.join(sub, e.name)]));

/** Save files in a folder on this PC (Editor). Files that do not exist are skipped. */
export class FolderStore {
  constructor(root, names) { this.root = root; this.names = names; }
  async pull(to) {
    for (const name of this.names)
      if (fs.existsSync(path.join(this.root, name))) fs.cpSync(path.join(this.root, name), path.join(to, name), { recursive: true });
  }
  async push(from) { fs.cpSync(from, this.root, { recursive: true, force: true }); }
  async remove(file) { fs.rmSync(path.join(this.root, file), { force: true }); }
}

/** Save files in the app's external data folder on the phone. */
export class PhoneStore {
  constructor(adb, root, names) { this.adb = adb; this.root = root; this.names = names; }
  async pull(to) {
    const present = (await this.adb('shell', `cd ${this.root} && ls -d ${this.names.join(' ')} 2>/dev/null; true`)).split(/\s+/).filter(Boolean);
    for (const name of present) await this.adb('pull', `${this.root}/${name}`, path.join(to, name));
  }
  async push(from) {
    for (const file of filesUnder(from)) await this.adb('push', path.join(from, file), `${this.root}/${file}`);
  }
  async remove(file) { await this.adb('shell', `rm -f '${this.root}/${file}'`); }
}

/** Keeps the only good copy of the save safe: never overwrites a backup that was not restored yet. */
export class SaveGuard {
  constructor(store, dir) { this.store = store; this.dir = dir; }

  async backup() {
    if (fs.existsSync(this.dir)) throw new Error(`${this.dir} holds a save that was not put back. Run stop first.`);
    const partial = this.dir + '.partial';
    fs.rmSync(partial, { recursive: true, force: true });
    fs.mkdirSync(partial, { recursive: true });
    await this.store.pull(partial);
    if (!filesUnder(partial).length) throw new Error('No save files found, so nothing was backed up.');
    await rename(partial, this.dir);
  }

  /** Moves the backup aside unused: the game was never started. */
  async discard() { if (fs.existsSync(this.dir)) await rename(this.dir, `${this.dir}-${stamp()}`); }

  /** Puts the save back, removes save files the run created, and returns what still differs. The save it replaces is kept beside the backup. */
  async restore() {
    if (!fs.existsSync(this.dir)) return [];
    const replaced = `${this.dir}.replaced-${stamp()}`;
    fs.rmSync(replaced, { recursive: true, force: true });
    fs.mkdirSync(replaced, { recursive: true });
    await this.store.pull(replaced);
    const wanted = filesUnder(this.dir);
    await this.store.push(this.dir);
    for (const file of filesUnder(replaced)) if (!wanted.includes(file)) await this.store.remove(file);

    const after = this.dir + '.after';
    fs.rmSync(after, { recursive: true, force: true });
    fs.mkdirSync(after, { recursive: true });
    await this.store.pull(after);
    const different = [...new Set([...wanted, ...filesUnder(after)])].filter(f => {
      const a = path.join(this.dir, f), b = path.join(after, f);
      return !fs.existsSync(a) || !fs.existsSync(b) || !fs.readFileSync(a).equals(fs.readFileSync(b));
    });
    fs.rmSync(after, { recursive: true, force: true });
    if (!different.length) await rename(this.dir, `${this.dir}-${stamp()}`);
    return different;
  }
}

/** Where backups and markers live. Not in Temp: Unity empties that folder at every start, and a backup may be the only good save. */
export function workFolder(project, config) {
  const folder = path.resolve(project, config.workDir ?? 'UserSettings/agent-link');
  if (/^temp([\\/]|$)/i.test(path.relative(project, folder))) throw new Error('workDir must not lie in Temp: Unity deletes it.');
  return folder;
}

/** Backs up, opens the game, waits for it. A refused start leaves the save alone; a game that never answers is closed and undone. */
export async function launch({ backup, open, ready, discard, undo }) {
  await backup();
  try { await open(); } catch (e) { await discard(); throw e; }
  try { return await ready(); } catch (e) { await undo(); throw e; }
}

/** Windows refuses a rename for a moment while a virus scanner reads the new files. */
async function rename(from, to) {
  for (let tries = 1; ; tries++) {
    try { return fs.renameSync(from, to); }
    catch (e) { if (tries === 10 || !['EPERM', 'EBUSY', 'EACCES'].includes(e.code)) throw e; }
    await sleep(300);
  }
}

const stamp = () => new Date().toISOString().replace(/[-:]/g, '').replace('T', '-').slice(0, 15);

// ---------------------------------------------------------------- command line

const HELP = `agent-link start editor|phone [--install]
agent-link send <cmd> [name] [args-json]        cmd: hello state do check logs begin end ping back
agent-link run <scenario> [--levels 5-20] [--ads fake|real] [--test-device-confirmed]
agent-link job editor|phone <scenario> [run options]   start, run, stop
agent-link shot <name>
agent-link stop
Add --on editor|phone when both are started.`;

async function main(argv) {
  const configPath = process.env.AGENT_LINK_CONFIG;
  if (!configPath) throw new Error('AGENT_LINK_CONFIG must name the project config file.');
  const config = JSON.parse(fs.readFileSync(configPath, 'utf8'));
  const project = path.resolve(path.dirname(configPath), config.project ?? '.');
  const inProject = p => path.resolve(project, p);
  const work = workFolder(project, config);
  const reports = inProject(config.reportDir ?? 'AutoTestReports/agent-link');
  fs.mkdirSync(work, { recursive: true });
  fs.mkdirSync(reports, { recursive: true });
  const targetFile = kind => path.join(work, `target-${kind}.txt`);

  const flags = {}, words = [];
  for (let i = 0; i < argv.length; i++) {
    if (!argv[i].startsWith('--')) { words.push(argv[i]); continue; }
    const name = argv[i].slice(2);
    flags[name] = ['levels', 'ads', 'on'].includes(name) ? argv[++i] : true;
  }

  const target = () => chooseTarget(['editor', 'phone'].filter(kind => fs.existsSync(targetFile(kind))), flags.on);
  // The phone gets its own port on this PC, so it can run at the same time as the Editor.
  const port = kind => (kind === 'phone' ? PORT + 1 : PORT);

  const adbPath = process.env.ADB || config.adb;
  const adb = async (...args) => (await exec(adbPath, args, { maxBuffer: 1 << 26 })).stdout.replace(/\r/g, '');
  const phoneData = `/sdcard/Android/data/${config.appId}/files`;
  const editorData = path.join(process.env.USERPROFILE ?? '', 'AppData', 'LocalLow', ...(config.editorData ?? []));
  const editor = async method => {
    try { return (await exec('bash', [config.unityBridge, `exec:${method}`, '60'], { cwd: project })).stdout; }
    catch (e) { throw new Error(`Unity: ${e.stdout || e.message}`); }
  };
  const guard = kind => new SaveGuard(
    kind === 'phone' ? new PhoneStore(adb, phoneData, config.saveFiles) : new FolderStore(editorData, config.saveFiles),
    path.join(work, `save-${kind}`));

  const shot = async name => {
    if (target() !== 'phone') return undefined;
    const file = path.join(reports, `${stamp()}-${String(name).replace(/[^\w.-]+/g, '_')}.png`);
    try {
      const { stdout } = await exec(adbPath, ['exec-out', 'screencap', '-p'], { encoding: 'buffer', maxBuffer: 1 << 26 });
      fs.writeFileSync(file, stdout);
      return file;
    } catch { return undefined; }
  };

  const waitForGame = async (kind, seconds) => {
    const until = Date.now() + seconds * 1000;
    let last = 'no connection';
    while (Date.now() < until) {
      let link;
      try {
        link = await Link.connect(port(kind), { graceMs: 2000 });
        const hello = await link.request('hello', '', undefined, 3);
        if (hello.status === 'passed') return JSON.parse(hello.data);
        last = hello.message;
      } catch (e) { last = e.message; }
      finally { link?.close(); }
      await sleep(1000);
    }
    throw new Error(`The game did not open the link in ${seconds} s (${last}).`);
  };

  const start = async kind => {
    if (kind !== 'editor' && kind !== 'phone') throw new Error(HELP);
    if (kind === 'phone') {
      if (/isKeyguardShowing=true/.test(await adb('shell', 'dumpsys window'))) throw new Error('The phone is locked.');
      await adb('shell', `am force-stop ${config.appId}`);
    }
    const hello = await launch({
      backup: () => guard(kind).backup(),
      open: async () => {
        if (kind === 'phone') {
          if (flags.install) console.log((await adb('install', '-r', inProject(config.apk))).trim());
          await adb('forward', `tcp:${port(kind)}`, `tcp:${PORT}`);
          await adb('shell', `echo phone > ${phoneData}/agent-link.txt`);
          fs.writeFileSync(targetFile(kind), kind);
          await adb('shell', `logcat -c; am start -n ${config.appId}/${config.activity}`);
        } else {
          await editor(config.editorStart);
          fs.writeFileSync(targetFile(kind), kind);
        }
      },
      ready: () => waitForGame(kind, 120),
      discard: async () => {
        fs.rmSync(targetFile(kind), { force: true });
        if (kind === 'phone') await adb('shell', `rm -f ${phoneData}/agent-link.txt`).catch(() => {});
        await guard(kind).discard();
      },
      undo: () => stop(kind),
    });
    console.log(`link open: ${hello.gameId} ${hello.appVersion}, ${hello.actions.length} actions`);
  };

  const stop = async (kind = target()) => {
    if (!kind) { console.log('nothing to stop'); return; }
    try {
      const link = await Link.connect(port(kind), { graceMs: 5000 });
      await link.request('end', '', undefined, 15);
      link.close();
    } catch { /* a dead game must not keep the save from going back */ }
    if (kind === 'phone') {
      await adb('shell', `am force-stop ${config.appId}; rm -f ${phoneData}/agent-link.txt`);
      await adb('forward', '--remove', `tcp:${port(kind)}`).catch(() => {});
    } else {
      await editor(config.editorStop);
      let open = true;
      for (let i = 0; i < 30 && open; i++) {
        open = await Link.connect(port(kind)).then(l => { l.close(); return true; }, () => false);
        if (open) await sleep(500);
      }
      if (open) throw new Error('The Editor is still in Play mode, so the save was not put back. Leave Play mode and run stop again.');
      await sleep(2000);   // the game writes its save while leaving Play mode
    }
    const different = await guard(kind).restore();
    if (different.length) throw new Error(`Save differs after restore, backup kept in ${path.join(work, `save-${kind}`)}: ${different.join(', ')}`);
    fs.rmSync(targetFile(kind));
    console.log('save restored and identical');
  };

  const needTestAds = async () => {
    if (!(target() === 'phone' && adsAreTest(await adb('logcat', '-d'), config.testAdsLog)))
      throw new Error(`Real ads refused: the phone log has no line "${config.testAdsLog}", so these would be live ads.`);
  };

  const run = async name => {
    if (flags.ads === 'real') await needTestAds();
    const file = fs.existsSync(name) ? name : path.join(inProject(config.scenarios), `${name}.json`);
    const link = await Link.connect(port(target()));
    try {
      const report = await runScenario(JSON.parse(fs.readFileSync(file, 'utf8')), {
        link, shot, closeAd: adCloser({ shot }), measure: target() === 'phone' ? phonePerf(adb, config.appId) : undefined, ads: flags.ads ?? 'fake', levels: flags.levels, testDeviceConfirmed: !!flags['test-device-confirmed'],
        ignoreLogs: config.ignoreLogs, log: line => console.log(line),
      });
      report.target = target();
      const out = path.join(reports, `${stamp()}-${report.scenario}.json`);
      fs.writeFileSync(out, JSON.stringify(report, null, 1));
      console.log(`${report.status.toUpperCase()} ${report.scenario} on ${report.target}, ${report.ads} ads, ${report.steps.length} steps`
        + (report.levels.passed.length + report.levels.failed.length ? `, levels ${report.levels.passed.length} passed, failed: ${report.levels.failed.join(' ') || 'none'}` : '')
        + `\n${out}`);
      if (report.status !== 'passed') process.exitCode = 1;
      return report;
    } finally { link.close(); }
  };

  const [command, ...rest] = words;
  switch (command) {
    case 'start': return start(rest[0]);
    case 'stop': return stop();
    case 'run': return run(rest[0]);
    case 'job': flags.on = rest[0]; return job({ start: () => start(rest[0]), run: () => run(rest[1]), stop });
    case 'shot': return console.log(await shot(rest[0] ?? 'shot'));
    case 'send': {
      if (rest[0] === 'begin' && rest[2] && JSON.parse(rest[2]).adMode === 'real') await needTestAds();
      const link = await Link.connect(port(target()));
      const response = await link.request(rest[0], rest[1], rest[2] ? JSON.parse(rest[2]) : undefined);
      link.close();
      console.log(JSON.stringify({ ...response, data: parse(response.data) }, null, 1));
      if (response.status !== 'passed') process.exitCode = 1;
      return;
    }
    default: throw new Error(HELP);
  }
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href)
  main(process.argv.slice(2)).catch(e => { console.error(e.message); process.exitCode = 1; });
