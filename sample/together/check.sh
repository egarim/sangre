#!/bin/bash
# usage: sample/together/check.sh <port> <the program and its arguments>
port=$1; shift; base="http://127.0.0.1:$port"
rm -rf out/together/store-$port
SANGRE_STORE=out/together/store-$port PORT=$port "$@" > /dev/null & server=$!
trap 'kill $server 2>/dev/null' EXIT
until curl -s -o /dev/null -m 2 "$base/count"; do kill -0 $server 2>/dev/null || { echo "the server did not start"; exit 1; }; sleep 0.2; done
# Eight slow reads at once: together they take about as long as one (300 ms), not eight.
start=$(python3 -c 'import time; print(time.time())')
for i in 1 2 3 4 5 6 7 8; do curl -s -o /dev/null -m 20 "$base/slow" & done; wait $(jobs -p | grep -v "^$server$")
python3 -c "import time; took = time.time() - $start; print('eight slow reads at once:', 'together' if took < 1.2 else 'one after another (%.1f s)' % took)"
# Twenty changes at once, each reading the number and writing it back one higher: none is lost.
for i in $(seq 20); do curl -s -o /dev/null -m 20 -d '{}' "$base/add" & done; wait $(jobs -p | grep -v "^$server$")
# Ten reads at once that each want to make the same document: it is made once.
for i in $(seq 10); do curl -s -o /dev/null -m 20 "$base/first" & done; wait $(jobs -p | grep -v "^$server$")
echo "after ten first reads at once: $(curl -s -m 5 "$base/first")"
echo "after twenty additions at once: $(curl -s -m 5 "$base/count")"
