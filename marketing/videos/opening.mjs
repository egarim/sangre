// The films' music, and the times the opening's picture cuts on: node opening.mjs <folder>
// Writes <folder>/music-opening.wav (the song), music-under.wav (the same chords, key and tempo, played softly for under a
// voice), music-groove.wav (the song's bass and drums alone, to let through between scenes) and src/opening.json.
// Every sound is computed here; no recording and no sample is used, and the tune is our own.
// The style: an action chiptune, as in the first stage of an 8-bit game. Square-wave chords open, then a square lead
// plays a heroic line in D minor over a galloping bass, with an echo on the lead and a second voice a third below.
// In the break every instrument plays the same odd-length figure.
import { writeFileSync } from 'node:fs';
import { join } from 'node:path';

const R = 44100, BPM = 150, S = 60 / BPM / 4, BAR = 16 * S, BARS = 33;   // S is one sixteenth note
let N, music, drums, echo;
const fresh = bars => { N = Math.ceil((bars * BAR + 2) * R); music = new Float64Array(N); drums = new Float64Array(N); echo = new Float64Array(N); };
fresh(BARS);
const hz = n => 440 * 2 ** ((n - 69) / 12), TAU = 2 * Math.PI;
let seed = 11; const rnd = () => { seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
const hits = [], mark = (t, k) => hits.push({ t: +t.toFixed(3), k });

/** One sound: `f(t)` gives the sample at second t; a few milliseconds of fade at each end so it does not click. */
const play = (bus, at, len, v, f, attack = 0.003, release = 0.012) => { const a = Math.round(at * R), n = Math.round(len * R);
  for (let i = 0; i < n && a + i < N; i++) { const t = i / R; bus[a + i] += f(t) * v * Math.min(1, t / attack) * Math.min(1, (len - t) / release); } };
const lowpass = cut => { let y = 0; return x => (y += (1 - Math.exp(-TAU * cut / R)) * (x - y)); };
/** A square wave with its high part `duty` of the time; 0.25 and 0.125 are the thin, nasal ones. */
const pulse = (p, duty) => p - Math.floor(p) < duty ? 1 : -1;
const tri = p => 4 * Math.abs(p - Math.floor(p + 0.5)) - 1;

// The lead goes to the echo bus too: it comes back three sixteenths later, twice, quieter each time.
const lead = (at, len, note, v = 0.085, duty = 0.25) => { const f = hz(note), lp = lowpass(6500), g = t => lp(pulse(f * t + 0.004 * f / 5.5 * Math.sin(TAU * 5.5 * Math.max(0, t - 0.09)), duty)) * (0.75 + 0.25 * Math.exp(-t * 9));
  play(music, at, len, v, g); play(echo, at, len, v, g); };
const second = (at, len, note, v = 0.05) => { const f = hz(note), lp = lowpass(5000); play(music, at, len, v, t => lp(pulse(f * t, 0.5))); };
const bass = (at, len, note, v = 0.3) => { const f = hz(note); play(music, at, len, v, t => tri(f * t) + 0.25 * pulse(f * t, 0.5) * Math.exp(-t * 18)); };
// A chord hit: square waves that start hard and fall away. And a soft pad to hold a chord: the note and its octave.
const organ = (at, len, notes, v = 0.045) => { const lp = lowpass(4200); play(music, at, len, v * 1.5, t => lp(notes.reduce((s, n) => s + pulse(hz(n) * t, 0.5), 0)) * Math.exp(-t * 7)); };
const pad = (at, len, notes, v, attack) => play(music, at, len, v, t => notes.reduce((s, n) => s + Math.sin(TAU * hz(n) * t) + 0.3 * Math.sin(TAU * hz(n) * 2 * t), 0), attack, 0.09);
// The second voice: two steps down the D minor scale.
const SCALE = [2, 4, 5, 7, 9, 10, 0], third = n => { const i = SCALE.indexOf(n % 12), d = SCALE[(i + 5) % 7]; return n - ((n % 12 - d + 12) % 12); };
const kick = (at, v = 1) => { let p = 0; play(drums, at, 0.22, 0.8 * v, t => { p += (50 + 130 * Math.exp(-t * 40)) / R; return Math.sin(TAU * p) * Math.exp(-t * 11); }); mark(at, 'kick'); };
const snare = (at, v = 1) => { const lp = lowpass(7000); play(drums, at, 0.16, 0.36 * v, t => lp(rnd() * 2 - 1) * Math.exp(-t * 22) + 0.4 * Math.sin(TAU * 200 * t) * Math.exp(-t * 40)); };
const hat = (at, v = 0.07) => { let last = 0; play(drums, at, 0.04, v, t => { const x = rnd() * 2 - 1, y = x - last; last = x; return y * Math.exp(-t * 90); }); };

// D minor. The first progression is i VI III VII, the heroic one; the second walks round the circle of fifths.
const P1 = [[62, 65, 69], [58, 62, 65], [60, 65, 69], [60, 64, 67]], R1 = [38, 34, 41, 36];
const P2 = [[62, 65, 69], [55, 58, 62], [60, 64, 67], [53, 57, 60], [58, 62, 65], [52, 55, 58], [57, 61, 64], [57, 61, 64]], R2 = [38, 43, 36, 41, 34, 40, 33, 33];
const at16 = (bar, i) => bar * BAR + i * S;
// The tune, four bars of sixteenths (0 holds the note before).
const TUNE = [[74, 0, 69, 74, 77, 0, 76, 74, 81, 0, 79, 77, 76, 0, 77, 0], [77, 0, 74, 70, 74, 0, 77, 79, 82, 0, 81, 79, 77, 0, 74, 0],
  [81, 0, 77, 72, 77, 0, 81, 84, 86, 0, 84, 81, 79, 0, 77, 0], [79, 0, 76, 72, 76, 0, 79, 84, 88, 0, 86, 84, 81, 79, 76, 0]];
const line = (bar, notes, f) => { for (let i = 0; i < 16; i++) { if (!notes[i]) continue; let n = 1; while (i + n < 16 && !notes[i + n]) n++; f(at16(bar, i), n * S * 0.92, notes[i], i); } };

/** A galloping bass (long, short, short) and the drums: what stays when the tune is taken away. */
const groove = (bar, root, full) => {
  for (let b = 0; b < 4; b++) { bass(at16(bar, b * 4), S * 1.8, root); bass(at16(bar, b * 4 + 2), S * 0.85, root + 12); bass(at16(bar, b * 4 + 3), S * 0.85, root + (b === 3 ? 7 : 12)); }
  for (let b = 0; b < 4; b++) { kick(at16(bar, b * 4)); if (b % 2) snare(at16(bar, b * 4)); hat(at16(bar, b * 4 + 2)); if (full) { hat(at16(bar, b * 4 + 1), 0.04); hat(at16(bar, b * 4 + 3), 0.04); } }
  if (full) kick(at16(bar, 10), 0.7); };

// A, bars 0 to 3: chord hits alone, a chord for each word and silence between; then the drum, and a roll.
[[0, 6, 12], [0, 6, 12, 14], [0, 3, 6, 10, 12, 14], [0, 3, 6, 10, 12, 14]].forEach((p, bar) => { const c = P1[bar], low = R1[bar];
  for (const i of p) { organ(at16(bar, i), S * 1.7, [low, low + 12, ...c, c[0] + 12], 0.04); mark(at16(bar, i), 'word'); }
  if (bar >= 2) for (let b = 0; b < 4; b++) kick(at16(bar, b * 4)); if (bar === 3) for (let i = 8; i < 16; i++) snare(at16(bar, i), 0.4 + i / 26); });
// B, bars 4 to 11: the tune, twice; the second time a second voice follows it a sixth below.
for (let bar = 4; bar < 12; bar++) { const k = bar % 4; groove(bar, R1[k], false);
  line(bar, TUNE[k], (t, len, n, i) => { lead(t, len, n); mark(t, 'cut'); if (bar >= 8) second(t, len, third(n)); });
  for (let i = 0; i < 16; i += 4) second(at16(bar, i), S * 3.5, P1[k][(i / 4) % 3] - 12, 0.03); }
// C, bars 12 to 15: everything plays one figure of seven sixteenths, eight times, then runs up the scale.
const RIFF = [38, 41, 38, 45, 38, 41, 43, 37];
for (let g = 0; g < 8; g++) [0, 2, 3, 5].forEach((o, k) => { const t = 12 * BAR + (g * 7 + o) * S, n = RIFF[(g + k * 3) % 8] + (k === 3 ? 12 : 0);
  bass(t, S * 0.8, n, 0.36); lead(t, S * 0.8, n + 24, 0.1, 0.125); organ(t, S * 0.8, [n + 12, n + 19], 0.035); kick(t, 0.8); if (k === 3) snare(t); mark(t, 'hit'); });
[50, 52, 53, 55, 57, 58, 61, 62].forEach((n, i) => { const t = 12 * BAR + (56 + i) * S; bass(t, S * 0.8, n - 12, 0.36); lead(t, S * 0.8, n + 12, 0.1); snare(t, 0.5 + i / 14); mark(t, 'run'); });
// D, bars 16 to 23: round the circle of fifths. Broken chords in sixteenths, and a slower line above them.
for (let bar = 16; bar < 24; bar++) { const k = bar - 16, c = P2[k], up = [c[0], c[1], c[2], c[0] + 12]; groove(bar, R2[k], true);
  for (let i = 0; i < 16; i++) second(at16(bar, i), S * 0.85, up[[0, 1, 2, 3, 2, 1, 2, 3][i % 8]] + 12, 0.045);
  [[0, 3, 3], [3, 2, 2], [5, 3, 1], [6, 2, 2], [8, 4, 3], [12, 2, 2], [14, 2, 1]].forEach(([i, n, d]) => { lead(at16(bar, i), n * S * 0.92, up[d] + 12 + (k % 2 && d === 3 ? 0 : 0)); mark(at16(bar, i), 'cut'); }); }
// E, bars 24 to 27: the build, on the fifth. The drum doubles its speed twice and the broken chord climbs.
for (let bar = 24; bar < 28; bar++) { const step = bar < 26 ? 4 : bar === 26 ? 2 : 1, climb = [57, 61, 64, 69, 73, 76, 81, 85];
  for (let i = 0; i < 16; i += step) { kick(at16(bar, i), 0.85); if (bar >= 26) snare(at16(bar, i), 0.3 + (bar - 26) * 0.3 + i / 40); }
  for (let i = 0; i < 16; i += 2) { bass(at16(bar, i), S * 1.7, 33 + (i % 4 === 2 ? 12 : 0)); mark(at16(bar, i), 'build'); }
  for (let i = 0; i < 16; i++) second(at16(bar, i), S * 0.85, climb[(i + (bar - 24) * 2) % 8], 0.035 + (bar - 24) * 0.012);
  pad(at16(bar, 0), BAR, [45, 57, 61, 64, ...(bar >= 26 ? [67] : [])], 0.02 + (bar - 24) * 0.008, 0.3); }
// F, bars 28 to 31: the tune again with everything, and a chord hit on the first beat of every bar.
for (let bar = 28; bar < 32; bar++) { const k = bar % 4; groove(bar, R1[k], true);
  line(bar, TUNE[k], (t, len, n) => { lead(t, len, n, 0.09); second(t, len, third(n), 0.055); });
  organ(at16(bar, 0), S * 6, [R1[k], R1[k] + 12, ...P1[k], P1[k][0] + 12], 0.035); mark(at16(bar, 0), 'slam'); }
const end = 32 * BAR; kick(end); snare(end); mark(end, 'end');
organ(end, 1.9, [38, 50, 57, 62, 65, 69, 74], 0.04); pad(end, 1.9, [38, 50, 57, 62], 0.03, 0.01); lead(end, 1.2, 86, 0.07);

const save = (name, level) => { const out = new Float64Array(N), d1 = Math.round(3 * S * R); let max = 0;
  for (let i = 0; i < N; i++) { if (i >= d1) echo[i] += echo[i - d1] * 0.36; const wet = i >= d1 ? echo[i - d1] * 0.42 : 0;
    out[i] = Math.tanh((music[i] + wet + drums[i]) * 1.5); max = Math.max(max, Math.abs(out[i])); }
  const b = Buffer.alloc(44 + N * 2); b.write('RIFF', 0); b.writeUInt32LE(36 + N * 2, 4); b.write('WAVEfmt ', 8); b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(1, 22); b.writeUInt32LE(R, 24); b.writeUInt32LE(R * 2, 28); b.writeUInt16LE(2, 32); b.writeUInt16LE(16, 34); b.write('data', 36); b.writeUInt32LE(N * 2, 40);
  for (let i = 0; i < N; i++) b.writeInt16LE(Math.round(out[i] / max * level * 32767), 44 + i * 2);
  writeFileSync(join(process.argv[2], name), b); console.log(name, (N / R).toFixed(1), 's'); };
save('music-opening.wav', 0.9);
hits.sort((x, y) => x.t - y.t);
writeFileSync(new URL('src/opening.json', import.meta.url), JSON.stringify({ bpm: BPM, bar: +BAR.toFixed(4), seconds: +(N / R).toFixed(2), hits }));
// The picture relies on these: every section starts on a bar line, and the break has its 32 hits.
console.assert(hits.filter(h => h.k === 'hit').length === 32 && hits.at(-1).k === 'end', 'the break or the ending is not as the film expects');

// For under a voice: the first progression held softly, and a quiet low note on each beat. No drums and no
// tune, so words stay clear. Bar n of these two files has the chord of bar n of the song's tune (bars 4 to 11 and 28 to 31),
// so a film can go from one to another on any bar line.
const LONG = 90;
fresh(LONG);
for (let bar = 0; bar < LONG; bar++) { const k = bar % 4;
  pad(at16(bar, 0), BAR + 0.3, [P1[k][0] - 12, ...P1[k]], 0.05, 0.4);
  for (let b = 0; b < 4; b++) play(music, at16(bar, b * 4), S * 2.5, 0.2, t => Math.sin(TAU * hz(R1[k] + 12) * t) * Math.exp(-t * 6)); }
save('music-under.wav', 0.6);
fresh(LONG); for (let bar = 0; bar < LONG; bar++) groove(bar, R1[bar % 4], false); save('music-groove.wav', 0.9);
