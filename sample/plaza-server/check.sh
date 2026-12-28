#!/bin/sh
# Talks to a Plaza server and prints what it answers, with tokens left out: ./check.sh 8790
# The passwords are made up here for the test and are not printed.
set -eu
at="http://127.0.0.1:$1"
secret="test-$(od -An -N8 -tx1 /dev/urandom | tr -d ' \n')"
ask() { if [ "$1" = GET ]; then curl -s -m 10 -H "Authorization: Bearer ${4:-}" "$at$2"; else curl -s -m 10 -X "$1" -H "Authorization: Bearer ${4:-}" -d "${3:-}" "$at$2"; fi; }
show() { sed -E 's/"token":"[0-9a-f]{64}"/"token":"(64 letters)"/; s/"(now|at)":[0-9]+/"\1":(time)/g'; echo; }
token() { sed -E 's/.*"token":"([0-9a-f]{64})".*/\1/'; }

ana=$(ask POST /signup "{\"name\":\"ana\",\"password\":\"$secret-a\"}" | token)
bruno=$(ask POST /signup "{\"name\":\"bruno\",\"password\":\"$secret-b\"}" | token)
echo "two people signed up: $([ ${#ana} = 64 ] && [ ${#bruno} = 64 ] && [ "$ana" != "$bruno" ] && echo yes)"
ask POST /signup "{\"name\":\"ana\",\"password\":\"$secret-x\"}" | show
ask POST /signup "{\"name\":\"a b\",\"password\":\"$secret-x\"}" | show
ask POST /signup '{"name":"carla","password":"short"}' | show
ask POST /signin "{\"name\":\"ana\",\"password\":\"$secret-a\"}" | show
ask POST /signin "{\"name\":\"ana\",\"password\":\"$secret-b\"}" | show
ask POST /signin "{\"name\":\"nobody\",\"password\":\"$secret-a\"}" | show
ask POST /signin "{\"name\":\"ana' or 1=1\",\"password\":\"$secret-a\"}" | show
ask GET /feed "" "" | show
ask GET /feed "" "0000000000000000000000000000000000000000000000000000000000000000" | show
ask GET /me "" "$ana" | show
ask POST /posts '{"text":"Hello from Ana"}' "$ana" | show
ask POST /posts '{"text":"Bruno \"was\" here","photo":"aGVsbG8="}' "$bruno" | show
ask POST /posts '{"text":"   "}' "$ana" | show
ask GET /feed "" "$ana" | show
ask GET "/feed?following=1" "" "$ana" | show
ask POST /people/2/follow "" "$ana" | show
ask GET "/feed?following=1" "" "$ana" | show
ask POST /posts/2/like "" "$ana" | show
ask POST /posts/2/like "" "$bruno" | show
ask GET /feed "" "$bruno" | show
ask POST /posts/2/like "" "$ana" | show
ask POST /posts/99/like "" "$ana" | show
ask POST /people/1/follow "" "$ana" | show
ask GET /people "" "$ana" | show
ask POST /people/2/follow "" "$ana" | show
ask POST /me/avatar '{"photo":"d29ybGQ="}' "$ana" | show
ask GET /photos/1 "" "$ana" | show
ask GET /photos/2 "" "$bruno" | show
echo "a page that is not there: $(curl -s -o /dev/null -w '%{http_code}' -H "Authorization: Bearer $ana" "$at/nothing")"
