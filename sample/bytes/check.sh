#!/bin/bash
# usage: sample/bytes/check.sh <port> <the program and its arguments>
port=$1; shift; base="http://127.0.0.1:$port"; dir=out/bytes/$port; rm -rf $dir; mkdir -p $dir
FOLDER=$dir PORT=$port "$@" > /dev/null & server=$!
trap 'kill $server 2>/dev/null' EXIT
until curl -s -o /dev/null -m 2 "$base/"; do kill -0 $server 2>/dev/null || { echo "the server did not start"; exit 1; }; sleep 0.2; done
echo "nothing kept yet: $(curl -s -o /dev/null -w '%{http_code}' "$base/file")"
# Every byte value, 0 to 255, forty times: not text. Then three megabytes of them, and a text with a mark at its start.
python3 -c "import sys; sys.stdout.buffer.write(bytes(range(256)) * 40)" > $dir/small.bin
python3 -c "import sys; sys.stdout.buffer.write(bytes(range(256)) * 12000)" > $dir/large.bin
printf '\xef\xbb\xbfhola, ma\xc3\xb1ana' > $dir/text.txt
for name in small.bin large.bin text.txt; do
    curl -s -m 60 -X PUT --data-binary @$dir/$name "$base/file"; echo
    curl -s -m 60 -D $dir/head.txt -H "Accept: image/png" -o $dir/back "$base/file"
    curl -s -m 60 -o $dir/handed "$base/handed"; cmp -s $dir/$name $dir/handed || echo "$name: DIFFERENT through Http.ReplyBytes"
    cmp -s $dir/$name $dir/back && echo "$name: the same $(wc -c < $dir/back | tr -d ' ') bytes came back, as $(grep -i '^content-type' $dir/head.txt | tr -d '\r' | cut -d' ' -f2)" || echo "$name: DIFFERENT"
done
