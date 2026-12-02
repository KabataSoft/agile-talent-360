import test from 'node:test';
import assert from 'node:assert/strict';
import * as fs from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { spawnSync } from 'node:child_process';
import {
  id, sha, canonical, libpqDatabase, relativeName, h2DatabasePath, inside, noLinks, rootDirectory,
  privateFile, writeNew, hashFile, tarInventory, normalizeSchema, parseArgs, command, acquireBackupLock,
} from './recovery-core.mjs';

const scripts = path.dirname(fileURLToPath(import.meta.url));
const scratch = path.join(scripts, `.recovery-test-${id()}`);
await fs.mkdir(scratch, { mode: 0o700 });
test.after(async () => { await fs.rm(scratch, { recursive: true }); });
let sequence = 0;
const fixture = async data => {
  const file = path.join(scratch, `${++sequence}.txt`);
  await writeNew(file, data); return file;
};
function tar(entries) {
  const result = [];
  for (const { name, type = '0', content = '', mode = 0o640 } of entries) {
    const bytes = Buffer.from(content), header = Buffer.alloc(512);
    header.write(name, 0, 100);
    const octal = (offset, length, value) =>
      header.write(`${value.toString(8).padStart(length - 1, '0')}\0`, offset, length);
    octal(100, 8, mode); octal(108, 8, 1001); octal(116, 8, 1002);
    octal(124, 12, bytes.length); octal(136, 12, 0);
    header.fill(32, 148, 156); header.write(type, 156, 1);
    header.write('ustar\0', 257, 6);
    header.write(`${header.reduce((a, b) => a + b, 0).toString(8).padStart(6, '0')}\0 `, 148, 8);
    result.push(header, bytes);
    if (bytes.length % 512) result.push(Buffer.alloc(512 - bytes.length % 512));
  }
  result.push(Buffer.alloc(1024)); return Buffer.concat(result);
}

