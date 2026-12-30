"""Synthesizes every CoralRush sound from scratch.
Usage: python3 make_audio.py <Audio folder> [--sfx | --music name]. Music needs Blender on the PATH, whose audio module writes the OGG files."""
import sys,wave,os,subprocess,tempfile,shutil,numpy as np
R=44100; O=sys.argv[1]; rng=np.random.default_rng(7)
t=lambda d:np.arange(int(R*d))/R
def env(n,a=.005,k=6.): x=np.arange(n)/R; return np.minimum(1,x/a)*np.exp(-k*x)*np.minimum(1,(n/R-x)/.01)
def lp(x,fc):
    f=np.fft.rfftfreq(len(x),1/R); return np.fft.irfft(np.fft.rfft(x)/np.sqrt(1+(f/fc)**4),len(x))
def bp(x,a,b): return lp(x,b)-lp(x,a)
def sweep(d,f0,f1,k=1.): x=t(d); f=f0*(f1/f0)**((x/d)**k); return np.sin(2*np.pi*np.cumsum(f)/R)
noise=lambda d:rng.standard_normal(int(R*d))
def bubble(f): return sweep(.11,f,f*2.1,1.6)*env(int(R*.11),.004,24)
def tone(d,f,h=(1,.3,.1),k=6,a=.004): x=t(d); return sum(g*np.sin(2*np.pi*f*(i+1)*x)*np.exp(-i*4*x) for i,g in enumerate(h))*env(len(x),a,k)
def seq(ns,step,**k):
    L=int(R*(step*(len(ns)-1)+k.get('d',.4)))+1; o=np.zeros(L)
    for i,f in enumerate(ns): y=tone(k.get('d',.4),f,k.get('h',(1,.35,.15)),k.get('k',7)); s=int(i*step*R); o[s:s+len(y)]+=y[:L-s]
    return o
def save(p,x,peak=.8,st=False):
    x=x/np.abs(x).max()*peak; x=(x*32767).astype('<i2')
    with wave.open(os.path.join(O,p),'wb') as w: w.setnchannels(2 if st else 1); w.setsampwidth(2); w.setframerate(R); w.writeframes(x.tobytes())
S={}
for i in range(3): n=noise(.09); S[f'Footstep{i+1}']=bp(n,250,1500+300*i)*env(len(n),.002,55)+.8*sweep(.09,150-12*i,60)*env(len(n),.002,40)
S['Jump']=sweep(.24,280,760,.6)*env(int(R*.24),.01,9)+.25*bp(noise(.24),900,5000)*env(int(R*.24),.02,14)
S['Land']=sweep(.2,170,48)*env(int(R*.2),.002,18)+.35*bp(noise(.2),200,2500)*env(int(R*.2),.002,30)
n=noise(.5); S['Slide']=bp(n,700,4200)*env(len(n),.03,6)
n=noise(.14); S['LaneChange']=bp(n,900,5200)*np.sin(np.pi*np.linspace(0,1,len(n)))**2
S['Coin']=np.concatenate([tone(.055,1318.5,k=8),tone(.3,1975.5,(1,.3,.2),11)])
S['Combo']=seq([1046.5,1318.5,1568,2093],.055,d=.35,k=9); S['PowerUp']=seq([523.25,659.25,784,1046.5,1318.5],.06,d=.6,k=5)+0
S['BoardOn']=sweep(.6,130,620,.7)*env(int(R*.6),.03,3.5)+.35*bp(noise(.6),1200,7000)*env(int(R*.6),.1,5)
x=noise(.7); S['BoardBreak']=bp(x,400,6500)*env(len(x),.001,9)+sum(.5*np.pad(tone(.35,f,(1,.6,.4),16),(int(R*.03*i),0))[:len(x)].copy() if False else np.pad(tone(.35,f,(1,.6,.4),16),(int(R*.03*i),len(x)-int(R*.35)-int(R*.03*i)))*.5 for i,f in enumerate((1730,2310,1290,2890)))
S['Stumble']=sweep(.3,220,80)*env(int(R*.3),.002,12)+.5*bp(noise(.3),300,2200)*env(int(R*.3),.002,20)
S['Crash']=sweep(.8,130,32)*env(int(R*.8),.002,5)+.8*bp(noise(.8),120,3800)*env(int(R*.8),.001,8)+.25*tone(.8,415,(1,.8,.7,.5),9)
S['Click']=tone(.07,880,(1,.2),45,.001); S['Purchase']=seq([784,988,1175,1568],.07,d=.5,k=6); S['Denied']=seq([220,185],.11,d=.18,h=(1,.6,.4,.3),k=10); S['Reward']=seq([659.25,784,1046.5,1318.5,1568,2093],.075,d=.7,k=4.5)
S['Gem']=seq([1568,2093,2637,3136],.05,d=.55,h=(1,.45,.3,.2),k=6)
S['Shield']=sweep(.7,240,900,.5)*env(int(R*.7),.05,4)+.5*seq([659.25,987.8],.12,d=.58,k=5)[:int(R*.7)]
x=noise(.6); S['ShieldBreak']=bp(x,1500,9000)*env(len(x),.001,11)+sweep(.6,900,160)*env(len(x),.002,7)*.6
S['Boost']=sweep(.9,90,740,.6)*env(int(R*.9),.04,2.6)+.6*bp(noise(.9),500,6000)*env(int(R*.9),.08,3)
S['LevelUp']=seq([523.25,659.25,784,1046.5,784,1046.5,1318.5,1568],.085,d=.9,h=(1,.4,.25,.12),k=4)
# ---------------- ocean currents, shark, worlds and rewards ----------------
def pad(x,n): return np.pad(x,(0,max(0,n-len(x))))[:n]
def mix(d,*p):
    o=np.zeros(int(R*d))
    for at,x in p: i=int(at*R); x=x[:len(o)-i]; o[i:i+len(x)]+=x
    return o
