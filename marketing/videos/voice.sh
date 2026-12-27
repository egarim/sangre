#!/usr/bin/env bash
# Speak narration.lines into artifacts/takes/narration/<name>.wav. A file that exists is kept.
# With ~/.config/telekinesis-voice/azure-speech.env it uses the same natural voice as the Telekinesis Voice films
# (their voice.py, passed as VOICE_PY); without it, the Mac's own voice, as a stand-in.
set -euo pipefail
cd "$(dirname "$0")"; out=../../artifacts/takes/narration; mkdir -p "$out"
if [ -f ~/.config/telekinesis-voice/azure-speech.env ] && [ -n "${VOICE_PY:-}" ]; then
  python3 "$VOICE_PY" "$out" en-US-AndrewMultilingualNeural < narration.lines; exit; fi
while IFS='|' read -r name text; do [ -f "$out/$name.wav" ] || { say -v "${SAY_VOICE:-Samantha}" -r 165 -o "$out/$name.aiff" "$text"; ffmpeg -v error -y -i "$out/$name.aiff" -ar 24000 -ac 1 "$out/$name.wav"; rm "$out/$name.aiff"; }
  echo "$name $(ffprobe -v error -show_entries format=duration -of csv=p=0 "$out/$name.wav")"; done < narration.lines
