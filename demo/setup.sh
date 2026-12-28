#!/bin/sh
# Puts the demo kit where you can find it: a folder of its own with the examples and the presentation.
#   demo/setup.sh            -> ~/Desktop/Sangre-Demo
#   demo/setup.sh ~/Talks/x  -> there
set -eu
to="${1:-$HOME/Desktop/Sangre-Demo}"
cd "$(dirname "$0")"
mkdir -p "$to"
for item in 1-hello 2-real-csharp 3-window 4-animation 5-controls presentation same.sh STEPS.md Start.command; do
    rm -rf "${to:?}/$item"
    rsync -aL --exclude out "$item" "$to/"   # -L: the pictures are a link into docs/media here, real files there
done
echo "ready: $to (double-click Start.command, read STEPS.md)"
