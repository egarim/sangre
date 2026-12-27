// The launch film: seven scenes, one per narration line. Times come from timeline.json (node timeline.mjs).
import React from 'react';
import { AbsoluteFill, Audio, Composition, Img, Sequence, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig } from 'remotion';
import timeline from './timeline.json';

const RED = '#d7262b', INK = '#0b0b0d', PAPER = '#f3efe9', DIM = '#8d8a86', PANEL = '#17171a';
const SANS = 'Inter, "Helvetica Neue", Helvetica, Arial, sans-serif', MONO = '"SF Mono", Menlo, Consolas, monospace';

// 0 → 1 starting at second `at` of the scene.
const useIn = (at: number, soft = 18) => { const f = useCurrentFrame(), { fps } = useVideoConfig();
  return spring({ frame: f - at * fps, fps, config: { damping: 200 }, durationInFrames: soft }); };
const Rise: React.FC<{ at: number; children: React.ReactNode; style?: React.CSSProperties }> = ({ at, children, style }) => { const p = useIn(at);
  return <div style={{ opacity: p, transform: `translateY(${(1 - p) * 24}px)`, ...style }}>{children}</div>; };
const Stage: React.FC<{ children: React.ReactNode; label?: string }> = ({ children, label }) => (
  <AbsoluteFill style={{ background: INK, color: PAPER, fontFamily: SANS, padding: '90px 120px', justifyContent: 'center' }}>
    {label && <div style={{ position: 'absolute', top: 60, left: 120, color: RED, fontSize: 26, letterSpacing: 4, textTransform: 'uppercase', fontWeight: 700 }}>{label}</div>}
    {children}
    <div style={{ position: 'absolute', bottom: 54, right: 120, color: DIM, fontSize: 24, fontWeight: 600 }}>Sangre <span style={{ color: RED }}>·</span> C# for Blood</div>
  </AbsoluteFill>);
const Big: React.FC<{ children: React.ReactNode; size?: number; color?: string }> = ({ children, size = 96, color }) =>
  <div style={{ fontSize: size, fontWeight: 800, lineHeight: 1.08, letterSpacing: -2, color }}>{children}</div>;
const Panel: React.FC<{ title: string; children: React.ReactNode; style?: React.CSSProperties }> = ({ title, children, style }) => (
  <div style={{ background: PANEL, borderRadius: 18, border: '1px solid #2a2a2f', overflow: 'hidden', ...style }}>
    <div style={{ padding: '14px 22px', color: DIM, fontSize: 22, fontFamily: MONO, borderBottom: '1px solid #2a2a2f' }}>{title}</div>
    <div style={{ padding: '20px 24px', fontFamily: MONO, fontSize: 25, lineHeight: 1.5, whiteSpace: 'pre' }}>{children}</div>
  </div>);

const Problem = () => (
  <Stage label="The problem">
    <Rise at={0.2}><Big>A new language arrives.</Big></Rise>
    <div style={{ display: 'flex', gap: 22, marginTop: 44 }}>
      {['fast', 'small programs', 'no runtime'].map((t, i) => <Rise key={t} at={1.8 + i * 1.1}>
        <div style={{ border: `2px solid ${RED}`, color: PAPER, borderRadius: 999, padding: '14px 34px', fontSize: 40, fontWeight: 600 }}>{t}</div></Rise>)}
    </div>
    <Rise at={6.4} style={{ marginTop: 70 }}><Big size={64} color={DIM}>To use it, you have to learn it.</Big></Rise>
    <Rise at={8.9} style={{ marginTop: 24 }}><Big size={110} color={RED}>Or do you?</Big></Rise>
  </Stage>);

// Real lines: sample/Hello.cs and the Blood that `sangre build` wrote from it (out/hello/lib.blood).
const CS = `static int[] Sieve(int limit)
{
    var composite = new bool[limit + 1];
    var count = 0;
    for (int i = 2; i <= limit; i++)
    {
        if (composite[i]) continue;
        count++;`;
const BLOOD = `priv fn Sieve(limit: i32) -> Vec<i32> {
    let composite: Vec<bool> =
        Vec.filled<bool>((limit + 1).to_u64(), false)
    let count: i32 = 0
    {
        let i: i32 = 2
        while i <= limit {
            if composite[i.to_u64()] {`;
