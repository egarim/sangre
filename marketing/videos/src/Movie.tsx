// The long film: why, what, a build in the terminal, windows, Plaza, the Studio, how it works, where to get it.
import { AbsoluteFill, Audio, Sequence, staticFile } from 'remotion';
import opening from './opening.json';
import term from './terminal.json';
import type { ReactNode } from 'react';
import { ALL, at, Back, C, Code, EndCard, FPS, frames, Line, Logo, Narrator, Pill, said, seconds, SERIF, Term, Window, Words, type Name, type Shot, type View } from './kit';

/** A scene lasts as long as its line, or as its footage if that is longer, and a short breath. */
type Scene = { say: Name; shots?: Shot[]; node: (len: number) => ReactNode };
// The takes are 1920x1088 with the window in the middle; these are the windows themselves.
const STUDIO: View = [44, 0, 1832], PLAZA: View = [280, 0, 1360], GALLERY: View = [258, 0, 1403], FORM: View = [195, 0, 1530];
const Stage = ({ title, shots, len, view, children }: { title: string; shots: Shot[]; len: number; view: View; children?: ReactNode }) => { const h = 890, w = Math.round(h * view[2] / 1088);
  return <Back><div style={{ position: 'absolute', left: 60, top: 36 }}><Window title={title} shots={shots} w={w} h={h} fill={len} /></div>{children}</Back>; };
const Tags = ({ children }: { children: ReactNode }) => <div style={{ position: 'absolute', right: 60, top: 110, display: 'grid', gap: 18, justifyItems: 'end' }}>{children}</div>;
const step = (...n: number[]) => n.map(i => term.steps[i]!);
const KB = Math.round(term.bytes / 1000);

const controls: Shot[] = [{ take: 'gallery', a: 2.1, b: 4, view: GALLERY }, { take: 'gallery', a: 4, b: 6, view: GALLERY }, { take: 'form', a: 0, b: 2, view: FORM }, { take: 'form', a: 4, b: 6, view: FORM }];
const plaza: Shot[] = [{ take: 'plaza', a: 0, b: 2.5, view: PLAZA }, { take: 'plaza', a: 2.5, b: 4, view: PLAZA }, { take: 'plaza', a: 4, b: 6, view: PLAZA }, { take: 'plaza', a: 6, b: 8, view: PLAZA }, { take: 'plaza', a: 8, b: 10, view: PLAZA }];
const studio: Shot[] = [{ take: 'studio', a: 2, b: 4, view: STUDIO }, { take: 'studio', a: 4, b: 6.5, view: STUDIO }, { take: 'studio', a: 6.5, b: 8, view: STUDIO }, { take: 'studio', a: 8, b: 10, view: STUDIO }, { take: 'studio', a: 10, b: 12, view: STUDIO }];

const Why = () => <Back><AbsoluteFill style={{ justifyContent: 'center', padding: '0 150px', gap: 30 }}>
  <Line from={0.3} size={120}><span style={{ fontFamily: SERIF, fontStyle: 'italic' }}>C# is a great language.</span></Line>
  <Line from={2.4} size={54} color="#e9dfd6" weight={650}>But every program ships with a runtime, or asks for one.</Line>
  <Line from={7.4} size={70} color={C.orange}>What if the same C# became a small native program?</Line></AbsoluteFill></Back>;

const What = () => <Back><AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', gap: 34 }}>
  <Logo size={100} /><Line from={1.2} size={52} color={C.grey} weight={650}>turns C# into a native program</Line>
  <Code title="Hello.cs" size={30} style={{ width: 1280 }} times={term.steps[1]!.lines.map((_, i) => 3.6 + i * 0.1)} lines={term.steps[1]!.lines} />
  <div style={{ display: 'flex', gap: 22 }}><Pill size={36} from={4.2} color={C.blue}>ordinary C#</Pill><Pill size={36} from={6.2}>sangre build Hello</Pill><Pill size={36} from={7} color={C.green}>a native program</Pill></div></AbsoluteFill></Back>;