swell=lambda d,a,b:bp(noise(d),a,b)*np.sin(np.pi*np.linspace(0,1,int(R*d))**.6)**1.5
S['Current']=mix(1.5,(0,.9*swell(1.5,250,3500)),(0,sweep(1.2,110,520,.8)*env(int(R*1.2),.2,2.2)*.8),(.15,seq([523.25,659.25,784,1046.5,1318.5,1568],.09,d=.7,k=4)*.55))
S['Ring']=mix(.6,(0,tone(.6,1046.5,(1,.15,.3,.05,.12),7)),(.045,tone(.5,1568,(1,.2,.2),8)*.7))
S['Bounce']=mix(.55,(0,sweep(.45,170,880,.45)*env(int(R*.45),.004,6)),(0,.5*sweep(.3,90,240)*env(int(R*.3),.003,9)),(.08,.25*seq([1318.5,1760],.07,d=.3)))
S['Crystal']=mix(1.1,*[(i*.012,tone(1.05,f,(1,.05,.35,.02,.18),k)*g) for i,(f,k,g) in enumerate(((1174.7,3.2,1),(1760,4,.5),(2793.8,6,.3),(3520,8,.2)))])
S['Resonance']=mix(2.0,*[(i*.07,tone(1.7,f,(1,.1,.35,.08,.2),2.4)) for i,f in enumerate((587.3,880,1174.7,1480,1760,2349))],(.05,.5*sweep(1.2,60,40)*env(int(R*1.2),.01,3)),(.1,.3*swell(1.4,3000,11000)))
S['Lantern']=mix(1.0,(0,.35*swell(.5,900,6000)),(.05,seq([440,554.4,659.3,880],.06,d=.8,h=(1,.2,.05),k=4)))
S['Pearl']=mix(1.2,(0,bubble(700)*.4),(.05,seq([784,1174.7,1568,2349.3],.08,d=.95,h=(1,.25,.3,.05,.1),k=3.6)))
S['CloseCall']=mix(.32,(0,bp(noise(.3),1500,9000)*np.sin(np.pi*np.linspace(0,1,int(R*.3)))**4),(.1,tone(.2,1568,(1,.3),16)*.6))
S['Flow']=mix(1.7,(0,.6*sweep(1.,80,900,.6)*env(int(R*1.),.05,2)),(0,.5*swell(1.1,700,9000)),(.35,seq([523.25,784,1046.5,1318.5,1568,2093],.07,d=1.0,h=(1,.5,.35,.2),k=3)),(.35,.7*sweep(.6,150,42,.5)*env(int(R*.6),.002,6)))
S['Warning']=mix(.7,*[(i*.17,sum(np.sin(2*np.pi*f*t(.14))/(j+1) for j,f in enumerate((349.2,698.5,1047.6)))*env(int(R*.14),.004,9)) for i in range(2)],(0,.6*sweep(.7,70,52)*env(int(R*.7),.02,4)))
S['SharkBite']=mix(.7,(0,1.0*sweep(.5,190,38,.5)*env(int(R*.5),.002,7)),(0,bp(noise(.2),500,5200)*env(int(R*.2),.001,26)),(.07,.7*bp(noise(.3),200,2500)*env(int(R*.3),.002,14)))
S['Escape']=mix(1.6,(0,seq([523.25,659.25,784],.1,d=.5,h=(1,.5,.3,.2),k=6)),(.32,sum(tone(1.2,f,(1,.4,.3,.15),2.6) for f in(523.25,784,1046.5,1318.5))*.45),(.3,.25*swell(1.2,2500,10000)))
S['Pillar']=mix(.8,(0,sweep(.7,95,30,.6)*env(int(R*.7),.002,5.5)),(0,.7*bp(noise(.5),90,1400)*env(int(R*.5),.002,9)),*[(.05+.06*i,.25*bp(noise(.1),700,3000)*env(int(R*.1),.002,35)) for i in range(5)])
only=sys.argv[3] if '--music' in sys.argv else None
if only is None:
    for k,v in S.items(): save(f'Sfx/{k}.wav',v)

