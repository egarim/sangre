#!/bin/sh
# Fills a Plaza server with three people, posts, pictures, likes and follows, for a first look: ./seed.sh 8790
# The three get passwords made up here and shown nowhere: they are scenery. Make your own account in the window.
# With PLAZA_TOKEN_FILE set, the first person's token is written to that file (to open the window without the door).
set -eu
at="http://127.0.0.1:$1"
media="$(cd "$(dirname "$0")/../media" && pwd)"
join() { curl -s -m 20 -d "{\"name\":\"$1\",\"password\":\"$(od -An -N12 -tx1 /dev/urandom | tr -d ' \n')\"}" "$at/signup" | sed -E 's/.*"token":"([0-9a-f]{64})".*/\1/'; }
say() { curl -s -m 20 -o /dev/null -H "Authorization: Bearer $1" -d "$3" "$at$2"; }
photo() { printf '{"text":"%s","photo":"%s"}' "$1" "$(base64 < "$media/$2" | tr -d '\n')"; }

ana=$(join ana); bruno=$(join bruno); carla=$(join carla)
[ ${#ana} = 64 ] && [ ${#bruno} = 64 ] && [ ${#carla} = 64 ] || { echo "seed: the server at $at did not sign the people up (is it running, and empty?)"; exit 1; }
say "$ana" /me/avatar "$(photo "" face.png)"
say "$bruno" /me/avatar "$(photo "" face2.png)"
say "$ana" /posts '{"text":"First post on Plaza. The server and this window are both C#, built by Sangre into native programs."}'
say "$bruno" /posts "$(photo "Evening over the water." sea.png)"
say "$carla" /posts '{"text":"No picture for me yet, so I get my initials."}'
say "$ana" /posts "$(photo "The city at night, drawn by a few lines of Python." city.png)"
say "$bruno" /posts '{"text":"Likes and follows are one request each. Try them."}'
say "$ana" /people/2/follow ""; say "$bruno" /people/1/follow ""; say "$carla" /people/1/follow ""
say "$ana" /posts/2/like ""; say "$carla" /posts/2/like ""; say "$bruno" /posts/4/like ""; say "$carla" /posts/4/like ""; say "$ana" /posts/5/like ""
[ -z "${PLAZA_TOKEN_FILE:-}" ] || { umask 077; printf '%s' "$ana" > "$PLAZA_TOKEN_FILE"; }
echo "seed: three people, five posts"
