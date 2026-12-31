#!/bin/sh
# Builds a Sangre window program on a Linux machine and draws it there without a screen:
#   tools/linux-window.sh <ssh host> <name> <png>      (after: sangre build sample/Counter.cs, name = counter)
# The Linux machine needs Blood, clang 19 (apt install clang-19), wgpu-native v29 in /usr/local, and the
# HarfBuzz, FreeType, Fontconfig, Wayland, xkbcommon and xcb development packages.
# ponytail: built there, not cross-built from the Mac; sangre build --target linux-x64 for windows when it is wanted.
set -e
host=$1; name=$2; png=$3; dir=sangre-window-test/$name
ssh "$host" "rm -rf $dir && mkdir -p $dir sangre-window-test/bin && ln -sf /usr/bin/clang-19 sangre-window-test/bin/clang"
scp -q out/$name/*.blood out/$name/package.lock "$host:$dir/"
ssh "$host" "cd $dir && export PATH=\$PWD/../bin:\$HOME/.blood/bin:\$PATH && blood pkg fetch > /dev/null && blood build $name.main --emit ir -o ir > /dev/null && cd ir &&
# ponytail: Blood 0.0.25's host presses Tab, Space and more by itself when it draws without a screen;
# they become plain ticks, as in the Windows build. Drop when Blood stops.
sed -i -E 's/case ([1-6]): ev.kind = EV_(KEY|TEXT);.*/case \1: ev.kind = EV_TICK; break;/' native/p0000/linux/shell_linux.c &&
for f in *.ll; do clang -c -O2 -Wno-override-module -ffunction-sections -fdata-sections -fPIC \$f -o \${f%.ll}.o & done; wait
n=0; for src in \$(sed -n 's/^native-src: \([^ ]*\).*/\1/p' MANIFEST.txt); do n=\$((n+1)); clang -c -O2 -std=c23 -w -I/usr/include/freetype2 -I/usr/include/harfbuzz -I/usr/local/include \$src -o native\$n.o || exit 1; done
clang -Wl,--gc-sections -Wl,-s *.o -o ../$name -lm -lwayland-client -lxkbcommon -lxcb -lwgpu_native -lharfbuzz -lfontconfig -lfreetype -lpthread -ldl &&
cd .. && ./$name --headless-render shot.png --frames 3 > /dev/null && echo \"$name for Linux: \$(wc -c < $name) bytes\""
scp -q "$host:$dir/shot.png" "$png"
