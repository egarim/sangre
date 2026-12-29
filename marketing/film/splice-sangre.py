# Put the approved "Sangre" (take A) over every Sangre in the narration, so the accent is the same everywhere.
import json, wave, numpy as np, sys, pathlib
SR=24000
def rd(p):
    w=wave.open(str(p)); a=np.frombuffer(w.readframes(w.getnframes()),np.int16).astype(np.float32); return a
def wr(p,a):
    w=wave.open(str(p),'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(np.clip(a,-32768,32767).astype(np.int16).tobytes())
def env(a): f=SR//100; n=len(a)//f; return np.sqrt((a[:n*f].reshape(n,f)**2).mean(1))
def snap(a,t,lo,hi):  # move a boundary to the quietest 10 ms frame near t
    e=env(a); i0=max(0,int((t+lo)*100)); i1=min(len(e),int((t+hi)*100)); return (i0+int(np.argmin(e[i0:i1])))/100
A=rd('accent/a.wav'); e=env(A)
cut=(40+int(np.argmin(e[40:95])))/100            # the dip between "Sangre." and "Sangre Azul"
trim=lambda x: x[np.argmax(np.abs(x)>500):len(x)-np.argmax(np.abs(x[::-1])>500)]
WORD=trim(A[:int(cut*SR)]); PAIR=trim(A[int(cut*SR):])
print('cut',cut,'word',len(WORD)/SR,'pair',len(PAIR)/SR)
X=int(0.02*SR)
def put(a,s,e,clip):
    s,e=int(s*SR),int(e*SR); f=np.linspace(0,1,X)
    head=a[:s].copy(); tail=a[e:].copy(); c=clip.copy()
    c[:X]*=f; c[-X:]*=f[::-1]
    if len(head)>=X: head[-X:]*=f[::-1]
    if len(tail)>=X: tail[:X]*=f
    return np.concatenate([head,c,tail])
src=pathlib.Path(sys.argv[1]); dst=pathlib.Path(sys.argv[2]); dst.mkdir(exist_ok=True)
for name in sys.argv[3:]:
    a=rd(src/f'{name}.wav'); ws=[w for s in json.load(open(f'words/{name}.json'))['segments'] for w in s['words']]
    hits=[]
    for i,w in enumerate(ws):
        t=w['word'].lower()
        if 'sangr' in t:
            pair = i+1<len(ws) and 'azul' in ws[i+1]['word'].lower()
            hits.append((w['start'], ws[i+1]['end'] if pair else w['end'], PAIR if pair else WORD))
    for s,e,clip in sorted(hits,reverse=True):
        a=put(a,snap(a,s,-0.08,0.04),snap(a,e,-0.04,0.10),clip)
    wr(dst/f'{name}.wav',a); print(name,len(hits),'replaced')
