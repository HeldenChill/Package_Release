// node --test agent-link.test.mjs
import test from 'node:test';
import assert from 'node:assert/strict';
import net from 'node:net';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { Link, SaveGuard, FolderStore, runScenario, job, adCloser, adsAreTest, chooseTarget, workFolder, launch, readPerf } from './agent-link.mjs';

const ok = (data = '{"scene":"x"}') => ({ status: 'passed', message: '', data });

/** A TCP game. reply(request) returns a response body, or null to stay silent. */
async function fakeGame(t, reply) {
  const seen = [];
  const server = net.createServer(socket => {
    let buffer = '';
    socket.on('error', () => {});
    socket.on('data', chunk => {
      buffer += chunk;
      let end;
      while ((end = buffer.indexOf('\n')) >= 0) {
        const request = JSON.parse(buffer.slice(0, end));
        buffer = buffer.slice(end + 1);
        seen.push(request);
        let body = reply(request);
        if (body === undefined) body = request.cmd === 'logs' ? ok('{"errors":[]}') : ok();
        if (body) socket.write(JSON.stringify({ id: request.id, ...body }) + '\n');
      }
    });
  });
  await new Promise(done => server.listen(0, '127.0.0.1', done));
  const link = await Link.connect(server.address().port, { graceMs: 200 });
  t.after(() => { link.close(); server.close(); });
  return { link, seen, names: () => seen.filter(r => r.cmd === 'do' || r.cmd === 'check').map(r => r.name) };
}

const run = (link, steps, options = {}) =>
  runScenario({ name: 's', begin: {}, steps }, { link, ads: 'fake', shot: async () => 'shot.png', pollMs: 5, ...options });

test('playsStepsInOrder', async t => {
  const game = await fakeGame(t, () => undefined);
  const report = await run(game.link, [{ do: 'A', args: { intValue: 2 } }, { check: 'b.c' }, { do: 'D' }]);
  assert.equal(report.status, 'passed');
  assert.deepEqual(game.names(), ['A', 'b.c', 'D']);
  assert.deepEqual(JSON.parse(game.seen.find(r => r.name === 'A').args), { intValue: 2 });
  assert.equal(game.seen[0].cmd, 'begin');
  assert.equal(game.seen.at(-1).cmd, 'end');
  assert.equal(report.ads, 'fake');
});

test('replacesLevel', async t => {
  const game = await fakeGame(t, () => undefined);
  await run(game.link, [{ levels: '1-9', steps: [{ do: 'Play', args: { intValue: '$level' } }] }], { levels: '3-4' });
  assert.deepEqual(game.seen.filter(r => r.name === 'Play').map(r => JSON.parse(r.args).intValue), [3, 4]);
});

test('nextLevel_isLevelPlusOne', async t => {
  const game = await fakeGame(t, () => undefined);
  await run(game.link, [{ levels: '7', steps: [{ check: 'c', args: { intParam: '$next' } }] }]);
  assert.equal(JSON.parse(game.seen.find(r => r.name === 'c').args).intParam, 8);
});

test('levelsOption_picksFromSeveralLoops', async t => {
  const game = await fakeGame(t, () => undefined);
  const loop = n => ({ levels: String(n), onFail: 'next', steps: [{ do: 'L' + n }] });
  const report = await run(game.link, [loop(24), loop(2), loop(55)], { levels: '2-24' });
  assert.deepEqual(game.names(), ['L24', 'L2']);
  assert.deepEqual(report.levels.passed, [24, 2]);
});

test('levelsOption_matchingNothing_isRefused', async t => {
  const game = await fakeGame(t, () => undefined);
  await assert.rejects(run(game.link, [{ levels: '1-3', steps: [{ do: 'A' }] }], { levels: '50' }), /no level/);
});

