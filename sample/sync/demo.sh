#!/bin/bash
# A hub and two nodes on this machine: each node saves, they sync through the hub, and both end with the same
# customers. usage: sample/sync/demo.sh <port> <the program and its arguments>
#   sample/sync/demo.sh 18801 ./out/sync/sync
port=$1; shift; S=$(mktemp -d)
SANGRE_NODE=9 SANGRE_STORE=$S/hub DO=hub PORT=$port TOKEN=t "$@" > $S/hub.log 2>&1 & hub=$!
trap 'kill $hub 2>/dev/null' EXIT
until curl -s -o /dev/null -m 2 "http://127.0.0.1:$port/"; do kill -0 $hub 2>/dev/null || { echo "the hub did not start:"; cat $S/hub.log; exit 1; }; sleep 0.2; done
a(){ SANGRE_NODE=1 SANGRE_STORE=$S/a TOKEN=t HUB=http://127.0.0.1:$port/data "$@"; }
b(){ SANGRE_NODE=2 SANGRE_STORE=$S/b TOKEN=t HUB=http://127.0.0.1:$port/data "$@"; }
DO=add NAME=Ana SEATS=12 a "$@"; DO=add NAME=Bruno SEATS=3 a "$@"; DO=add NAME=Carla SEATS=7 b "$@"
echo "node 1 syncs:"; DO=sync a "$@"; echo "node 2 syncs:"; DO=sync b "$@"; echo "node 1 syncs again:"; DO=sync a "$@"
echo "node 1 has:"; DO=list a "$@"; echo "node 2 has:"; DO=list b "$@"
echo "node 2's log:"; DO=log b "$@"
echo "nothing new:"; DO=sync a "$@"; DO=sync b "$@"
