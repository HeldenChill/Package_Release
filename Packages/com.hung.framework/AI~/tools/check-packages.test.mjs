// node --test check-packages.test.mjs
import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { after, test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { check } from './check-packages.mjs';

const TOOL = join(dirname(fileURLToPath(import.meta.url)), 'check-packages.mjs');
const root = mkdtempSync(join(tmpdir(), 'check packages-'));
after(() => rmSync(root, { recursive: true, force: true }));

const id = letter => letter.repeat(32);
const meta = letter => `fileFormatVersion: 2\nguid: ${id(letter)}\n`;

function write(base, files) {
  for (const [path, content] of Object.entries(files)) {
    const full = join(base, path);
    mkdirSync(dirname(full), { recursive: true });
    writeFileSync(full, typeof content === 'string' ? content : JSON.stringify(content));
  }
  return base;
}

function project(name, manifest, files = {}) {
  const base = write(join(root, name), {
    'Packages/manifest.json': { dependencies: Object.fromEntries(manifest.map(p => [p, 'https://example.com#tag'])) },
    'Assets/Own.cs.meta': meta('0'),
    ...files,
  });
  execFileSync('git', ['init', '-q'], { cwd: base });
  return base;
}

function packages(name, suffix, wanted, found) {
  return write(join(root, name), {
    [`com.hung.a${suffix}/package.json`]: { name: 'com.hung.a', version: '1.0.0', dependencies: { 'com.hung.b': wanted, 'com.unity.ugui': '2.0.0' } },
    [`com.hung.a${suffix}/Runtime.meta`]: meta('c'),
    [`com.hung.a${suffix}/Runtime/A.cs.meta`]: meta('a'),
    [`com.hung.a${suffix}/Runtime/Hung.A.asmdef`]: { name: 'Hung.A' },
    [`com.hung.b${suffix}/package.json`]: { name: 'com.hung.b', version: found },
    'com.unity.other@1/Other.cs.meta': meta('0'),
  });
}

const COPY = {
  'Assets/My [Old] Code/A.cs.meta': meta('a'),
  'Assets/My [Old] Code/Hung.A.asmdef': '\ufeff{ "name": "Hung.A" }',
};
const EXPECTED = [
  'ASSEMBLY Hung.A: Assets/My [Old] Code/Hung.A.asmdef = com.hung.a/Runtime/Hung.A.asmdef',
  'ID Assets/My [Old] Code/A.cs = com.hung.a/Runtime/A.cs',
  'MANIFEST com.hung.a wants com.hung.b, not in Packages/manifest.json',
  'VERSION com.hung.a wants com.hung.b 2.0.0, found 2.1.0',
];

test('reports each kind once', () => {
  const found = check({ project: project('dirty', ['com.hung.a'], COPY), packages: packages('cache', '@1f', '2.0.0', '2.1.0') });
  assert.deepEqual(found.sort(), EXPECTED);
});

test('a clean project gives nothing', () => {
  const found = check({ project: project('clean', ['com.hung.a', 'com.hung.b']), packages: packages('fits', '@1f', '2.1.0', '2.1.0') });
  assert.deepEqual(found, []);
});

test('a listed package that was not looked at is a finding', () => {
  const found = check({ project: project('unseen', ['com.hung.a', 'com.hung.b', 'com.hung.local']), packages: packages('fits3', '@1f', '2.1.0', '2.1.0') });
  assert.deepEqual(found, ['MISSING com.hung.local: in Packages/manifest.json, not among the packages checked']);
});

test('a folder that shares its ID with a package folder counts', () => {
  const found = check({
    project: project('folder', ['com.hung.a', 'com.hung.b'], { 'Assets/Runtime.meta': meta('c') }),
    packages: packages('fits2', '@1f', '2.1.0', '2.1.0'),
  });
  assert.deepEqual(found, ['ID Assets/Runtime = com.hung.a/Runtime']);
});

test('an imported sample is no clash: Unity ignores Samples~ in the package', () => {
  const cache = write(packages('samples', '@1f', '2.1.0', '2.1.0'), {
    'com.hung.b@1f/Samples~/Basic/S.cs.meta': meta('5'),
    'com.hung.b@1f/Samples~/Basic/Hung.S.asmdef': { name: 'Hung.S' },
  });
  const found = check({
    project: project('sample', ['com.hung.a', 'com.hung.b'], {
      'Assets/Samples/S.cs.meta': meta('5'), 'Assets/Samples/Hung.S.asmdef': { name: 'Hung.S' },
    }),
    packages: cache,
  });
  assert.deepEqual(found, []);
});

test('reads a release clone, whose folders have no hash', () => {
  const found = check({ project: project('dirty2', ['com.hung.a'], COPY), packages: packages('clone', '', '2.0.0', '2.1.0') });
  assert.deepEqual(found.sort(), EXPECTED);
});

test('a package the project does not list gives no version noise', () => {
  const found = check({ project: project('empty', []), packages: packages('clone2', '', '2.0.0', '2.1.0') });
  assert.deepEqual(found, []);
});

test('command: findings exit 1, none exit 0, with a count', () => {
  const run = (p, k) => spawnSync(process.execPath, [TOOL, '--project', join(root, p), '--packages', join(root, k)], { encoding: 'utf8' });
  const dirty = run('dirty', 'cache');
  assert.equal(dirty.status, 1);
  assert.match(dirty.stdout, /\n4 finding\(s\), 2 package\(s\)\n$/);
  const clean = run('clean', 'fits');
  assert.equal(clean.status, 0);
  assert.equal(clean.stdout, '0 finding(s), 2 package(s)\n');
});

test('no package is an error, not a pass', () => {
  mkdirSync(join(root, 'nothing'), { recursive: true });
  for (const folder of ['nothing', 'missing']) {
    const run = spawnSync(process.execPath, [TOOL, '--project', join(root, 'clean'), '--packages', join(root, folder)], { encoding: 'utf8' });
    assert.equal(run.status, 2, folder);
    assert.ok(run.stderr.includes(join(root, folder)), run.stderr);
  }
});

test('a project without git is an error, not a pass', () => {
  const base = write(join(root, 'nogit'), { 'Packages/manifest.json': { dependencies: {} }, 'Assets/A.cs.meta': meta('a') });
  const run = spawnSync(process.execPath, [TOOL, '--project', base, '--packages', join(root, 'cache')], {
    encoding: 'utf8', env: { ...process.env, GIT_CEILING_DIRECTORIES: root },
  });
  assert.equal(run.status, 2);
});
