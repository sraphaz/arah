#!/usr/bin/env node
// Corrige vulnerabilidades do `npm audit` num projeto npm sem trocar de versão maior quando há correção
// na mesma: para cada pacote vulnerável, escolhe a maior versão publicada fora de todas as faixas
// vulneráveis (de preferência na versão maior já instalada) e a fixa em `overrides` (e na dependência
// direta, quando for o caso). Depois regrava só o package-lock (sem rodar scripts de instalação).
// Uso: node scripts/security/npm-audit-fix.mjs <pasta-do-package.json>   (precisa de `semver` global)
import { execFileSync, spawnSync } from 'node:child_process';
import { createRequire } from 'node:module';
import fs from 'node:fs';
import path from 'node:path';

const dir = path.resolve(process.argv[2] ?? '.');
const globalRoot = execFileSync('npm', ['root', '-g']).toString().trim();
const semver = createRequire(path.join(globalRoot, 'noop.js'))('semver');

function npm(args, { allowFail = false } = {}) {
  const r = spawnSync('npm', args, { cwd: dir, encoding: 'utf8', maxBuffer: 256 * 1024 * 1024 });
  if (r.status !== 0 && !allowFail) throw new Error(`npm ${args.join(' ')}: ${r.stderr}`);
  return r.stdout;
}

function audit() {
  const out = npm(['audit', '--json'], { allowFail: true });
  return JSON.parse(out || '{}').vulnerabilities ?? {};
}

function installedVersions(name) {
  const lock = JSON.parse(fs.readFileSync(path.join(dir, 'package-lock.json'), 'utf8'));
  return [...new Set(Object.entries(lock.packages ?? {})
    .filter(([key]) => key.endsWith(`node_modules/${name}`))
    .map(([, value]) => value.version)
    .filter(Boolean))];
}

function pickFixed(name, ranges) {
  const versions = JSON.parse(npm(['view', name, 'versions', '--json']))
    .filter((v) => !semver.prerelease(v))
    .filter((v) => ranges.every((r) => !semver.satisfies(v, r)));
  if (versions.length === 0) return null;
  const majors = [...new Set(installedVersions(name).map((v) => semver.major(v)))];
  // Uma versão só por pacote (overrides por nome): a maior correção dentro da maior versão maior instalada;
  // se essa não tem correção, a maior corrigida de todas.
  const topMajor = Math.max(...majors);
  return semver.maxSatisfying(versions, `^${topMajor}.0.0 || ${topMajor}.x`) ?? semver.maxSatisfying(versions, '*');
}

const pkgPath = path.join(dir, 'package.json');
for (let round = 1; round <= 3; round++) {
  const vulns = audit();
  const targets = Object.entries(vulns)
    .map(([name, v]) => [name, (v.via ?? []).filter((x) => typeof x === 'object').map((x) => x.range).filter(Boolean)])
    .filter(([, ranges]) => ranges.length > 0);
  console.log(`[${path.relative(process.cwd(), dir) || '.'}] rodada ${round}: ${Object.keys(vulns).length} vulneráveis, ${targets.length} com aviso próprio`);
  if (targets.length === 0) break;

  const pkg = JSON.parse(fs.readFileSync(pkgPath, 'utf8'));
  pkg.overrides ??= {};
  let changed = false;
  for (const [name, ranges] of targets) {
    const fixed = pickFixed(name, ranges);
    if (!fixed) {
      console.log(`  ${name}: sem versão corrigida publicada (${ranges.join(' | ')})`);
      continue;
    }
    const spec = `^${fixed}`;
    for (const section of ['dependencies', 'devDependencies']) {
      if (pkg[section]?.[name] && pkg[section][name] !== spec && pkg[section][name] !== fixed) {
        // Dependência fixa (sem ^) continua fixa, só que na versão corrigida.
        pkg[section][name] = /^[\d]/.test(pkg[section][name]) ? fixed : spec;
        changed = true;
      }
    }
    const direct = pkg.dependencies?.[name] ?? pkg.devDependencies?.[name];
    const overrideValue = direct ? `$${name}` : spec;
    if (pkg.overrides[name] !== overrideValue) {
      pkg.overrides[name] = overrideValue;
      changed = true;
    }
    console.log(`  ${name}: ${installedVersions(name).join(', ')} -> ${fixed} (vulnerável: ${ranges.join(' | ')})`);
  }
  if (!changed) break;
  fs.writeFileSync(pkgPath, JSON.stringify(pkg, null, 2) + '\n');
  npm(['install', '--package-lock-only', '--ignore-scripts', '--no-audit', '--no-fund']);
}

const left = audit();
console.log(`[${path.relative(process.cwd(), dir) || '.'}] restantes: ${JSON.stringify(Object.fromEntries(Object.entries(left).map(([n, v]) => [n, v.severity])))}`);
