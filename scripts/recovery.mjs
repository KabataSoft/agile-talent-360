#!/usr/bin/env node
import * as fs from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { randomBytes } from 'node:crypto';
import {
  RecoveryError, check, id, canonical, libpqDatabase, relativeName, h2DatabasePath, inside, noLinks, exists,
  privateFile, privateDirectory, rootDirectory, newDirectory, writeNew, writeJson, acquireBackupLock,
  readJson, hashFile, inventory, installSignals, recoveryMode, assertActive,
  command, docker, dockerJson, tarInventory, normalizeSchema, parseArgs,
} from './recovery-core.mjs';

const scripts = path.dirname(fileURLToPath(import.meta.url));
const repo = path.dirname(scripts);
const home = process.env.HOME ?? '';
const DEFAULT_ROOT = path.join(home, '.local/share/agile-talent360/backups');
const PG_IMAGE = 'sha256:f2f98726820d0342055351c6e9d36e705f5bfffb3dd53ff556325114b08afb6d';
const MB_IMAGE = 'sha256:f8dbde1aa67b525ed64637f1903a79c9320319360a9d7a3b995d68b8c0f3c2bb';
const BOOTSTRAP = 'identity_preflight_owner';
const VALIDATION_DB = 'agile_restore_validation';
const LABEL = 'agile-talent360.recovery';
const SOURCE = { pg: 'agile_talent_db', api: 'agile_talent_api', web: 'agile_talent_web', mb: 'metabase-taller4' };
const IDENTITY = ['AspNetUsers', 'AspNetRoles', 'AspNetUserRoles', 'AspNetUserClaims',
  'AspNetUserLogins', 'AspNetUserTokens', 'AspNetRoleClaims'];
const H2_TABLES = ['REPORT_CARD', 'REPORT_DASHBOARD', 'COLLECTION', 'METABASE_DATABASE', 'CORE_USER'];
const DATABASES_SQL = `SELECT coalesce(json_agg(datname ORDER BY datname COLLATE "C"), '[]')
  FROM pg_database WHERE NOT datistemplate;`;
const HELP = `Recuperación manual Block6D (Node >=20; Docker local; imágenes exactas ya disponibles).
  node scripts/recovery.mjs backup --allow-service-pause [--env-file /ruta/privada/.env] [--root /ruta/privada]
  node scripts/recovery.mjs verify /ruta/absoluta/BACKUP
  node scripts/recovery.mjs list [--root /ruta/privada]
  node scripts/recovery.mjs restore-test /ruta/absoluta/BACKUP [--root /ruta/privada]
  node scripts/recovery.mjs --help
Por defecto: ~/.local/share/agile-talent360/backups; env: .env local ignorado por Git.
Backup pausa API/Metabase y los recupera en finally; PostgreSQL permanece activo.
Sin borrado, sobreescritura, login de usuarios ni conexiones externas de clones.
Restore-test conserva volúmenes y contenedores nuevos detenidos; reportes privados
en ROOT/restore-tests. Los bundles incompletos terminan en .partial y no se restauran.
No se ejecutan contenedores principales desde un respaldo. Consulte scripts/operations.txt.`;

const sqlFile = name => path.join(scripts, `recovery-${name}.sql`);
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
function combineFailures(previous, next) {
  if (!previous) return next;
  const safe = error => error instanceof RecoveryError ? error.message : 'error de E/S';
  return new RecoveryError('etapas fallidas', `${safe(previous)}; ${safe(next)}`);
}
const jsonParse = (text, stage) => {
  try { return JSON.parse(text); } catch { throw new RecoveryError(stage, 'JSON inválido'); }
};
async function inspect(name) {
  const result = await dockerJson(['inspect', '--type', 'container', name]);
  check(result.length === 1, 'inspect'); return result[0];
}
function environment(container) {
  const result = Object.create(null);
  for (const entry of container.Config.Env ?? []) {
    const index = entry.indexOf('=');
    check(index > 0 && !Object.hasOwn(result, entry.slice(0, index)), 'inspect-env');
    result[entry.slice(0, index)] = entry.slice(index + 1);
  }
  return result;
}
function mountAt(container, destination, type) {
  const found = container.Mounts.filter(m => m.Destination === destination);
  check(found.length === 1 && found[0].Type === type, 'inspect-montaje', 'montaje esperado ausente');
  check(!container.Mounts.some(m => m.Destination.startsWith(`${destination}/`)),
    'inspect-montaje', 'montajes anidados no soportados');
  if (type === 'volume') check(/^[A-Za-z0-9][A-Za-z0-9_.-]+$/.test(found[0].Name), 'inspect-montaje');
  return found[0];
}
async function pg(container, user, database, sql, options = {}) {
  return docker(['exec', '-i', container, 'psql', '-X', '-qAt', '-v', 'ON_ERROR_STOP=1',
    '-U', user, '-d', libpqDatabase(database), ...(options.variables ?? [])],
  { stage: 'postgres-consulta', input: sql, ...options });
}
async function state(container, user, database, sql) {
  return jsonParse(await pg(container, user, database, sql), 'postgres-estado');
}
async function roles(container, user, sql, bootstrap) {
  return jsonParse(await pg(container, user, 'postgres',
    sql, { variables: ['-v', `bootstrap=${bootstrap}`, '-v', `init_owner=${user}`] }), 'postgres-roles');
}
function assertIdentity(snapshot) {
  const names = snapshot.tables.filter(t => t.schema === 'public').map(t => t.table);
  check([...IDENTITY, '__EFMigrationsHistory'].every(t => names.includes(t)),
    'identity', 'faltan tablas Identity o historial EF');
  check(names.some(t => /audit/i.test(t)), 'auditoría', 'falta tabla de auditoría');
}
async function schema(container, user, db, output) {
  const text = await docker(['exec', container, 'pg_dump', '-U', user, '-d', libpqDatabase(db),
    '--schema-only', '--quote-all-identifiers'], { stage: 'postgres-esquema', maxBytes: 64 * 1024 * 1024 });
  const normalized = normalizeSchema(text);
  if (output) await writeNew(output, normalized);
  return normalized;
}

