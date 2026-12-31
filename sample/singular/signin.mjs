// usage: node sample/singular/signin.mjs <base url> [realm]
// Signs in against an OpenID Connect server the way Keycloak defines it and prints every answer with what changes
// from run to run (tokens, ids, times, the address) hidden. Run it against Keycloak and against the Sangre program:
// the two outputs must be the same. Every token's signature is checked here with the keys the server publishes.
// The users and passwords are test values from realm.json.
import { createPublicKey, verify } from 'node:crypto';
const [base, realm = 'repairs'] = process.argv.slice(2);
const at = `${base}/realms/${realm}`, oidc = `${at}/protocol/openid-connect`;
const uuid = /[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}/g;
const hide = (text) => text.replaceAll(base, 'BASE').replace(uuid, 'UUID');
const parts = (jwt) => jwt.split('.').slice(0, 2).map((p) => JSON.parse(Buffer.from(p, 'base64url').toString()));
const keys = (await (await fetch(`${oidc}/certs`)).json()).keys;

function signed(jwt) {
  const [head] = parts(jwt);
  const jwk = keys.find((k) => k.kid === head.kid);
  if (!jwk) return 'no such key published';
  const [h, p, s] = jwt.split('.');
  return verify('sha256', Buffer.from(`${h}.${p}`), { key: createPublicKey({ key: jwk, format: 'jwk' }), dsaEncoding: 'ieee-p1363' }, Buffer.from(s, 'base64url'));
}
// What a token says, with the claims that describe Keycloak's own account console left out (aud, resource_access,
// allowed-origins): no such console exists in the Sangre program.
function token(name, jwt) {
  const [head, claims] = parts(jwt);
  const { exp, iat, jti, sub, sid, aud, resource_access, 'allowed-origins': origins, at_hash, auth_time, ...rest } = claims;
  if (rest.realm_access) rest.realm_access.roles.sort();
  const shape = `life=${exp - iat}s jti=${uuid.test(jti) && !(uuid.lastIndex = 0)} sub=${uuid.test(sub) && !(uuid.lastIndex = 0)} sid=${uuid.test(sid) && !(uuid.lastIndex = 0)}`;
  console.log(`   ${name}: ${name === 'refresh_token' ? 'signed for the server alone' : `alg=${head.alg} typ=${head.typ} kid=${typeof head.kid} signed=${signed(jwt)}`} ${shape}`);
  if (name !== 'refresh_token') console.log(`   ${name} claims: ${hide(JSON.stringify(Object.fromEntries(Object.entries(rest).sort())))}`);
  else console.log(`   ${name} claims: typ=${rest.typ} azp=${rest.azp}`);
}
async function ask(label, path, { form, bearer, method } = {}) {
  const headers = {};
  if (form) headers['Content-Type'] = 'application/x-www-form-urlencoded';
  if (bearer) headers.Authorization = `Bearer ${bearer}`;
  const response = await fetch(`${oidc}${path}`, { method: method ?? (form ? 'POST' : 'GET'), headers, body: form ? new URLSearchParams(form) : undefined });
  const text = await response.text();
  let body; try { body = JSON.parse(text); } catch { body = text; }
  const challenge = response.headers.get('www-authenticate');
  const isTokens = body && typeof body === 'object' && body.access_token;
  console.log(`-- ${label}\n   ${response.status}${challenge ? ` challenge: ${challenge}` : ''}${form || response.status !== 200 ? ` cache: ${response.headers.get('cache-control')}` : ''}`);
  if (isTokens) {
    const { access_token, refresh_token, id_token, session_state, ...plain } = body;
    console.log(`   ${JSON.stringify(Object.fromEntries(Object.entries(plain).sort()))} session_state=${uuid.test(session_state) && !(uuid.lastIndex = 0)}`);
    token('access_token', access_token); token('refresh_token', refresh_token); if (id_token) token('id_token', id_token);
  } else console.log(`   ${hide(typeof body === 'string' ? JSON.stringify(body) : JSON.stringify(Object.fromEntries(Object.entries(body).sort())))}`);
  return body;
}
const pass = (username, password, more = {}) => ({ grant_type: 'password', client_id: 'repairs-app', username, password, ...more });

const found = await (await fetch(`${at}/.well-known/openid-configuration`)).json();
console.log(`-- discovery\n   ${hide(JSON.stringify({ issuer: found.issuer, token_endpoint: found.token_endpoint, userinfo_endpoint: found.userinfo_endpoint, end_session_endpoint: found.end_session_endpoint, jwks_uri: found.jwks_uri }))}`);
console.log(`   offers password=${found.grant_types_supported.includes('password')} refresh_token=${found.grant_types_supported.includes('refresh_token')} ES256=${found.id_token_signing_alg_values_supported.includes('ES256')}`);
const ec = keys.filter((k) => k.alg === 'ES256');
console.log(`-- certs\n   ES256 keys: ${ec.length}; ${JSON.stringify(Object.keys(ec[0]).sort())} crv=${ec[0].crv} use=${ec[0].use} x=${Buffer.from(ec[0].x, 'base64url').length} y=${Buffer.from(ec[0].y, 'base64url').length}`);

