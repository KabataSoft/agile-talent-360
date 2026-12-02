import { constants, createReadStream, createWriteStream } from 'node:fs';
import * as fs from 'node:fs/promises';
import path from 'node:path';
import { createHash, randomBytes } from 'node:crypto';
import { spawn } from 'node:child_process';

process.umask(0o077);
export const uid = process.getuid();
export class RecoveryError extends Error {
  constructor(stage, detail = 'validación rechazada') {
    super(`${stage}: ${detail}`);
    this.name = 'RecoveryError';
  }
}
export function check(value, stage, detail) {
  if (!value) throw new RecoveryError(stage, detail);
}
export const id = () => `${new Date().toISOString().replace(/[-:.]/g, '')}-${randomBytes(6).toString('hex')}`;
export const sha = data => createHash('sha256').update(data).digest('hex');
export const canonical = value => JSON.stringify(sort(value));
export function libpqDatabase(name) {
  check(typeof name === 'string' && name.length > 0 && !/[\0\r\n]/.test(name), 'postgres-nombre');
  return `dbname='${name.replace(/\\/g, '\\\\').replace(/'/g, "\\'")}'`;
}
function sort(value) {
  if (Array.isArray(value)) return value.map(sort);
  if (value && typeof value === 'object')
    return Object.fromEntries(Object.keys(value).sort().map(key => [key, sort(value[key])]));
  return value;
}
export function relativeName(name) {
  check(typeof name === 'string' && name.length > 0 && name.length < 1024
    && !name.includes('\\') && !/[\x00-\x1f\x7f]/.test(name)
    && !path.posix.isAbsolute(name)
    && name.split('/').every(part => part && part !== '.' && part !== '..'),
  'ruta', 'nombre de artefacto inseguro');
  return name;
}
export function h2DatabasePath(entries) {
  const databases = entries.filter(entry => entry.type === '0'
    && /(^|\/)metabase\.db\.mv\.db$/.test(entry.path));
  check(databases.length === 1, 'h2-archivo', 'se requiere una base H2 inequívoca');
  const file = relativeName(databases[0].path);
  check(/^[A-Za-z0-9._/-]+$/.test(file), 'h2-archivo', 'ruta H2 no admitida');
  return file.slice(0, -'.mv.db'.length);
}
export function inside(parent, child) {
  const rel = path.relative(parent, child);
  return rel === '' || (!rel.startsWith(`..${path.sep}`) && rel !== '..' && !path.isAbsolute(rel));
}
export async function noLinks(target, { missing = false, noGit = false } = {}) {
  check(path.isAbsolute(target) && !/[\x00-\x1f\x7f]/.test(target),
    'ruta', 'se requiere ruta absoluta sin caracteres de control');
  let current = path.parse(target).root;
  for (const part of target.split(path.sep).filter(Boolean)) {
    current = path.join(current, part);
    let st;
    try { st = await fs.lstat(current); }
    catch (error) {
      if (error.code === 'ENOENT' && missing) return;
      throw new RecoveryError('ruta', 'ruta inaccesible');
    }
    check(!st.isSymbolicLink(), 'ruta', 'no se permiten enlaces simbólicos');
    if (noGit && st.isDirectory()) {
      try {
        await fs.lstat(path.join(current, '.git'));
        throw new RecoveryError('ruta', 'destino dentro de Git');
      } catch (error) {
        if (error instanceof RecoveryError) throw error;
        if (error.code !== 'ENOENT') throw new RecoveryError('ruta');
      }
      // Also reject bare repositories.
      if (await exists(path.join(current, 'HEAD')) && await exists(path.join(current, 'objects'))
        && await exists(path.join(current, 'refs'))) throw new RecoveryError('ruta', 'repositorio bare');
    }
  }
}
export async function exists(file) {
  try { await fs.lstat(file); return true; }
  catch (error) { if (error.code === 'ENOENT') return false; throw error; }
}
export async function privateFile(file) {
  await noLinks(file);
  const st = await fs.lstat(file);
  check(st.isFile() && st.uid === uid && (st.mode & 0o7777) === 0o600 && st.nlink === 1,
    'permisos', 'archivo debe ser privado 0600, propio y sin enlaces');
  return st;
}
export async function privateDirectory(dir) {
  await noLinks(dir, { noGit: true });
  const st = await fs.lstat(dir);
  check(st.isDirectory() && st.uid === uid && (st.mode & 0o7777) === 0o700,
    'permisos', 'directorio debe ser privado 0700 y propio');
}
export async function rootDirectory(root, home, create = false) {
  root = path.resolve(root);
  home = path.resolve(home);
  check(inside(home, root) && root !== home, 'destino', 'use un directorio privado bajo HOME');
  check(!root.slice(home.length).split(path.sep).some(p => /^(?:public|shared|www|htdocs|sites)$/i.test(p)),
    'destino', 'directorio público prohibido');
  check(!/^\/(?:private\/)?(?:tmp|var\/tmp|var\/folders)(?:\/|$)/.test(root),
    'destino', 'directorio temporal o público prohibido');
  await noLinks(root, { missing: create, noGit: true });
  let ancestor = home;
  for (const part of ['', ...path.relative(home, root).split(path.sep)]) {
    if (part) ancestor = path.join(ancestor, part);
    if (!await exists(ancestor)) break;
    const st = await fs.lstat(ancestor);
    check(st.isDirectory() && st.uid === uid && (st.mode & 0o022) === 0,
      'destino', 'ancestros deben ser propios y no escribibles por terceros');
  }
  if (create) await fs.mkdir(root, { recursive: true, mode: 0o700 });
  await privateDirectory(root);
  return root;
}
export async function newDirectory(dir) {
  await fs.mkdir(dir, { mode: 0o700 });
  await privateDirectory(dir);
}
export async function writeNew(file, data) {
  const handle = await fs.open(file, 'wx', 0o600);
  try { await handle.writeFile(data); await handle.sync(); }
  finally { await handle.close(); }
}
export const writeJson = (file, value) => writeNew(file, `${JSON.stringify(value, null, 2)}\n`);
export async function readJson(file) {
  await privateFile(file);
  try { return JSON.parse(await fs.readFile(file, 'utf8')); }
  catch { throw new RecoveryError('json', 'metadatos inválidos'); }
}
export async function acquireBackupLock(directory) {
  await noLinks(directory, { missing: true });
  const parent = await fs.lstat(path.dirname(directory));
  check(parent.isDirectory() && parent.uid === uid && (parent.mode & 0o7777) === 0o700,
    'bloqueo', 'directorio de bloqueo debe ser privado');
  try { await fs.mkdir(directory, { mode: 0o700 }); }
  catch (error) {
    if (error.code === 'EEXIST')
      throw new RecoveryError('bloqueo', 'ya existe un respaldo activo o un bloqueo pendiente de revisión');
    throw error;
  }
  const token = id(), owner = path.join(directory, 'owner.json');
  await writeJson(owner, { pid: process.pid, token, startedAt: new Date().toISOString() });
  return async () => {
    const recorded = await readJson(owner);
    check(recorded.pid === process.pid && recorded.token === token, 'bloqueo', 'propietario cambió');
    await fs.unlink(owner);
    await fs.rmdir(directory);
  };
}
export async function hashFile(file) {
  await privateFile(file);
  const hash = createHash('sha256');
  for await (const chunk of createReadStream(file, { flags: constants.O_RDONLY | constants.O_NOFOLLOW }))
    hash.update(chunk);
  return hash.digest('hex');
}
export async function inventory(dir, prefix = '') {
  const files = [];
  for (const entry of (await fs.readdir(path.join(dir, prefix), { withFileTypes: true }))
    .sort((a, b) => a.name.localeCompare(b.name))) {
    const name = relativeName(prefix ? `${prefix}/${entry.name}` : entry.name);
    const full = path.join(dir, name);
    if (entry.isDirectory()) {
      await privateDirectory(full);
      files.push(...await inventory(dir, name));
    } else {
      const st = await privateFile(full);
      files.push({ path: name, bytes: st.size, sha256: await hashFile(full), secret: true });
    }
  }
  return files;
}

