#!/bin/bash
# usage: tools/keycloak-ref.sh <ssh host> [port]
# The reference for sign-in: a throwaway Keycloak 26 in Docker on that machine, reachable only from itself, holding
# the realm of sample/singular/realm.json. Sangre's own sign-in is compared with it (sample/singular/signin.mjs).
# Then, to reach it from here:   ssh -N -L 18890:127.0.0.1:18890 <ssh host> &
#                                SANGRE_KEYCLOAK=http://127.0.0.1:18890 ./test.sh
# To remove it:                  ssh <ssh host> 'docker rm -f sangre-ref-kc; rm -rf ~/sangre-ref'
set -eu
host=$1; port=${2:-18890}; here=$(cd "$(dirname "$0")/.." && pwd)
ssh "$host" 'mkdir -p ~/sangre-ref'
scp -q "$here/sample/singular/realm.json" "$host":sangre-ref/realm.json
ssh "$host" "bash -s $port" <<'REMOTE'
set -eu
port=$1
if ! docker ps --format '{{.Names}}' | grep -qx sangre-ref-kc; then
    docker rm -f sangre-ref-kc > /dev/null 2>&1 || true
    # The admin password is made here and stays on this machine.
    head -c 12 /dev/urandom | od -An -tx1 | tr -d ' \n' > ~/sangre-ref/admin.pw; chmod 600 ~/sangre-ref/admin.pw
    docker run -d --name sangre-ref-kc -p 127.0.0.1:$port:8080 -e KC_BOOTSTRAP_ADMIN_USERNAME=admin \
        -e KC_BOOTSTRAP_ADMIN_PASSWORD="$(cat ~/sangre-ref/admin.pw)" quay.io/keycloak/keycloak:26.0 start-dev > /dev/null
fi
for i in $(seq 1 90); do curl -s -o /dev/null -m 2 http://127.0.0.1:$port/realms/master && break; sleep 2; done
k() { docker exec sangre-ref-kc /opt/keycloak/bin/kcadm.sh "$@" 2>&1 | tail -1; }
k config credentials --server http://localhost:8080 --realm master --user admin --password "$(cat ~/sangre-ref/admin.pw)" > /dev/null
k delete realms/repairs > /dev/null || true
docker cp ~/sangre-ref/realm.json sangre-ref-kc:/tmp/realm.json
k create realms -f /tmp/realm.json
REMOTE
echo "Keycloak is at 127.0.0.1:$port on $host"