class Resources {
  constructor(token, reportDir) {
    this.token = token; this.reportDir = reportDir;
    this.containers = []; this.volumes = []; this.counter = 0;
  }
  name(kind) { return `agile-recovery-${this.token.toLowerCase()}-${kind}-${++this.counter}`; }
  async volume(kind) {
    const name = this.name(kind);
    // Docker volume create is not exclusive; unpredictable names plus a prior exact inspect
    // and post-create ownership label prevent using an existing unlabelled resource.
    const all = await docker(['volume', 'ls', '--format', '{{.Name}}'], { stage: 'volumen-inventario' });
    check(!all.split('\n').includes(name), 'volumen-nuevo');
    this.volumes.push(name);
    await docker(['volume', 'create', '--label', `${LABEL}=${this.token}`, name], { stage: 'volumen-crear' });
    const [v] = await dockerJson(['volume', 'inspect', name]);
    check(v.Name === name && v.Labels?.[LABEL] === this.token && v.Driver === 'local'
      && Object.keys(v.Options ?? {}).length === 0, 'volumen-guardia');
    return name;
  }
  async run(kind, image, args, options = {}, mounts = [], extra = []) {
    const name = this.name(kind);
    this.containers.push(name);
    const [imageInfo] = await dockerJson(['image', 'inspect', image], 'imagen-montajes');
    check(imageInfo.Id === image, 'imagen-montajes');
    // Override image VOLUME declarations so Docker never creates unlabelled
    // anonymous volumes, even for short-lived tar/pg_restore helpers.
    const shadow = [];
    for (const destination of Object.keys(imageInfo.Config.Volumes ?? {})) {
      check(path.posix.isAbsolute(destination) && !/[:,\s]/.test(destination), 'imagen-montajes');
      if (!mounts.some(m => m.split(',').includes(`target=${destination}`)))
        shadow.push('--tmpfs', `${destination}:rw,noexec,nosuid,mode=0700`);
    }
    const detached = extra.includes('-d'), interactive = extra.includes('-i');
    await docker(['create', '--pull=never', '--name', name,
      '--label', `${LABEL}=${this.token}`, '--network', 'none',
      ...mounts.flatMap(m => ['--mount', m]), ...shadow, ...extra.filter(arg => arg !== '-d'),
      '--entrypoint', args[0], image, ...args.slice(1)],
    { stage: 'recurso-crear', env: options.env, protectedCommand: true, timeout: 60_000 });
    // Create finishes before attach/start. Cleanup can therefore always find the
    // labelled resource, even if a signal disconnects the attached Docker client.
    const result = await docker(['start', ...(!detached ? ['--attach', ...(interactive ? ['--interactive'] : [])] : []), name],
      { ...options, env: {}, protectedCommand: detached || options.protectedCommand });
    if (!detached) {
      const completed = await inspect(name);
      check(!completed.State.Running && completed.State.ExitCode === 0
        && !completed.State.OOMKilled && !completed.State.Error,
      options.stage ?? 'recurso-ejecutar', `contenedor falló (salida ${completed.State.ExitCode})`);
    }
    return { name, result };
  }
  async guard(name) {
    check(this.containers.includes(name), 'recurso-guardia');
    const c = await inspect(name);
    check(c.Name === `/${name}` && c.Config.Labels?.[LABEL] === this.token
      && c.HostConfig.NetworkMode === 'none'
      && Object.keys(c.HostConfig.PortBindings ?? {}).length === 0
      && c.Mounts.every(m => (m.Type === 'volume' && this.volumes.includes(m.Name)) || m.Type === 'tmpfs'),
    'recurso-guardia', 'recurso no aislado');
    return c;
  }
  async stopAll() {
    const failures = [];
    for (const name of this.containers.toReversed ? this.containers.toReversed() : [...this.containers].reverse()) {
      try {
        // Capture helpers legitimately use source read-only mounts, but are still new,
        // labelled and network-none. Never address a source by an arbitrary name here.
        const found = await docker(['ps', '-a', '--filter', `name=^/${name}$`, '--format', '{{.Names}}'],
          { stage: 'limpieza-inventario', protectedCommand: true });
        if (!found.trim()) continue;
        const c = await inspect(name);
        check(c.Config.Labels?.[LABEL] === this.token && c.Name === `/${name}`
          && c.HostConfig.NetworkMode === 'none', 'limpieza-guardia');
        await docker(['stop', '--time', '20', c.Id], { stage: 'clon-detener', protectedCommand: true });
        check(!(await inspect(name)).State.Running, 'clon-detener', 'contenedor sigue ejecutándose');
      } catch { failures.push(name); }
    }
    if (failures.length) throw new RecoveryError('limpieza', `${failures.length} contenedor(es) requieren revisión`);
  }
  summary() { return { containers: this.containers, volumes: this.volumes, network: 'none', ports: [] }; }
}
function volumeMount(name, target, readonly = false) {
  check(/^[A-Za-z0-9][A-Za-z0-9_.-]+$/.test(name), 'montaje-volumen');
  return `type=volume,source=${name},target=${target},volume-nocopy${readonly ? ',readonly' : ''}`;
}
function sourceMount(mount) {
  if (mount.Type === 'volume') return volumeMount(mount.Name, '/payload', true);
  check(mount.Type === 'bind' && !/[,\n\r]/.test(mount.Source), 'montaje-bind');
  return `type=bind,source=${mount.Source},target=/payload,readonly`;
}
async function archive(resources, mount, file) {
  await resources.run('tar-capture', PG_IMAGE, ['tar', '-C', '/payload', '-cpf', '-', '.'],
    { stage: 'archivo-capturar', outputFile: file, timeout: 600_000 },
    [sourceMount(mount)], ['--read-only', '--user', '0:0']);
}
async function unpack(resources, volume, file) {
  await resources.run('tar-restore', PG_IMAGE, ['tar', '-C', '/payload', '-xpf', '-'],
    { stage: 'archivo-restaurar', inputFile: file, timeout: 600_000 },
    [volumeMount(volume, '/payload')], ['-i', '--read-only', '--user', '0:0']);
}
async function compareVolume(resources, volume, backup, archiveName, evidenceDir) {
  const output = path.join(evidenceDir, `${archiveName}-restored.tar`);
  await archive(resources, { Type: 'volume', Name: volume }, output);
  const original = await tarInventory(path.join(backup, `${archiveName}.tar`));
  const restored = await tarInventory(output);
  check(canonical(original) === canonical(restored), 'archivos-comparar',
    'bytes, permisos o propietarios no coinciden');
}