let interrupted = false;
let currentChild;
let recovering = false;
export function installSignals() {
  const handler = () => {
    interrupted = true;
    if (!recovering) currentChild?.kill('SIGTERM');
  };
  process.on('SIGINT', handler);
  process.on('SIGTERM', handler);
  return () => {
    process.off('SIGINT', handler);
    process.off('SIGTERM', handler);
  };
}
export function recoveryMode(value) { recovering = value; }
export function assertActive() { check(!interrupted || recovering, 'señal', 'operación interrumpida'); }
export async function command(program, args, {
  stage = 'subproceso', input, inputFile, outputFile, env = {},
  maxBytes = 32 * 1024 * 1024, timeout = 300_000, protectedCommand = false,
} = {}) {
  assertActive();
  let output;
  if (outputFile) output = await fs.open(outputFile, 'wx', 0o600);
  let inputHandle;
  if (inputFile) {
    try {
      await privateFile(inputFile);
      inputHandle = await fs.open(inputFile, constants.O_RDONLY | constants.O_NOFOLLOW);
    } catch (error) {
      await output?.close(); throw error;
    }
  }
  return new Promise((resolve, reject) => {
    let child;
    try {
      child = spawn(program, args, {
        env: { ...process.env, ...env },
        stdio: [inputHandle ? inputHandle.fd : 'pipe', output ? output.fd : 'pipe', 'pipe'],
        shell: false,
      });
    } catch {
      output?.close(); inputHandle?.close();
      reject(new RecoveryError(stage, 'no se pudo iniciar')); return;
    }
    if (!protectedCommand) currentChild = child;
    let bytes = 0, overflow = false, timedOut = false;
    const chunks = [];
    child.stdout?.on('data', chunk => {
      bytes += chunk.length;
      if (bytes > maxBytes) { overflow = true; child.kill('SIGTERM'); }
      else chunks.push(chunk);
    });
    // stderr can contain SQL, connection strings or passwords. Never log or persist it.
    child.stderr.on('data', () => {});
    child.stdin?.on('error', () => {});
    if (!inputHandle) child.stdin.end(input ?? undefined);
    const timer = setTimeout(() => { timedOut = true; child.kill('SIGKILL'); }, timeout);
    child.on('error', () => {});
    child.on('close', async (code, signal) => {
      clearTimeout(timer);
      if (currentChild === child) currentChild = undefined;
      try {
        if (output) { await output.sync(); await output.close(); }
        await inputHandle?.close();
        check(code === 0 && !overflow && !timedOut, stage,
          `falló (salida ${Number.isInteger(code) ? code : 'no disponible'}${signal ? ', señal' : ''}${timedOut ? ', tiempo agotado' : ''}${overflow ? ', límite de salida' : ''})`);
        assertActive();
        resolve(Buffer.concat(chunks).toString('utf8'));
      } catch (error) { reject(error); }
    });
  });
}
export const docker = (args, options = {}) => command('docker', args, options);
export async function dockerJson(args, stage = 'docker-inspect') {
  const text = await docker(args, { stage });
  try { return JSON.parse(text); }
  catch { throw new RecoveryError(stage, 'JSON inválido'); }
}

