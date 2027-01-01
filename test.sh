#!/bin/sh
# Builds every sample with sangre and checks the native result against .NET running the same C#.
set -eu
# The optional machines and the optional client: empty means that step is skipped.
: "${SANGRE_LINUX_HOST:=}" "${SANGRE_WINDOWS_HOST:=}" "${SINGULAR_SDK:=}" "${SANGRE_KEYCLOAK:=}"
cd "$(dirname "$0")"

echo "== library: sample/Logic.cs called from C# through P/Invoke"
./sangre.sh build sample/Logic.cs
dotnet run --project host -c Release

echo "== program: sample/Hello.cs, native output vs .NET output"
./sangre.sh build sample/Hello.cs
dotnet run sample/Hello.cs > out/hello/dotnet.txt
./out/hello/hello > out/hello/native.txt
diff out/hello/dotnet.txt out/hello/native.txt && echo "same output ($(wc -l < out/hello/native.txt | tr -d ' ') lines)"

echo "== program: sample/Classes.cs (classes), native output vs .NET output"
./sangre.sh build sample/Classes.cs
dotnet run sample/Classes.cs > out/classes/dotnet.txt
./out/classes/classes > out/classes/native.txt
diff out/classes/dotnet.txt out/classes/native.txt && echo "same output ($(wc -l < out/classes/native.txt | tr -d ' ') lines)"

echo "== program: sample/Words.cs (Dictionary, files), native output vs .NET output"
./sangre.sh build sample/Words.cs
dotnet run sample/Words.cs > out/words/dotnet.txt
./out/words/words > out/words/native.txt
diff out/words/dotnet.txt out/words/native.txt && echo "same output ($(wc -l < out/words/native.txt | tr -d ' ') lines)"

echo "== program: sample/shop (three files), native output vs .NET output"
./sangre.sh build sample/shop
dotnet run --project sample/shop > out/shop/dotnet.txt
./out/shop/shop > out/shop/native.txt
diff out/shop/dotnet.txt out/shop/native.txt && echo "same output ($(wc -l < out/shop/native.txt | tr -d ' ') lines)"

echo "== program: sample/web with sample/server (JSON by path, criteria, Http.Local, the document store, the same store behind Http.Serve), native output vs .NET output"
./sangre.sh build sample/web
./sangre.sh build sample/server
dotnet build sample/server -v q > /dev/null
rm -rf out/web/store-* out/server/store-*
SANGRE_STORE=out/server/store-native SERVER_TOKEN=test SERVER_PORT=18791 ./out/server/server > /dev/null &
native_server=$!
SANGRE_STORE=out/server/store-net SERVER_TOKEN=test SERVER_PORT=18792 dotnet sample/server/bin/Debug/net10.0/server.dll > /dev/null &
net_server=$!
trap 'kill $native_server $net_server 2> /dev/null || true' EXIT
for port in 18791 18792; do
    tries=0
    until curl -s -o /dev/null -m 2 "http://127.0.0.1:$port/"; do tries=$((tries + 1)); [ "$tries" -lt 50 ] || { echo "the server on port $port did not start"; exit 1; }; sleep 0.2; done
done
SANGRE_STORE=out/web/store-net SANGRE_SERVER=http://127.0.0.1:18792 SERVER_TOKEN=test dotnet run --project sample/web > out/web/dotnet.txt
SANGRE_STORE=out/web/store-native SANGRE_SERVER=http://127.0.0.1:18791 SERVER_TOKEN=test ./out/web/web > out/web/native.txt
diff out/web/dotnet.txt out/web/native.txt && echo "same output ($(wc -l < out/web/native.txt | tr -d ' ') lines)"
# Many clients at once: 60 adds from 12 clients must leave 60 documents, numbered 1 to 60.
seq 1 60 | xargs -P 12 -I{} curl -s -m 10 -o /dev/null -H "Authorization: Bearer test" -d '{"n":{}}' http://127.0.0.1:18791/data/crowd
crowd=$(curl -s -H "Authorization: Bearer test" "http://127.0.0.1:18791/data/crowd?order=id%20desc&limit=1" | grep -c '"id":60,')
[ "$crowd" = 1 ] && echo "60 adds from 12 clients at once: 60 documents" || { echo "the crowd lost a document"; exit 1; }
# What a stranger may send must not stop the server.
for bad in '{' '' '[1]' '{"a":1e999999}'; do curl -s -m 5 -o /dev/null -H "Authorization: Bearer test" -d "$bad" http://127.0.0.1:18791/data/crowd; done
for bad in 'limit=abc' 'order=' 'where=((((((((' 'where=not%20not%20not' 'skip=-1' 'after=99999999999999999999999999'; do curl -s -m 5 -o /dev/null -H "Authorization: Bearer test" "http://127.0.0.1:18791/data/crowd?$bad"; done
[ "$(curl -s -o /dev/null -w '%{http_code}' -H 'Authorization: Bearer test' http://127.0.0.1:18791/data/crowd/60)" = 200 ] && echo "still answering after bad requests" || { echo "the server stopped"; exit 1; }
kill $native_server $net_server
wait $native_server $net_server 2> /dev/null || true
trap - EXIT