const Product = () => { const arrow = useIn(4.2);
  return <Stage label="The product">
    <Rise at={0.1}><Big size={120}>Sangre<span style={{ color: RED }}>.</span></Big></Rise>
    <Rise at={1.0}><div style={{ fontSize: 40, color: DIM, marginTop: 8, marginBottom: 40 }}>C# is the language. Blood is the compile target.</div></Rise>
    <div style={{ display: 'flex', alignItems: 'center', gap: 30 }}>
      <Rise at={1.6} style={{ flex: 1 }}><Panel title="Hello.cs   ·   you write this">{CS}</Panel></Rise>
      <div style={{ fontSize: 80, color: RED, opacity: arrow, transform: `translateX(${(1 - arrow) * -30}px)` }}>→</div>
      <Rise at={4.6} style={{ flex: 1 }}><Panel title="lib.blood   ·   Sangre writes this">{BLOOD}</Panel></Rise>
    </div>
  </Stage>; };

// Real output of the two commands, shortened to the lines shown.
const TERM: [number, string, string][] = [
  [0.4, '$ ', './sangre.sh build sample/Hello.cs'],
  [2.4, '', 'ok: built hello.main -> hello'],
  [2.7, '', 'sangre: sample/Hello.cs -> out/hello/hello'],
  [3.6, '$ ', './out/hello/hello'],
  [4.8, '', 'Hola desde Sangre!'],
  [5.0, '', 'primes: 2 3 5 7 11 13 17 19 23 29 31 37 41 43 47 53 59'],
  [5.2, '', '148933 primes below 2,000,000; the last is 1999993'],
];
const Command = () => { const f = useCurrentFrame(), { fps } = useVideoConfig(), t = f / fps;
  return <Stage label="One command">
    <Panel title="Terminal" style={{ minHeight: 470 }}>
      {TERM.map(([at, prompt, text]) => t < at ? null : <div key={text} style={{ fontSize: 32 }}>
        <span style={{ color: RED }}>{prompt}</span><span style={{ color: prompt ? PAPER : '#bdb9b3' }}>{prompt ? text.slice(0, Math.floor((t - at) * 34)) : text}</span></div>)}
    </Panel>
    <div style={{ display: 'flex', gap: 24, marginTop: 36 }}>
      {[['2.5 s', 'to build'], ['235,906 bytes', 'the whole program'], ['no .NET', 'needed to run it']].map(([a, b], i) => <Rise key={a} at={5.6 + i * 0.7} style={{ flex: 1 }}>
        <div style={{ background: PANEL, borderRadius: 18, padding: '22px 28px', borderLeft: `6px solid ${RED}` }}>
          <div style={{ fontSize: 50, fontWeight: 800 }}>{a}</div><div style={{ fontSize: 26, color: DIM }}>{b}</div></div></Rise>)}
    </div>
  </Stage>; };