test('onFailNext_continuesAndReportsFailed', async t => {
  const game = await fakeGame(t, r => r.name === 'Play' && JSON.parse(r.args).intValue === 2 ? { status: 'failed', message: 'no win', data: '{"s":1}' } : undefined);
  const report = await run(game.link, [{ levels: '1-3', onFail: 'next', steps: [{ do: 'Play', args: { intValue: '$level' } }, { do: 'After' }] }]);
  assert.equal(report.status, 'failed');
  assert.deepEqual(report.levels, { passed: [1, 3], failed: [2] });
  assert.equal(game.names().filter(n => n === 'After').length, 2);
  const bad = report.steps.find(s => s.status === 'failed');
  assert.equal(bad.level, 2);
  assert.equal(bad.message, 'no win');
  assert.deepEqual(bad.snapshot, { s: 1 });
  assert.equal(bad.shot, 'shot.png');
});

test('failureOutsideLevels_stopsAndKeepsRunOpen', async t => {
  const game = await fakeGame(t, r => r.name === 'A' ? { status: 'failed', message: 'x', data: '' } : undefined);
  const report = await run(game.link, [{ do: 'A' }, { do: 'B' }]);
  assert.equal(report.status, 'failed');
  assert.deepEqual(game.names(), ['A']);
  assert.ok(!game.seen.some(r => r.cmd === 'end'));
});

test('silentGame_isNotResponding', async t => {
  const game = await fakeGame(t, r => r.name === 'Hang' ? null : undefined);
  const report = await run(game.link, [{ levels: '1-5', onFail: 'next', steps: [{ do: 'Hang', timeout: 0.1 }] }]);
  assert.equal(report.status, 'failed');
  assert.match(report.steps.at(-1).message, /game not responding/);
  assert.equal(report.steps.length, 1);
});

test('loggedError_failsStep', async t => {
  const game = await fakeGame(t, r => r.cmd === 'logs' ? ok(JSON.stringify({ errors: ['NullReferenceException: x', 'known noise'] })) : undefined);
  const bad = await run(game.link, [{ do: 'A' }], { ignoreLogs: ['known noise'] });
  assert.equal(bad.status, 'failed');
  assert.match(bad.steps[0].message, /NullReferenceException/);
  assert.doesNotMatch(bad.steps[0].message, /known noise/);
  const quiet = await run(game.link, [{ do: 'A' }], { ignoreLogs: ['known noise', 'NullReference'] });
  assert.equal(quiet.status, 'passed');
});

test('pausedThenWait_getsResult', async t => {
  let waits = 0;
  const game = await fakeGame(t, r => {
    if (r.name === 'Ad') return { status: 'paused', message: '', data: '' };
    if (r.cmd === 'wait') return ++waits < 6 ? { status: 'paused', message: '', data: '' } : { status: 'failed', message: 'after ad', data: '' };
  });
  const report = await run(game.link, [{ do: 'Ad' }]);
  assert.equal(report.steps[0].message, 'after ad');
  const ad = game.seen.find(r => r.name === 'Ad');
  assert.ok(game.seen.filter(r => r.cmd === 'wait').every(r => r.id === ad.id));
});

test('realAds_refusedWithoutConfirmation', async t => {
  const game = await fakeGame(t, () => undefined);
  await assert.rejects(run(game.link, [{ do: 'A' }], { ads: 'real' }), /test-device-confirmed/);
  assert.equal(game.seen.length, 0);
});

function folders(t) {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'agent-link-'));
  t.after(() => fs.rmSync(root, { recursive: true, force: true }));
  const data = path.join(root, 'data');
  fs.mkdirSync(path.join(data, 'ComHung', 'Keys'), { recursive: true });
  fs.writeFileSync(path.join(data, 'ComHung', 'Keys', 'k'), 'key');
  fs.writeFileSync(path.join(data, 'energy.json'), 'full');
  const guard = new SaveGuard(new FolderStore(data, ['ComHung', 'energy.json', 'absent.json']), path.join(root, 'backup'));
  return { root, data, guard };
}