echo "== HTTPS: the same server with a certificate (SANGRE_TLS_CERT, SANGRE_TLS_KEY); a test authority of this run signs it"
tls=out/server/tls; rm -rf $tls; mkdir -p $tls
openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:prime256v1 -pkeyopt ec_param_enc:named_curve -nodes -keyout $tls/ca-key.pem -out $tls/ca.pem -days 2 -subj "/CN=Sangre test authority" -addext "basicConstraints=critical,CA:TRUE" -addext "keyUsage=critical,keyCertSign" 2> /dev/null
printf 'basicConstraints=critical,CA:FALSE\nkeyUsage=critical,digitalSignature\nextendedKeyUsage=serverAuth\nsubjectAltName=DNS:localhost,IP:127.0.0.1\n' > $tls/ext.cnf
for kind in ec rsa; do
    if [ $kind = ec ]; then openssl req -newkey ec -pkeyopt ec_paramgen_curve:prime256v1 -pkeyopt ec_param_enc:named_curve -nodes -keyout $tls/$kind-key.pem -out $tls/$kind.csr -subj "/CN=localhost" 2> /dev/null
    else openssl req -newkey rsa:2048 -nodes -keyout $tls/$kind-key.pem -out $tls/$kind.csr -subj "/CN=localhost" 2> /dev/null; fi
    openssl x509 -req -in $tls/$kind.csr -CA $tls/ca.pem -CAkey $tls/ca-key.pem -CAcreateserial -days 2 -extfile $tls/ext.cnf -out $tls/$kind-leaf.pem 2> /dev/null
    cat $tls/$kind-leaf.pem $tls/ca.pem > $tls/$kind.pem
    SANGRE_TLS_CERT=$tls/$kind.pem SANGRE_TLS_KEY=$tls/$kind-key.pem SANGRE_STORE=$tls/store-$kind SERVER_TOKEN=test SERVER_PORT=18793 ./out/server/server > /dev/null 2>&1 &
    secure=$!; trap 'kill $secure 2> /dev/null || true' EXIT
    tries=0; until curl -s -o /dev/null -m 2 --cacert $tls/ca.pem "https://localhost:18793/"; do tries=$((tries + 1)); [ "$tries" -lt 50 ] || { echo "the HTTPS server ($kind) did not start"; exit 1; }; sleep 0.2; done
    added=$(curl -s -m 10 --cacert $tls/ca.pem -H "Authorization: Bearer test" -d '{"name":"Ana"}' https://localhost:18793/data/people)
    read=$(curl -s -m 10 --cacert $tls/ca.pem -w ' %{http_code}' -H "Authorization: Bearer test" https://127.0.0.1:18793/data/people/1)
    distrusted=$(curl -s -m 10 -o /dev/null -w '%{http_code}' https://localhost:18793/data/people/1 || true)
    plain=$(curl -s -m 10 -o /dev/null -w '%{http_code}' http://localhost:18793/data/people/1 || true)
    kill $secure; wait $secure 2> /dev/null || true; trap - EXIT
    [ "$added" = '{"id":1,"name":"Ana"}' ] && [ "$read" = '{"id":1,"name":"Ana"} 200' ] && [ "$distrusted" = 000 ] && [ "$plain" = 000 ] || { echo "HTTPS ($kind): added '$added', read '$read', without the authority $distrusted, over plain HTTP $plain"; exit 1; }
    echo "$kind certificate: a document added and read back over HTTPS; refused without the authority, and over plain HTTP"
done
wrong=$(SANGRE_STORE=$tls/store-wrong SANGRE_TLS_CERT=$tls/ec.pem SANGRE_TLS_KEY=$tls/rsa-key.pem SERVER_PORT=18793 ./out/server/server 2>&1 | tail -1)
[ "$wrong" = "sangre: the key is not the certificate's own; nothing is served" ] && echo "a key that is not the certificate's: $wrong" || { echo "a wrong key gave: $wrong"; exit 1; }
onnet=$(SANGRE_STORE=$tls/store-net SANGRE_TLS_CERT=$tls/ec.pem SANGRE_TLS_KEY=$tls/ec-key.pem SERVER_PORT=18793 dotnet sample/server/bin/Debug/net10.0/server.dll 2>&1 | tail -1)
[ "$onnet" = "sangre: SANGRE_TLS_CERT and SANGRE_TLS_KEY are for the native program; on .NET nothing is served with them set" ] && echo "on .NET: said so, nothing served" || { echo "on .NET: $onnet"; exit 1; }

echo "== signed: ES256 signatures, the kind a JSON Web Token carries, the same natively and on .NET, and the RFC's own signature checks"
./sangre.sh build sample/signed
./out/signed/signed > out/signed/native.txt
dotnet run --project sample/signed > out/signed/net.txt
diff out/signed/net.txt out/signed/native.txt && grep -q "the RFC's own signature: True" out/signed/native.txt && echo "same output ($(wc -l < out/signed/native.txt | tr -d ' ') lines)" || { echo "signed: FAILED"; exit 1; }

echo "== places: distances and the store's near and box, the same natively and on .NET, and PostGIS's answers to the millimetre"
./sangre.sh build sample/places
rm -rf out/places/store-native out/places/store-net
(cd sample/places && SANGRE_STORE=../../out/places/store-native ../../out/places/places > ../../out/places/native.txt)
(cd sample/places && SANGRE_STORE=../../out/places/store-net dotnet run --project . > ../../out/places/net.txt)
diff out/places/net.txt out/places/native.txt && grep -q "a box across the date line: Suva, Apia" out/places/native.txt \
    && head -n "$(wc -l < sample/places/pairs.postgis.txt | tr -d ' ')" out/places/native.txt | paste - sample/places/pairs.postgis.txt \
    | awk '{ d = $1 - $2 * 1000; if (d < 0) d = -d; if (d > 1) bad++ } END { if (bad + 0 > 0 || NR < 2500) exit 1; print "same output, and " NR " distances within a millimetre of PostGIS" }' || { echo "places: FAILED"; exit 1; }

echo "== secrets: passwords, tokens and files as text, the same natively and on .NET"
./sangre.sh build sample/secrets
./out/secrets/secrets > out/secrets/native.txt
dotnet run --project sample/secrets > out/secrets/net.txt
diff out/secrets/native.txt out/secrets/net.txt && echo "same $(wc -l < out/secrets/native.txt | tr -d ' ') lines"

echo "== plaza: a social network. The server answers the same natively and on .NET; the window builds"
./sangre.sh build sample/plaza-server
dotnet build sample/plaza-server -v q > /dev/null
rm -rf out/plaza_server/store-native out/plaza_server/store-net
SANGRE_STORE=out/plaza_server/store-native PLAZA_PORT=18795 ./out/plaza_server/plaza_server > /dev/null &
native_server=$!
SANGRE_STORE=out/plaza_server/store-net PLAZA_PORT=18796 dotnet sample/plaza-server/bin/Debug/net10.0/plaza-server.dll > /dev/null &
net_server=$!
trap 'kill $native_server $net_server 2> /dev/null || true' EXIT
sleep 2
./sample/plaza-server/check.sh 18795 > out/plaza_server/native.txt
./sample/plaza-server/check.sh 18796 > out/plaza_server/net.txt
kill $native_server $net_server
wait $native_server $net_server 2> /dev/null || true
trap - EXIT
diff out/plaza_server/native.txt out/plaza_server/net.txt && echo "same $(wc -l < out/plaza_server/native.txt | tr -d ' ') answers"
grep -q '"likes":2,"liked":true' out/plaza_server/native.txt || { echo "plaza: the likes are wrong"; exit 1; }
./sangre.sh build sample/plaza

echo "== program: sample/sql (PostgreSQL with Sql.Query: Blood's pg package natively, Npgsql on .NET), native output vs .NET output"
./sangre.sh build sample/sql
if command -v initdb > /dev/null && command -v pg_ctl > /dev/null; then
    # A PostgreSQL of our own for the test, in out/, on a port nobody uses, stopped at the end.
    pg_ctl -D out/sql/pgdata stop > /dev/null 2>&1 || true
    rm -rf out/sql/pgdata
    LC_ALL=C initdb -D out/sql/pgdata -A trust -U sangre > /dev/null
    LC_ALL=C pg_ctl -D out/sql/pgdata -w -o "-p 54339 -c listen_addresses=127.0.0.1 -c unix_socket_directories=''" -l out/sql/pg.log start > /dev/null
    trap 'pg_ctl -D out/sql/pgdata stop > /dev/null 2>&1 || true' EXIT
    SANGRE_PG=postgres://sangre@127.0.0.1:54339/postgres dotnet run --project sample/sql > out/sql/dotnet.txt
    SANGRE_PG=postgres://sangre@127.0.0.1:54339/postgres ./out/sql/sql > out/sql/native.txt
    pg_ctl -D out/sql/pgdata stop > /dev/null
    trap - EXIT
    diff out/sql/dotnet.txt out/sql/native.txt && echo "same output ($(wc -l < out/sql/native.txt | tr -d ' ') lines)"
else
    echo "built; not run: this machine has no PostgreSQL (initdb, pg_ctl) to test against"
fi

echo "== program: sample/Lists.cs (List<T>), native output vs .NET output"
./sangre.sh build sample/Lists.cs
dotnet run sample/Lists.cs > out/lists/dotnet.txt
./out/lists/lists > out/lists/native.txt
diff out/lists/dotnet.txt out/lists/native.txt && echo "same output ($(wc -l < out/lists/native.txt | tr -d ' ') lines)"

echo "== program: sample/Names.cs (two names for one object), native output vs .NET output"
./sangre.sh build sample/Names.cs
dotnet run sample/Names.cs > out/names/dotnet.txt
./out/names/names > out/names/native.txt
diff out/names/dotnet.txt out/names/native.txt && echo "same output ($(wc -l < out/names/native.txt | tr -d ' ') lines)"

echo "== program: sample/Shapes.cs (base classes, virtual methods, interfaces), native output vs .NET output"
./sangre.sh build sample/Shapes.cs
dotnet run sample/Shapes.cs > out/shapes/dotnet.txt
./out/shapes/shapes > out/shapes/native.txt
diff out/shapes/dotnet.txt out/shapes/native.txt && echo "same output ($(wc -l < out/shapes/native.txt | tr -d ' ') lines)"

echo "== program: sample/Queries.cs (LINQ), native output vs .NET output"
./sangre.sh build sample/Queries.cs
dotnet run sample/Queries.cs > out/queries/dotnet.txt
./out/queries/queries > out/queries/native.txt
diff out/queries/dotnet.txt out/queries/native.txt && echo "same output ($(wc -l < out/queries/native.txt | tr -d ' ') lines)"

echo "== program: sample/More.cs (switch expressions, patterns, StringBuilder, lambdas in variables), native output vs .NET output"
./sangre.sh build sample/More.cs
dotnet run sample/More.cs > out/more/dotnet.txt
./out/more/more > out/more/native.txt
diff out/more/dotnet.txt out/more/native.txt && echo "same output ($(wc -l < out/more/native.txt | tr -d ' ') lines)"

echo "== tests: sample/checks is an xUnit project; the same [Fact] methods run natively"
./sangre.sh test sample/checks

if command -v lldb >/dev/null; then
  echo "== debugger: a stop at a C# line shows the variables there"
  ./sangre.sh debug sample/Shapes.cs --break Shapes.cs:83 > out/shapes/debug.txt
  grep -q "stopped at sample/Shapes.cs(83)" out/shapes/debug.txt && grep -q "total = 31" out/shapes/debug.txt && echo "stopped at Shapes.cs(83) with total = 31"
fi

echo "== program: sample/Generics.cs (generic classes, more Dictionary), native output vs .NET output"
./sangre.sh build sample/Generics.cs
dotnet run sample/Generics.cs > out/generics/dotnet.txt
./out/generics/generics > out/generics/native.txt
diff out/generics/dotnet.txt out/generics/native.txt && echo "same output ($(wc -l < out/generics/native.txt | tr -d ' ') lines)"

echo "== program: sample/Shared.cs (one object in two lists, linked list, tree), native output vs .NET output"
./sangre.sh build sample/Shared.cs
dotnet run sample/Shared.cs > out/shared/dotnet.txt
./out/shared/shared > out/shared/native.txt
diff out/shared/dotnet.txt out/shared/native.txt && echo "same output ($(wc -l < out/shared/native.txt | tr -d ' ') lines)"

echo "== program: sample/Free.cs (shared objects are freed), native output vs .NET output"
./sangre.sh build sample/Free.cs
dotnet run sample/Free.cs > out/free/dotnet.txt
./out/free/free > out/free/native.txt
diff out/free/dotnet.txt out/free/native.txt && echo "same output ($(wc -l < out/free/native.txt | tr -d ' ') lines)"

echo "== program: sample/FreeInside.cs (shared objects are freed inside any method), native output vs .NET output"
./sangre.sh build sample/FreeInside.cs
dotnet run sample/FreeInside.cs > out/freeinside/dotnet.txt
./out/freeinside/freeinside > out/freeinside/native.txt
diff out/freeinside/dotnet.txt out/freeinside/native.txt && echo "same output ($(wc -l < out/freeinside/native.txt | tr -d ' ') lines)"

echo "== program: sample/Order.cs (string order as in .NET), native output vs .NET output"
./sangre.sh build sample/Order.cs
dotnet run sample/Order.cs > out/order/dotnet.txt
./out/order/order > out/order/native.txt
diff out/order/dotnet.txt out/order/native.txt && echo "same output ($(wc -l < out/order/native.txt | tr -d ' ') lines)"

echo "== program: sample/Gaps.cs (initializers after constructors, tuples, HashSet, virtual generic methods), native output vs .NET output"
./sangre.sh build sample/Gaps.cs
dotnet run sample/Gaps.cs > out/gaps/dotnet.txt
./out/gaps/gaps > out/gaps/native.txt
diff out/gaps/dotnet.txt out/gaps/native.txt && echo "same output ($(wc -l < out/gaps/native.txt | tr -d ' ') lines)"

echo "== program: sample/Lambdas.cs (lambdas and methods as values, captured variables), native output vs .NET output"
./sangre.sh build sample/Lambdas.cs
dotnet run sample/Lambdas.cs > out/lambdas/dotnet.txt
./out/lambdas/lambdas > out/lambdas/native.txt
diff out/lambdas/dotnet.txt out/lambdas/native.txt && echo "same output ($(wc -l < out/lambdas/native.txt | tr -d ' ') lines)"

echo "== program: sample/GenericFamilies.cs (generic classes with base classes and interfaces), native output vs .NET output"
./sangre.sh build sample/GenericFamilies.cs
dotnet run sample/GenericFamilies.cs > out/genericfamilies/dotnet.txt
./out/genericfamilies/genericfamilies > out/genericfamilies/native.txt
diff out/genericfamilies/dotnet.txt out/genericfamilies/native.txt && echo "same output ($(wc -l < out/genericfamilies/native.txt | tr -d ' ') lines)"

echo "== program: sample/Nulls.cs (string?, int?, objects that may be null), native output vs .NET output"
./sangre.sh build sample/Nulls.cs
dotnet run sample/Nulls.cs > out/nulls/dotnet.txt
./out/nulls/nulls > out/nulls/native.txt
diff out/nulls/dotnet.txt out/nulls/native.txt && echo "same output ($(wc -l < out/nulls/native.txt | tr -d ' ') lines)"

echo "== program: sample/Exceptions.cs (throw, try, catch, finally, uncaught), native output and exit code vs .NET"
./sangre.sh build sample/Exceptions.cs
dotnet run sample/Exceptions.cs > out/exceptions/dotnet.txt 2> out/exceptions/dotnet.err && exit 1 || echo $? > out/exceptions/dotnet.code
./out/exceptions/exceptions > out/exceptions/native.txt 2> out/exceptions/native.err && exit 1 || echo $? > out/exceptions/native.code
diff out/exceptions/dotnet.txt out/exceptions/native.txt && diff out/exceptions/dotnet.code out/exceptions/native.code && echo "same output ($(wc -l < out/exceptions/native.txt | tr -d ' ') lines), same exit code"
head -1 out/exceptions/dotnet.err > out/exceptions/dotnet.first; diff out/exceptions/dotnet.first out/exceptions/native.err && echo "same message for the uncaught exception"

echo "== objects: sample/objects (Persistent classes and a Session over the store), native output vs .NET output"
./sangre.sh build sample/objects
rm -rf out/objects/store-*
SANGRE_STORE=out/objects/store-net dotnet run --project sample/objects > out/objects/dotnet.txt
SANGRE_STORE=out/objects/store-native ./out/objects/objects > out/objects/native.txt
diff out/objects/dotnet.txt out/objects/native.txt && grep -q "^by key: 7, 6, seven, missing '', past the end ''$" out/objects/native.txt && grep -q "^hidden: 'a' 'abcd' 'ab' 'añ' 'año' '' 'x' 'xyz'$" out/objects/native.txt && echo "same output ($(wc -l < out/objects/native.txt | tr -d ' ') lines)"

echo "== sync: sample/sync (a hub and two nodes, every change a delta), native output vs .NET output"
./sangre.sh build sample/sync
dotnet build sample/sync -v q > /dev/null
sample/sync/demo.sh 18793 dotnet sample/sync/bin/Debug/net10.0/sync.dll > out/sync/dotnet.txt
sample/sync/demo.sh 18794 ./out/sync/sync > out/sync/native.txt
diff out/sync/dotnet.txt out/sync/native.txt && grep -q "102 Carla" out/sync/native.txt && echo "same output ($(wc -l < out/sync/native.txt | tr -d ' ') lines): both nodes hold all three customers"

echo "== balance: sample/sync again, three nodes behind one address, one of them stopped on the way"
sample/sync/balance.sh 18800 dotnet sample/sync/bin/Debug/net10.0/sync.dll > out/sync/balance-dotnet.txt
sample/sync/balance.sh 18810 ./out/sync/sync > out/sync/balance-native.txt
diff out/sync/balance-dotnet.txt out/sync/balance-native.txt && grep -q "node 2 does not answer" out/sync/balance-native.txt && [ "$(grep -c Dora out/sync/balance-native.txt)" = 7 ] && echo "same output ($(wc -l < out/sync/balance-native.txt | tr -d ' ') lines): every request answered with a node stopped" || { echo "balance: FAILED"; exit 1; }

echo "== syncframework: a node and a .NET app through one real SyncFramework server (its package comes from NuGet)"
dotnet build sample/syncframework -v q > /dev/null
sample/sync/syncframework.sh 18820 dotnet sample/sync/bin/Debug/net10.0/sync.dll > out/sync/sf-dotnet.txt
sample/sync/syncframework.sh 18821 ./out/sync/sync > out/sync/sf-native.txt
diff out/sync/sf-dotnet.txt out/sync/sf-native.txt && grep -q "from 1: .*José" out/sync/sf-native.txt && [ "$(grep -c "107 Carla" out/sync/sf-native.txt)" = 2 ] && echo "same output ($(wc -l < out/sync/sf-native.txt | tr -d ' ') lines): the library read the node's deltas, and the nodes its" || { echo "syncframework: FAILED"; exit 1; }

echo "== many: sample/many, a server that asks itself (Http.ServeMany: several requests at once), native vs .NET"
./sangre.sh build sample/many
dotnet build sample/many -v q > /dev/null
sample/many/check.sh 18830 dotnet sample/many/bin/Debug/net10.0/many.dll > out/many/dotnet.txt
sample/many/check.sh 18831 ./out/many/many > out/many/native.txt
diff out/many/dotnet.txt out/many/native.txt && grep -q "outer, with inner" out/many/native.txt && echo "same output: the server answered itself" || { echo "many: FAILED"; exit 1; }

echo "== together: sample/together, reads answered together and changes alone (Http.ServeTogether), native vs .NET"
./sangre.sh build sample/together
dotnet build sample/together -v q > /dev/null
sample/together/check.sh 18832 dotnet sample/together/bin/Debug/net10.0/together.dll > out/together/dotnet.txt
sample/together/check.sh 18833 ./out/together/together > out/together/native.txt
diff out/together/dotnet.txt out/together/native.txt && grep -q "at once: together" out/together/native.txt && grep -q '"n":20' out/together/native.txt && grep -q 'at once: made 1$' out/together/native.txt && echo "same output: eight reads together, twenty changes and none lost" || { echo "together: FAILED"; exit 1; }

echo "== bytes: sample/bytes, a server that is sent a file and gives it back (Sangre-Body-Base64, Http.ReplyFile), native vs .NET"
./sangre.sh build sample/bytes
dotnet build sample/bytes -v q > /dev/null
sample/bytes/check.sh 18834 dotnet sample/bytes/bin/Debug/net10.0/bytes.dll > out/bytes/dotnet.txt
sample/bytes/check.sh 18835 ./out/bytes/bytes > out/bytes/native.txt
diff out/bytes/dotnet.txt out/bytes/native.txt && [ "$(grep -c 'the same' out/bytes/native.txt)" = 3 ] && grep -q "the same 3072000 bytes" out/bytes/native.txt && echo "same output: three files came back byte for byte, one of 3 MB" || { echo "bytes: FAILED"; exit 1; }

echo "== shrink: sample/shrink, pictures made smaller by the program itself (Pictures.Fit), native only, sizes read back by file"
./sangre.sh build sample/shrink
sample/shrink/check.sh ./out/shrink/shrink > out/shrink/native.txt
grep -q 'a.png: PNG image data, 128 x 80' out/shrink/native.txt && grep -q 'a.jpg: JPEG image data .*128x80' out/shrink/native.txt && grep -q 'a.webp: Web/P image' out/shrink/native.txt && grep -q 'b.jpg: JPEG image data .*30x100' out/shrink/native.txt \
    && grep -q 'g.png: PNG image data, 64 x 40' out/shrink/native.txt && grep -q 'smaller again: 16x10' out/shrink/native.txt && grep -q 'never made larger:  *128x80' out/shrink/native.txt && [ "$(grep -c '""' out/shrink/native.txt)" = 2 ] \
    && echo "png, jpeg and webp written and read back at the sizes asked for" || { echo "shrink: FAILED"; cat out/shrink/native.txt; exit 1; }

echo "== carry: sample/carry, a request signed as S3 asks (HMAC-SHA256, Amazon's published example) and a file sent and fetched, native vs .NET"
./sangre.sh build sample/carry
dotnet build sample/carry -v q > /dev/null
sample/carry/check.sh 18836 dotnet sample/bytes/bin/Debug/net10.0/bytes.dll -- dotnet sample/carry/bin/Debug/net10.0/carry.dll > out/carry/dotnet.txt
sample/carry/check.sh 18837 ./out/bytes/bytes -- ./out/carry/carry > out/carry/native.txt
diff out/carry/dotnet.txt out/carry/native.txt && grep -q 'signature: f0e8bdb87c964420e857bd35b5d6ed310bd44f0170aba48dd91039c6036bdb41' out/carry/native.txt && grep -q 'the same 12000000 bytes came back' out/carry/native.txt \
    && echo "same output: the signature Amazon publishes, and 12 MB sent and fetched byte for byte" || { echo "carry: FAILED"; exit 1; }

echo "== reply: sample/reply, a server that reads headers and answers with a status and headers (Http.Reply), native vs .NET"
./sangre.sh build sample/reply
dotnet build sample/reply -v q > /dev/null
sample/reply/check.sh 18840 dotnet sample/reply/bin/Debug/net10.0/reply.dll > out/reply/dotnet.txt
sample/reply/check.sh 18841 ./out/reply/reply > out/reply/native.txt
diff out/reply/dotnet.txt out/reply/native.txt && grep -q '"currentRevision":1' out/reply/native.txt && grep -q "app=shop" out/reply/native.txt && echo "same output ($(wc -l < out/reply/native.txt | tr -d ' ') lines): 400, 409 with the revision, 204, and headers both ways" || { echo "reply: FAILED"; exit 1; }

echo "== singular: sample/singular, Singular Framework's data API from one program (service key, revisions, filters), native vs .NET"
./sangre.sh build sample/singular
dotnet build sample/singular -v q > /dev/null
sample/singular/check.sh 18850 dotnet sample/singular/bin/Debug/net10.0/singular.dll > out/singular/dotnet.txt
sample/singular/check.sh 18851 ./out/singular/singular > out/singular/native.txt
diff out/singular/dotnet.txt out/singular/native.txt && grep -q "based on revision 7.\",\"currentRevision\":1" out/singular/native.txt && [ "$(grep -c '"TIME"' out/singular/native.txt)" -ge 10 ] && echo "same output ($(wc -l < out/singular/native.txt | tr -d ' ') lines): keys, revisions, filters, places and Singular's refusals" || { echo "singular: FAILED"; exit 1; }
# Sign-in: Keycloak is the contract. signin.keycloak.txt is what a real Keycloak 26 answered to these requests; both
# programs must answer the same. With SANGRE_KEYCLOAK set (tools/keycloak-ref.sh), Keycloak is asked again first.
if [ -n "$SANGRE_KEYCLOAK" ]; then
    node sample/singular/signin.mjs "$SANGRE_KEYCLOAK" > out/singular/signin-keycloak.txt
    diff sample/singular/signin.keycloak.txt out/singular/signin-keycloak.txt && echo "Keycloak at $SANGRE_KEYCLOAK still answers as recorded" || { echo "sign-in: Keycloak no longer answers as recorded"; exit 1; }
fi
sample/singular/signin.sh 18854 dotnet sample/singular/bin/Debug/net10.0/singular.dll > out/singular/signin-dotnet.txt
sample/singular/signin.sh 18855 ./out/singular/singular > out/singular/signin-native.txt
diff sample/singular/signin.keycloak.txt out/singular/signin-dotnet.txt && diff sample/singular/signin.keycloak.txt out/singular/signin-native.txt && grep -q "signed=true" out/singular/signin-native.txt && echo "sign-in: $(grep -c '^-- ' out/singular/signin-native.txt | tr -d ' ') requests answered as Keycloak answers them ($(wc -l < out/singular/signin-native.txt | tr -d ' ') lines), tokens checked with the published key" || { echo "sign-in: FAILED"; exit 1; }
# With SINGULAR_SDK set to a checkout of singular-js, Singular's own TypeScript client is run against both.
if [ -n "$SINGULAR_SDK" ] && command -v bun > /dev/null; then
    sample/singular/sdk.sh 18852 "$SINGULAR_SDK" dotnet sample/singular/bin/Debug/net10.0/singular.dll > out/singular/sdk-dotnet.txt
    sample/singular/sdk.sh 18853 "$SINGULAR_SDK" ./out/singular/singular > out/singular/sdk-native.txt
    diff out/singular/sdk-dotnet.txt out/singular/sdk-native.txt && [ "$(wc -l < out/singular/sdk-native.txt | tr -d ' ')" = 30 ] && grep -q "marta, after signing out *401" out/singular/sdk-native.txt && grep -q "all at the end .*\[job-3 job-1\]" out/singular/sdk-native.txt && echo "Singular's own client: 30 calls, with a service key and as a signed-in person, same answers from both" || { echo "singular sdk: FAILED"; exit 1; }
else echo "skipped: Singular's own client (set SINGULAR_SDK to a checkout of singular-js; needs bun)"; fi

echo "== Linux: sample/sync built here for linux-x64; with SANGRE_LINUX_HOST set, run there and compared with this machine's run"
if [ -x "$HOME/.sangre/sysroots/linux-x64/bin/x86_64-unknown-linux-gnu-clang" ]; then
    ./sangre.sh build sample/sync --target linux-x64
    file out/sync/sync.linux-x64 | grep -q "ELF 64-bit" && echo "sync.linux-x64: $(wc -c < out/sync/sync.linux-x64 | tr -d ' ') bytes"
    if [ -n "$SANGRE_LINUX_HOST" ]; then
        ssh "$SANGRE_LINUX_HOST" 'rm -rf /tmp/sangre-test && mkdir /tmp/sangre-test'
        scp -q out/sync/sync.linux-x64 sample/sync/demo.sh "$SANGRE_LINUX_HOST":/tmp/sangre-test/
        ssh "$SANGRE_LINUX_HOST" 'cd /tmp/sangre-test && chmod +x sync.linux-x64 && bash demo.sh 18795 ./sync.linux-x64' > out/sync/linux.txt
        diff out/sync/native.txt out/sync/linux.txt && echo "same output on $SANGRE_LINUX_HOST"
    fi
else echo "skipped: no Linux system libraries here (tools/linux-sysroot.sh <ssh host>)"; fi

echo "== Windows: sample/sync built here for windows-x64; with SANGRE_WINDOWS_HOST set, run there and compared with this machine's run"
if command -v x86_64-w64-mingw32-gcc > /dev/null; then
    ./sangre.sh build sample/sync --target windows-x64
    file out/sync/sync.exe | grep -q "PE32+ executable" && echo "sync.exe: $(wc -c < out/sync/sync.exe | tr -d ' ') bytes"
    if [ -n "$SANGRE_WINDOWS_HOST" ]; then
        ssh "$SANGRE_WINDOWS_HOST" 'if not exist sangre-test mkdir sangre-test'
        scp -q out/sync/sync.exe "$SANGRE_WINDOWS_HOST":sangre-test/sangre-sync-test.exe; scp -q sample/sync/demo.cmd "$SANGRE_WINDOWS_HOST":sangre-test/
        ssh "$SANGRE_WINDOWS_HOST" 'cd sangre-test && demo.cmd 18797 sangre-sync-test.exe' | tr -d '\r' > out/sync/windows.txt
        diff out/sync/native.txt out/sync/windows.txt && echo "same output on $SANGRE_WINDOWS_HOST" || { echo "windows: FAILED"; exit 1; }
    fi
    echo "== Pixels: the Counter window built for Windows; with SANGRE_WINDOWS_HOST set, drawn there and counted against this machine's picture"
    ./sangre.sh build sample/Counter.cs && ./sangre.sh build sample/Counter.cs --target windows-x64
    file out/counter/counter.exe | grep -q "PE32+ executable" && echo "counter.exe: $(wc -c < out/counter/counter.exe | tr -d ' ') bytes"
    if [ -n "$SANGRE_WINDOWS_HOST" ]; then
        ./shot.sh counter out/counter/mac.png > /dev/null
        scp -q out/counter/counter.exe "$SANGRE_WINDOWS_HOST":sangre-test/sangre-counter-test.exe
        ssh "$SANGRE_WINDOWS_HOST" 'cd sangre-test && sangre-counter-test.exe --headless-render counter.png --frames 3 > nul 2>&1'
        scp -q "$SANGRE_WINDOWS_HOST":sangre-test/counter.png out/counter/windows.png
        tools/pixels.sh out/counter/mac.png out/counter/windows.png out/counter/difference.png || { echo "pixels: FAILED"; exit 1; }
    fi
    if [ -n "$SANGRE_WINDOWS_HOST" ] && [ -n "$SANGRE_LINUX_HOST" ]; then
        tools/linux-window.sh "$SANGRE_LINUX_HOST" counter out/counter/linux.png || { echo "linux window: FAILED"; exit 1; }
        tools/pixels.sh out/counter/mac.png out/counter/linux.png || { echo "pixels: FAILED"; exit 1; }
        tools/pixels.sh out/counter/windows.png out/counter/linux.png || { echo "pixels: FAILED"; exit 1; }
    fi
else echo "skipped: no MinGW-w64 here (brew install mingw-w64 llvm)"; fi

echo "== tests: sample/calc ([Test] methods), run natively"
./sangre.sh test sample/calc

echo "== WebAssembly: sample/maze, the same answers from the native tests and from maze.wasm"
./sangre.sh test sample/maze
if command -v wasm-ld > /dev/null && command -v node > /dev/null; then
    ./sangre.sh build sample/maze --wasm
    node -e 'const e = new WebAssembly.Instance(new WebAssembly.Module(require("fs").readFileSync("out/maze/maze.wasm")), {}).exports; if (e.__wasm_call_ctors) e.__wasm_call_ctors();
        const got = [e.Free(1500, 1500), e.Free(500, 500), e.Column(1500, 1500, 300, 0, 120), e.Column(1500, 1500, 300, 119, 120), e.Column(5500, 5500, -2000, 10, 320)].join(" ");
        if (got !== "1 0 7237 25507 22359") { console.error("maze.wasm answered " + got); process.exit(1); }'
    echo "maze.wasm: $(wc -c < out/maze/maze.wasm | tr -d ' ') bytes, same answers as .NET"
    # Every pixel painted in the C#: 200 frames walked under .NET and in maze3d.wasm must leave the same pictures.
    ./sangre.sh build sample/maze3d --wasm
    dotnet run --project sample/maze3d-check > out/maze3d/dotnet.txt
    node sample/maze3d-check/check.js out/maze3d/maze3d.wasm > out/maze3d/wasm.txt
    diff out/maze3d/dotnet.txt out/maze3d/wasm.txt && echo "maze3d.wasm: $(wc -c < out/maze3d/maze3d.wasm | tr -d ' ') bytes, the same 200 frames as .NET"
else echo "skipped the WebAssembly build: it needs wasm-ld (brew install lld) and node"; fi

echo "== window: sample/Counter.cs builds (run out/counter/counter to see it)"
./sangre.sh build sample/Counter.cs

echo "== window: sample/Team.cs builds (a window whose state holds shared objects)"
./sangre.sh build sample/Team.cs

echo "== window: sample/Browser.cs builds (run out/browser/browser from this folder to see it)"
./sangre.sh build sample/Browser.cs

echo "== window: sample/Fetch.cs builds (a window that asks a server for JSON)"
./sangre.sh build sample/Fetch.cs

echo "== window: sample/Form.cs builds (a data form and a grid: dropdown, radio, checkbox, slider, dialog)"
./sangre.sh build sample/Form.cs

echo "== window: sample/Schema.cs builds (a form drawn from a JSON Schema, and a table whose columns come from it)"
./sangre.sh build sample/Schema.cs

echo "== window: sample/Pictures.cs builds (pictures, avatars, a message from a timer)"
./sangre.sh build sample/Pictures.cs

echo "== window: sample/Gallery.cs builds (every control; the pictures in docs/CONTROLS.md come from it)"
./sangre.sh build sample/Gallery.cs

echo "== window: sample/Studio.cs builds (run out/studio/studio from this folder to see it)"
./sangre.sh build sample/Studio.cs
echo "== browser: sample/Counter.cs and sample/Team.cs built with --target web; the program asks nothing of the page"
for w in Counter Team; do
    ./sangre.sh build sample/$w.cs --target web
    d=out/$(echo $w | tr A-Z a-z)/web
    for f in index.html host.js abi.js trap.js window.js render.js editor.js ui.wgsl surface.wasm; do test -s $d/$f || { echo "$d/$f is missing"; exit 1; }; done
    # Blood's page loader refuses a program with imports; it calls these exported functions.
    node -e 'const m = new WebAssembly.Module(require("fs").readFileSync(process.argv[1])); const e = WebAssembly.Module.exports(m).map(x => x.name); const i = WebAssembly.Module.imports(m); for (const n of ["open_surface", "close_surface", "step_surface", "edit_surface", "read_surface_quads", "read_surface_runs", "read_surface_controls"]) if (!e.includes(n)) { console.error("no export " + n); process.exit(1) } if (i.length) { console.error("imports: " + JSON.stringify(i)); process.exit(1) } console.log(process.argv[1] + ": " + e.length + " exports, no imports")' $d/surface.wasm
    grep -q "measureText(text)" $d/render.js || { echo "$d/render.js: labels are still cut to Blood's own measure"; exit 1; }
done
grep -q "<title>Sangre team</title>" out/team/web/index.html
if ./sangre.sh build sample/Browser.cs --target web 2> out/web-refused.txt; then echo "a window that reads folders was built for the browser"; exit 1; fi
grep -q "files, folders, other programs and the console are not there" out/web-refused.txt
if ./sangre.sh build sample/Studio.cs --target web 2> out/web-refused.txt; then echo "a window that writes files was built for the browser"; exit 1; fi
grep -q "not built for the browser yet because it uses files or folders" out/web-refused.txt
echo "== browser: a window that asks a server and reads a setting does both through the page (sample/Fetch.cs, a stand-in server)"
./sangre.sh build sample/Fetch.cs --target web
node tools/page-check.cjs out/fetch/web
# #if SANGRE_WEB: the browser build has the line marked for it, the desktop build does not.
grep -q "The page asks for the list" out/fetch/web-parts/lib.blood
./sangre.sh build sample/Fetch.cs && ! grep -q "The page asks for the list" out/fetch/lib.blood
grep -q "sangrePage" out/fetch/web/window.js
./sangre.sh build sample/Form.cs --target web
if ./sangre.sh build sample/Hello.cs --target web 2> out/web-refused.txt; then echo "a console program was built for the browser"; exit 1; fi
grep -q "builds a window program" out/web-refused.txt
echo "== terminal: the same windows built with --target terminal and driven by keys, each in a terminal of its own"
if command -v python3 > /dev/null; then
    for w in Counter Team Greet Fetch Browser; do ./sangre.sh build sample/$w.cs --target terminal; done
    # Tab to the plus button, Enter twice.
    python3 tools/terminal-frame.py out/counter/terminal/counter '\t\r\r' 60 14 > out/terminal-counter.txt
    grep -q "positive and even" out/terminal-counter.txt && grep -q "^ │ 2 " out/terminal-counter.txt || { echo "terminal counter: FAILED"; cat out/terminal-counter.txt; exit 1; }
    # Pick the first person (a class on the heap), then Tab to Add and press it.
    python3 tools/terminal-frame.py out/team/terminal/team '\r\t\t\t\t\t\t\r' 60 22 > out/terminal-team.txt
    grep -q "5 people" out/terminal-team.txt && grep -q "Person 5, 20" out/terminal-team.txt && grep -q "│ Ana  " out/terminal-team.txt || { echo "terminal team: FAILED"; cat out/terminal-team.txt; exit 1; }
    # Type a name, take two letters back, type two more; a password; tick the box; press the button.
    python3 tools/terminal-frame.py out/greet/terminal/greet 'Ana\x7f\x7fda\tpw1\t \t\r' 50 19 > out/terminal-greet.txt
    grep -q "HELLO, ADA!" out/terminal-greet.txt && grep -q "│\*\*\* " out/terminal-greet.txt && grep -q "3 letters in the password" out/terminal-greet.txt && grep -q "\[x\] Loud" out/terminal-greet.txt \
        && ! grep -q "pw1" out/terminal-greet.txt || { echo "terminal greet: FAILED"; cat out/terminal-greet.txt; exit 1; }
    # The caret moves: a letter goes in two letters back; Home, Delete and a letter change the first; a paste with a
    # line break and a bell goes in as plain letters; in the password, a letter put in the middle is one more star.
    python3 tools/terminal-frame.py out/greet/terminal/greet 'Ada\x1b[D\x1b[DX' 50 19 | grep -q "│AXda " || { echo "terminal caret: FAILED"; exit 1; }
    python3 tools/terminal-frame.py out/greet/terminal/greet 'José\x1b[D\x7f\x1b[H\x1b[3~Z\x1b[F!' 50 19 | grep -q "│Zoé! " || { echo "terminal caret keys: FAILED"; exit 1; }
    python3 tools/terminal-frame.py out/greet/terminal/greet 'Ada\x1b[D\x1b[200~1\n2\x07\x1b[201~' 50 19 | grep -q "│Ad1 2a " || { echo "terminal paste: FAILED"; exit 1; }
    python3 tools/terminal-frame.py out/greet/terminal/greet '\tabc\x1b[DX' 50 19 | grep -q "│\*\*\*\* " || { echo "terminal secret caret: FAILED"; exit 1; }
    # Text that tries to clear the screen arrives as plain letters: what was drawn before it is still there.
    ./sangre.sh build tools/terminal-hazard.cs out/hazard --target terminal
    python3 tools/terminal-frame.py out/hazard/terminal/terminal_hazard '' 50 20 > out/terminal-hazard.txt
    grep -q "^ before" out/terminal-hazard.txt && grep -q "^ label" out/terminal-hazard.txt && grep -q "│field" out/terminal-hazard.txt && ! grep -q "2J" out/terminal-hazard.txt || { echo "terminal hazard: FAILED"; cat out/terminal-hazard.txt; exit 1; }
    # The pieces of a tool window: a question answered Yes, a plan picked from a list that opens in place, a table
    # row opened; the hostile plan is listed as plain letters.
    ./sangre.sh build tools/terminal-tools.cs out/tools --target terminal
    python3 tools/terminal-frame.py out/tools/terminal/terminal_tools '\r' 70 14 > out/terminal-asked.txt
    grep -q "│ Remove every customer?" out/terminal-asked.txt && grep -q "│  No   Yes" out/terminal-asked.txt || { echo "terminal question: FAILED"; cat out/terminal-asked.txt; exit 1; }
    python3 tools/terminal-frame.py out/tools/terminal/terminal_tools '\r\t\r\t\r' 70 14 > out/terminal-listed.txt
    grep -q "\[ \] Hostile" out/terminal-listed.txt && ! grep -q "2J" out/terminal-listed.txt || { echo "terminal list: FAILED"; cat out/terminal-listed.txt; exit 1; }
    python3 tools/terminal-frame.py out/tools/terminal/terminal_tools '\r\t\r\t\r\t\t\r\t\t\r' 70 14 > out/terminal-tools.txt
    grep -q "1 removed" out/terminal-tools.txt && grep -q "Plan: Team ▾" out/terminal-tools.txt && grep -q "Opened  *7 times" out/terminal-tools.txt && grep -q "^ready" out/terminal-tools.txt \
        && grep -q "^Places  *Customers" out/terminal-tools.txt || { echo "terminal tools: FAILED"; cat out/terminal-tools.txt; exit 1; }
    ./sangre.sh build sample/Schema.cs --target terminal
    # A Scroll scrolls: a file opened in the browser, thirty Page Downs stop at its last lines; Page Up goes back.
    python3 tools/terminal-frame.py out/browser/terminal/browser "\\t\\r$(printf '\\x1b[6~%.0s' $(seq 1 30))" 90 12 > out/terminal-scrolled.txt
    grep -q "primes below 2" out/terminal-scrolled.txt && ! grep -q "using System" out/terminal-scrolled.txt || { echo "terminal scroll: FAILED"; cat out/terminal-scrolled.txt; exit 1; }
    python3 tools/terminal-frame.py out/browser/terminal/browser "\\t\\r$(printf '\\x1b[6~%.0s' 1 2 3)$(printf '\\x1b[5~%.0s' 1 2 3)" 90 12 > out/terminal-scrolled-back.txt
    grep -q "using System" out/terminal-scrolled-back.txt || { echo "terminal scroll back: FAILED"; cat out/terminal-scrolled-back.txt; exit 1; }
    echo "counter counts, team picks and adds, greet takes typing and hides the password, hostile text is cleaned, a tool window asks, lists and opens a row, a long text scrolls to its end and back"
else
    echo "SKIPPED (no python3 to give the program a terminal)"
fi
if ./sangre.sh build sample/Gallery.cs --target terminal 2> out/terminal-refused.txt; then echo "a control the terminal does not draw yet was built"; exit 1; fi
grep -q "in a terminal yet" out/terminal-refused.txt
if ./sangre.sh build sample/Hello.cs --target terminal 2> out/terminal-refused.txt; then echo "a console program was built as a terminal window"; exit 1; fi
grep -q "builds a window program" out/terminal-refused.txt

echo "== tools: doctor, and check accepts a sample and refuses a list with two owners"
./sangre.sh doctor
./sangre.sh check sample/Hello.cs
printf 'using System.Collections.Generic;\nclass Box { public List<int> Items = new List<int>(); }\nstatic class P { static void Main() { var items = new List<int>(); var box = new Box(); box.Items = items; items.Add(1); System.Console.WriteLine(box.Items.Count); } }\n' > out/Bad.cs
if ./sangre.sh check out/Bad.cs; then echo "check let a list through that has two owners"; exit 1; fi
echo "ALL OK"
