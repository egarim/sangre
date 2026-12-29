// A proof of concept: the story as an 8-bit game's cut scene, built from panels at the top, the middle and the bottom of
// a 4:3 game screen, with a dialogue box. Black, white and one red, as Blood's own pages are. Everything is drawn here
// from squares on a 240x135 grid (one square is 8 film pixels); no picture file and no font file.
import { AbsoluteFill, Audio, staticFile } from 'remotion';
import o from './opening.json';
import { frames, useT } from './kit';

type R = [x: number, y: number, w: number, h: number, c: string][];
const INK = '#0a0a0a', DARK = '#1c1c1c', WHITE = '#eeeeee', GREY = '#8a8a8a', RED = '#dc1f3a';
// Letters five squares wide and seven tall, row by row.
const F: Record<string, string> = { 'A': '01110100011000111111100011000110001', 'B': '11110100011000111110100011000111110', 'C': '01110100011000010000100001000101110', 'D': '11110100011000110001100011000111110', 'E': '11111100001000011110100001000011111', 'F': '11111100001000011110100001000010000', 'G': '01110100011000010111100011000101111', 'H': '10001100011000111111100011000110001', 'I': '01110001000010000100001000010001110', 'J': '00111000100001000010000101001001100', 'K': '10001100101010011000101001001010001', 'L': '10000100001000010000100001000011111', 'M': '10001110111010110101100011000110001', 'N': '10001110011010110011100011000110001', 'O': '01110100011000110001100011000101110', 'P': '11110100011000111110100001000010000', 'Q': '01110100011000110001101011001001101', 'R': '11110100011000111110101001001010001', 'S': '01111100001000001110000010000111110', 'T': '11111001000010000100001000010000100', 'U': '10001100011000110001100011000101110', 'V': '10001100011000110001100010101000100', 'W': '10001100011000110101101011101110001', 'X': '10001100010101000100010101000110001', 'Y': '10001100010101000100001000010000100', 'Z': '11111000010001000100010001000011111', '0': '01110100011001110101110011000101110', '1': '00100011000010000100001000010001110', '2': '01110100010000100010001000100011111', '3': '11110000010000101110000010000111110', '4': '00010001100101010010111110001000010', '5': '11111100001111000001000011000101110', '6': '00110010001000011110100011000101110', '7': '11111000010001000100010000100001000', '8': '01110100011000101110100011000101110', '9': '01110100011000101111000010001001100', '.': '00000000000000000000000000110001100', ',': '00000000000000000000011000010001000', '#': '01010010101111101010111110101001010', ':': '00000011000110000000011000110000000', '!': '00100001000010000100001000000000100', '?': '01110100010000100010001000000000100', '-': '00000000000000011111000000000000000', "'": '00100001000100000000000000000000000', '/': '00001000010001000100010001000010000', '>': '01000001000001000001000100010001000', '*': '00000101010111011111011101010100000', '_': '00000000000000000000000000000011111' };
const text = (r: R, s: string, x: number, y: number, c: string, k = 1) => { let cx = x, cy = y;
  for (const ch of s) { if (ch === '\n') { cx = x; cy += 10 * k; continue; } const g = F[ch];
    if (g) for (let i = 0; i < 35; i++) if (g[i] === '1') r.push([cx + (i % 5) * k, cy + Math.floor(i / 5) * k, k, k, c]); cx += 6 * k; } };
const sprite = (r: R, rows: string[], x: number, y: number, c: string, k = 1) => rows.forEach((row, j) => [...row].forEach((ch, i) => { if (ch === 'X') r.push([x + i * k, y + j * k, k, k, c]); }));
const disc = (r: R, cx: number, cy: number, rad: number, c: string) => { for (let y = -rad; y <= rad; y++) { const w = Math.round(Math.sqrt(rad * rad - y * y)); r.push([cx - w, cy + y, 2 * w, 1, c]); } };
const rnd = (n: number) => { const x = Math.sin(n * 127.1) * 43758.5453; return x - Math.floor(x); };
const DROP = ['...X...', '...X...', '..XXX..', '..XXX..', '.XXXXX.', 'XXXXXXX', 'XXXXXXX', 'XXXXXXX', '.XXXXX.'];
const BAT = [['X.....X', 'XX.X.XX', '.XXXXX.', '...X...'], ['.......', '.X.X.X.', 'XXXXXXX', 'X..X..X']];