async function waitReady(container, kind, expectedId) {
  const deadline = Date.now() + (kind === 'mb' ? 240_000 : 120_000);
  let probe;
  while (Date.now() < deadline) {
    assertActive();
    const c = await inspect(container);
    if (expectedId) check(c.Id === expectedId, 'servicio-identidad');
    check(c.State.Running, 'servicio-salud', 'contenedor detenido');
    if (kind === 'pg') {
      try {
        await docker(['exec', container, 'pg_isready', '-h', '127.0.0.1', '-U', BOOTSTRAP, '-d', VALIDATION_DB],
          { stage: 'postgres-salud', timeout: 10_000 });
        return;
      } catch { /* PostgreSQL may still be initializing. */ }
    } else if (c.State.Health) {
      if (c.State.Health.Status === 'healthy') return;
    } else if (kind === 'mb') {
      if (!probe) {
        const tool = await docker(['exec', container, 'sh', '-c', 'command -v curl || command -v wget'],
          { stage: 'metabase-sonda' });
        probe = tool.trim().split('\n')[0].endsWith('curl') ? 'curl' : 'wget';
      }
      try {
        const output = await docker(['exec', container, probe,
          ...(probe === 'curl' ? ['-fsS', '--max-time', '5'] : ['-qO-', '-T', '5']),
          'http://localhost:3000/api/health'], { stage: 'metabase-salud', timeout: 10_000 });
        check(jsonParse(output, 'metabase-salud').status === 'ok', 'metabase-salud'); return;
      } catch { /* A running Metabase JVM is not yet a healthy service. */ }
    } else throw new RecoveryError('servicio-salud', 'falta healthcheck');
    await sleep(2000);
  }
  throw new RecoveryError('servicio-salud', 'tiempo de espera agotado');
}

async function sourceContext() {
  const containers = {};
  for (const [key, name] of Object.entries(SOURCE)) {
    containers[key] = await inspect(name);
    check(containers[key].Name === `/${name}`, 'origen-identidad');
    check(!containers[key].State.Paused && !containers[key].State.Restarting
      && !containers[key].State.Dead, 'origen-estado');
  }
  const pgEnv = environment(containers.pg), apiEnv = environment(containers.api), mbEnv = environment(containers.mb);
  check(containers.pg.State.Running && containers.pg.Image === PG_IMAGE, 'postgres-imagen');
  check(containers.mb.Image === MB_IMAGE, 'metabase-imagen');
  check(pgEnv.POSTGRES_USER === 'agile_admin' && pgEnv.POSTGRES_DB === 'agile_talent_360_db',
    'postgres-configuración');
  check(apiEnv.DataProtection__KeyPath === '/var/agile-talent/keys', 'dp-configuración');
  check((apiEnv.METABASE_READONLY_USER || 'metabase_reader') === 'metabase_reader', 'reader-configuración');
  check((mbEnv.MB_DB_TYPE ?? 'h2') === 'h2' && mbEnv.MB_DB_FILE === '/metabase-data/metabase.db',
    'metabase-configuración');
  check(!mbEnv.MB_DB_CONNECTION_URI, 'metabase-configuración', 'URI de base alternativa no soportada');
  const dp = mountAt(containers.api, '/var/agile-talent/keys', 'volume');
  const tls = mountAt(containers.web, '/etc/nginx/tls', 'bind');
  const h2 = mountAt(containers.mb, '/metabase-data', 'volume');
  await noLinks(tls.Source);
  check(path.resolve(tls.Source) === path.join(home, '.config/agile-talent360/tls'),
    'tls-configuración', 'origen TLS inesperado');
  check(!tls.RW, 'tls-configuración', 'TLS debe estar montado solo lectura');
  const data = pgEnv.PGDATA || '/var/lib/postgresql/data';
  check(path.posix.isAbsolute(data) && !data.includes('..'), 'pgdata-configuración');
  check(containers.pg.Mounts.some(m => m.Type === 'volume'
    && (m.Destination === data || data.startsWith(`${m.Destination}/`))), 'pgdata-montaje');
  const databases = jsonParse(await pg(SOURCE.pg, pgEnv.POSTGRES_USER, 'postgres', DATABASES_SQL), 'postgres-bases');
  check(databases.includes('postgres') && databases.includes(pgEnv.POSTGRES_DB)
    && !databases.includes(VALIDATION_DB), 'postgres-bases');
  for (const name of databases) check(typeof name === 'string' && !/[\0\r\n]/.test(name), 'postgres-bases');
  const preflight = await pg(SOURCE.pg, pgEnv.POSTGRES_USER, 'postgres',
    `SELECT (SELECT rolsuper FROM pg_roles WHERE rolname=current_user)
      AND NOT EXISTS (SELECT FROM pg_roles WHERE rolname='${BOOTSTRAP}')
      AND NOT EXISTS (SELECT FROM pg_tablespace WHERE spcname NOT IN ('pg_default','pg_global'))
      AND NOT EXISTS (SELECT FROM pg_database WHERE NOT datistemplate AND (NOT datallowconn OR datconnlimit=0));`);
  check(preflight.trim() === 't', 'postgres-preflight', 'rol de bootstrap, tablespaces o conexiones incompatibles');
  return { containers, pgEnv, mbEnv, mounts: { dp, tls, h2 }, databases, user: pgEnv.POSTGRES_USER };
}
async function restartSources(context, attempted) {
  const failures = [], started = [];
  for (const kind of ['api', 'mb']) {
    if (!attempted.has(kind) || !context.containers[kind].State.Running) continue;
    try {
      const current = await inspect(SOURCE[kind]);
      check(current.Id === context.containers[kind].Id, 'servicio-identidad');
      if (!current.State.Running)
        await docker(['start', current.Id], { stage: 'servicio-recuperar', protectedCommand: true });
      started.push({ kind, containerId: current.Id });
    } catch { failures.push(SOURCE[kind]); }
  }
  // Start both before health waits so an unhealthy API cannot prolong H2 downtime.
  for (const { kind, containerId } of started) {
    try { await waitReady(SOURCE[kind], kind, containerId); }
    catch { failures.push(SOURCE[kind]); }
  }
  if (failures.length) throw new RecoveryError('servicio-recuperar',
    `ATENCIÓN: revisar salud de ${failures.join(', ')}`);
}