# ---------------- music: arranged pieces that loop without a seam ----------------
hz=lambda m:440*2**((m-69)/12)
def reverb(x,wet,d=1.7):
    n=int(R*d); r=np.random.default_rng(3); o=[]
    for c in(0,1): ir=lp(r.standard_normal(n),5200)*np.exp(-4.2*np.arange(n)/n*1.4)*np.minimum(1,np.arange(n)/600); ir/=np.sqrt((ir**2).sum()); L=x.shape[0]; o.append(np.fft.irfft(np.fft.rfft(x[:,c],L)*np.fft.rfft(np.pad(ir,(0,max(0,L-n)))[:L],L),L))
    return x+wet*np.stack(o,1)
def song(name,bpm,key,scale,form,style,seed):
    """form: (chords as scale steps, layers, energy) per 4-bar phrase. Layers: p pad, b bass, k drums, h hats, a arpeggio, m melody, o octave, c bells, r riser."""
    b=60/bpm; bars=len(form)*4; N=int(R*b*4*bars); L=np.zeros(N); Q=np.zeros(N); g=np.random.default_rng(seed)
    def add(y,at,v,pan=0.): i=(int(at*R)+np.arange(len(y)))%N; L[i]+=y*v*(1-max(0,pan)); Q[i]+=y*v*(1+min(0,pan))
    deg=lambda d,o=0:key+scale[d%7]+12*(d//7+o)
    saw=lambda f,d,h:sum(np.sin(2*np.pi*f*i*t(d)+i*i)/i for i in range(1,h))
    kick=sweep(.3,165,43,.4)*env(int(R*.3),.001,12); n=noise(.22); snare=bp(n,1100,8000)*env(len(n),.001,18)+.5*tone(.22,196,(1,.3),20); n=noise(.05); hat=(n-lp(n,7500))*env(len(n),.001,75); n=noise(.2); shake=(n-lp(n,5200))*env(len(n),.03,22); crash=bp(noise(1.8),3000,12000)*env(int(R*1.8),.002,2.6)
    swing=style.get('swing',0); beat=style.get('kick',(0,4,8,12)); lead=style['lead']; arp=style.get('arp',(0,1,2,3,2,1,2,3)); cache={}
    def pluck(m,d,h,k): 
        key_=(m,d,h,k)
        if key_ not in cache: cache[key_]=tone(d,hz(m),h,k)
        return cache[key_]
    # A phrase that answers itself: motif, motif, variation, ending on a chord tone.
    def phrase():
        rh=g.choice(len(RH)); line=[]; cur=int(g.integers(7,10))
        for s_ in RH[rh]: line.append((s_,cur)); cur=int(np.clip(cur+g.choice([-2,-1,-1,1,1,2,3]),5,13))
        return line
    RH=[(0,3,6,8,12),(0,2,4,8,10,14),(0,4,6,10,12),(0,3,6,10,11,12),(0,6,8,11,14)]; A=phrase(); B=phrase()
    for f,(ch,lay,en) in enumerate(form):
        for k in range(4):
            bar=f*4+k; T0=bar*4*b; root=ch[k%len(ch)]; tr=[root,root+2,root+4]
            if 'p' in lay:
                for j,q in enumerate((tr[0],tr[1],tr[2],tr[0]+7)):
                    d=4*b+.25; y=lp(sum(saw(hz(deg(q,1))*x,d,6) for x in(1,1.005,.995)),style.get('dark',1300)*(.6+.6*en)); y*=np.minimum(1,t(d)/.18)*np.minimum(1,(d-t(d))/.3); add(y,T0,.028,(-.6,.6,-.3,.3)[j])
            if 'b' in lay:
                for s_ in style.get('bass',(0,3,6,8,11,14)): d=b*.62; m=deg(root,-1)+(12 if s_ in(6,14) and en>.6 else 0); y=lp(saw(hz(m),d,8),260+520*en)*env(int(R*d),.005,3.6); add(y+.5*np.sin(2*np.pi*hz(m)*t(d)[:len(y)])*env(len(y),.005,3.6),T0+s_*b/4,.21)
            if 'k' in lay:
                for s_ in beat: add(kick,T0+s_*b/4,.5*(.7+.3*en))
                for s_ in(4,12): add(snare,T0+s_*b/4,.2*(.6+.5*en))
                if k==3 and en>.5: [add(snare,T0+(12+i)*b/4,.07+.04*i) for i in range(4)]
                if k==0 and en>.7: add(crash,T0,.07)
            if 'h' in lay:
                for s_ in range(16): add(hat if s_%4!=2 else shake,T0+(s_+(swing if s_%2 else 0))*b/4,(.035,.02,.06,.025)[s_%4]*(.6+.6*en),.25 if s_%2 else -.15)
            if 'a' in lay:
                for s_ in range(16): q=arp[s_%len(arp)]; add(pluck(deg((tr+[root+7])[q],2),.32,(1,.35,.2,.08),11),T0+(s_+(swing if s_%2 else 0))*b/4,.05*(.6+.5*en),(-.55,.55)[s_%2])
            if 'm' in lay:
                src=(A,A,B,A)[k]; cut=len(src)-(1 if k==3 else 0)
                for i,(s_,q) in enumerate(src[:cut]):
                    if k==2: q+=1
                    if i==0 or i==cut-1: q=min((c+7*o for c in tr for o in range(-1,3)),key=lambda c:abs(c-q)) # chord tone on strong notes
                    y=pluck(deg(q,1),.62,lead,style.get('decay',5)); add(y,T0+(s_)*b/4,.15,.12); add(y,T0+(s_+3)*b/4,.035,-.7); 
                    if 'o' in lay: add(pluck(deg(q,2),.5,(1,.2,.1),7),T0+s_*b/4,.045,-.3)
            if 'c' in lay:
                for s_,q in((0,2),(6,0),(10,1)): add(pluck(deg(tr[q],3),1.3,(1,.04,.3,.02,.15),2.8),T0+s_*b/4,.05,(-.5,.5,0)[q])
            if 'r' in lay and k==3: d=4*b; x=t(d)/d; add((lambda z:z-lp(z,1800))(noise(d))[:len(x)]*x**3,T0,.09)
    for _ in range(style.get('bub',3)*bars//2): add(bubble(g.uniform(260,900)),g.uniform(0,N/R),g.uniform(.015,.045),g.uniform(-.8,.8))
    x=reverb(np.stack([L,Q],1),style.get('wet',.10)); x=np.tanh(x/np.sqrt((x**2).mean())*.17*1.5); tmp=tempfile.mkdtemp(); w=os.path.join(tmp,name+'.wav'); global O; keep,O=O,tmp; save(name+'.wav',x,.86,True); O=keep
    blender=shutil.which('blender') or '/Applications/Blender.app/Contents/MacOS/Blender'
    subprocess.run([blender,'-b','--factory-startup','--python-expr',f"import aud; aud.Sound({w!r}).write({os.path.join(os.path.abspath(O),'Music',name+'.ogg')!r},rate=44100,channels=2,format=aud.FORMAT_S16,container=aud.CONTAINER_OGG,codec=aud.CODEC_VORBIS,bitrate=144000)"],check=True,stdout=subprocess.DEVNULL); shutil.rmtree(tmp); print(name,round(N/R,1),'s')
maj=[0,2,4,5,7,9,11]; mino=[0,2,3,5,7,8,10]; lyd=[0,2,4,6,7,9,11]; dor=[0,2,3,5,7,9,10]; phr=[0,1,3,5,7,8,10]
V=(0,4,5,3); C=(3,4,5,5); D=(5,3,0,4); E=(3,0,4,5)
SONGS={
'Menu':(92,48,lyd,[(V,'pc',.3),(V,'pcbh',.4),(D,'pbhm',.45),(E,'pbhkma',.5),(V,'pcbh',.4),(D,'pbhkma',.55)],dict(lead=(1,.08,.35,.03,.1),kick=(0,10),bass=(0,6,10),decay=3.2,wet=.2,dark=1000,bub=5),5),
'Reef':(126,48,maj,[(V,'pbha',.45),(V,'pbkhm',.7),(V,'pbkhma',.8),(C,'pbkhao',.85),(E,'pbkhmaor',.95),(D,'pcm',.35),(D,'pcbhar',.5),(V,'pbkhma',.85),(E,'pbkhmaoc',1),(C,'pbkhar',.8)],dict(lead=(1,.12,.32,.05),kick=(0,6,8,14),wet=.1,dark=1700),21),
'City':(116,45,dor,[(V,'pbhc',.4),((0,3,6,4),'pbkhm',.65),((0,3,6,4),'pbkhma',.75),((5,6,0,0),'pbkhoma',.85),((3,4,0,6),'pbkhmar',.9),((0,6,5,4),'pcm',.3),((0,6,5,4),'pbhamr',.5),((0,3,6,4),'pbkhmao',.95),((5,6,0,0),'pbkhmac',1)],dict(lead=(1,.5,.2,.2),kick=(0,4,8,12),swing=.28,bass=(0,3,4,8,11,12),wet=.12,dark=1400),34),
'Cave':(122,41,lyd,[(V,'pc',.35),((0,1,0,4),'pbhca',.5),((0,1,0,4),'pbkhcm',.7),((5,1,4,0),'pbkham',.8),((5,1,4,0),'pbkhamor',.9),((3,4,5,1),'pcm',.3),((0,1,0,4),'pbhcar',.55),((5,1,4,0),'pbkhamc',.95),((3,1,4,0),'pbkhamoc',1)],dict(lead=(1,.05,.5,.35),kick=(0,7,8),arp=(0,2,1,3,2,3,1,2),wet=.24,dark=2100,decay=4),47),
'Abyss':(132,38,phr,[((0,0,1,0),'pb',.45),((0,1,0,6),'pbkh',.7),((0,1,5,6),'pbkhm',.8),((0,1,5,6),'pbkhma',.9),((5,6,0,1),'pbkhmaor',1),((0,0,5,1),'pc',.3),((0,0,5,1),'pbhcr',.5),((0,1,5,6),'pbkhmao',1),((5,6,0,1),'pbkhma',1),((3,1,0,0),'pbkhar',.85)],dict(lead=(1,.6,.45,.3),kick=(0,3,8,11),bass=(0,2,3,6,8,10,11,14),arp=(0,0,2,1,0,3,2,1),wet=.14,dark=900),58)}
if '--sfx' not in sys.argv:
    for k,a in SONGS.items():
        if only in(None,k): song(k,*a)
