# How the film is made

Marketing only; nothing here ships with Sangre. Takes and films are too big for git, so they live in `artifacts/`,
on one computer only. Everything can be made again with the scripts here. The method is the one of the
Telekinesis Voice films.

```bash
cd marketing/videos && npm ci
./voice.sh                          # narration.lines into artifacts/takes/narration
node music.mjs ../../artifacts/takes
./render.sh                         # artifacts/films/launch.mp4
```

- **What is real:** the C# and Blood code, the terminal lines, the numbers, and the window. The window pictures
  (`artifacts/takes/window/w0.jpg` to `w6.jpg`) are captures of `sample/Counter.cs` running, one after each press.
- **What is not:** the terminal is drawn from the real output, not filmed, and the lines are shortened. The
  window is shown press by press, not as moving film.
- **The voice:** without a speech account, `voice.sh` uses the Mac's own voice as a stand-in. With
  `~/.config/telekinesis-voice/azure-speech.env` and `VOICE_PY=<path to voice.py of Telekinesis Voice>`, it uses the
  same natural voice as those films. Delete `artifacts/takes/narration` first to speak the lines again.
- A change in `narration.lines` changes the times: `render.sh` measures the sound again by itself.

Remotion is free for people and companies of up to three; larger companies need a licence.
