// The page's side of a Sangre window built with --target web: the three functions the program may call.
// An empty name to `setting` asks how long the last answer is.
globalThis.sangrePage = function (memory) {
  const text = (at, size) => new TextDecoder().decode(new Uint8Array(memory().buffer, at >>> 0, size >>> 0))
  let held = new Uint8Array(0)
  return {
    // One request, waited for: the program's C# asks and goes on with the answer, as on the desktop.
    sangre_page_ask(method, methodSize, url, urlSize, headers, headersSize, body, bodySize) {
      held = new Uint8Array(0)
      try {
        const ask = new XMLHttpRequest()
        ask.open(text(method, methodSize), text(url, urlSize), false)
        const lines = text(headers, headersSize).split('\n')
        for (let i = 0; i + 1 < lines.length; i += 2) ask.setRequestHeader(lines[i], lines[i + 1])
        const sent = text(body, bodySize)
        if (sent && !lines.some((name, i) => i % 2 === 0 && name.toLowerCase() === 'content-type')) ask.setRequestHeader('Content-Type', 'application/json')
        ask.send(sent || null)
        held = new TextEncoder().encode(ask.responseText)
        return ask.status
      } catch {
        return 0
      }
    },
    sangre_page_setting(name, size) {
      if (!(size >>> 0)) return held.length
      const key = text(name, size)
      const value = globalThis.sangreSettings?.[key] ?? new URLSearchParams(location.search).get(key)
      if (value == null) return -1
      held = new TextEncoder().encode(String(value))
      return held.length
    },
    // Throws where the browser has no source of random numbers: the program stops rather than make a weak secret.
    sangre_page_random(out, size) {
      crypto.getRandomValues(new Uint8Array(memory().buffer, out >>> 0, size >>> 0))
      return size >>> 0
    },
    sangre_page_take(out, size) {
      const count = Math.min(held.length, size >>> 0)
      new Uint8Array(memory().buffer, out >>> 0, count).set(held.subarray(0, count))
      return count
    },
  }
}

// Blood keeps a real text field over each drawn one, with its name but nothing to read in it while it is empty:
// the name is shown there, as the desktop window shows it.
if (typeof document !== 'undefined') {
  const name = () => { for (const field of document.querySelectorAll('#access input:not([placeholder])')) field.placeholder = field.getAttribute('aria-label') ?? '' }
  new MutationObserver(name).observe(document.documentElement, { childList: true, subtree: true })
}