async function backup(options) {
  check(options.allowPause, 'consentimiento', 'backup requiere --allow-service-pause');
  const root = await rootDirectory(options.root, home, true);
  await noLinks(options.envFile);
  await privateFile(options.envFile);
  if (inside(repo, options.envFile)) {
    check(options.envFile === path.join(repo, '.env'), 'env', 'solo se admite .env local ignorado');
    const tracked = await command('git', ['-C', repo, 'ls-files', '--', '.env'], { stage: 'env-no-versionado' });
    check(!tracked.trim(), 'env', '.env no puede estar versionado');
    await command('git', ['-C', repo, 'check-ignore', '-q', '--', '.env'], { stage: 'env-ignorado' });
  } else await noLinks(options.envFile, { noGit: true });
  const token = id(), partial = path.join(root, `${token}.partial`), final = path.join(root, token);
  await newDirectory(partial);
  for (const folder of ['private', 'private/config', 'private/inspect', 'private/postgres', 'private/tool'])
    await newDirectory(path.join(partial, folder));
  const resources = new Resources(token, partial), attempted = new Set();
  let context, failure, manifest;
  const startedAt = new Date().toISOString();
  try {
    context = await sourceContext();
    for (const [kind, c] of Object.entries(context.containers))
      await writeJson(path.join(partial, 'private/inspect', `${kind}.json`), c);
    const imageMetadata = {};
    for (const image of [PG_IMAGE, MB_IMAGE]) {
      const meta = await dockerJson(['image', 'inspect', image]);
      check(meta.length === 1 && meta[0].Id === image, 'imagen-metadatos');
      imageMetadata[image] = { digests: meta[0].RepoDigests ?? [], architecture: meta[0].Architecture, os: meta[0].Os };
      await writeJson(path.join(partial, 'private/inspect', `${image === PG_IMAGE ? 'postgres' : 'metabase'}-image.json`), meta);
    }
    await fs.copyFile(options.envFile, path.join(partial, 'private/config/environment.env'), fs.constants.COPYFILE_EXCL);
    await fs.chmod(path.join(partial, 'private/config/environment.env'), 0o600);
    const gitHead = (await command('git', ['-C', repo, 'rev-parse', 'HEAD'], { stage: 'git-head' })).trim();
    const gitStatus = await command('git', ['-C', repo, 'status', '--porcelain=v1', '--untracked-files=all'], { stage: 'git-status' });
    await writeNew(path.join(partial, 'private/config/git-status.txt'), gitStatus);
    await command('git', ['-C', repo, 'diff', '--binary', 'HEAD', '--'],
      { stage: 'git-diff', outputFile: path.join(partial, 'private/config/git-diff.txt') });
    const tracked = (await command('git', ['-C', repo, 'ls-files', '-z'], { stage: 'git-archivos' })).split('\0').filter(Boolean);
    const configs = tracked.filter(name => /(^docker-compose\.ya?ml$|Dockerfile$|nginx\.conf$|(?:^|\/)(?:package(?:-lock)?\.json|global\.json|NuGet\.Config)$|\.csproj$|\.props$|appsettings[^/]*\.json$|\.env\.example$)/i.test(name));
    check(configs.includes('docker-compose.yml'), 'configuración');
    await newDirectory(path.join(partial, 'private/config/source'));
    for (const name of configs) {
      relativeName(name);
      await noLinks(path.join(repo, name));
      const out = path.join(partial, 'private/config/source', name);
      await fs.mkdir(path.dirname(out), { recursive: true, mode: 0o700 });
      await writeNew(out, await fs.readFile(path.join(repo, name)));
    }
    for (const name of ['state', 'roles', 'reader'])
      await writeNew(path.join(partial, `private/tool/${name}.sql`), await fs.readFile(sqlFile(name)));
    for (const name of ['recovery.mjs', 'recovery-core.mjs', 'operations.txt'])
      await writeNew(path.join(partial, 'private/tool', name), await fs.readFile(path.join(scripts, name)));
    const serverVersion = (await pg(SOURCE.pg, context.user, 'postgres', 'SHOW server_version;')).trim();
    const dumpVersion = (await docker(['exec', SOURCE.pg, 'pg_dump', '--version'], { stage: 'postgres-versión' })).trim();
    // Mark before stop: even an interrupted docker stop can have reached the daemon.
    for (const kind of ['api', 'mb']) {
      if (!context.containers[kind].State.Running) continue;
      attempted.add(kind);
      const c = await inspect(SOURCE[kind]);
      check(c.Id === context.containers[kind].Id, 'servicio-identidad');
      await docker(['stop', '--time', '45', c.Id],
        { stage: 'servicio-pausar', protectedCommand: true, timeout: 90_000 });
      const stopped = await inspect(SOURCE[kind]);
      check(!stopped.State.Running, 'servicio-pausar');
      if (kind === 'mb') check(stopped.State.ExitCode !== 137 && !stopped.State.OOMKilled,
        'metabase-detener', 'H2 no tuvo cierre limpio; se rechaza la captura');
    }
    check(!(await inspect(SOURCE.mb)).State.Running && !(await inspect(SOURCE.api)).State.Running,
      'captura-coordinada', 'API y Metabase deben estar detenidos');
    const pauseAt = new Date().toISOString();
    await archive(resources, context.mounts.h2, path.join(partial, 'h2.tar'));
    await archive(resources, context.mounts.dp, path.join(partial, 'dp.tar'));
    await archive(resources, context.mounts.tls, path.join(partial, 'tls.tar'));
    const rolesSQL = await fs.readFile(sqlFile('roles'), 'utf8');
    const beforeRoles = await roles(SOURCE.pg, context.user, rolesSQL, BOOTSTRAP);
    await docker(['exec', SOURCE.pg, 'pg_dumpall', '-U', context.user, '--globals-only'],
      { stage: 'postgres-globales', outputFile: path.join(partial, 'private/postgres/globals.sql') });
    await writeJson(path.join(partial, 'private/postgres/roles.json'), beforeRoles);
    const configPaths = jsonParse(await pg(SOURCE.pg, context.user, 'postgres',
      `SELECT json_build_object('postgresql.conf',current_setting('config_file'),
      'pg_hba.conf',current_setting('hba_file'),'pg_ident.conf',current_setting('ident_file'),
      'postgresql.auto.conf',current_setting('data_directory')||'/postgresql.auto.conf');`), 'postgres-config');
    for (const [name, source] of Object.entries(configPaths)) {
      check(['postgresql.conf', 'pg_hba.conf', 'pg_ident.conf', 'postgresql.auto.conf'].includes(name)
        && path.posix.isAbsolute(source) && !/[\0\r\n]/.test(source), 'postgres-config');
      await docker(['exec', SOURCE.pg, 'cat', '--', source],
        { stage: 'postgres-config', outputFile: path.join(partial, 'private/postgres', name) });
    }
    const databases = [];
    const stateSQL = await fs.readFile(sqlFile('state'), 'utf8');
    for (const [index, database] of context.databases.entries()) {
      const prefix = `private/postgres/db-${index}`;
      const before = await state(SOURCE.pg, context.user, database, stateSQL);
      if (database === context.pgEnv.POSTGRES_DB) assertIdentity(before);
      const beforeSchema = await schema(SOURCE.pg, context.user, database);
      await docker(['exec', SOURCE.pg, 'pg_dump', '-U', context.user, '-d', libpqDatabase(database),
        '--format=custom', '--create'],
      { stage: 'postgres-dump', outputFile: path.join(partial, `${prefix}.dump`), timeout: 900_000 });
      const afterSchema = await schema(SOURCE.pg, context.user, database, path.join(partial, `${prefix}.schema.sql`));
      check(beforeSchema === afterSchema, 'postgres-consistencia', 'cambió el esquema o sus ACL durante la captura');
      const after = await state(SOURCE.pg, context.user, database, stateSQL);
      check(canonical(before) === canonical(after), 'postgres-consistencia',
        'cambió la base durante la captura; detenga otros escritores');
      await writeJson(path.join(partial, `${prefix}.state.json`), after);
      databases.push({ name: database, prefix });
    }
    const afterRoles = await roles(SOURCE.pg, context.user, rolesSQL, BOOTSTRAP);
    check(canonical(afterRoles) === canonical(beforeRoles),
      'postgres-consistencia', 'cambiaron los roles');
    const afterDatabases = jsonParse(await pg(SOURCE.pg, context.user, 'postgres', DATABASES_SQL), 'postgres-bases');
    check(canonical(afterDatabases) === canonical(context.databases), 'postgres-consistencia',
      'cambió el inventario de bases');
    manifest = {
      format: 'agile-talent360-recovery', version: 1, status: 'complete',
      startedAt, capturedAt: new Date().toISOString(), pauseAt,
      source: { gitHead, gitDirty: gitStatus.length > 0,
        postgres: { image: PG_IMAGE, imageReference: context.containers.pg.Config.Image, serverVersion, dumpVersion,
          ...imageMetadata[PG_IMAGE] },
        metabase: { image: MB_IMAGE, imageReference: context.containers.mb.Config.Image, ...imageMetadata[MB_IMAGE] },
        mounts: { ...context.mounts, postgres: context.containers.pg.Mounts },
        config: { environmentSource: options.envFile, postgresPaths: configPaths, sourceFiles: configs },
        databases, appDatabase: context.pgEnv.POSTGRES_DB,
        originallyRunning: Object.fromEntries(Object.entries(context.containers).map(([k, c]) => [k, c.State.Running])) },
      secretNotice: 'Todos los artefactos, globales, metadatos y archivos son privados; no publicar.',
      resources: resources.summary(),
    };
  } catch (error) { failure = error; }
  finally {
    recoveryMode(true);
    try { if (context) await restartSources(context, attempted); }
    catch (error) { failure = combineFailures(failure, error); }
    try { await resources.stopAll(); } catch (error) { failure = combineFailures(failure, error); }
    recoveryMode(false);
  }
  if (failure) {
    await writeJson(path.join(partial, 'FAILURE.json'), {
      status: 'partial', stage: failure instanceof RecoveryError ? failure.message : 'error interno',
      date: new Date().toISOString(), resources: resources.summary(),
    });
    throw failure;
  }
  assertActive();
  try {
    for (const name of ['dp', 'tls', 'h2']) {
      const contents = await tarInventory(path.join(partial, `${name}.tar`));
      check(contents.some(e => e.type === '0'), 'archivo-vacío');
      if (name === 'h2') manifest.source.metabase.h2DatabasePath = h2DatabasePath(contents);
      await writeJson(path.join(partial, `${name}.files.json`), contents);
    }
    // Official archive parsing also happens before publishing a successful bundle.
    for (const db of manifest.source.databases) {
      const output = path.join(partial, `${db.prefix}.toc.txt`);
      await resources.run('pg-list', PG_IMAGE, ['pg_restore', '--list'],
        { stage: 'postgres-lista', inputFile: path.join(partial, `${db.prefix}.dump`), outputFile: output },
        [], ['-i', '--read-only']);
    }
  } finally {
    recoveryMode(true);
    try { await resources.stopAll(); } finally { recoveryMode(false); }
  }
  assertActive();
  manifest.resources = resources.summary();
  manifest.completedAt = new Date().toISOString();
  manifest.artifacts = await inventory(partial);
  await writeJson(path.join(partial, 'manifest.json'), manifest);
  const checksummed = [...manifest.artifacts, {
    path: 'manifest.json', sha256: await hashFile(path.join(partial, 'manifest.json')),
  }].sort((a, b) => a.path < b.path ? -1 : 1);
  await writeNew(path.join(partial, 'SHA256SUMS'),
    checksummed.map(a => `${a.sha256}  ${a.path}\n`).join(''));
  assertActive();
  await writeJson(path.join(partial, 'COMPLETE'), {
    manifestSha256: await hashFile(path.join(partial, 'manifest.json')),
    checksumsSha256: await hashFile(path.join(partial, 'SHA256SUMS')),
    completedAt: manifest.completedAt,
  });
  check(!await exists(final), 'publicar', 'destino ya existe');
  await fs.rename(partial, final);
  console.log(`Respaldo completo y privado: ${final}`);
}