// The pictures. Each draws into its own panel, whose corner is 0,0; p is the seconds since the panel opened.
const HERO = ['....XX......', '...XXXX.....', '...XXXX.....', '....XX......', '..XXXXXX....', '.XXXXXXXX...', 'XXXXXXXXX...', 'XX.XXXX.XX..', 'X..XXXX..XX.', '...XXXX...XX', '...XXXX....X', '...XXXX.....', '...X..X.....', '...X..X.....', '...X..X.....', '..XX..XX....'];
const BONES = ['..XXXXX..', '..X.X.X..', '..XXXXX..', '...XXX...', '....X....', '.XXXXXXX.', 'X.XXXXX.X', 'X...X...X', 'X.XXXXX.X', '....X....', '..XXXXX..', '..X...X..', '..X...X..', '..X...X..', '.XX...XX.'];
const KEY = ['..XXX.......', '.X...X......', '.X...XXXXXXX', '.X...X...X.X', '..XXX.......'];
const sky = (r: R, w: number, h: number, p: number) => { r.push([0, 0, w, h, '#34343a']); for (let i = 0; i < 30; i++) if ((i + Math.floor(p * 3)) % 6) r.push([Math.floor(rnd(i) * w), Math.floor(rnd(i + 9) * h * 0.6), 1, 1, GREY]); };
// 1. A desk, a screen of C#, and the years going by on the wall.
const desk = (r: R, p: number) => { r.push([0, 0, 172, 40, DARK], [0, 34, 172, 6, INK], [58, 8, 50, 24, GREY], [60, 10, 46, 18, INK], [78, 32, 10, 2, GREY]); text(r, 'C#', 63, 13, WHITE);
  for (let i = 0; i < 3; i++) r.push([78, 13 + i * 4, [22, 14, 18][i]!, 1, Math.floor(p * 4) % 3 === i ? WHITE : GREY]); sprite(r, HERO, 30, 14, GREY, 1.5);
  r.push([122, 6, 34, 14, WHITE], [123, 7, 32, 12, INK]); text(r, String(Math.min(2026, 2002 + Math.floor(p * 9))), 127, 10, RED); };
// 2. What I carry: one slot lights up after another.
const bag = (r: R, p: number) => { r.push([0, 0, 172, 42, INK]); ['.NET', 'XAF', 'XPO', 'XF', 'ODATA'].forEach((w, i) => { const on = p > 0.3 + i * 0.45, x = 4 + i * 34;
  r.push([x, 8, 30, 26, on ? WHITE : GREY], [x + 1, 9, 28, 24, INK]); if (on) text(r, w, x + 15 - w.length * 3, 18, i === Math.floor(p * 3) % 5 ? RED : WHITE); }); };
// 3. A new door every year, each with signs nobody has seen before.
const doors = (r: R, p: number) => { sky(r, 172, 40, p); r.push([0, 34, 172, 6, INK]); ['?', '>', '*', '/', '!', '_'].forEach((g, i) => { if (p < i * 0.4) return; const x = 8 + i * 27;
  r.push([x, 10, 16, 24, INK], [x + 2, 8, 12, 2, INK], [x + 4, 6, 8, 2, INK], [x + 12, 22, 1, 2, GREY]); text(r, g, x + 5, 14, i === 5 ? RED : WHITE); });
  sprite(r, BAT[Math.floor(p * 6) % 2]!, 20 + Math.floor(p * 8), 4, INK); };
// 4. Under the clothes, the same bones.
const bones = (name: string, c: string) => (r: R, p: number) => { r.push([0, 0, 92, 42, INK]); sprite(r, BONES, 8, 6, WHITE, 2); text(r, name, 32, 4, c);
  ['TYPES', 'VARS', 'LOOPS'].forEach((w, i) => { if (p > 0.5 + i * 0.5) text(r, w, 32, 14 + i * 9, GREY); }); };
// 5. A translator between two scrolls.
const scrolls = (r: R, p: number) => { r.push([0, 0, 172, 42, INK]); const page = (x: number, c: string, n: number) => { r.push([x, 5, 44, 32, WHITE], [x + 1, 6, 42, 30, INK]); for (let i = 0; i < Math.min(6, n); i++) r.push([x + 4, 10 + i * 4, [30, 22, 34, 18, 28, 24][i]!, 1, c]); };
  page(8, WHITE, 6); text(r, 'C#', 24, 0, WHITE, 0.6);  page(120, RED, Math.floor(p * 3)); 
  r.push([72, 12, 28, 18, GREY], [74, 14, 24, 14, INK], [78, 18, 4, 3, Math.floor(p * 2) % 4 ? WHITE : INK], [90, 18, 4, 3, Math.floor(p * 2) % 4 ? WHITE : INK], [80, 24, 12, 1, WHITE]);
  for (let i = 0; i < 3; i++) { r.push([56 + i * 4, 21, 2, 1, Math.floor(p * 6) % 3 === i ? WHITE : GREY]); r.push([104 + i * 4, 21, 2, 1, Math.floor(p * 6) % 3 === i ? RED : GREY]); } };
// 6. The key was in my hand all along.
const key = (r: R, p: number) => { sky(r, 172, 42, p); disc(r, 86, 20, 17, WHITE); r.push([0, 36, 172, 6, INK]); sprite(r, HERO, 74, 6, INK, 2);
  const up = Math.min(8, Math.floor(p * 10)); sprite(r, KEY, 112, 22 - up, RED, 2); if (p > 1) text(r, 'C#', 118, 30 - up + 6, WHITE);
  if (p > 1) for (let i = 0; i < 6; i++) r.push([108 + i * 7, 8 - (i % 2) * 3 + (Math.floor(p * 5) % 2), 1, 3, WHITE]); };

