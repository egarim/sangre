// usage: bun sample/singular/sdk.mjs <path to singular-js> <base url> <service key>
// Singular Framework's own TypeScript client, unchanged, talking to the Sangre program. Bun runs the SDK's source as it is.
const [sdk, url, key] = process.argv.slice(2);
const { createSingularClient } = await import(`${sdk}/src/client.ts`);
const client = createSingularClient({ url, appId: 'repairs', auth: { scheme: 'Service', getToken: async () => key } });
const jobs = client.from('jobs');
const time = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z$/;
const doc = (d) => d && `${d.key} r${d.revision} ${JSON.stringify(d.payload)} times=${time.test(d.createdAtUtc) && time.test(d.updatedAtUtc)}`;
const page = (p) => `total=${p.total} limit=${p.limit} offset=${p.offset} [${p.items.map((d) => d.key).join(' ')}]`;
const refused = async (work) => { try { await work(); return 'accepted'; } catch (e) { return `${e.status} ${e.message} current=${e.currentRevision}`; } };
const say = async (label, value) => console.log(label.padEnd(28), await value);

const who = await client.whoami();
await say('whoami', `${who.app} ${who.tenant} ${who.subject}`);
await say('upsert job-1', jobs.upsert('job-1', { title: 'Bicycle: new brakes', client: 'marta', status: 'received', total: 120 }).then(doc));
await say('upsert job-2', jobs.upsert('job-2', { title: 'Scooter: flat tyre', client: 'omar', status: 'ready', total: 35.5 }).then(doc));
await say('upsert job-3', jobs.upsert('job-3', { title: 'Bicycle: chain', client: 'marta', status: 'received', total: 40, address: { city: 'Nairobi' } }).then(doc));
const made = await jobs.create({ title: 'Made without a key', client: 'ana', status: 'received', total: 5 });
await say('create, key from the SDK', `r${made.revision} key is ${made.key.length} characters`);
await say('get job-1', jobs.get('job-1').then(doc));
await say('get job-9', jobs.get('job-9').then(String));
await say('new only, taken', refused(() => jobs.upsert('job-1', { title: 'again' }, { expectedRevision: 0 })));
await say('stale revision', refused(() => jobs.upsert('job-1', { title: 'late' }, { expectedRevision: 7 })));
await say('right revision', jobs.upsert('job-1', { title: 'Bicycle: new brakes', client: 'marta', status: 'ready', total: 120 }, { expectedRevision: 1 }).then(doc));
await say('unknown collection', refused(() => client.from('invoices').select()));
await say('all, by title', jobs.select().order('title').then(page));
await say('eq + order desc', jobs.select().eq('status', 'ready').order('total', 'desc').then(page));
await say('eq number', jobs.select().eq('total', 40).then(page));
await say('gt + lte, no count', jobs.select().gt('total', 36).lte('total', 120).withoutCount().order('total').then(page));
await say('in', jobs.select().in('client', ['omar', 'ana']).order('title').then(page));
await say('nested field', jobs.select().eq('address.city', 'Nairobi').then(page));
await say('like + neq', jobs.select().like('title', 'Bicycle%').neq('status', 'ready').then(page));
await say('limit + offset', jobs.select().order('title').limit(1).offset(1).then(page));
await say('delete stale', refused(() => jobs.delete('job-2', { expectedRevision: 9 })));
await say('delete job-2', jobs.delete('job-2').then(String));
await say('delete job-2 again', jobs.delete('job-2').then(String));
await say('delete the made one', jobs.delete(made.key, { expectedRevision: 1 }).then(String));
await say('all at the end', jobs.select().order('title').then(page));

// A person: signs in at the program's own realm, as an app does at Keycloak, and the SDK carries that token (Bearer).
const realm = `${url}/realms/repairs/protocol/openid-connect`;
const signIn = async (password) => (await fetch(`${realm}/token`, { method: 'POST', body: new URLSearchParams({ grant_type: 'password', client_id: 'repairs-app', username: 'marta', password }) })).json();
const tokens = await signIn('test-marta-1');
const marta = createSingularClient({ url, appId: 'repairs', auth: { getToken: async () => tokens.access_token } });
const me = await marta.whoami();
await say('marta, whoami', `${me.app} ${me.email} "${me.displayName}" subject is ${me.subject.length} characters`);
await say('marta reads', marta.from('jobs').select().order('title').then(page));
await say('marta writes', marta.from('jobs').upsert('job-5', { title: 'By Marta', status: 'received', total: 1 }).then(doc));
await say('a wrong password', signIn('nope').then((t) => `${t.error}: ${t.error_description}`));
await say('a made-up token', refused(() => createSingularClient({ url, appId: 'repairs', auth: { getToken: async () => tokens.access_token.slice(0, -3) + 'AAA' } }).whoami()));
await fetch(`${realm}/logout`, { method: 'POST', body: new URLSearchParams({ client_id: 'repairs-app', refresh_token: tokens.refresh_token }) });
await say('marta, after signing out', refused(() => marta.whoami()));
