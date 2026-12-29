// The opening: a minute of pictures cut to the marks in opening.json, which opening.mjs writes together with the music.
// ponytail: no full-screen black/white strobing. The break dims its cards instead of blanking them, and the white
// flash comes at most once a bar; raise those numbers only after checking the film against a flash-safety tool.
import { AbsoluteFill, Audio, Sequence, staticFile, useVideoConfig } from 'remotion';
import type { CSSProperties, ReactNode } from 'react';
import o from './opening.json';
import term from './terminal.json';
import { C, Film, FPS, frames, INSTALL, Logo, MONO, REPO, SANS, SERIF, useT, type Take, type View } from './kit';

const B = o.bar, S = B / 16;
const of = (k: string) => o.hits.filter(h => h.k === k).map(h => h.t);
const KICK = of('kick'), WORD = of('word'), CUT = of('cut'), HIT = of('hit'), RUN = of('run'), SLAM = [...of('slam'), ...of('end')];
/** The last mark at or before t, or -1. */
const idx = (a: number[], t: number) => { let i = -1; while (i + 1 < a.length && a[i + 1]! <= t) i++; return i; };
/** 1 on a mark, falling to 0 after it. */
const pulse = (a: number[], t: number, d = 9) => { const i = idx(a, t); return i < 0 ? 0 : Math.exp(-(t - a[i]!) * d); };
export const openingSeconds = o.seconds;
/** The same film upright, for phones: 1080 wide, with room kept free at the top and bottom for the app's own buttons. */
const useTall = () => { const { width, height } = useVideoConfig(); return height > width; };
const INK = '#0a0a0a', GROUND = `radial-gradient(110% 90% at 15% 0%, #3a0c14 0%, ${C.bg} 62%)`;

const Big = ({ children, size, color = C.text, outline, mono, style }: { children: ReactNode; size: number; color?: string; outline?: boolean; mono?: boolean; style?: CSSProperties }) =>
  <div style={{ fontFamily: mono ? MONO : SERIF, fontWeight: 800, textTransform: mono ? 'none' : 'uppercase', fontSize: size, lineHeight: 0.95, letterSpacing: mono ? 0 : '0.01em', wordSpacing: '0.12em', whiteSpace: 'nowrap', color: outline ? 'transparent' : color, WebkitTextStroke: outline ? `4px ${color}` : undefined, ...style }}>{children}</div>;
/** Rays from the middle, as behind a stained-glass figure; they jump fifteen times a second, as drawn ones do. */
const Lines = ({ t, power }: { t: number; power: number }) => <AbsoluteFill style={{ opacity: power, background: `repeating-conic-gradient(from ${Math.floor(t * 15) * 37}deg, #fff0 0deg 4deg, #ffffff14 4deg 5deg)`, WebkitMaskImage: 'radial-gradient(circle, #0000 30%, #000 78%)' }} />;
const Tag = ({ children, style }: { children: ReactNode; style?: CSSProperties }) => <div style={{ position: 'absolute', background: C.orange, color: INK, padding: '10px 44px 16px', transform: 'skewX(-10deg)', ...style }}><Big size={88} color={INK}>{children}</Big></div>;

// A, bars 0 to 3. One word for each organ chord, and nothing in the silences.
const WORDS = ['YOU', 'KNOW', 'C#.', 'WHY', 'LEARN', 'A', 'NEW', 'LANGUAGE?', 'THEY', 'ALL', 'SHARE', 'THE', 'SAME', 'BONES.', 'SO', 'TRANSLATE.', 'C# IN.', 'BLOOD', 'OUT.'];
const Words = ({ t }: { t: number }) => { const tall = useTall(), i = idx(WORD, t), dt = t - (WORD[i] ?? 0); if (i < 0 || dt > S * 1.7) return null;
  const col = [C.text, C.orange, C.purple][i % 3]!, k = Math.exp(-dt * 14), code = false;
  return <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center' }}>
    <div style={{ position: 'absolute', left: -200, right: -200, top: tall ? 820 : 400, height: 280, background: col, opacity: 0.16, transform: `skewY(-6deg) scaleX(${1 - k * 0.3})` }} />
    <div style={{ transform: `scale(${1 + k * 0.3}) skewX(${code ? 0 : -4}deg)` }}><Big size={tall ? Math.min(320, (code ? 1500 : 1500) / WORDS[i]!.length) : code ? 220 : Math.min(380, 2600 / WORDS[i]!.length)} color={code ? C.green : col} mono={code}>{WORDS[i]}</Big></div></AbsoluteFill>; };