// Deliberately accept only regular files/directories in portable ustar archives.
// PAX, GNU long names, sparse files, links and devices fail closed.
export async function tarInventory(file) {
  await privateFile(file);
  const stream = createReadStream(file);
  const iterator = stream[Symbol.asyncIterator]();
  let pending = Buffer.alloc(0), done = false;
  async function take(size) {
    while (pending.length < size && !done) {
      const next = await iterator.next();
      done = next.done;
      if (!done) pending = Buffer.concat([pending, next.value]);
    }
    check(pending.length >= size, 'tar', 'archivo truncado');
    const result = pending.subarray(0, size);
    pending = pending.subarray(size);
    return result;
  }
  const text = b => b.toString('utf8').replace(/\0.*$/s, '');
  const octal = b => {
    const value = text(b).trim();
    check(/^[0-7]*$/.test(value), 'tar', 'número no portable');
    const n = parseInt(value || '0', 8);
    check(Number.isSafeInteger(n), 'tar');
    return n;
  };
  const entries = [], seen = new Set();
  let zeros = 0;
  try {
    while (true) {
      const h = await take(512);
      if (h.every(n => n === 0)) { if (++zeros === 2) break; continue; }
      check(zeros === 0, 'tar', 'terminador inválido');
      const stored = octal(h.subarray(148, 156));
      const sum = h.reduce((n, byte, i) => n + (i >= 148 && i < 156 ? 32 : byte), 0);
      check(sum === stored, 'tar', 'cabecera corrupta');
      const magic = text(h.subarray(257, 263));
      check(magic === '' || magic === 'ustar' || magic === 'ustar ', 'tar', 'formato no soportado');
      let name = text(h.subarray(0, 100));
      const prefix = text(h.subarray(345, 500));
      if (prefix) name = `${prefix}/${name}`;
      name = name.replace(/^\.\//, '').replace(/\/$/, '');
      const type = h[156] === 0 ? '0' : String.fromCharCode(h[156]);
      check(type === '0' || type === '5', 'tar', 'enlaces/tipos especiales no permitidos');
      const size = octal(h.subarray(124, 136));
      check(type !== '5' || size === 0, 'tar');
      const mode = octal(h.subarray(100, 108));
      check((mode & ~0o7777) === 0, 'tar');
      if (name === '' || name === '.') {
        check(type === '5', 'tar');
        name = '.';
      } else relativeName(name);
      check(!seen.has(name), 'tar', 'entrada duplicada');
      seen.add(name);
      const hash = createHash('sha256');
      let left = size;
      while (left) {
        const n = Math.min(left, 64 * 1024);
        hash.update(await take(n)); left -= n;
      }
      if (size % 512) await take(512 - size % 512);
      entries.push({ path: name, type, mode, uid: octal(h.subarray(108, 116)),
        gid: octal(h.subarray(116, 124)), bytes: size, sha256: hash.digest('hex') });
    }
    check(pending.every(n => n === 0), 'tar', 'datos posteriores al terminador');
    for await (const chunk of iterator) check(chunk.every(n => n === 0), 'tar', 'datos posteriores al terminador');
    for (const entry of entries) {
      let parent = path.posix.dirname(entry.path);
      while (parent !== '.') {
        const p = entries.find(e => e.path === parent);
        check(!p || p.type === '5', 'tar', 'padre no es directorio');
        parent = path.posix.dirname(parent);
      }
    }
    return entries.sort((a, b) => a.path < b.path ? -1 : a.path > b.path ? 1 : 0);
  } finally { stream.destroy(); }
}

export function normalizeSchema(text) {
  return text.replace(/^\\(?:un)?restrict .*$/gm, '')
    .replace(/^-- Dumped (?:from database|by pg_dump) version .*$/gm, '')
    .replace(/\n{3,}/g, '\n\n').trim() + '\n';
}
export function parseArgs(args, defaultRoot, defaultEnv) {
  const commandName = args.shift() ?? '--help';
  check(['--help', 'help', 'backup', 'verify', 'list', 'restore-test'].includes(commandName),
    'argumentos', 'comando desconocido; use --help');
  const result = { command: commandName, root: defaultRoot, envFile: defaultEnv, allowPause: false };
  const seen = new Set();
  while (args.length) {
    const arg = args.shift();
    if ((arg === '--root' && ['backup', 'list', 'restore-test'].includes(commandName))
      || (arg === '--env-file' && commandName === 'backup')) {
      check(!seen.has(arg), 'argumentos', 'opción duplicada');
      seen.add(arg);
      const value = args.shift();
      check(value && !value.startsWith('-') && path.isAbsolute(value), 'argumentos', 'ruta absoluta requerida');
      result[arg === '--root' ? 'root' : 'envFile'] = value;
    } else if (arg === '--allow-service-pause' && commandName === 'backup') {
      check(!result.allowPause, 'argumentos', 'opción duplicada'); result.allowPause = true;
    } else if (['verify', 'restore-test'].includes(commandName) && !arg.startsWith('-') && !result.backup) {
      check(path.isAbsolute(arg), 'argumentos', 'BACKUP debe ser ruta absoluta'); result.backup = arg;
    } else throw new RecoveryError('argumentos', 'opción desconocida o sobrante');
  }
  if (['verify', 'restore-test'].includes(commandName))
    check(result.backup, 'argumentos', 'falta BACKUP');
  if (['--help', 'help'].includes(commandName)) check(seen.size === 0, 'argumentos');
  return result;
}
