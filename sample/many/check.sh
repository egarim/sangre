#!/bin/bash
# usage: sample/many/check.sh <port> <the program and its arguments>
port=$1; shift
PORT=$port "$@" > /dev/null & server=$!
trap 'kill $server 2>/dev/null' EXIT
until curl -s -o /dev/null -m 2 "http://127.0.0.1:$port/"; do kill -0 $server 2>/dev/null || { echo "the server did not start"; exit 1; }; sleep 0.2; done
curl -s -m 10 "http://127.0.0.1:$port/outer"; echo
for i in 1 2 3 4; do curl -s -m 10 "http://127.0.0.1:$port/outer" > /dev/null & done; wait $(jobs -p | grep -v "^$server$")
echo "four at once: answered"
curl -s -m 10 -o /dev/null -w "nothing there: %{http_code}\n" "http://127.0.0.1:$port/other"
