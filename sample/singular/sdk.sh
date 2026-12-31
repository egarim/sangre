#!/bin/bash
# usage: sample/singular/sdk.sh <port> <path to singular-js> <the program and its arguments>
# Starts the program and runs Singular Framework's own TypeScript client against it. Needs bun. The key is a test value.
port=$1; sdk=$2; shift 2; key=xsk_000000000000000000000000000000000000000000000001
rm -rf out/singular/store-$port
SANGRE_STORE=out/singular/store-$port PORT=$port APP=repairs COLLECTIONS=jobs,clients \
    REALM_FILE=$(dirname "$0")/realm.json KEY_DIGEST=$(printf %s "$key" | shasum -a 256 | cut -d' ' -f1) "$@" > /dev/null & server=$!
trap 'kill $server 2>/dev/null' EXIT
until curl -s -o /dev/null -m 2 "http://127.0.0.1:$port/health"; do kill -0 $server 2>/dev/null || { echo "the server did not start"; exit 1; }; sleep 0.2; done
# The key the SDK makes up for a new document changes from run to run.
bun "$(dirname "$0")/sdk.mjs" "$sdk" "http://127.0.0.1:$port" $key 2>&1 | sed -E 's/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}/MADE/g'
