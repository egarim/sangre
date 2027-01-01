#!/bin/bash
# usage: sample/pictures/check.sh <the program>
# Makes two pictures, has the program make them smaller, and asks `file` what was written.
dir=out/shrink/work; rm -rf $dir; mkdir -p $dir
python3 - $dir <<'PY'
import sys, zlib, struct
def png(path, w, h, alpha):
    rows = b''.join(b'\0' + b''.join(bytes((x * 255 // w, y * 255 // h, 128) + ((x * 255 // w,) if alpha else ())) for x in range(w)) for y in range(h))
    chunk = lambda kind, data: struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data))
    open(path, 'wb').write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6 if alpha else 2, 0, 0, 0)) + chunk(b'IDAT', zlib.compress(rows)) + chunk(b'IEND', b''))
png(sys.argv[1] + '/wide.png', 640, 400, False)
png(sys.argv[1] + '/tall.png', 90, 300, True)
open(sys.argv[1] + '/not.png', 'w').write('these are words, not a picture')
PY
FOLDER=$dir "$@"
for name in a.png a.jpg a.webp b.jpg c.webp d.png g.png; do echo "$name: $(file -b $dir/$name | grep -oE 'PNG image data, [0-9]+ x [0-9]+|JPEG image data|Web/P image|[0-9]+x[0-9]+' | tr '\n' ' ')"; done
ls $dir | tr '\n' ' '; echo