function validateManifest(manifest) {
  check(manifest?.format === 'agile-talent360-recovery' && manifest.version === 1
    && manifest.status === 'complete' && /^[a-f0-9]{40,64}$/.test(manifest.source?.gitHead ?? ''),
  'manifest', 'formato no soportado');
  check(manifest.source.postgres?.image === PG_IMAGE && manifest.source.metabase?.image === MB_IMAGE,
    'manifest', 'imágenes no admitidas');
  for (const field of ['startedAt', 'capturedAt', 'pauseAt', 'completedAt'])
    check(typeof manifest[field] === 'string'
      && /^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\.\d{3}Z$/.test(manifest[field])
      && Number.isFinite(Date.parse(manifest[field])), 'manifest-fechas');
  check(Array.isArray(manifest.artifacts) && manifest.artifacts.length > 0, 'manifest');
  const paths = new Set();
  for (const artifact of manifest.artifacts) {
    relativeName(artifact.path);
    check(!paths.has(artifact.path) && /^[a-f0-9]{64}$/.test(artifact.sha256)
      && Number.isSafeInteger(artifact.bytes) && artifact.bytes >= 0 && artifact.secret === true
      && !['manifest.json', 'SHA256SUMS', 'COMPLETE'].includes(artifact.path), 'manifest');
    paths.add(artifact.path);
  }
  for (const name of ['dp', 'tls', 'h2'])
    check(paths.has(`${name}.tar`) && paths.has(`${name}.files.json`), 'manifest');
  for (const name of ['state', 'roles', 'reader'])
    check(paths.has(`private/tool/${name}.sql`), 'manifest');
  check(paths.has('private/postgres/globals.sql') && paths.has('private/postgres/roles.json')
    && paths.has('private/inspect/mb.json'), 'manifest');
  const databases = manifest.source.databases;
  check(Array.isArray(databases) && databases.length >= 2 && databases.length < 1000, 'manifest-bases');
  const dbNames = new Set(), prefixes = new Set();
  for (const db of databases) {
    check(typeof db.name === 'string' && db.name.length > 0 && !/[\0\r\n]/.test(db.name)
      && !dbNames.has(db.name) && ![VALIDATION_DB, 'template0', 'template1'].includes(db.name)
      && /^private\/postgres\/db-[0-9]+$/.test(db.prefix) && !prefixes.has(db.prefix), 'manifest-bases');
    dbNames.add(db.name); prefixes.add(db.prefix);
    for (const suffix of ['dump', 'schema.sql', 'state.json', 'toc.txt'])
      check(paths.has(`${db.prefix}.${suffix}`), 'manifest-bases');
  }
  check(dbNames.has('postgres') && dbNames.has(manifest.source.appDatabase), 'manifest-bases');
  return paths;
}
async function verifyFiles(backupPath) {
  backupPath = path.resolve(backupPath);
  check(!backupPath.endsWith('.partial'), 'verificar', 'respaldo parcial');
  await rootDirectory(backupPath, home);
  const complete = await readJson(path.join(backupPath, 'COMPLETE'));
  check(complete.manifestSha256 === await hashFile(path.join(backupPath, 'manifest.json'))
    && complete.checksumsSha256 === await hashFile(path.join(backupPath, 'SHA256SUMS')), 'verificar-marcador');
  const manifest = await readJson(path.join(backupPath, 'manifest.json'));
  const paths = validateManifest(manifest);
  check(complete.completedAt === manifest.completedAt, 'verificar-marcador');
  const entries = await inventory(backupPath);
  const expected = new Set([...paths, 'manifest.json', 'SHA256SUMS', 'COMPLETE']);
  check(entries.length === expected.size && entries.every(e => expected.has(e.path)), 'verificar-inventario');
  const actual = new Map(entries.map(e => [e.path, e]));
  for (const artifact of manifest.artifacts)
    check(actual.get(artifact.path)?.sha256 === artifact.sha256
      && actual.get(artifact.path)?.bytes === artifact.bytes, 'verificar-sha256', 'artefacto dañado');
  const sumText = await fs.readFile(path.join(backupPath, 'SHA256SUMS'), 'utf8');
  const lines = sumText.split('\n');
  check(lines.pop() === '', 'verificar-sumas');
  const sumPaths = new Set();
  for (const line of lines) {
    const match = /^([a-f0-9]{64})  (.+)$/.exec(line);
    check(match, 'verificar-sumas');
    relativeName(match[2]);
    check(!sumPaths.has(match[2]) && actual.get(match[2])?.sha256 === match[1]
      && (paths.has(match[2]) || match[2] === 'manifest.json'), 'verificar-sumas');
    sumPaths.add(match[2]);
  }
  check(sumPaths.size === paths.size + 1, 'verificar-sumas');
  for (const name of ['dp', 'tls', 'h2']) {
    const parsed = await tarInventory(path.join(backupPath, `${name}.tar`));
    check(canonical(parsed) === canonical(await readJson(path.join(backupPath, `${name}.files.json`))),
      'verificar-tar');
    if (name === 'h2')
      check(manifest.source.metabase.h2DatabasePath === h2DatabasePath(parsed), 'verificar-h2');
  }
  return manifest;
}
async function verifyOfficial(resources, backupPath, manifest) {
  const [image] = await dockerJson(['image', 'inspect', PG_IMAGE], 'imagen-disponible');
  check(image.Id === PG_IMAGE, 'imagen-disponible');
  for (const db of manifest.source.databases)
    await resources.run('pg-verify', PG_IMAGE, ['pg_restore', '--list'],
      { stage: 'verificar-pg-restore', inputFile: path.join(backupPath, `${db.prefix}.dump`), maxBytes: 64 * 1024 * 1024 },
      [], ['-i', '--read-only']);
}
async function standaloneVerify(backupPath) {
  const manifest = await verifyFiles(backupPath);
  const resources = new Resources(id());
  try { await verifyOfficial(resources, backupPath, manifest); }
  finally {
    recoveryMode(true);
    try { await resources.stopAll(); } finally { recoveryMode(false); }
  }
  assertActive();
  console.log('Integridad, permisos, archivos y catálogos PostgreSQL: correctos.');
}

