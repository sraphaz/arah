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

function publishedFixes(name, ranges) {
  return JSON.parse(npm(['view', name, 'versions', '--json']))
    .filter((v) => !semver.prerelease(v))
    .filter((v) => ranges.every((r) => !semver.satisfies(v, r)));
}

// Correção para uma versão instalada: a maior corrigida na mesma versão maior (0.x: mesma menor);
// sem correção nela, a maior corrigida de todas.
function fixFor(installed, fixes) {
  const sameLine = semver.major(installed) === 0 ? `~${semver.major(installed)}.${semver.minor(installed)}.0` : `^${semver.major(installed)}.0.0`;
  return { line: sameLine, fixed: semver.maxSatisfying(fixes, sameLine) ?? semver.maxSatisfying(fixes, '*') };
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
    const fixes = publishedFixes(name, ranges);
    const vulnerable = installedVersions(name).filter((v) => ranges.some((r) => semver.satisfies(v, r)));
    if (fixes.length === 0 || vulnerable.length === 0) {
      console.log(`  ${name}: sem versão corrigida publicada ou nada instalado vulnerável (${ranges.join(' | ')})`);
      continue;
    }

    const direct = pkg.dependencies?.[name] ?? pkg.devDependencies?.[name];
    const lines = new Set(installedVersions(name).map((v) => fixFor(v, fixes).line));
    const allVulnerable = vulnerable.length === installedVersions(name).length && lines.size === 1;
    if (direct || allVulnerable || typeof pkg.overrides[name] === 'string') {
      // Dependência direta, uma linha só e toda vulnerável, ou override que já vale para todas: uma versão só,
      // a maior corrigida na linha da maior versão instalada (sem pular de versão maior se não precisar).
      const newest = vulnerable.reduce((a, b) => (semver.gt(a, b) ? a : b));
      const { fixed } = fixFor(newest, fixes);
      for (const section of ['dependencies', 'devDependencies']) {
        const current = pkg[section]?.[name];
        if (current) {
          const next = /^\d/.test(current) ? fixed : `^${fixed}`;
          if (current !== next) { pkg[section][name] = next; changed = true; }
        }
      }
      const value = direct ? `$${name}` : `^${fixed}`;
      if (pkg.overrides[name] !== value) { pkg.overrides[name] = value; changed = true; }
      console.log(`  ${name}: ${vulnerable.join(', ')} -> ${fixed} (todas as versões)`);
      continue;
    }

    // Transitiva: só as versões vulneráveis, cada uma dentro da sua linha (as outras continuam como estão).
    for (const installed of vulnerable) {
      const { line, fixed } = fixFor(installed, fixes);
      const key = `${name}@${line}`;
      if (pkg.overrides[key] !== fixed) { pkg.overrides[key] = fixed; changed = true; }
      console.log(`  ${key}: ${installed} -> ${fixed} (vulnerável: ${ranges.join(' | ')})`);
    }
  }
  if (!changed) break;
  fs.writeFileSync(pkgPath, JSON.stringify(pkg, null, 2) + '\n');
  npm(['install', '--package-lock-only', '--ignore-scripts', '--no-audit', '--no-fund']);
}

const left = audit();
console.log(`[${path.relative(process.cwd(), dir) || '.'}] restantes: ${JSON.stringify(Object.fromEntries(Object.entries(left).map(([n, v]) => [n, v.severity])))}`);
