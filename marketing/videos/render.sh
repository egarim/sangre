#!/usr/bin/env bash
# Render the film into artifacts/films/launch.mp4. Needs the takes in artifacts/takes; see ../README.md.
set -euo pipefail
cd "$(dirname "$0")"; root="$(cd ../.. && pwd)"; mkdir -p "$root/artifacts/films"
node timeline.mjs
npx remotion render src/index.ts launch "$root/artifacts/films/launch.mp4" --public-dir="$root/artifacts/takes" --crf=20 --log=error
ffprobe -v error -show_entries format=duration,size -of csv=p=0 "$root/artifacts/films/launch.mp4"
