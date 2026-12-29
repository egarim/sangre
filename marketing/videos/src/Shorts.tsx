// The short films, upright (1080x1920): one idea each, readable without sound.
import { AbsoluteFill, Audio, Sequence, staticFile } from 'remotion';
import opening from './opening.json';
import type { ReactNode } from 'react';
import { UNDER } from './Movie';
import term from './terminal.json';
import { Back, C, EndCard, Film, frames, Line, Logo, Narrator, Pill, said, seconds, Term, Words, type Name, type Shot, type View } from './kit';

// A 1000x900 box shows part of a take. The takes are 1920x1088 with the window in the middle.
const BW = 1000, BH = 900;
const step = (...n: number[]) => n.map(i => term.steps[i]!), KB = Math.round(term.bytes / 1000);
const T = (steps: number[], every = 1.6) => <Term title="Terminal · what these commands really printed" size={25} style={{ width: BW }} every={every} steps={step(...steps)} />;
type Short = { say: Name; title: ReactNode; shots: Shot[]; tags: [number, string][]; top?: ReactNode };
const shot = (take: Shot['take'], view: View, ...at: number[]): Shot[] => at.slice(0, -1).map((a, i) => ({ take, a, b: at[i + 1]!, view }));
export const shorts = {
  build: { say: 's-build', title: <>One command. <span style={{ color: C.orange }}>C# in, native out.</span></>, tags: [[1, 'ordinary C#'], [3.5, 'sangre build'], [6, 'no runtime to install']], shots: [], top: T([1, 3, 4], 1.8) },
  small: { say: 's-small', title: <>A C# program in <span style={{ color: C.orange }}>{KB} KB</span>.</>, tags: [[3, `${KB} KB`], [6, 'only the system library'], [9, `a run takes ${term.startMs} ms`]], shots: [], top: T([3, 6, 7, 4], 2.2) },
  plaza: { say: 's-plaza', title: <>A social network in C#, <span style={{ color: C.orange }}>compiled to native</span>.</>, tags: [[0.6, 'server: C#'], [3, 'window: C#'], [6, 'a real server answers']],
    shots: [...shot('plaza', [280, 0, 1209], 0, 2.5), ...shot('plaza', [560, 0, 1080], 2.5, 4, 6, 8), ...shot('plaza', [280, 0, 1209], 8, 10)] },
  studio: { say: 's-studio', title: <>An IDE written in C#, <span style={{ color: C.orange }}>built by its own compiler</span>.</>, tags: [[0.6, 'Sangre Azul'], [4, 'build'], [6.5, 'the generated Blood']],
    shots: shot('studio', [44, 0, 1209], 4, 6, 8, 10, 12) },
  same: { say: 's-same', title: <>Same file. <span style={{ color: C.orange }}>.NET and native.</span></>, tags: [[2, 'dotnet run'], [4.5, 'sangre build'], [8, 'same output, line for line']], shots: [], top: T([5, 3, 4], 2.4) },
} satisfies Record<string, Short>;
export type ShortName = keyof typeof shorts;
const END = 3.2, INTRO = 2 * opening.bar;   // the intro is bars 2 and 3 of the opening's music: organ chords, the drum, a roll
const body = (s: Short) => Math.ceil(Math.max(said(s.say) + 1, seconds(s.shots)) / opening.bar) * opening.bar;   // whole bars, so the ending comes in on the beat
export const shortSeconds = (name: ShortName) => INTRO + body(shorts[name]) + END;

export const Upright = ({ name }: { name: ShortName }) => { const s: Short = shorts[name], len = body(s);
  return <Back>
    <Sequence durationInFrames={frames(INTRO)}><Audio src={staticFile('music-opening.wav')} startFrom={frames(INTRO)} volume={0.5} />
      <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', gap: 90, padding: '0 50px', textAlign: 'center' }}><Logo size={84} /><Line from={0.05} size={118}>{s.title}</Line></AbsoluteFill></Sequence>
    <Sequence from={frames(INTRO)} durationInFrames={frames(len)}><Audio src={staticFile('music-under.wav')} startFrom={frames(2 * INTRO)} volume={UNDER} />
      <AbsoluteFill style={{ padding: '120px 40px 0', alignItems: 'center', gap: 44 }}>
        <div style={{ width: BW, textAlign: 'center' }}><Line from={0.1} size={78}>{s.title}</Line></div>
        {s.top}
        {s.shots.length > 0 && <div style={{ borderRadius: 22, overflow: 'hidden', border: `3px solid ${C.line}`, boxShadow: '0 30px 80px #000a' }}><Film shots={s.shots} w={BW} h={BH} fill={len} /></div>}
        <div style={{ width: BW, display: 'flex', flexWrap: 'wrap', gap: 16, justifyContent: 'center' }}>{s.tags.map(([from, text], i) => <Pill key={text} size={38} from={from} color={i % 2 ? C.orange : C.purple}>{text}</Pill>)}</div>
      </AbsoluteFill>
      <AbsoluteFill style={{ justifyContent: 'flex-end', alignItems: 'center', padding: '0 60px 190px' }}><Sequence from={frames(0.3)} layout="none"><Words say={s.say} size={42} /></Sequence></AbsoluteFill>
      <Sequence from={frames(0.3)} layout="none"><Narrator say={s.say} /></Sequence>
      <AbsoluteFill style={{ justifyContent: 'flex-end', alignItems: 'center', paddingBottom: 70, opacity: 0.9 }}><Logo size={34} /></AbsoluteFill>
    </Sequence>
    <Sequence from={frames(INTRO + len)}><Audio src={staticFile('music-opening.wav')} startFrom={frames(31 * opening.bar)} volume={0.7} /><EndCard tall /></Sequence></Back>; };
