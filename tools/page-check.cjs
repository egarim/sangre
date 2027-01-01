// Without a browser: the fetch sample built with --target web, started with the page's functions (sangre/page.js)
// and a stand-in for the browser's request. Checks that the program read the setting, asked the server through
// the page, and started. Run: node tools/page-check.cjs out/fetch/web
const fs = require('fs'), path = require('path')
const site = process.argv[2]
const asked = []
globalThis.XMLHttpRequest = class {
  open(method, url, wait) { this.call = { method, url, wait, headers: {} } }
  setRequestHeader(name, value) { this.call.headers[name] = value }
  send(body) {
    asked.push({ ...this.call, body })
    this.status = 200
    this.responseText = JSON.stringify([{ tag_name: 'v9.9.9', published_at: '2027-01-01T00:00:00Z' }, { tag_name: 'añejo', published_at: '2026-12-31T00:00:00Z' }])
  }
}
globalThis.sangreSettings = { FETCH_LOAD: '1' }
globalThis.location = { search: '?FROM_ADDRESS=yes' }
new Function(fs.readFileSync(path.join(site, 'page.js'), 'utf8'))()
const program = new WebAssembly.Module(fs.readFileSync(path.join(site, 'surface.wasm')))
let e
const env = globalThis.sangrePage(() => e.memory)
for (const i of WebAssembly.Module.imports(program)) {
  if (i.module !== 'env' || !/^(sangre_page_|blood_ui_)/.test(i.name)) throw Error('unexpected import ' + i.name)
  env[i.name] ??= () => { throw Error(i.name + ' was called') }
}
e = new WebAssembly.Instance(program, { env }).exports
e.__wasm_call_ctors?.()
const handle = e.open_surface(460, 520, 0)
if (!handle) throw Error('the window did not start')
if (asked.length !== 1 || asked[0].method !== 'GET' || !asked[0].url.startsWith('https://api.github.com/') || asked[0].wait !== false) throw Error('asked: ' + JSON.stringify(asked))
// A setting that is not there, an answer longer than the room given, and text that is not ASCII.
const room = e.blood_alloc(8, 16) >>> 0
const put = text => { const b = new TextEncoder().encode(text), at = e.blood_alloc(b.length || 1, 16) >>> 0; new Uint8Array(e.memory.buffer, at, b.length).set(b); return [at, b.length] }
if (env.sangre_page_setting(...put('NOT_SET')) !== -1) throw Error('a setting that is not there was found')
if (env.sangre_page_setting(...put('FROM_ADDRESS')) !== 3) throw Error('a setting in the address was not found')
globalThis.sangreSettings.LONG = 'añejo y más'
const size = env.sangre_page_setting(...put('LONG'))
if (size !== 13 || env.sangre_page_take(room, 8) !== 8) throw Error('take wrote past its room: ' + size)
const dice = e.blood_alloc(32, 16) >>> 0
if (env.sangre_page_random(dice, 32) !== 32 || new Uint8Array(e.memory.buffer, dice, 32).every(b => b === 0)) throw Error('no random bytes')
console.log(`page: the window started, asked ${asked[0].method} ${asked[0].url.split('?')[0]} once and waited for it`)
