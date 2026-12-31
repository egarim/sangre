#!/bin/sh
# Counts the pixels that differ between two pictures of the same size: tools/pixels.sh a.png b.png [difference.png]
# With a third name it also saves a picture that is black where the two agree.
set -e
[ -n "$3" ] && ffmpeg -v error -y -i "$1" -i "$2" -filter_complex "[0:v][1:v]blend=all_mode=difference,format=rgb24" "$3"
raw() { ffmpeg -v error -i "$1" -f rawvideo -pix_fmt rgba -; }
raw "$1" > "${TMPDIR:-/tmp}/pixels.a"; raw "$2" > "${TMPDIR:-/tmp}/pixels.b"
python3 - "${TMPDIR:-/tmp}/pixels.a" "${TMPDIR:-/tmp}/pixels.b" <<'PY'
import sys
# A window drawn without a screen has no backdrop on macOS: its empty pixels count as the window colour.
def flat(path): return open(path, "rb").read().replace(b"\0\0\0\0", bytes.fromhex("161618ff"))
a, b = flat(sys.argv[1]), flat(sys.argv[2])
if len(a) != len(b): sys.exit("the pictures are not the same size")
total = len(a) // 4
differ = sum(a[i:i + 4] != b[i:i + 4] for i in range(0, len(a), 4))
print(f"{differ} of {total} pixels differ ({100 * differ / total:.2f}%)")
PY
