// Runs the commands the films show and keeps what they really print: marketing/videos/src/terminal.json. node terminal.mjs
// The films draw these lines in a terminal panel; nothing in them is typed by hand. `sangre` here is ./sangre.sh.
import { execSync } from 'node:child_process';
import { mkdirSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { homedir } from 'node:os';
import { join } from 'node:path';
const repo = new URL('../../', import.meta.url).pathname, demo = join(homedir(), 'sangre-demo-terminal');
rmSync(demo, { recursive: true, force: true }); mkdirSync(demo);
const run = cmd => { const t = performance.now(); let out; try { out = execSync(cmd.replaceAll('sangre ', `${repo}sangre.sh `), { cwd: demo, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }); } catch (e) { out = `${e.stdout ?? ''}${e.stderr ?? ''}`; }
  return { cmd, ms: Math.round(performance.now() - t), lines: out.trimEnd().split('\n').filter(l => !/verified dependencies|^\s+ui/.test(l)) }; };
const steps = ['sangre new console Hello', 'cat Hello/Hello.cs', 'sangre check Hello', 'sangre build Hello', './out/hello/hello', 'dotnet run Hello/Hello.cs', 'ls -l out/hello/hello', 'otool -L out/hello/hello'].map(run);
run('./out/hello/hello'); const start = run('./out/hello/hello').ms;
const out = { steps, bytes: statSync(join(demo, 'out/hello/hello')).size, startMs: start };
writeFileSync(new URL('../videos/src/terminal.json', import.meta.url), JSON.stringify(out, null, 1));
for (const s of steps) console.log(`$ ${s.cmd}  (${s.ms} ms)\n${s.lines.join('\n')}`);
console.log('size', out.bytes, 'bytes; a run takes', start, 'ms');
rmSync(demo, { recursive: true, force: true });