const first = await ask('marta signs in', '/token', { form: pass('marta', 'test-marta-1') });
await ask('with openid', '/token', { form: pass('marta', 'test-marta-1', { scope: 'openid' }) }).then(async (open) => {
  await ask('userinfo', '/userinfo', { bearer: open.access_token });
  await ask('userinfo by POST', '/userinfo', { bearer: open.access_token, method: 'POST' });
});
await ask('userinfo, token without openid', '/userinfo', { bearer: first.access_token });
await ask('userinfo, no token', '/userinfo');
await ask('userinfo, a token cut short', '/userinfo', { bearer: first.access_token.slice(0, -4) });
await ask('userinfo, not a token', '/userinfo', { bearer: 'abc' });
await ask('userinfo, the refresh token', '/userinfo', { bearer: first.refresh_token });
await ask('by email', '/token', { form: pass('marta@example.test', 'test-marta-1') });
await ask('name in capitals', '/token', { form: pass('MARTA', 'test-marta-1') });
await ask('a name kept with a capital, a password with signs', '/token', { form: pass('ana', 'contraseña ñ+&=% 1') });
await ask('wrong password', '/token', { form: pass('marta', 'nope') });
await ask('password of another case', '/token', { form: pass('marta', 'TEST-MARTA-1') });
await ask('unknown user', '/token', { form: pass('nobody', 'nope') });
await ask('a name written to break a query', '/token', { form: pass("marta' or 'a' = 'a", 'nope') });
await ask('a name with a quote and the right password', '/token', { form: pass("x' or username = 'marta", 'test-marta-1') });
await ask('no password', '/token', { form: { grant_type: 'password', client_id: 'repairs-app', username: 'marta' } });
await ask('no username', '/token', { form: { grant_type: 'password', client_id: 'repairs-app', password: 'x' } });
await ask('empty password', '/token', { form: pass('marta', '') });
await ask('disabled user, right password', '/token', { form: pass('omar', 'test-omar-1') });
await ask('disabled user, wrong password', '/token', { form: pass('omar', 'nope') });
await ask('no client', '/token', { form: { grant_type: 'password', username: 'marta', password: 'test-marta-1' } });
await ask('unknown client', '/token', { form: pass('marta', 'test-marta-1', { client_id: 'zzz' }) });
await ask('a client that may not take passwords', '/token', { form: pass('marta', 'test-marta-1', { client_id: 'no-passwords' }) });
await ask('unknown grant', '/token', { form: { grant_type: 'magic', client_id: 'repairs-app' } });
await ask('unknown grant, no client', '/token', { form: { grant_type: 'magic' } });
await ask('no grant', '/token', { form: { client_id: 'repairs-app' } });
await ask('nothing at all', '/token', { form: {} });
await ask('token by GET', '/token');
await ask('refresh', '/token', { form: { grant_type: 'refresh_token', client_id: 'repairs-app', refresh_token: first.refresh_token } });
await ask('refresh, not a token', '/token', { form: { grant_type: 'refresh_token', client_id: 'repairs-app', refresh_token: 'nope' } });
await ask('refresh, missing', '/token', { form: { grant_type: 'refresh_token', client_id: 'repairs-app' } });
await ask('refresh with the access token', '/token', { form: { grant_type: 'refresh_token', client_id: 'repairs-app', refresh_token: first.access_token } });
await ask('refresh, cut short', '/token', { form: { grant_type: 'refresh_token', client_id: 'repairs-app', refresh_token: first.refresh_token.slice(0, -4) } });
await ask('refresh by another client', '/token', { form: { grant_type: 'refresh_token', client_id: 'no-passwords', refresh_token: first.refresh_token } });
await ask('logout', '/logout', { form: { client_id: 'repairs-app', refresh_token: first.refresh_token } });
await ask('refresh after logout', '/token', { form: { grant_type: 'refresh_token', client_id: 'repairs-app', refresh_token: first.refresh_token } });
await ask('logout again', '/logout', { form: { client_id: 'repairs-app', refresh_token: first.refresh_token } });
await ask('logout, not a token', '/logout', { form: { client_id: 'repairs-app', refresh_token: 'nope' } });
const open = await ask('a second session, with openid', '/token', { form: pass('marta', 'test-marta-1', { scope: 'openid' }) });
await ask('its logout', '/logout', { form: { client_id: 'repairs-app', refresh_token: open.refresh_token } });
await ask('userinfo after logout', '/userinfo', { bearer: open.access_token });
const gone = await fetch(`${base}/realms/nope/protocol/openid-connect/certs`);
console.log(`-- unknown realm\n   ${gone.status} ${await gone.text()}`);
