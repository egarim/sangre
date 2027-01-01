# Runs a terminal program in a terminal of its own, sends it keys, and prints the screen it drew, as text.
# For checks of `sangre build --target terminal`, where no person is looking.
#   python3 tools/terminal-frame.py <program> <keys> [columns rows]
# Keys are typed one at a time; \t is Tab, \r is Enter, \x7f is Backspace. Ctrl-C ends the program afterwards.
import fcntl, os, pty, re, select, signal, struct, sys, termios, time, unicodedata

prog = sys.argv[1]
keys = sys.argv[2].encode('latin1', 'backslashreplace').decode('unicode_escape')   # é stays é, \t becomes Tab
cols, rows = (int(sys.argv[3]), int(sys.argv[4])) if len(sys.argv) > 4 else (60, 16)

pid, fd = pty.fork()
if pid == 0:
    os.environ['TERM'] = 'xterm-256color'
    os.execv(prog, [prog])
# Whatever happens, the program is gone within a minute: a stuck one must not hold a test run.
def stop(*_):
    try: os.kill(pid, 9); os.waitpid(pid, 0)
    except OSError: pass
signal.signal(signal.SIGALRM, lambda *_: (stop(), sys.exit('terminal-frame: the program did not finish in a minute')))
signal.alarm(60)
fcntl.ioctl(fd, termios.TIOCSWINSZ, struct.pack('HHHH', rows, cols, 0, 0))

# A program asks its terminal what it can do and waits for the answers before it reads keys. These are the
# answers of a plain terminal: "not known" to each mode asked about, and a VT220 to "what are you?".
asked = re.compile(rb'\x1b\[\?(\d+)\$p|\x1b\[0?c')
def read(wait):
    out, end = b'', time.time() + wait
    while time.time() < end:
        if select.select([fd], [], [], 0.05)[0]:
            try: got = os.read(fd, 65536)
            except OSError: break
            for q in asked.finditer(got):
                os.write(fd, b'\x1b[?%s;0$y' % q.group(1) if q.group(1) else b'\x1b[?62;22c')
            out += got
    return out

try:
    data = read(float(os.environ.get('FRAME_WAIT', '1.0')))
    # An escape sequence (Page Down is ESC [ 6 ~, Shift-Tab ESC [ Z) goes in one piece, as a terminal sends it.
    for k in re.findall(r'\x1b\[200~.*?\x1b\[201~|\x1b\[[0-9;]*[A-Za-z~]|.', keys, re.S):
        os.write(fd, k.encode())
        data += read(float(os.environ.get('FRAME_KEY_WAIT', '0.4')))
    os.write(fd, b'\x03')
    read(0.5)
finally:
    stop()

# Enough of a terminal to place what was drawn: moves, erases, repeats. Colours and modes are skipped.
screen = [[' '] * cols for _ in range(rows)]
r = c = 0
top, bottom = 0, rows - 1
last = ' '
text = data.decode('utf-8', 'replace')
csi = re.compile(r'\x1b\[([0-?]*)([ -/]*)([@-~])')
other = re.compile(r'\x1b\][^\x07\x1b]*(?:\x07|\x1b\\)|\x1b[PX^_][^\x1b]*\x1b\\|\x1b[ -/]*[0-~]')
rev = False; lit = [[False] * cols for _ in range(rows)]   # FRAME_LIT=1 also prints what is drawn in reverse video
wrap = False    # a letter in the last column leaves the cursor there; the next letter goes to the next row
def put(ch):
    global r, c, last, wrap
    if wrap: r, c, wrap = r + 1, 0, False
    if 0 <= r < rows and 0 <= c < cols: screen[r][c] = ch; lit[r][c] = rev
    last = ch
    # A wide letter (＋, 你) fills two cells: the second holds nothing, so what is printed lines up in a terminal.
    if unicodedata.east_asian_width(ch) in 'WF' and c < cols - 1:
        c += 1
        if 0 <= r < rows: screen[r][c] = ''
    if c >= cols - 1: wrap = True
    else: c += 1
i = 0
while i < len(text):
    ch = text[i]
    if ch == '\x1b':
        m = csi.match(text, i)
        if m:
            p = [int(x) if x.isdigit() else 0 for x in m.group(1).split(';')] if not m.group(1).startswith(('?', '>', '<', '=')) else []
            n = (p[0] if p and p[0] else 1)
            if m.group(3) in 'HfABCDGd': wrap = False
            if m.group(3) == 'm' and not m.group(2):   # reverse video on and off; a colour's own numbers are skipped
                k = 0
                while k < max(len(p), 1):
                    v = p[k] if p else 0
                    if v in (38, 48): k += 4 if k + 1 < len(p) and p[k + 1] == 2 else 2
                    elif v == 7: rev = True
                    elif v in (0, 27): rev = False
                    k += 1
            f = m.group(3) if not m.group(2) and not m.group(1).startswith(('?', '>', '<', '=')) else '?'   # '?': a setting, not a move
            if f in 'Hf': r, c = (p[0] or 1) - 1 if p else 0, (p[1] or 1) - 1 if len(p) > 1 else 0
            elif f == 'A': r -= n
            elif f == 'B': r += n
            elif f == 'C': c = min(cols - 1, c + n)
            elif f == 'D': c = max(0, c - n)
            elif f == 'G': c = n - 1
            elif f == 'd': r = n - 1
            elif f == 'X':
                for x in range(c, min(cols, c + n)): screen[r][x] = ' '
            elif f == 'K':
                for x in (range(c, cols) if not p or p[0] == 0 else range(0, cols)): screen[r][x] = ' '
            elif f == 'J' and p and p[0] == 2: screen = [[' '] * cols for _ in range(rows)]
            elif f == 'r':                          # the rows that scroll; the cursor goes home
                top, bottom = (p[0] or 1) - 1 if p else 0, (p[1] or rows) - 1 if len(p) > 1 else rows - 1
                r = c = 0
            elif f in 'LT':                         # lines pushed down: from the cursor's row, or the whole scrolling part
                for _ in range(n): screen.insert(r if f == 'L' else top, [' '] * cols); screen.pop(bottom + 1)
            elif f in 'MS':                         # lines pulled up
                for _ in range(n): screen.pop(r if f == 'M' else top); screen.insert(bottom, [' '] * cols)
            elif f == '@':
                for _ in range(n): screen[r].insert(c, ' '); screen[r].pop()
            elif f == 'P':
                for _ in range(n): screen[r].pop(c); screen[r].append(' ')
            elif f == 'b':
                for _ in range(n): put(last)
            i = m.end()
            continue
        m = other.match(text, i)
        i = m.end() if m else i + 1
        continue
    if ch == '\r': c, wrap = 0, False
    elif ch == '\n': r, wrap = r + 1, False
    elif ch == '\b': c, wrap = max(0, c - 1), False
    elif ch >= ' ': put(ch)
    i += 1
if os.environ.get('FRAME_KINDS'): print(sorted(set(m.group(2) + m.group(3) for m in csi.finditer(text))), sorted(set(m.group(0)[:3] for m in other.finditer(csi.sub('', text)))), sorted(set(ch for ch in text if ch < ' ')))
print('\n'.join(''.join(row).rstrip() for row in screen))
if os.environ.get('FRAME_LIT'):
    for y in range(rows):
        run = ''.join(screen[y][x] if lit[y][x] else '\0' for x in range(cols))
        for part in run.split('\0'):
            if part.strip(): print(f'lit {y + 1}: {part.strip()}')

