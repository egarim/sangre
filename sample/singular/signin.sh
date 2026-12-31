#!/bin/bash
# usage: sample/singular/signin.sh <port> <the program and its arguments>
# Starts the program with the realm of realm.json and signs in against it; the output is what Keycloak must also give.
port=$1; shift; here=$(dirname "$0")
rm -rf out/singular/store-$port
SANGRE_STORE=out/singular/store-$port PORT=$port APP=repairs COLLECTIONS=jobs REALM_FILE=$here/realm.json "$@" > /dev/null & server=$!
trap 'kill $server 2>/dev/null' EXIT
until curl -s -o /dev/null -m 2 "http://127.0.0.1:$port/health"; do kill -0 $server 2>/dev/null || { echo "the server did not start"; exit 1; }; sleep 0.2; done
node "$here/signin.mjs" "http://127.0.0.1:$port" 2>&1