test('restore_putsSaveBackAndCompares', async t => {
  const { root, data, guard } = folders(t);
  await guard.backup();
  fs.writeFileSync(path.join(data, 'energy.json'), 'empty');
  fs.rmSync(path.join(data, 'ComHung', 'Keys', 'k'));
  assert.deepEqual(await guard.restore(), []);
  assert.equal(fs.readFileSync(path.join(data, 'energy.json'), 'utf8'), 'full');
  assert.equal(fs.readFileSync(path.join(data, 'ComHung', 'Keys', 'k'), 'utf8'), 'key');
  assert.ok(!fs.existsSync(path.join(root, 'backup')), 'backup is moved aside after a good restore');
  assert.equal(fs.readdirSync(root).filter(n => n.startsWith('backup-')).length, 1);
});

test('restore_keepsBackupWhenSaveDiffers', async t => {
  const { root, guard } = folders(t);
  await guard.backup();
  guard.store.push = async () => {};
  fs.writeFileSync(path.join(root, 'data', 'energy.json'), 'empty');
  assert.deepEqual(await guard.restore(), ['energy.json']);
  assert.ok(fs.existsSync(path.join(root, 'backup')));
});

test('restore_removesFilesTheRunCreated_andKeepsACopy', async t => {
  const { root, data, guard } = folders(t);
  await guard.backup();
  fs.writeFileSync(path.join(data, 'ComHung', 'Keys', 'new'), 'made by the run');
  fs.writeFileSync(path.join(data, 'other.txt'), 'not a save file');
  assert.deepEqual(await guard.restore(), []);
  assert.ok(!fs.existsSync(path.join(data, 'ComHung', 'Keys', 'new')));
  assert.ok(fs.existsSync(path.join(data, 'other.txt')), 'only save files are touched');
  const aside = fs.readdirSync(root).find(n => n.startsWith('backup.replaced-'));
  assert.equal(fs.readFileSync(path.join(root, aside, 'ComHung', 'Keys', 'new'), 'utf8'), 'made by the run');
});

test('workFolder_neverInUnitysTemp', () => {
  assert.equal(workFolder('/p', {}), path.resolve('/p', 'UserSettings/agent-link'));
  assert.throws(() => workFolder('/p', { workDir: 'Temp/x' }), /Temp/);
  assert.throws(() => workFolder('/p', { workDir: 'temp' }), /Temp/);
});

test('launch_refusedBeforeAnythingStarted_dropsTheBackup', async () => {
  const calls = [];
  const step = (name, fails) => async () => { calls.push(name); if (fails) throw new Error(name); };
  await assert.rejects(launch({ backup: step('backup'), open: step('open', true), ready: step('ready'), discard: step('discard'), undo: step('undo') }), /open/);
  assert.deepEqual(calls, ['backup', 'open', 'discard']);
});

test('launch_gameNeverAnswers_putsTheSaveBack', async () => {
  const calls = [];
  const step = (name, fails) => async () => { calls.push(name); if (fails) throw new Error(name); };
  await assert.rejects(launch({ backup: step('backup'), open: step('open'), ready: step('ready', true), discard: step('discard'), undo: step('undo') }), /ready/);
  assert.deepEqual(calls, ['backup', 'open', 'ready', 'undo']);
});

test('waitForRealAds_onlyWaitsInRealRuns', async t => {
  const steps = [{ do: 'A' }, { waitForRealAds: 0.2 }, { do: 'B' }];
  const took = async options => {
    const game = await fakeGame(t, () => undefined);
    const started = Date.now();
    const report = await run(game.link, steps, options);
    assert.equal(report.status, 'passed');
    assert.deepEqual(game.names(), ['A', 'B']);
    return Date.now() - started;
  };
  assert.ok(await took({}) < 180);
  assert.ok(await took({ ads: 'real', testDeviceConfirmed: true }) >= 200);
});

test('longPause_doesNotUseUpTheStep', async t => {
  let waits = 0;
  const game = await fakeGame(t, r => {
    if (r.name === 'Slow') return { status: 'paused', message: '', data: '' };
    if (r.cmd === 'wait') return ++waits < 30 ? { status: 'paused', message: '', data: '' } : ok();
  });
  const report = await run(game.link, [{ do: 'Slow', timeout: 0.05 }, { do: 'B' }]);
  assert.equal(report.status, 'passed');
  assert.deepEqual(game.names(), ['Slow', 'B']);
});

