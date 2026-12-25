#!/usr/bin/env node
// Compares a Unity project with com.hung.* packages. Only reads.
//   node check-packages.mjs [--project <dir>] [--packages <dir>]
// --packages: the project's Library/PackageCache by default, or the Packages folder of a release clone
// to see what would clash before anything is installed.
//   ID        an asset or folder in Assets has the same ID as one in a package: Unity ignores one of them
//   ASSEMBLY  two asmdefs with one name: the project does not compile
//   VERSION   an installed package asks for another version than the one found
//   MISSING   the manifest lists a package that is not in the folder, for example a file: path; it was not checked
//   MANIFEST  an installed package needs one that Packages/manifest.json does not list
// Exit code: 0 no finding, 1 findings, 2 nothing could be checked.
// ponytail: asks git for the files, so folders ignored by git are not searched.
import { spawnSync } from 'node:child_process';
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { parseArgs } from 'node:util';

const readText = path => readFileSync(path, 'utf8').replace(/^\ufeff/, '');
const readJson = path => JSON.parse(readText(path));

function git(project, ...args) {
  const run = spawnSync('git', args, { cwd: project, encoding: 'utf8', maxBuffer: 1 << 28 });
  if (run.error || run.status > 1) throw new Error(`git ${args[0]} failed in ${project}: ${run.error?.message ?? run.stderr.trim()}`);
  return run.stdout;
}

function readPackages(folder) {
  if (!existsSync(folder)) throw new Error(`Folder not found: ${folder}`);
  const found = readdirSync(folder)
    .filter(name => name.startsWith('com.hung.') && existsSync(join(folder, name, 'package.json')))
    .map(name => ({ dir: join(folder, name), ...readJson(join(folder, name, 'package.json')) }));
  if (!found.length) throw new Error(`No com.hung.* package in ${folder}`);
  return found;
}

/** Everything Unity imports from a package: folders that end with ~ are invisible to it. */
const visibleFiles = dir => readdirSync(dir, { recursive: true })
  .map(path => path.replaceAll('\\', '/'))
  .filter(path => !/~(\/|$)/.test(path));

export function check({ project, packages }) {
  const installed = readPackages(packages);
  const byName = new Map(installed.map(p => [p.name, p]));
  const listed = readJson(join(project, 'Packages', 'manifest.json')).dependencies;
  const findings = Object.keys(listed).filter(name => name.startsWith('com.hung.') && !byName.has(name))
    .map(name => `MISSING ${name}: in Packages/manifest.json, not among the packages checked`);

  for (const p of installed.filter(p => p.name in listed)) {
    for (const [need, version] of Object.entries(p.dependencies ?? {}).filter(([n]) => n.startsWith('com.hung.'))) {
      if (!(need in listed)) findings.push(`MANIFEST ${p.name} wants ${need}, not in Packages/manifest.json`);
      const have = byName.get(need)?.version;
      if (have && have !== version) findings.push(`VERSION ${p.name} wants ${need} ${version}, found ${have}`);
    }
  }

  const ids = new Map(), assemblies = new Map();
  for (const p of installed) {
    for (const path of visibleFiles(p.dir)) {
      const full = join(p.dir, path);
      if (path.endsWith('.meta')) {
        const id = readText(full).match(/^guid: ([0-9a-f]{32})/m)?.[1];
        if (id) ids.set(id, `${p.name}/${path.slice(0, -5)}`);
      } else if (path.endsWith('.asmdef')) assemblies.set(readJson(full).name, `${p.name}/${path}`);
    }
  }

  for (const line of git(project, 'grep', '--untracked', '-z', '-E', '^guid: ', '--', 'Assets/*.meta').split('\n')) {
    const [path, id] = line.split(/\0guid: /);
    const owner = ids.get(id?.trim());
    if (owner) findings.push(`ID ${path.slice(0, -5)} = ${owner}`);
  }
  for (const path of git(project, 'ls-files', '-z', '--cached', '--others', '--exclude-standard', '--', 'Assets/*.asmdef').split('\0')) {
    if (!path || !existsSync(join(project, path))) continue;
    const name = readText(join(project, path)).match(/"name"\s*:\s*"([^"]+)"/)?.[1];
    if (assemblies.has(name)) findings.push(`ASSEMBLY ${name}: ${path} = ${assemblies.get(name)}`);
  }
  return findings;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  try {
    const { values } = parseArgs({ options: { project: { type: 'string', default: '.' }, packages: { type: 'string' } } });
    const project = resolve(values.project);
    const packages = resolve(values.packages ?? join(project, 'Library', 'PackageCache'));
    const findings = check({ project, packages });
    for (const line of findings) console.log(line);
    console.log(`${findings.length} finding(s), ${readPackages(packages).length} package(s)`);
    process.exitCode = findings.length ? 1 : 0;
  } catch (error) {
    console.error(error.message);
    process.exitCode = 2;
  }
}
