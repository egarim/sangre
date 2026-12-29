#!/bin/sh
# Films the real programs into artifacts/takes/<take>/film.mp4: ./takes.sh   (or name some: ./takes.sh plaza studio)
# A take is a row of pictures of the real window, each drawn by the program itself after real steps (a build, a post, a
# click sent by script), two seconds a picture. Nothing is painted by hand. The windows are drawn without a screen
# (--headless-render), so this runs while the Mac is in use.
set -eu
repo="$(cd "$(dirname "$0")/../.." && pwd)"; takes="$repo/artifacts/takes"; work="$(mktemp -d)"; trap 'rm -rf "$work"; kill $server 2>/dev/null || true' EXIT
server=""; export PATH="$HOME/.dotnet/tools:$HOME/.blood/bin:$PATH"; [ -d /opt/homebrew/share/dotnet ] && export DOTNET_ROOT=/opt/homebrew/share/dotnet
cd "$repo"
[ $# -gt 0 ] || set -- studio plaza gallery form terminal

# still <take> <number> <program> : the program's window, in the folder we are in, with the environment as it is.
still() { mkdir -p "$takes/$1/stills"; png="$takes/$1/stills/$2.png"; rm -f "$png"
  "$3" --headless-render "$png" --frames 6 > /dev/null 2>&1 & pid=$!
  i=0; while kill -0 $pid 2>/dev/null && [ $i -lt 240 ]; do sleep 0.5; i=$((i + 1)); done; kill $pid 2>/dev/null || true
  [ -s "$png" ] || { echo "takes: $1 picture $2 was not drawn"; exit 1; }; }
# film <take> : its pictures in order, two seconds each, on a 1920x1088 ground.
film() { list="$work/$1.txt"; : > "$list"; for png in $(ls "$takes/$1/stills"/*.png | sort); do printf "file '%s'\nduration 2\n" "$png" >> "$list"; last="$png"; done; printf "file '%s'\n" "$last" >> "$list"
  ffmpeg -v error -y -f concat -safe 0 -i "$list" -vf "fps=30,scale=1920:1088:force_original_aspect_ratio=decrease,pad=1920:1088:(ow-iw)/2:(oh-ih)/2:color=0x101016,format=yuv420p" -c:v libx264 -crf 14 "$takes/$1/film.mp4"
  echo "$1 $(ls "$takes/$1/stills" | wc -l | tr -d ' ') pictures"; }

for take in "$@"; do case "$take" in
studio)   # Sangre Studio on a folder with two new projects: open a file, build, look at the Blood, run.
  ./sangre.sh build sample/Studio.cs > /dev/null; rm -rf "$takes/studio" "$HOME/sangre-demo"; mkdir -p "$HOME/sangre-demo"; cd "$HOME/sangre-demo"
  "$repo/sangre.sh" new console Hello > /dev/null; "$repo/sangre.sh" new window Clicks > /dev/null
  n=1; for script in "" "node=1" "node=1;node=2" "node=1;node=2;build" "node=1;node=2;build;tab=1" "node=1;node=2;run" "node=0;node=1" "node=0;node=1;build" "node=0;node=1;build;tab=1"; do
    STUDIO_SCRIPT="$script" still studio "0$n" "$repo/out/studio/studio"; n=$((n + 1)); done
  pkill -f out/studio-build/ 2>/dev/null || true; cd "$repo"; film studio ;;
plaza)    # The social network: a real server with three people, and the window signed in as one of them.
  ./sangre.sh build sample/plaza-server > /dev/null; ./sangre.sh build sample/plaza > /dev/null; rm -rf "$takes/plaza"
  SANGRE_STORE="$work/store" PLAZA_PORT=18801 ./out/plaza_server/plaza_server > /dev/null 2>&1 & server=$!; sleep 1
  PLAZA_TOKEN_FILE="$work/token" ./sample/plaza/seed.sh 18801 > /dev/null; export PLAZA_SERVER=http://127.0.0.1:18801; cd "$work"
  say() { curl -s -m 20 -o /dev/null -H "Authorization: Bearer $(cat "$work/token")" -d "$2" "$PLAZA_SERVER$1"; }
  still plaza 01 "$repo/out/plaza/plaza"
  PLAZA_TOKEN="$(cat "$work/token")" still plaza 02 "$repo/out/plaza/plaza"
  say /posts "{\"text\":\"Posted a second ago. The feed asked the server by itself.\",\"photo\":\"$(base64 < "$repo/sample/media/hills.png" | tr -d '\n')\"}"
  PLAZA_TOKEN="$(cat "$work/token")" still plaza 03 "$repo/out/plaza/plaza"
  say /posts/6/like ""; say /posts/5/like ""
  PLAZA_TOKEN="$(cat "$work/token")" still plaza 04 "$repo/out/plaza/plaza"
  PLAZA_TOKEN="$(cat "$work/token")" PLAZA_TAB=people still plaza 05 "$repo/out/plaza/plaza"
  kill $server; server=""; unset PLAZA_SERVER; cd "$repo"; film plaza ;;
gallery)  # Every control Sangre draws, page by page.
  ./sangre.sh build sample/Gallery.cs > /dev/null; rm -rf "$takes/gallery"
  n=1; for page in 0 1 2 3 4 5 6; do GALLERY_PAGE="$page" still gallery "0$n" "$repo/out/gallery/gallery"; n=$((n + 1)); done; film gallery ;;
form)     # A data form with a grid, its dropdown and its dialog, and a form drawn from a JSON Schema.
  ./sangre.sh build sample/Form.cs > /dev/null; ./sangre.sh build sample/Schema.cs > /dev/null; rm -rf "$takes/form"
  still form 01 "$repo/out/form/form"; FORM_SHOW=select still form 02 "$repo/out/form/form"; FORM_SHOW=dialog still form 03 "$repo/out/form/form"; still form 04 "$repo/out/schema/schema"; film form ;;
terminal) # What the terminal really prints, for the films' terminal panels: src/terminal.json.
  node "$repo/marketing/film/terminal.mjs" ;;
*) echo "takes: no take named $take"; exit 1 ;;
esac; done
