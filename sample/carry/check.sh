#!/bin/bash
# usage: sample/carry/check.sh <port> <the bytes sample's program> -- <this sample's program>
port=$1; shift; server=(); while [ "$1" != "--" ]; do server+=("$1"); shift; done; shift
dir=out/carry/$port; rm -rf $dir; mkdir -p $dir
python3 -c "import sys; sys.stdout.buffer.write(bytes(range(256)) * 46875)" > $dir/sent.bin
FOLDER=$dir PORT=$port "${server[@]}" > /dev/null & pid=$!
trap 'kill $pid 2>/dev/null' EXIT
until curl -s -o /dev/null -m 2 "http://127.0.0.1:$port/"; do sleep 0.2; done
FOLDER=$dir BYTES=http://127.0.0.1:$port "$@"
cmp -s $dir/sent.bin $dir/back.bin && echo "the same $(wc -c < $dir/back.bin | tr -d ' ') bytes came back" || echo "DIFFERENT"