// The takes are 1920x1088 with the window in the middle: where each window is, and where its upright cut starts.
const STUDIO: View = [44, 0, 1832], PLAZA: View = [280, 0, 1360], GALLERY: View = [258, 0, 1403], FORM: View = [195, 0, 1530];
// B, bars 4 to 11. Real windows, a new shot every two beats. Each take holds a picture for two seconds; `a` picks one.
const SHOTS: [Take, number, View, string, number][] = [['studio', 4.3, [44, 0, 1000], 'AN IDE', 44], ['studio', 12.3, [44, 0, 1000], 'WINDOWS TOO', 44], ['gallery', 2.3, [450, 0, 950], 'CONTROLS', 470], ['form', 0.3, [195, 0, 1050], 'FORMS', 195],
  ['studio', 8.3, [44, 0, 1000], 'C# BECOMES BLOOD', 44], ['gallery', 8.3, [450, 0, 950], 'TOOL WINDOWS', 470], ['gallery', 4.3, [450, 380, 950], 'TABLES', 470], ['form', 4.3, [400, 150, 1050], 'DIALOGS', 520]];
const Footage = ({ t }: { t: number }) => { const tall = useTall(), n = Math.floor((t - 4 * B) / (B / 2)), [take, a0, v, label, tx] = SHOTS[n % 8]!, again = n >= 8, start = 4 * B + n * B / 2, dt = t - start;
  const a = a0 + (again ? 2 : 0), wide: View = again ? [v[0] + v[2] * 0.08, v[1] + 30, v[2] * 0.8] : v;
  // Upright, 612 take pixels fill the frame's height.
  const view: View = tall ? [tx, 0, 612] : wide;
  return <AbsoluteFill style={{ transform: `scale(${1.05 + pulse(KICK, t) * 0.03}) rotate(${n % 2 ? 1 : -1}deg)`, filter: `brightness(${1.1 + pulse(CUT, t, 18) * 0.25}) saturate(1.2)` }}>
    <Sequence key={n} from={Math.floor(start * FPS)} durationInFrames={frames(B / 2) + 2} layout="none"><Film shots={[{ take, a, b: a + B / 2 + 0.2, view }]} w={tall ? 1080 : 1920} h={tall ? 1920 : 1080} /></Sequence>
    <Lines t={t} power={0.5} />
    <Tag style={{ left: (tall ? 50 : 90) - (1 - Math.min(1, dt * 9)) * 500, bottom: tall ? 500 : 110, zoom: tall ? 0.8 : 1 }}>{label}</Tag>
    <div style={{ position: 'absolute', right: tall ? 60 : 110, top: tall ? 230 : 80, fontFamily: MONO, fontSize: 44, fontWeight: 700, color: C.text, background: '#000a', padding: '4px 18px' }}>{String(n + 1).padStart(2, '0')}/16</div></AbsoluteFill>; };

