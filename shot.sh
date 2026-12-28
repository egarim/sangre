#!/bin/sh
# Renders a window sample to a PNG without showing it: ./shot.sh studio out/studio/shot.png "open=7;build"
# The picture is the first frame after STUDIO_SCRIPT ran.
name=$1; png=$2; STUDIO_SCRIPT=${3:-} "out/$name/$name" --headless-render "$png" --frames 3 >/dev/null 2>&1 &
pid=$!; for i in 1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20; do sleep 1; kill -0 $pid 2>/dev/null || break; done; kill $pid 2>/dev/null; ls -la "$png"