test('CLI only accepts explicit nonduplicated options and absolute paths', () => {
  assert.equal(parseArgs(['backup', '--allow-service-pause', '--env-file', '/private.env'], '/root', '/env').allowPause, true);
  assert.equal(parseArgs(['verify', '/backup'], '/root', '/env').backup, '/backup');
  for (const args of [
    ['restore-test'], ['verify', '../backup'], ['verify', '/a', '/b'],
    ['backup', '--allow-service-pause', '--allow-service-pause'],
    ['list', '--allow-service-pause'], ['backup', '--env-file', '--root'],
    ['list', '--root', '/a', '--root', '/b'], ['backup', '--unknown'], ['destroy'],
    ['verify', '/backup', '--root', '/unused'],
  ]) assert.throws(() => parseArgs(args, '/root', '/env'));
});
test('relative artifact names cannot escape or inject checksum lines', () => {
  assert.equal(relativeName('private/postgres/db-0.dump'), 'private/postgres/db-0.dump');
  for (const name of ['', '../a', 'a/../b', '/etc/passwd', 'a//b', './a', 'a\\b', 'a\nb', 'a\0b'])
    assert.throws(() => relativeName(name));
  assert.equal(inside('/safe', '/safe/a'), true);
  assert.equal(inside('/safe', '/safe-other/a'), false);
});
test('database names cannot be interpreted as URI or libpq options', () => {
  assert.equal(libpqDatabase('normal'), "dbname='normal'");
  assert.equal(libpqDatabase("a' host=example"), "dbname='a\\' host=example'");
  assert.equal(libpqDatabase('postgresql://external/db'), "dbname='postgresql://external/db'");
  assert.equal(libpqDatabase('a\\b'), "dbname='a\\\\b'");
  assert.throws(() => libpqDatabase('bad\nname'));
});
test('H2 discovers both flat and directory-based Metabase storage without guessing', () => {
  assert.equal(h2DatabasePath([{ path: 'metabase.db.mv.db', type: '0' }]), 'metabase.db');
  assert.equal(h2DatabasePath([{ path: 'metabase.db/metabase.db.mv.db', type: '0' }]),
    'metabase.db/metabase.db');
  assert.throws(() => h2DatabasePath([]));
  assert.throws(() => h2DatabasePath([{ path: '../metabase.db.mv.db', type: '0' }]));
  assert.throws(() => h2DatabasePath([
    { path: 'metabase.db.mv.db', type: '0' },
    { path: 'other/metabase.db.mv.db', type: '0' },
  ]));
});
test('hashes are deterministic, private and exclusive', async () => {
  const file = await fixture('confidential-test-fixture');
  assert.equal(await hashFile(file), sha('confidential-test-fixture'));
  await assert.rejects(writeNew(file, 'overwrite'));
  await fs.chmod(file, 0o644);
  await assert.rejects(privateFile(file));
  await fs.chmod(file, 0o600);
  const linked = path.join(scratch, 'linked.txt');
  await fs.symlink(file, linked);
  await assert.rejects(privateFile(linked));
  await assert.rejects(noLinks(linked));
  const hard = path.join(scratch, 'hard.txt');
  await fs.link(file, hard);
  await assert.rejects(privateFile(hard));
});
test('only one backup can pause source services, even with different backup destinations', async () => {
  const lock = path.join(scratch, 'backup.lock');
  const release = await acquireBackupLock(lock);
  await assert.rejects(acquireBackupLock(lock), /bloqueo/);
  await release();
  const again = await acquireBackupLock(lock);
  await again();
  assert.equal(await fs.stat(lock).then(() => true, error => {
    if (error.code === 'ENOENT') return false;
    throw error;
  }), false);
});
test('backup destinations reject Git, public, temporary and outside-HOME paths', async () => {
  await assert.rejects(rootDirectory(scratch, process.env.HOME));
  await assert.rejects(rootDirectory('/etc/agile-backups', process.env.HOME));
  await assert.rejects(rootDirectory(path.join(process.env.HOME, 'Public', 'backups'), process.env.HOME));
  await assert.rejects(rootDirectory('/private/var/folders/forbidden', '/private/var/folders'));
});
test('portable tar retains bytes/modes/UID/GID, root and empty files', async () => {
  const file = await fixture(tar([
    { name: './', type: '5', mode: 0o700 },
    { name: './keys/', type: '5', mode: 0o700 },
    { name: './keys/data.xml', content: '<secret />' },
    { name: './empty', content: '' },
  ]));
  const entries = await tarInventory(file);
  assert.equal(entries.length, 4);
  const entry = entries.find(e => e.path === 'keys/data.xml');
  assert.deepEqual(entry, { path: 'keys/data.xml', type: '0', mode: 0o640,
    uid: 1001, gid: 1002, bytes: 10, sha256: sha('<secret />') });
});
test('tar refuses traversal, duplicate names, links, extensions and devices', async () => {
  for (const entries of [
    [{ name: '../escape' }], [{ name: '/absolute' }], [{ name: 'a/../../escape' }],
    [{ name: 'a' }, { name: 'a' }], [{ name: 'a', type: '2' }],
    [{ name: 'a', type: '1' }], [{ name: 'a', type: 'x' }],
    [{ name: 'a', type: 'L' }], [{ name: 'a', type: '3' }],
    [{ name: 'a' }, { name: 'a/child' }], [{ name: 'a\ninjection' }],
  ]) await assert.rejects(tarInventory(await fixture(tar(entries))));
});
test('tar refuses damaged/truncated archives and appended payloads', async () => {
  const good = tar([{ name: 'file', content: 'abc' }]);
  const damaged = Buffer.from(good); damaged[0] ^= 1;
  for (const data of [damaged, good.subarray(0, 600), Buffer.concat([good, Buffer.from('payload')])])
    await assert.rejects(tarInventory(await fixture(data)));
});
test('schema normalizes only generated restrictions/version comments', () => {
  const a = '-- Dumped by pg_dump version 16.4\n\\restrict random\nCREATE TABLE "a"();\n\\unrestrict random\n';
  const b = '-- Dumped by pg_dump version 16.5\n\\restrict other\nCREATE TABLE "a"();\n\\unrestrict other\n';
  assert.equal(normalizeSchema(a), normalizeSchema(b));
  assert.notEqual(normalizeSchema(a), normalizeSchema(a.replace('"a"', '"b"')));
  assert.equal(canonical({ b: 2, a: [3, { z: 1 }] }), '{"a":[3,{"z":1}],"b":2}');
});
test('subprocess errors never expose stderr or argv content', async () => {
  const secret = 'fixture-not-a-real-password';
  await assert.rejects(command(process.execPath, ['-e',
    `process.stderr.write(${JSON.stringify(secret)});process.exit(9)`], { stage: 'test-stage' }),
  error => error.message.includes('test-stage') && error.message.includes('9') && !error.message.includes(secret));
  assert.equal(await command(process.execPath, ['-e', 'process.stdout.write("ok")']), 'ok');
  await assert.rejects(command(process.execPath, ['-e', 'process.stdout.write("too big")'], { maxBytes: 2 }));
});
test('help is local and does not use Docker or credentials', async () => {
  const help = await command(process.execPath, [path.join(scripts, 'recovery.mjs'), '--help'], { env: { PATH: '' } });
  assert.match(help, /--allow-service-pause/);
  assert.match(help, /restore-test/);
  assert.match(help, /0700|privad/);
});
test('backup without consent refuses before contacting Docker or creating a backup', () => {
  const result = spawnSync(process.execPath, [path.join(scripts, 'recovery.mjs'), 'backup'],
    { env: { ...process.env, PATH: '' }, encoding: 'utf8' });
  assert.equal(result.status, 1);
  assert.match(result.stderr, /consentimiento/);
  assert.equal(result.stdout, '');
});