// C, bars 12 to 15. Eight words, each hit four times by every instrument together; then the run up, with what was measured.
const THINGS = ['STRINGS', 'LISTS', 'JSON', 'HTTP', 'A STORE', 'SQL', 'TESTS', 'A DEBUGGER'];
const KB = `${Math.round(term.bytes / 1000)} KB`, MS = `${term.startMs} MS`;
const Break = ({ t }: { t: number }) => { const tall = useTall(), r = idx(RUN, t);
  if (r >= 0) return <AbsoluteFill style={{ background: C.bg, alignItems: 'center', justifyContent: 'center' }}>
    {[...Array(r + 1)].map((_, j) => <div key={j} style={{ position: 'absolute', left: 0, right: 0, bottom: j * (tall ? 240 : 135), height: tall ? 240 : 135, background: j % 2 ? C.purple : C.orange, opacity: 0.2 + j * 0.07 }} />)}
    <div style={{ transform: `scale(${0.7 + r * 0.06}) skewX(-4deg)` }}><Big size={tall ? 200 : 150} style={{ textAlign: 'center', lineHeight: 1.05 }}>{tall ? <>{KB}<br />{MS}<br />NO RUNTIME</> : `${KB} · ${MS} · NO RUNTIME`}</Big>
      <div style={{ fontFamily: SANS, fontSize: 34, fontWeight: 700, color: C.text, textAlign: 'center', marginTop: 24 }}>the Hello program: its size, and how long a run takes</div></div></AbsoluteFill>;
  const i = idx(HIT, t); if (i < 0) return null; const g = i >> 2, k = i & 3, lit = t - HIT[i]! < S, [back, ink] = g % 2 ? [C.orange, INK] : [C.purple, C.text];
  return <AbsoluteFill style={{ background: k === 2 ? ink : back, alignItems: 'center', justifyContent: 'center', filter: `brightness(${lit ? 1 : 0.55})` }}>
    <div style={{ transform: `translateX(${[0, -70, 70, 0][k]! * (tall ? 0.5 : 1)}px) scale(${[1, 1, 1, 1.14][k]}) skewX(-6deg)` }}><Big size={tall ? Math.min(300, 1500 / THINGS[g]!.length) : THINGS[g]!.length > 8 ? 250 : 360} color={k === 2 ? back : ink} outline={k === 1}>{THINGS[g]}</Big></div>
    <div style={{ position: 'absolute', left: tall ? 70 : 100, bottom: tall ? 360 : 70, fontFamily: MONO, fontSize: 44, fontWeight: 700, color: k === 2 ? back : ink }}>{'█'.repeat(k + 1)}{'░'.repeat(3 - k)}  {g + 1}/8</div></AbsoluteFill>; };

// D, bars 16 to 23. A screen for every bar: Sangre Studio, then the windows C# can describe.
// Each shows a part of the window about twice its size on screen, so the text can be read.
const APPS: [Take, number, View, string, number][] = [['studio', 4.3, [44, 0, 1000], 'WRITE C#', 44], ['studio', 6.3, [44, 690, 700], 'BUILD', 44], ['studio', 8.3, [44, 0, 1000], 'READ THE BLOOD', 44], ['studio', 10.3, [44, 690, 700], 'RUN', 44],
  ['gallery', 2.3, [450, 0, 950], 'BUTTONS', 470], ['gallery', 4.3, [450, 400, 950], 'TABLES', 470], ['form', 0.3, [195, 0, 1000], 'FORMS', 195], ['form', 4.3, [400, 150, 1000], 'DIALOGS', 520]];
const Apps = ({ t }: { t: number }) => { const tall = useTall(), n = Math.min(7, Math.floor((t - 16 * B) / B)), dt = t - 16 * B - n * B, come = 1 - (1 - Math.min(1, dt * 6)) ** 3, side = n % 2 ? 1 : -1, [take, a, v, label, tx] = APPS[n]!, plaza = take !== 'studio';
  const w = tall ? 1020 : 1400, view: View = tall ? [tx, 0, 720] : v, h = tall ? Math.round(w * 1088 / 720 * 0.72) : 790;
  return <AbsoluteFill style={{ background: GROUND, filter: `brightness(${1 + pulse(CUT, t, 18) * 0.12})` }}>
    <Lines t={t} power={0.7} />
    <Sequence key={n} from={Math.floor((16 * B + n * B) * FPS)} durationInFrames={frames(B) + 2} layout="none">
      <div style={{ position: 'absolute', left: (tall ? 30 : 470) + (1 - come) * side * 1300, top: tall ? 640 : 250, borderRadius: 14, overflow: 'hidden', border: `3px solid ${C.line}`, boxShadow: '0 40px 120px #000c', transform: `rotate(${side * -0.6}deg) scale(${1 + pulse(KICK, t) * 0.012 + dt * 0.02})` }}><Film shots={[{ take, a, b: a + B + 0.2, view }]} w={w} h={h} /></div></Sequence>
    <div style={{ position: 'absolute', left: tall ? 60 : 80, top: tall ? 250 : 50, transform: 'skewX(-4deg)' }}><Big size={tall ? 150 : 130}>{plaza ? 'NATIVE WINDOWS' : 'SANGRE STUDIO'}</Big>
      <div style={{ fontFamily: SANS, fontSize: 34, fontWeight: 700, color: C.grey, marginTop: 10 }}>{plaza ? 'described in C#, drawn by Blood' : 'an IDE written in C#, built by Sangre'}</div></div>
    <Tag style={{ left: 60, bottom: tall ? 440 : 90 }}>{label}</Tag></AbsoluteFill>; };

