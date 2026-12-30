// The same 200 frames as Check.cs, from maze3d.wasm.
const m = new WebAssembly.Instance(new WebAssembly.Module(require("fs").readFileSync(process.argv[2])), {}).exports;
const n = 640 * 480 + 4, at = m.memory.grow(Math.ceil(n * 4 / 65536)) * 65536, screen = new Int32Array(m.memory.buffer, at, n);
const keys = [2, 2, 6, 2, 4, 4, 2, 3, 1, 2, 2, 8, 6, 2, 2, 2, 5, 2, 2, 2];
let sum = 0n, won = 0;
for (let f = 0; f < 200; f++) {
  won += m.Render(at, n, 16 + f % 7, keys[Math.floor(f / 10)]);
  if (f % 20 == 19) for (const p of screen) sum = (sum * 31n + BigInt(p >>> 0)) % 1000000007n;
}
console.log(`${sum} ${won} ${screen[n - 4]} ${screen[n - 3]} ${screen[n - 2]} ${screen[n - 1]}`);