test('waitAfterPause_getsTheStepsTime', async t => {
  const game = await fakeGame(t, r => (r.name === 'Slow' ? { status: 'paused', message: '', data: '' } : undefined));
  await run(game.link, [{ do: 'Slow', timeout: 90 }]);
  assert.equal(game.seen.find(r => r.cmd === 'wait').timeout, 90);
});

test('neverUncovered_endsTheRun_notEachLevel', async t => {
  const game = await fakeGame(t, r => (r.cmd === 'do' || r.cmd === 'wait' ? { status: 'paused', message: '', data: '' } : undefined));
  const report = await run(game.link, [{ levels: '1-3', onFail: 'next', steps: [{ do: 'A' }] }], { coveredMs: 40 });
  assert.equal(report.status, 'failed');
  assert.equal(game.names().length, 1);
});

test('logsBehindAPause_areStillRead', async t => {
  let logs = 0;
  const game = await fakeGame(t, r => {
    if (r.cmd === 'logs') return ++logs === 2 ? { status: 'paused', message: '', data: '' } : ok('{"errors":[]}');
    if (r.cmd === 'wait') return ok('{"errors":["NullReferenceException"]}');
  });
  const report = await run(game.link, [{ do: 'A' }]);
  assert.match(report.steps[0].message, /NullReference/);
});

test('start_refusesWhenOldBackupExists', async t => {
  const { data, guard } = folders(t);
  await guard.backup();
  fs.writeFileSync(path.join(data, 'energy.json'), 'test data');
  await assert.rejects(guard.backup(), /stop/);
  await guard.restore();
  assert.equal(fs.readFileSync(path.join(data, 'energy.json'), 'utf8'), 'full');
});

test('restore_runsWhenRunThrows', async () => {
  const calls = [];
  await assert.rejects(job({
    start: async () => calls.push('start'),
    run: async () => { calls.push('run'); throw new Error('cable'); },
    stop: async () => calls.push('stop'),
  }), /cable/);
  assert.deepEqual(calls, ['start', 'run', 'stop']);
});

/** A game covered by an ad. Back closes it when `closes`; `refused` is what the game answers to back. */
function coveredGame({ closes = true, refused } = {}) {
  const calls = [];
  let covered = true;
  const link = {
    request: async cmd => {
      if (cmd !== 'back') return { status: 'passed', data: JSON.stringify({ paused: covered }) };
      calls.push('back');
      if (refused) return { status: 'error', message: refused };
      if (closes) covered = false;
      return { status: 'passed', message: '' };
    },
  };
  const shot = async name => { calls.push('shot ' + name); };
  return { calls, link, close: adCloser({ shot, settleMs: 5, watchMs: 1, closeMs: 30, pollMs: 2 }) };
}

test('adStep_real_shotsWaitsBackAndResumes', async () => {
  const phone = coveredGame();
  assert.equal(await phone.close('interstitial', phone.link), undefined);
  assert.deepEqual(phone.calls, ['shot ad-interstitial', 'back']);
});

test('adStep_real_backRefused_saysWhy', async () => {
  const phone = coveredGame({ refused: 'no back here' });
  assert.match(await phone.close('rewarded', phone.link), /no back here/);
});

test('adStep_real_adComesBack_isNotClosed', async () => {
  let pings = 0;
  const link = { request: async cmd => ({ status: 'passed', data: cmd === 'back' ? '' : JSON.stringify({ paused: ++pings !== 2 }) }) };
  const close = adCloser({ shot: async () => {}, settleMs: 5, watchMs: 1, closeMs: 20, pollMs: 2 });
  assert.match(await close('interstitial', link), /still covers the game/);
});

test('adsAreTest_needsTheTestModeLine', () => {
  assert.equal(adsAreTest('x\nD AppLovinSdk: Test Mode On: true\n', 'Test Mode On: true'), true);
  assert.equal(adsAreTest('D AppLovinSdk: Test Mode On: false', 'Test Mode On: true'), false);
  assert.equal(adsAreTest('', 'Test Mode On: true'), false);
  assert.equal(adsAreTest('anything', undefined), false);
});