// E, bars 24 to 27. The one command types itself while everything tightens.
const CMD = 'sangre build Hello.cs', LINE = `${CMD}  ->  out/hello/hello`;
const Build = ({ t }: { t: number }) => { const tall = useTall(), p = (t - 24 * B) / (4 * B), typed = LINE.slice(0, Math.floor(p * 1.25 * LINE.length)), shake = p * 9;
  return <AbsoluteFill style={{ background: C.bg, alignItems: 'center', justifyContent: 'center', gap: 50, filter: `brightness(${1 + p * p * 0.5})` }}>
    <Lines t={t} power={p} />
    <div style={{ transform: `translate(${Math.sin(t * 90) * shake}px, ${Math.cos(t * 70) * shake}px) scale(${0.8 + p * 0.35})` }}>
      <Big size={tall ? 62 : 64} mono color={C.text} style={{ lineHeight: 1.4 }}>{typed.slice(0, CMD.length)}{tall && typed.length > CMD.length && <br />}<span style={{ color: C.green }}>{typed.slice(CMD.length)}</span><span style={{ color: C.orange }}>█</span></Big></div>
    {p > 0.5 && <div style={{ transform: `scale(${1 + pulse(KICK, t) * 0.08}) skewX(-4deg)` }}><Big size={tall ? 150 : 200} color={C.purple}>ONE COMMAND.</Big></div>}</AbsoluteFill>; };

// F, bars 28 to the end. The name, and where to get it: one more line on the first beat of each bar.
const Name = ({ t }: { t: number }) => { const tall = useTall(), i = idx(SLAM, t), k = pulse(SLAM, t, 6);
  return <AbsoluteFill style={{ background: `radial-gradient(90% 80% at 50% 40%, #3a0c14 0%, ${C.bg} 70%)`, alignItems: 'center', justifyContent: 'center', gap: 38 }}>
    <Lines t={t} power={i < 4 ? 0.8 : 0.25} />
    <div style={{ transform: `scale(${1 + k * 0.1})` }}><Logo size={tall ? 110 : 130} /></div>
    <div style={{ opacity: i >= 1 ? 1 : 0, textAlign: 'center' }}><Big size={tall ? 100 : 104} style={{ lineHeight: 1.05 }}>KEEP YOUR LANGUAGE.<br /><span style={{ color: C.purple }}>C# IN. BLOOD OUT.</span></Big></div>
    <div style={{ opacity: i >= 2 ? 1 : 0, fontFamily: MONO, fontSize: tall ? 33 : 44, color: C.green, background: '#101016', border: `2px solid ${C.line}`, borderRadius: 16, padding: tall ? '20px 22px' : '20px 40px' }}>{INSTALL}</div>
    <div style={{ opacity: i >= 3 ? 1 : 0, fontFamily: SANS, fontSize: 32, fontWeight: 650, color: C.grey, textAlign: 'center', lineHeight: 1.4, padding: '0 60px' }}>{REPO}{tall ? <br /> : ' · '}early preview · open source{tall ? <br /> : ' · '}macOS on Apple silicon<br />Built on Blood (anomalyco/blood).{tall ? <br /> : ' '}Not made or endorsed by its authors.</div>
    <AbsoluteFill style={{ background: '#fff', opacity: k * 0.2 }} /></AbsoluteFill>; };

export const Opening = () => { const t = useT(), bar = t / B, tall = useTall();
  return <AbsoluteFill style={{ background: '#000', color: C.text }}><Audio src={staticFile('music-opening.wav')} volume={0.55} />
    {bar < 4 ? <Words t={t} /> : bar < 12 ? <Footage t={t} /> : bar < 16 ? <Break t={t} /> : bar < 24 ? <Apps t={t} /> : bar < 28 ? <Build t={t} /> : <Name t={t} />}
    {((bar >= 4 && bar < 12) || (bar >= 16 && bar < 24)) && <div style={{ position: 'absolute', right: 40, bottom: tall ? 250 : 26, fontFamily: MONO, fontSize: tall ? 20 : 24, color: '#ffffffb0', background: '#000a', padding: '2px 12px' }}>SANGRE · early preview · real windows, drawn by the programs</div>}</AbsoluteFill>; };