const Build = () => <Back><AbsoluteFill style={{ padding: '50px 90px', flexDirection: 'row', gap: 40, alignItems: 'flex-start' }}>
  <Term title="Terminal · what these commands really printed" size={27} style={{ width: 1180 }} every={1.6} steps={step(0, 3, 4, 5, 6)} />
  <div style={{ display: 'grid', gap: 20, marginTop: 60 }}><Pill size={38} from={2.2} color={C.blue}>built in {(term.steps[3]!.ms / 1000).toFixed(1)} s</Pill><Pill size={38} from={5}>{KB} KB</Pill><Pill size={38} from={8} color={C.green}>a run takes {term.startMs} ms</Pill><Pill size={38} from={10} color={C.purple}>same output as .NET</Pill>
    <div style={{ fontSize: 24, color: C.grey, opacity: at(0, 0), maxWidth: 480, lineHeight: 1.35 }}>Measured on a Mac Studio while making this film. Yours will differ.</div></div></AbsoluteFill></Back>;

const How = () => <Back><AbsoluteFill style={{ padding: '80px 120px', gap: 38 }}>
  <div style={{ display: 'flex', gap: 20, alignItems: 'center' }}>{(['Your C#', 'Roslyn reads it', 'Sangre writes Blood', 'Blood makes machine code'] as const).map((w, i) => <Pill key={w} size={38} from={1.6 + i * 2.2} color={[C.blue, C.blue, C.purple, C.green][i]}>{w}</Pill>)}</div>
  <div style={{ display: 'flex', gap: 30 }}>
    <Code title="Hello.cs · you write this" size={24} style={{ width: 800 }} times={term.steps[1]!.lines.map(() => 1.6)} lines={term.steps[1]!.lines.map(l => l.length > 52 ? l.slice(0, 51) + '…' : l)} />
    <Code title="lib.blood · Sangre writes this" size={24} style={{ width: 850 }} times={[...Array(9)].map(() => 6)} lines={['fn Square(n: i32) -> i32 {', '    return n * n', '}', 'pub fn main() fails { std.sys.IoError } {', '    let i: i32 = 1', '    while i <= 5 {', '        …write_out("${i} squared is ${Square(i)}\\n")?', '        i += 1', '    } }']} /></div>
  <Line from={14.5} size={46} color={C.orange}>Not supported? It stops and names the line.</Line>
  <Line from={18.5} size={46}>The same file still runs on .NET, so the two can be compared.</Line>
  <Line from={6} size={26} color={C.grey} weight={600}>The Blood on the right is shortened from the generated file.</Line></AbsoluteFill></Back>;

const Where = () => <Back><AbsoluteFill style={{ justifyContent: 'center', alignItems: 'center', gap: 34, padding: '0 150px', textAlign: 'center' }}>
  <Logo size={90} />
  <div style={{ display: 'flex', gap: 20 }}><Pill size={40} from={1} color={C.purple}>early preview</Pill><Pill size={40} from={2} color={C.green}>open source</Pill><Pill size={40} from={3} color={C.blue}>Macs with Apple silicon</Pill></div>
  <Line from={5} size={54} weight={650} color="#e9dfd6">Blood programs, written in C#. No new language to learn.</Line></AbsoluteFill></Back>;

