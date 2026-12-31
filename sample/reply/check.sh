#!/bin/bash
# usage: sample/reply/check.sh <port> <the program and its arguments>
port=$1; shift; at="http://127.0.0.1:$port/note"
rm -f out/reply/note-$port.txt
NOTE=out/reply/note-$port.txt PORT=$port "$@" > /dev/null & server=$!
trap 'kill $server 2>/dev/null' EXIT
until curl -s -o /dev/null -m 2 "http://127.0.0.1:$port/"; do kill -0 $server 2>/dev/null || { echo "the server did not start"; exit 1; }; sleep 0.2; done
ask() { echo "-- ${*//$port/PORT}"; curl -s -m 10 -H "Authorization: Bearer letmein" -o /dev/stdout -w '\n%{http_code} %{content_type} etag=%header{etag} app=%header{x-app}\n' "$@" | sed 's/; charset=utf-8//'; }
curl -s -m 10 -w '\nno token: %{http_code}\n' "$at"
ask -X PUT -d 'first' "$at"
ask -X PUT -H "If-Match: 0" -d '{"text":"first"}' "$at"
ask -X PUT -H "If-Match: 0" -d '{"text":"late"}' "$at"
ask -H "X-App-Id: shop" "$at"
ask -X DELETE "$at"
ask "http://127.0.0.1:$port/other"