async function h2Counts(resources, volume, mbEnv, databasePath) {
  // No URL/user/password in argv: H2 Shell receives its interactive connection
  // answers on stdin. The restored volume is read-only and the JVM has no network.
  for (const key of ['MB_DB_USER', 'MB_DB_PASS'])
    check(!/[\r\n]/.test(mbEnv[key] ?? ''), 'h2-configuración');
  const sql = H2_TABLES.map(table => `SELECT 'RECOVERY_${table}=' || COUNT(*) FROM PUBLIC.${table};`).join('\n') + String.raw`
SELECT 'RECOVERY_POSTGRES_CONNECTIONS=' || COUNT(*) FROM PUBLIC.METABASE_DATABASE WHERE ENGINE='postgres';
SELECT 'RECOVERY_READER_CONNECTIONS=' || COUNT(*) FROM PUBLIC.METABASE_DATABASE
WHERE ENGINE='postgres' AND REGEXP_LIKE(DETAILS, '"user"\s*:\s*"metabase_reader"');`;
  const input = `jdbc:h2:file:/restore/${databasePath};ACCESS_MODE_DATA=r;IFEXISTS=TRUE\n\n${mbEnv.MB_DB_USER ?? ''}\n${mbEnv.MB_DB_PASS ?? ''}\n${sql}\nexit\n`;
  const { result } = await resources.run('h2-counts', MB_IMAGE,
    ['java', '-XX:-UsePerfData', '-Djava.io.tmpdir=/work', '-Duser.home=/work',
      '-cp', '/app/metabase.jar', 'org.h2.tools.Shell', '-properties', 'null'],
    { stage: 'h2-inspección', input, timeout: 180_000 },
    [volumeMount(volume, '/restore', true)],
    ['-i', '--read-only', '--user', '0:0', '--tmpfs', '/work:rw,nosuid,nodev,mode=0700']);
  // H2 Shell can return exit 0 after a SQL error, so require every expected result.
  check(!/\b(?:Exception|Error|SQLState)\b/i.test(result), 'h2-inspección', 'H2 rechazó la consulta');
  const counts = {};
  for (const table of [...H2_TABLES, 'POSTGRES_CONNECTIONS', 'READER_CONNECTIONS']) {
    const matches = [...result.matchAll(new RegExp(`^RECOVERY_${table}=([0-9]+)\\s*$`, 'gm'))];
    check(matches.length === 1, 'h2-inspección', 'resultado incompleto');
    counts[table] = matches[0][1];
  }
  check(counts.POSTGRES_CONNECTIONS !== '0' && counts.POSTGRES_CONNECTIONS === counts.READER_CONNECTIONS,
    'h2-conexiones', 'una conexión PostgreSQL no usa el lector restringido');
  return counts;
}
async function schemaReference(resources, pgName, expected, ddl, stateSQL) {
  await resources.guard(pgName);
  const name = `agile_schema_reference_${randomBytes(12).toString('hex')}`;
  const database = expected.database;
  check(['c', 'i'].includes(database.locale_provider), 'esquema-referencia', 'locale no admitido');
  await docker(['exec', pgName, 'createdb', '-U', BOOTSTRAP, '--template=template0',
    `--owner=${database.owner}`, `--encoding=${database.encoding}`,
    `--lc-collate=${database.collate}`, `--lc-ctype=${database.ctype}`,
    `--locale-provider=${database.locale_provider === 'i' ? 'icu' : 'libc'}`,
    ...(database.icu_locale ? [`--icu-locale=${database.icu_locale}`] : []), name],
  { stage: 'esquema-referencia-crear' });
  if (/^CREATE SCHEMA "public";$/m.test(ddl))
    await pg(pgName, BOOTSTRAP, name, 'DROP SCHEMA public;');
  await pg(pgName, BOOTSTRAP, name, ddl);
  const reference = await state(pgName, BOOTSTRAP, name, stateSQL);
  const structure = constraints => constraints.map(({ definition, ...constraint }) => constraint);
  check(canonical(structure(expected.constraints)) === canonical(structure(reference.constraints)),
    'esquema-referencia', 'restricciones del esquema y del inventario no coinciden');
  // PostgreSQL can rewrite array coercions on a dump/restore round-trip. Reparse
  // the independently captured original DDL instead of weakening SQL comparisons.
  return { constraints: reference.constraints, schema: await schema(pgName, BOOTSTRAP, name) };
}
async function metabaseBoot(resources, volume, environmentValues) {
  const env = Object.fromEntries(Object.entries(environmentValues)
    .filter(([key]) => key.startsWith('MB_') || ['JAVA_OPTS', 'JAVA_TOOL_OPTIONS'].includes(key)));
  const { name } = await resources.run('metabase-http', MB_IMAGE, ['/app/run_metabase.sh'],
    { stage: 'metabase-clon-iniciar', env }, [volumeMount(volume, '/metabase-data')],
    ['-d', '--hostname', 'localhost', ...Object.keys(env).flatMap(key => ['--env', key])]);
  await resources.guard(name);
  await waitReady(name, 'mb');
  await docker(['stop', '--time', '45', name], { stage: 'metabase-clon-detener', timeout: 90_000 });
  const stopped = await resources.guard(name);
  check(!stopped.State.Running && stopped.State.ExitCode !== 137 && !stopped.State.OOMKilled,
    'metabase-clon-detener', 'H2 no tuvo cierre limpio');
}
async function restoreTest(options) {
  const manifest = await verifyFiles(options.backup);
  const root = await rootDirectory(options.root, home, true);
  check(!inside(options.backup, root), 'restore-destino', 'reportes fuera del bundle');
  const reports = path.join(root, 'restore-tests');
  if (!await exists(reports)) await newDirectory(reports);
  await privateDirectory(reports);
  const token = id(), output = path.join(reports, `${token}.partial`);
  await newDirectory(output);
  const resources = new Resources(token, output);
  const result = { version: 1, startedAt: new Date().toISOString(), status: 'partial', checks: {} };
  let failure;
  try {
    await verifyOfficial(resources, options.backup, manifest);
    result.checks.bundleIntegrity = true;
    const [mbImage] = await dockerJson(['image', 'inspect', MB_IMAGE], 'metabase-imagen-disponible');
    check(mbImage.Id === MB_IMAGE, 'metabase-imagen-disponible');
    const volume = await resources.volume('pgdata');
    const password = randomBytes(36).toString('base64url');
    const { name: pgName } = await resources.run('postgres', PG_IMAGE, ['docker-entrypoint.sh', 'postgres'],
      { stage: 'clon-postgres-crear', env: { POSTGRES_PASSWORD: password } },
      [volumeMount(volume, '/var/lib/postgresql/data')],
      ['-d', '--env', 'POSTGRES_PASSWORD', '--env', `POSTGRES_USER=${BOOTSTRAP}`,
        '--env', `POSTGRES_DB=${VALIDATION_DB}`]);
    await resources.guard(pgName);
    await waitReady(pgName, 'pg');
    // Destruction is restricted to the fresh initdb postgres database in this labelled,
    // isolated container. No source container/volume can satisfy the guard.
    await resources.guard(pgName);
    await pg(pgName, BOOTSTRAP, VALIDATION_DB, 'DROP DATABASE postgres WITH (FORCE);');
    await pg(pgName, BOOTSTRAP, VALIDATION_DB, undefined,
      { inputFile: path.join(options.backup, 'private/postgres/globals.sql') });
    for (const db of manifest.source.databases) {
      await resources.guard(pgName);
      await docker(['exec', '-i', pgName, 'pg_restore', '-U', BOOTSTRAP, '-d', VALIDATION_DB,
        '--exit-on-error', '--create'],
      { stage: 'clon-postgres-restaurar', inputFile: path.join(options.backup, `${db.prefix}.dump`), timeout: 900_000 });
    }
    result.checks.pgRestore = true;
    const stateSQL = await fs.readFile(path.join(options.backup, 'private/tool/state.sql'), 'utf8');
    for (const db of manifest.source.databases) {
      const restored = await state(pgName, BOOTSTRAP, db.name, stateSQL);
      const expected = await readJson(path.join(options.backup, `${db.prefix}.state.json`));
      const expectedSchema = await fs.readFile(path.join(options.backup, `${db.prefix}.schema.sql`), 'utf8');
      const reference = await schemaReference(resources, pgName, expected, expectedSchema, stateSQL);
      check(canonical(restored) === canonical({ ...expected, constraints: reference.constraints }), 'clon-postgres-estado',
        'datos, secuencias, restricciones o base no coinciden');
      if (db.name === manifest.source.appDatabase) assertIdentity(restored);
      const restoredSchema = await schema(pgName, BOOTSTRAP, db.name);
      check(restoredSchema === reference.schema, 'clon-postgres-esquema',
        'esquema, propietarios, ACL o privilegios predeterminados no coinciden');
    }
    const roleSQL = await fs.readFile(path.join(options.backup, 'private/tool/roles.sql'), 'utf8');
    const restoredRoles = await roles(pgName, BOOTSTRAP, roleSQL, BOOTSTRAP);
    const expectedRoles = await readJson(path.join(options.backup, 'private/postgres/roles.json'));
    check(canonical(restoredRoles) === canonical(expectedRoles), 'clon-postgres-roles',
      'roles, hashes o membresías no coinciden');
    await pg(pgName, BOOTSTRAP, manifest.source.appDatabase,
      await fs.readFile(path.join(options.backup, 'private/tool/reader.sql'), 'utf8'));
    result.checks.postgres = { allDatabases: true, allTablesIncludingAuditAndIdentity: true,
      schemasOwnersAclsDefaults: true, constraints: true, sequences: true,
      originalSchemaReparsedByPostgres: true,
      roleMetadataAndPasswordHashes: true, readerSelectAndDeniedIdentityAndWrites: true };
    const volumes = {};
    for (const name of ['dp', 'tls', 'h2']) {
      volumes[name] = await resources.volume(name);
      await unpack(resources, volumes[name], path.join(options.backup, `${name}.tar`));
      await compareVolume(resources, volumes[name], options.backup, name, output);
      result.checks[`${name}ExactFiles`] = true;
    }
    const mb = await readJson(path.join(options.backup, 'private/inspect/mb.json'));
    const counts = await h2Counts(resources, volumes.h2, environment(mb), manifest.source.metabase.h2DatabasePath);
    const secondCounts = await h2Counts(resources, volumes.h2, environment(mb), manifest.source.metabase.h2DatabasePath);
    check(canonical(counts) === canonical(secondCounts), 'h2-reapertura', 'conteos cambiaron al reabrir');
    // Confirm read-only inspection has not changed the restored H2 bytes.
    await compareVolume(resources, volumes.h2, options.backup, 'h2',
      await makeSubdirectory(output, 'h2-after'));
    await metabaseBoot(resources, volumes.h2, environment(mb));
    const bootedCounts = await h2Counts(resources, volumes.h2, environment(mb), manifest.source.metabase.h2DatabasePath);
    check(canonical(counts) === canonical(bootedCounts), 'h2-arranque', 'cambió el inventario de Metabase');
    result.checks.h2 = { counts, repeatedReadOnlyOpen: true, unchangedFilesBeforeBoot: true,
      metabaseStarted: true, httpHealth: true, countsPreservedAfterBoot: true,
      savedConnectionsIsolated: true };
    result.status = 'complete';
  } catch (error) { failure = error; }
  finally {
    recoveryMode(true);
    try { await resources.stopAll(); }
    catch (error) { failure = combineFailures(failure, error); }
    recoveryMode(false);
  }
  if (!failure) {
    try { assertActive(); } catch (error) { failure = error; }
  }
  if (failure) {
    result.status = 'partial';
    result.failure = failure instanceof RecoveryError ? failure.message : 'error interno';
  }
  result.resources = resources.summary();
  result.finishedAt = new Date().toISOString();
  await writeJson(path.join(output, 'result.json'), result);
  if (failure) throw failure;
  assertActive();
  const final = path.join(reports, token);
  check(!await exists(final), 'reporte-publicar');
  await fs.rename(output, final);
  console.log(`Restauración aislada correcta; recursos nuevos detenidos. Reporte privado: ${final}`);
}
async function makeSubdirectory(parent, name) {
  const dir = path.join(parent, name); await newDirectory(dir); return dir;
}
async function list(root) {
  root = await rootDirectory(root, home);
  const dirs = (await fs.readdir(root, { withFileTypes: true })).sort((a, b) => a.name < b.name ? -1 : 1);
  let count = 0;
  for (const entry of dirs) {
    if (entry.name === 'restore-tests') continue;
    check(entry.isDirectory() && /^[0-9TZ]+-[a-f0-9]{12}(?:\.partial)?$/.test(entry.name), 'listar', 'entrada inesperada');
    const dir = path.join(root, entry.name);
    await privateDirectory(dir);
    if (entry.name.endsWith('.partial')) {
      console.log(`${entry.name} PARCIAL (no restaurable)`); count++; continue;
    }
    const manifest = await verifyFiles(dir);
    console.log(`${entry.name} ÍNTEGRO ${manifest.completedAt} ${manifest.source.databases.length} bases`);
    count++;
  }
  if (!count) console.log('No hay respaldos.');
}