const scenes: Scene[] = [
  { say: 'm1', node: () => <Why /> },
  { say: 'm2', node: () => <What /> },
  { say: 'm3', node: () => <Build /> },
  { say: 'm4', shots: controls, node: len => <Stage title="Sangre controls" view={GALLERY} shots={controls} len={len}><Tags><Pill size={32} from={0.6} color={C.purple}>drawn by Blood's UI kit</Pill><Pill size={32} from={3}>described in C#</Pill></Tags></Stage> },
  { say: 'm5', shots: plaza, node: len => <Stage title="Plaza" view={PLAZA} shots={plaza} len={len}><Tags><Pill size={32} from={0.6} color={C.purple}>a sample app</Pill><Pill size={32} from={3.5}>server: C#, native</Pill><Pill size={32} from={5}>window: C#, native</Pill><Pill size={32} from={7.5} color={C.green}>a real server answers</Pill></Tags></Stage> },
  { say: 'm6', shots: studio, node: len => <Stage title="Sangre Azul" view={STUDIO} shots={studio} len={len} /> },
  { say: 'm7', node: () => <How /> },
  { say: 'm8', node: () => <Where /> },
];
// Scenes change on the song's grid where it is heard: the first one lasts whole bars, and the end card starts on a bar line.
const bars = (s: number) => Math.ceil(s / opening.bar - 0.001) * opening.bar;
const lengths = scenes.map(s => Math.max(said(s.say), s.shots ? seconds(s.shots) : 0) + 0.9);
lengths[0] = bars(lengths[0]!); lengths[lengths.length - 1]! += bars(lengths.reduce((a, b) => a + b, 0)) - lengths.reduce((a, b) => a + b, 0);
const END = 5;
export const movieSeconds = lengths.reduce((a, b) => a + b, 0) + END;

// The voice is about 15 dB above the soft version at these volumes (measured with ffmpeg volumedetect); keep it near that.
/** One song all through: its tune, then the same chords played softly under the voice, then its build and its ending.
 * The files share one grid of bars and chords, so each is played from the place the film has reached. Between scenes the groove comes through for a moment. */
const Sound = () => { const bar = opening.bar, soft = Math.round(lengths[0]! / bar) * bar, last = movieSeconds - END, sec = (f: number) => f / FPS;
  const cuts = lengths.slice(0, -1).map((_, i) => lengths.slice(0, i + 1).reduce((a, b) => a + b, 0));
  return <><Sequence durationInFrames={frames(soft)}><Audio src={staticFile('music-opening.wav')} startFrom={frames(4 * bar)} volume={0.1} /></Sequence>
    <Sequence from={frames(soft)} durationInFrames={frames(last - soft)}>
      <Audio src={staticFile('music-under.wav')} startFrom={frames(soft)} volume={f => UNDER * (1 - at(sec(f), last - soft - 2 * bar, 2 * bar))} />
      <Audio src={staticFile('music-groove.wav')} startFrom={frames(soft)} volume={f => 0.2 * Math.max(0, ...cuts.map(c => 1 - Math.abs(soft + sec(f) - c) / 0.8))} /></Sequence>
    <Sequence from={frames(last - 2 * bar)} durationInFrames={frames(2 * bar)}><Audio src={staticFile('music-opening.wav')} startFrom={frames(26 * bar)} volume={f => 0.08 + 0.4 * at(sec(f), 2 * bar - 0.6, 0.6)} /></Sequence>
    <Sequence from={frames(last)}><Audio src={staticFile('music-opening.wav')} startFrom={frames(31 * bar)} volume={0.7} /></Sequence></>; };
export const UNDER = 0.3;
export const Movie = () => { let t = 0;
  return <AbsoluteFill style={{ background: C.bg }}><Sound />
    {scenes.map((s, i) => { const from = t, len = lengths[i]!; t += len; return <Sequence key={String(s.say)} from={frames(from)} durationInFrames={frames(len)}>
      {s.node(len)}<Sequence from={frames(0.35)} layout="none"><Narrator say={s.say} /></Sequence>
      <AbsoluteFill style={{ justifyContent: 'flex-end', alignItems: 'center', padding: '0 220px 34px' }}><Sequence from={frames(0.35)} layout="none"><Words say={s.say} size={36} /></Sequence></AbsoluteFill></Sequence>; })}
    <Sequence from={frames(t)}><EndCard /></Sequence></AbsoluteFill>; };
export { ALL };