test('adStep_real_notClosed_asksAgent', async () => {
  const phone = coveredGame({ closes: false });
  assert.match(await phone.close('rewarded', phone.link), /still covers the game/);
  assert.equal(phone.calls.at(-1), 'shot ad-rewarded-open');
});

test('adStep_real_noAd_isAProblem', async () => {
  const link = { request: async () => ({ status: 'passed', data: '{"paused":false}' }) };
  assert.match(await adCloser({ shot: async () => {}, settleMs: 5, watchMs: 1, closeMs: 20, pollMs: 2 })('interstitial', link), /no ad/);
});

test('chooseTarget_oneOpen_orNamed', () => {
  assert.equal(chooseTarget(['phone']), 'phone');
  assert.equal(chooseTarget(['editor', 'phone'], 'editor'), 'editor');
  assert.throws(() => chooseTarget(['editor', 'phone']), /--on/);
  assert.throws(() => chooseTarget(['editor'], 'phone'), /not started/);
  assert.equal(chooseTarget([]), '');
});

test('measure_isReportedPerStep_andLoggedInsideLoops', async t => {
  const game = await fakeGame(t, () => undefined);
  const lines = [];
  let fps = 60;
  const report = await run(game.link, [{ levels: '1-2', steps: [{ measure: 'after ad' }] }], { measure: async () => ({ fps: fps-- }), log: line => lines.push(line) });
  assert.equal(report.status, 'passed');
  assert.deepEqual(report.steps.map(s => [s.step, s.level, s.perf.fps]), [['measure after ad', 1, 60], ['measure after ad', 2, 59]]);
  assert.ok(lines.some(line => /level 2/.test(line) && /fps=59/.test(line)));
});

test('measure_withoutAPhone_isSkippedNotFailed', async t => {
  const game = await fakeGame(t, () => undefined);
  const report = await run(game.link, [{ measure: 'x' }]);
  assert.equal(report.status, 'passed');
  assert.match(report.steps[0].message, /not measured/);
});

test('measure_noFrames_fails', async t => {
  const game = await fakeGame(t, () => undefined);
  const report = await run(game.link, [{ measure: 'x' }], { measure: async () => { throw new Error('no frames'); } });
  assert.equal(report.status, 'failed');
  assert.match(report.steps[0].message, /no frames/);
});

const perfText = `@cpu 100.00 7 (om.block (x) y) S 872 872 0 0 -1 1 2 0 3 0 1000 500 0 0 10
layerName = SurfaceView[other.app/x](BLAST)#0
averageFPS = 11.000
present2present histogram is as below:
0ms=0 16ms=1 100ms=9
latch2present histogram is as below:
layerName = SurfaceView[my.app/x](BLAST)#0
totalFrames = 150
droppedFrames = 2
averageFPS = 30.500
present2present histogram is as below:
0ms=0 16ms=10 33ms=130 50ms=7 100ms=3
latch2present histogram is as below:
0ms=0 200ms=99
@cpu 105.00 7 (om.block (x) y) S 872 872 0 0 -1 1 2 0 3 0 1300 600 0 0 10
         Native Heap:    40960                          41928
            Graphics:    81920                          83180
           TOTAL PSS:   582656            TOTAL RSS:   682296       TOTAL SWAP PSS:      278
@threads 144
@webview 2048
@webview 1024
  temperature: 336`;

test('readPerf_readsOnlyTheGame', () => {
  assert.deepEqual(readPerf(perfText, 'my.app'), {
    fps: 30.5, frames: 150, dropped: 2, slow50ms: 10, cpuPercent: 80, memoryMb: 569, nativeMb: 40, graphicsMb: 80, threads: 144, webviewMb: 3, temperature: 33.6,
  });
});

test('readPerf_noFrames_throws', () => {
  assert.throws(() => readPerf('@threads 3', 'my.app'), /no frames/);
});