async function main() {
  check(Number(process.versions.node.split('.')[0]) >= 20, 'node', 'se requiere Node >=20');
  check(typeof home === 'string' && path.isAbsolute(home), 'HOME');
  const options = parseArgs(process.argv.slice(2), DEFAULT_ROOT, path.join(repo, '.env'));
  if (['--help', 'help'].includes(options.command)) { console.log(HELP); return; }
  if (options.command === 'list') { await list(options.root); return; }
  if (options.command === 'backup')
    check(options.allowPause, 'consentimiento', 'backup requiere --allow-service-pause');
  // A remote Docker daemon could place bind mounts or clones on an unintended host.
  const endpoint = process.env.DOCKER_HOST;
  check(!endpoint || endpoint.startsWith('unix://'), 'docker-contexto', 'solo Docker local por socket Unix');
  const context = (await docker(['context', 'show'], { stage: 'docker-contexto' })).trim();
  const [contextInfo] = await dockerJson(['context', 'inspect', context], 'docker-contexto');
  check((contextInfo.Endpoints?.docker?.Host ?? '').startsWith('unix://'),
    'docker-contexto', 'contexto remoto prohibido');
  const uninstall = installSignals();
  try {
    if (options.command === 'backup') {
      const lockRoot = await rootDirectory(path.join(home, '.local/share/agile-talent360'), home, true);
      const release = await acquireBackupLock(path.join(lockRoot, 'backup.lock'));
      try { await backup(options); } finally { await release(); }
    }
    else if (options.command === 'verify') await standaloneVerify(options.backup);
    else if (options.command === 'restore-test') await restoreTest(options);
    else await list(options.root);
  } finally { uninstall(); }
}
main().catch(error => {
  console.error(`ERROR de recuperación: ${error instanceof RecoveryError ? error.message : 'fallo interno o de E/S; revisar permisos y espacio'}. No se declara éxito.`);
  process.exitCode = 1;
});