const B = o.bar, X0 = 34;   // the 4:3 screen is 180 squares wide and starts at 30; panels keep 4 squares from its edge
type Panel = { at: number; until: number; x: number; y: number; w: number; h: number; draw: (r: R, p: number) => void };
const panels: Panel[] = [
  { at: 0, until: 4, x: X0, y: 5, w: 172, h: 40, draw: desk },
  { at: 2, until: 4, x: X0, y: 49, w: 172, h: 42, draw: bag },
  { at: 4, until: 8, x: X0, y: 5, w: 172, h: 40, draw: doors },
  { at: 6, until: 8, x: X0, y: 49, w: 84, h: 42, draw: bones('C#', WHITE) },
  { at: 7, until: 8, x: X0 + 88, y: 49, w: 84, h: 42, draw: bones('BLOOD', RED) },
  { at: 8, until: 10, x: X0, y: 27, w: 172, h: 42, draw: scrolls },
  { at: 10, until: 12, x: X0, y: 27, w: 172, h: 42, draw: key },
];
const lines: [at: number, s: string][] = [[0, '* I HAVE WRITTEN C#\n  SINCE DAY ONE.'], [2, '* .NET. XAF. XPO.\n  XAMARIN FORMS. ODATA.\n  THEY SHAPED MY MIND.'], [4, '* EVERY YEAR, A NEW\n  LANGUAGE. LEARN IT\n  ALL AGAIN?'],
  [6, '* LOOK CLOSER. TYPES.\n  VARIABLES. LOOPS.\n  THE SAME BONES.'], [8, '* LANGUAGE MODELS BEGAN\n  WITH TRANSLATION.'], [10, '* WHY LEARN A NEW ONE?\n  TRANSLATE THE ONE\n  YOU LOVE.']];
const TITLE = 12, BARS = 14;
export const cutsceneSeconds = BARS * B;
export const Cutscene = () => { const t = useT(), bar = t / B, r: R = [[30, 0, 180, 135, INK]];
  const open = panels.filter(p => bar >= p.at && bar < p.until).map(p => { const age = t - p.at * B, h = Math.min(p.h, Math.ceil(age * 8 * p.h)), inner: R = []; p.draw(inner, age);
    r.push([p.x - 1, p.y + (p.h - h) / 2 - 1, p.w + 2, h + 2, WHITE]); return { ...p, h, top: p.y + (p.h - h) / 2, inner }; });
  if (bar < TITLE) { const now = [...lines].reverse().find(l => bar >= l[0]);
    if (now) { r.push([X0 - 1, 96, 174, 35, WHITE], [X0 + 1, 98, 170, 31, INK]); sprite(r, DROP, X0 + 7, 105, RED, 1.5); text(r, now[1].slice(0, Math.floor((t - now[0] * B) * 30)), X0 + 24, 100, WHITE); } }
  else { const p = t - TITLE * B; text(r, 'SANGRE', 50, 22, RED, 4); text(r, 'EARLY PREVIEW', 81, 8, GREY); text(r, 'KEEP YOUR LANGUAGE.', 63, 56, WHITE); text(r, 'C# IN. BLOOD OUT.', 69, 67, RED);
    ['BUILD', 'CHECK', 'TEST'].forEach((w, i) => text(r, w, 62 + i * 44, 82, i === Math.floor(p / 0.8) % 3 ? RED : WHITE)); sprite(r, ['X.X', 'XXX', '.X.'], 57 + (Math.floor(p / 0.8) % 3) * 44, 84, RED);
    r.push([X0 - 1, 96, 174, 35, WHITE], [X0 + 1, 98, 170, 31, INK]); text(r, 'GITHUB.COM/EGARIM/SANGRE\nBUILT ON BLOOD. NOT MADE OR\nENDORSED BY ITS AUTHORS.', X0 + 8, 100, WHITE); }
  const draw = (a: R) => a.map(([x, y, w, h, c], i) => <rect key={i} x={x} y={y} width={w} height={h} fill={c} />);
  return <AbsoluteFill style={{ background: '#000' }}><Audio src={staticFile('music-opening.wav')} startFrom={frames(4 * B)} volume={f => Math.min(1, (frames(cutsceneSeconds) - f) / 20)} />
    <svg viewBox="0 0 240 135" width="100%" height="100%" shapeRendering="crispEdges">{draw(r)}
      {open.map((p, i) => <svg key={i} x={p.x} y={p.top} width={p.w} height={p.h} viewBox={`0 ${p.top - p.y} ${p.w} ${p.h}`}>{draw(p.inner)}</svg>)}</svg></AbsoluteFill>; };