const Same = () => { const f = useCurrentFrame(), { fps } = useVideoConfig();
  const n = Math.round(interpolate(f, [3.2 * fps, 8.2 * fps], [0, 10260], { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' })), done = useIn(8.6);
  return <Stage label="The same file, two ways">
    <div style={{ display: 'flex', gap: 30, alignItems: 'stretch' }}>
      {[['.NET', 'dotnet run'], ['Blood', 'sangre build']].map(([a, b], i) => <Rise key={a} at={0.4 + i * 0.8} style={{ flex: 1 }}>
        <div style={{ background: PANEL, borderRadius: 18, padding: '34px 40px', border: `2px solid ${i ? RED : '#2a2a2f'}` }}>
          <div style={{ fontSize: 30, color: DIM, fontFamily: MONO }}>Logic.cs → {b}</div><Big size={84}>{a}</Big></div></Rise>)}
    </div>
    <Rise at={2.8} style={{ marginTop: 56, textAlign: 'center' }}>
      <div style={{ fontSize: 190, fontWeight: 800, fontVariantNumeric: 'tabular-nums', letterSpacing: -4 }}>{n.toLocaleString('en-US')}</div>
      <div style={{ fontSize: 40, color: DIM }}>checks compared</div></Rise>
    <div style={{ textAlign: 'center', marginTop: 20, fontSize: 64, fontWeight: 800, color: RED, opacity: done, transform: `scale(${0.9 + done * 0.1})` }}>They agree.</div>
  </Stage>; };

// The real window of sample/Counter.cs, captured after each press.
const PRESS = ['start', 'press +', 'press +', 'press +', 'press Step', 'press +', 'Locked on, press +: nothing moves'];
const Window = () => { const f = useCurrentFrame(), { fps, durationInFrames } = useVideoConfig();
  const each = (durationInFrames - 1.2 * fps) / PRESS.length, i = Math.min(PRESS.length - 1, Math.max(0, Math.floor((f - 0.4 * fps) / each)));
  return <Stage label="A window in C#">
    <div style={{ display: 'flex', gap: 60, alignItems: 'center' }}>
      <div style={{ borderRadius: 30, overflow: 'hidden', boxShadow: '0 40px 120px #000', background: '#141416' }}>
        <Img src={staticFile(`window/w${i}.jpg`)} style={{ width: 1050, display: 'block', imageRendering: 'auto' }} /></div>
      <div style={{ flex: 1 }}>
        <div style={{ fontSize: 30, color: DIM }}>one file</div><div style={{ fontFamily: MONO, fontSize: 40, marginBottom: 40 }}>Counter.cs</div>
        <div style={{ fontSize: 30, color: DIM }}>real presses</div><div style={{ fontSize: 46, fontWeight: 700, color: RED, minHeight: 120 }}>{PRESS[i]}</div>
      </div>
    </div>
  </Stage>; };

const Early = () => (
  <Stage label="It is early">
    <Rise at={0.2}><Big size={80}>What it cannot do yet</Big></Rise>
    <div style={{ display: 'flex', gap: 20, marginTop: 40, flexWrap: 'wrap' }}>
      {['classes', 'List and Dictionary', 'exceptions', 'files', 'more than one file'].map((t, i) => <Rise key={t} at={1.0 + i * 0.45}>
        <div style={{ background: PANEL, color: DIM, borderRadius: 14, padding: '14px 28px', fontSize: 36, textDecoration: 'line-through', textDecorationColor: RED }}>{t}</div></Rise>)}
    </div>
    <Rise at={3.6} style={{ marginTop: 36, fontSize: 38 }}>Not faster than .NET: <b>328 ms</b> against <b>299 ms</b> for the same prime count.</Rise>
    <Rise at={7.6} style={{ marginTop: 40 }}><Panel title="when it cannot translate something">
      <span style={{ color: RED }}>Orders.cs(5)</span>: sangre does not support 'TryStatement' yet</Panel></Rise>
  </Stage>);

const End = () => (
  <Stage>
    <Rise at={0.1}><Big size={92}>You do not learn Blood.</Big></Rise>
    <Rise at={1.5}><Big size={92} color={RED}>Your C# does.</Big></Rise>
    <Rise at={3.4} style={{ marginTop: 60, fontFamily: MONO, fontSize: 40, color: DIM }}>github.com/egarim/sangre</Rise>
  </Stage>);

const SCENES = [Problem, Product, Command, Same, Window, Early, End];
const Film = () => { const f = useCurrentFrame(), { durationInFrames } = useVideoConfig();
  const music = interpolate(f, [0, 30, durationInFrames - 60, durationInFrames], [0, 0.16, 0.16, 0], { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' });
  return <AbsoluteFill style={{ background: INK }}>
    <Audio src={staticFile('music-warm.wav')} volume={music} />
    {timeline.scenes.map((s, i) => { const Scene = SCENES[i]; return <Sequence key={s.name} from={s.from} durationInFrames={s.frames}>
      <Scene /><Sequence from={8}><Audio src={staticFile(`narration/${s.name}.wav`)} /></Sequence></Sequence>; })}
  </AbsoluteFill>; };

export const Root = () => <Composition id="launch" component={Film} durationInFrames={timeline.total} fps={timeline.fps} width={1920} height={1080} />;
