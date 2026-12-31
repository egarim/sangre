#!/bin/bash
# usage: sample/singular/check.sh <port> <the program and its arguments>
# Speaks Singular Framework's data API to the program with curl and prints every answer. The key is a test value.
port=$1; shift; base="http://127.0.0.1:$port"; key=xsk_000000000000000000000000000000000000000000000001
rm -rf out/singular/store-$port
SANGRE_STORE=out/singular/store-$port PORT=$port APP=repairs COLLECTIONS=jobs,clients,shops PLACES=shops:lng:lat \
    KEY_DIGEST=$(printf %s "$key" | shasum -a 256 | cut -d' ' -f1) "$@" > /dev/null & server=$!
trap 'kill $server 2>/dev/null' EXIT
until curl -s -o /dev/null -m 2 "$base/health"; do kill -0 $server 2>/dev/null || { echo "the server did not start"; exit 1; }; sleep 0.2; done
# Lists are asked in a named order: the default, newest change last, is by the second and two runs can differ.
# Times change from run to run: they are checked for their shape and then hidden.
show() { sed -E 's/"(createdAtUtc|updatedAtUtc)":"[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}Z"/"\1":"TIME"/g'; }
ask() { echo "-- ${*//$port/PORT}"; curl -s -m 10 -H "Authorization: Service $key" -H "X-App-Id: repairs" -w '\n%{http_code} version=%header{x-xafbase-version}\n' "$@" | show; }
data="$base/api/app/data"
curl -s -m 10 -w '\n%{http_code}\n' "$base/health"
curl -s -m 10 -w '\nno key: %{http_code}\n' "$data/jobs"
curl -s -m 10 -H "Authorization: Service xsk_wrong" -H "X-App-Id: repairs" -w '\nwrong key: %{http_code}\n' "$data/jobs"
curl -s -m 10 -H "Authorization: Service $key" -w '\nno app: %{http_code}\n' "$data/jobs"
curl -s -m 10 -H "Authorization: Service $key" -H "X-App-Id: other" -w '\nother app: %{http_code}\n' "$data/jobs"
ask "$base/api/app/whoami"
ask "$data/invoices"
ask -X PUT -d '{"title":"Bicycle: new brakes","client":"marta","status":"received","total":120}' "$data/jobs/job-1"
ask -X PUT -d '{"title":"Scooter: flat tyre","client":"omar","status":"ready","total":35.5}' "$data/jobs/job-2"
ask -X PUT -d '{"title":"Bicycle: chain","client":"marta","status":"received","total":40,"address":{"city":"Nairobi"}}' "$data/jobs/job-3"
ask "$data/jobs/job-1"
ask "$data/jobs/job-9"
ask -X PUT -H "If-None-Match: *" -d '{"title":"again"}' "$data/jobs/job-1"
ask -X PUT -H "If-Match: 7" -d '{"title":"late"}' "$data/jobs/job-1"
ask -X PUT -H "If-Match: 1" -H "If-None-Match: *" -d '{"title":"both"}' "$data/jobs/job-1"
ask -X PUT -H 'If-Match: "1"' -d '{"title":"Bicycle: new brakes","client":"marta","status":"ready","total":120}' "$data/jobs/job-1"
ask -X PUT -H "If-Match: 3" -d '{"title":"gone"}' "$data/jobs/job-9"
ask -X PUT -d 'not json' "$data/jobs/job-4"
ask -X PUT -d '{}' "$data/jobs/bad%20key"
ask "$data/jobs?order=title.asc"
ask "$data/jobs?status=eq.ready&order=total.desc"
ask "$data/jobs?total=gt.36&total=lte.120&count=false&order=title.asc"
ask "$data/jobs?client=in.(omar,ana)&order=title.asc"
# The same three filters as Singular's own client writes them: every value as JSON.
ask "$data/jobs?client=in.%5B%22omar%22,%22ana%22%5D&order=title.asc"
ask "$data/jobs?title=like.%22Bicycle%25%22&status=neq.%22ready%22&order=title.asc"
ask "$data/jobs?total=eq.40&title=eq.%22Bicycle:%20chain%22&order=title.asc"
ask "$data/jobs?address.city=eq.Nairobi&order=title.asc"
ask "$data/jobs?title=like.Bicycle%25&status=neq.ready&order=title.asc"
ask "$data/jobs?order=title.asc&limit=1&offset=1"
ask "$data/jobs?limit=0"
ask "$data/jobs?status=is.ready"
ask -X DELETE -H "If-Match: 1" "$data/jobs/job-1"
ask -X DELETE "$data/jobs/job-1"
ask -X DELETE "$data/jobs/job-1"
ask "$data/clients"
# Places: the collection 'shops' keeps its place in lng and lat. Distances are PostGIS's, to the millimetre.
ask -X PUT -d '{"name":"San Salvador","lng":-89.2182,"lat":13.6929}' "$data/shops/san-salvador"
ask -X PUT -d '{"name":"Santa Tecla","lng":-89.2797,"lat":13.6769}' "$data/shops/santa-tecla"
ask -X PUT -d '{"name":"Santa Ana","lng":-89.5597,"lat":13.9942}' "$data/shops/santa-ana"
ask -X PUT -d '{"name":"Suva","lng":178.4419,"lat":-18.1416}' "$data/shops/suva"
ask -X PUT -d '{"name":"Apia","lng":-171.7514,"lat":-13.8507}' "$data/shops/apia"
ask -X PUT -d '{"name":"Not yet placed","lng":null}' "$data/shops/nowhere"
ask -X PUT -d '{"name":"Text","lng":"-89.2","lat":13.7}' "$data/shops/text"
ask "$data/shops?near=-89.2182,13.6929,10000"
ask "$data/shops?near=-89.2182,13.6929,100000&order=name.desc&limit=2&offset=1"
ask "$data/shops?near=-89.2182,13.6929,100000&name=like.Santa%25"
ask "$data/shops?bbox=-90.2,13.1,-87.6,14.5&count=false&order=name.asc"
ask "$data/shops?bbox=170,-25,-165,-10&order=name.asc"
ask "$data/shops?near=13.6929,-89.2182,10000"
ask "$data/shops?near=-89.2182,13.6929"
ask "$data/shops?near=-89.2182,13.6929,0"
ask "$data/shops?near=200,13.6929,10"
ask "$data/shops?bbox=-90.2,14.5,-87.6,13.1&order=name.asc"
ask "$data/shops?bbox=west,south,east,north&order=name.asc"
ask "$data/jobs?near=-89.2182,13.6929,10000"
ask "$data/jobs?bbox=-90.2,13.1,-87.6,14.5&order=title.asc"
