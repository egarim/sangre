#!/bin/bash
# A Sangre node and a .NET app syncing through one SyncFramework server (sample/syncframework, .NET, the real
# library from NuGet; build it first: dotnet build sample/syncframework).
# usage: sample/sync/syncframework.sh <port> <the program and its arguments>
port=$1; shift; S=$(mktemp -d); here=$(cd "$(dirname "$0")" && pwd)
net="dotnet $here/../syncframework/bin/Debug/net10.0/syncframework.dll"; url=http://127.0.0.1:$port/Sync
ASPNETCORE_URLS=http://127.0.0.1:$port $net > $S/server.log 2>&1 & server=$!
trap 'kill $server 2>/dev/null' EXIT
until curl -s -o /dev/null -m 2 "http://127.0.0.1:$port/"; do kill -0 $server 2>/dev/null || { echo "the server did not start:"; cat $S/server.log; exit 1; }; sleep 0.2; done
a(){ SANGRE_NODE=1 SANGRE_STORE=$S/a SERVER=$url SERVERNODE=sangre "$@"; }
b(){ SANGRE_NODE=2 SANGRE_STORE=$S/b SERVER=$url SERVERNODE=sangre "$@"; }
DO=add NAME=Ana SEATS=12 a "$@"; DO=add NAME="José" SEATS=3 a "$@"
echo "node 1 syncs with the SyncFramework server:"; DO=syncframework a "$@"
echo "a .NET app fetches with SyncFramework's own client:"; $net fetch $url 7
echo "the .NET app pushes a change:"; $net push $url 7 '{"method":"PUT","path":"/customer/107","body":{"Name":"Carla","Seats":7}}'
echo "node 1 syncs:"; DO=syncframework a "$@"; echo "node 1 has:"; DO=list a "$@"
echo "node 2 syncs for the first time:"; DO=syncframework b "$@"; echo "node 2 has:"; DO=list b "$@"
echo "nothing new:"; DO=syncframework a "$@"; DO=syncframework b "$@"
