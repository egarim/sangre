#!/bin/bash
# One address, three nodes behind it: requests go round the nodes, one node is stopped, the requests are still
# answered, and the node catches up when it is back. usage: sample/sync/balance.sh <port> <the program and its arguments>
#   sample/sync/balance.sh 18800 ./out/sync/sync        (uses the five ports from <port>)
port=$1; shift; S=$(mktemp -d); pids=()
trap 'kill ${pids[@]} 2>/dev/null' EXIT
up(){ until curl -s -o /dev/null -m 2 "http://127.0.0.1:$1/"; do sleep 0.2; done; }
node(){ SANGRE_NODE=$1 SANGRE_STORE=$S/n$1 DO=node PORT=$((port + 1 + $1)) HUB=http://127.0.0.1:$((port + 1))/data TOKEN=t "${@:2}" > /dev/null 2>&1 & pids[$1]=$!; up $((port + 1 + $1)); }
SANGRE_NODE=9 SANGRE_STORE=$S/hub DO=hub PORT=$((port + 1)) TOKEN=t "$@" > /dev/null 2>&1 & pids[0]=$!; up $((port + 1))
node 1 "$@"; node 2 "$@"; node 3 "$@"
SANGRE_STORE=$S/balancer DO=balancer PORT=$port TOKEN=t NODES=http://127.0.0.1:$((port + 2)),http://127.0.0.1:$((port + 3)),http://127.0.0.1:$((port + 4)) "$@" > $S/balancer.log 2>&1 & pids[4]=$!; up $port
ask(){ curl -s -m 20 -H "Authorization: Bearer t" "${@:2}" "http://127.0.0.1:$port/data/$1"; echo; }
echo "three customers saved through the one address:"
ask customer -d '{"Name":"Ana","Seats":12}'; ask customer -d '{"Name":"Bruno","Seats":3}'; ask customer -d '{"Name":"Carla","Seats":7}'
echo "the list, asked three times:"; ask customer; ask customer; ask customer
echo "node 2 is stopped. A fourth customer, and the list three times:"
kill ${pids[2]}; wait ${pids[2]} 2>/dev/null
ask customer -d '{"Name":"Dora","Seats":5}'; ask customer; ask customer; ask customer
echo "node 2 is back. The list three times:"
node 2 "$@"; ask customer; ask customer; ask customer
echo "those with more than 5 seats:"; ask "customer?where=Seats%20%3E%205"
echo "who answered:"; tail -n +2 $S/balancer.log
