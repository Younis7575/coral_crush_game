"""Synthesizes every CoralRush sound from scratch. Usage: python3 make_audio.py <Audio folder>"""
import sys,wave,os,numpy as np
R=44100; O=sys.argv[1]; rng=np.random.default_rng(7)
t=lambda d:np.arange(int(R*d))/R
def env(n,a=.005,k=6.): x=np.arange(n)/R; return np.minimum(1,x/a)*np.exp(-k*x)*np.minimum(1,(n/R-x)/.01)
def lp(x,fc):
    f=np.fft.rfftfreq(len(x),1/R); return np.fft.irfft(np.fft.rfft(x)/np.sqrt(1+(f/fc)**4),len(x))
def bp(x,a,b): return lp(x,b)-lp(x,a)
def sweep(d,f0,f1,k=1.): x=t(d); f=f0*(f1/f0)**((x/d)**k); return np.sin(2*np.pi*np.cumsum(f)/R)
noise=lambda d:rng.standard_normal(int(R*d))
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
for k,v in S.items(): save(f'Sfx/{k}.wav',v)

def bubble(f): return sweep(.11,f,f*2.1,1.6)*env(int(R*.11),.004,24)
def music(path,bpm,prog,bars,run,seed=0,lead=(1,.12,.32,.05),drums=1.,pad=.05,arp=1.,bub=6,dark=1500,scale=None):
    b=60/bpm; N=int(R*b*4*bars); L=np.zeros(N); Rr=np.zeros(N)
    def add(y,at,g,pan=0.):  # wraps the tail so the loop is seamless
        i=(int(at*R)+np.arange(len(y)))%N; np.add.at(L,i,y*g*(1-max(0,pan))); np.add.at(Rr,i,y*g*(1+min(0,pan)))
    hz=lambda m:440*2**((m-69)/12); penta=scale or [0,2,4,7,9,12,14,16]
    saw=lambda f,d,h=9:sum(np.sin(2*np.pi*f*i*t(d)+i)/i for i in range(1,h))
    kick=sweep(.28,150,42,.45)*env(int(R*.28),.001,13); s=noise(.2); snare=bp(s,900,7500)*env(len(s),.001,20)+.5*tone(.2,190,(1,),22); hs=noise(.05); hat=(hs-lp(hs,7500))*env(len(hs),.001,75)
    mel=np.random.default_rng(seed or (11 if run else 5)); motif=[mel.choice(len(penta)) if mel.random()<.68 else -1 for _ in range(16)]
    for bar in range(bars):
        root,q=prog[bar%len(prog)]; T0=bar*4*b; ch=[root,root+(3 if q else 4),root+7,root+12]
        for j,m in enumerate(ch):
            d=4*b; y=lp(saw(hz(m+12),d,7)+saw(hz(m+12)*1.006,d,7),dark if run else 1000); y*=np.minimum(1,t(d)/.25)*np.minimum(1,(d-t(d))/.3); add(y,T0,pad,(-.5,.5,-.25,.25)[j])
        for e in range(8):
            if run or e in(0,3,6): d=b*(.42 if run else .7); y=lp(saw(hz(root-12+(12 if run and e%4==3 else 0)),d),520)*env(int(R*d),.005,4); add(y[:int(R*d)],T0+e*b/2,.26)
        for e in range(16):
            if (bar//4)%2 or not run: 
                n=motif[(e+bar%2*5)%16]
                if n>=0 and (run or e%2==0): add(tone(.45,hz(72+penta[n]),lead,7),T0+e*b/4,.12,.35 if e%4<2 else -.35)
            elif run: add(tone(.2,hz(ch[e%4]+24),(1,.4,.2),14),T0+e*b/4,.075*arp,(-.4,.4)[e%2])
        for q4 in range(4):
            if run or q4%2==0: add(kick,T0+q4*b,.55*drums if run else .3)
            if q4%2: add(snare,T0+q4*b,.2*drums if run else .07)
            for h in range(4 if run else 2): add(hat,T0+(q4+h/(4 if run else 2))*b,.08*drums if h%2 else .05*drums,.2)
    bs=np.random.default_rng(seed+99)
    for _ in range(bub*bars//2): add(bubble(bs.uniform(260,900)),bs.uniform(0,N/R),bs.uniform(.02,.06),bs.uniform(-.8,.8))
    x=np.stack([L,Rr],1); save(path,np.tanh(x*1.15),.82,True)
mino=[0,3,5,7,10,12,15,17]; lyd=[0,2,4,6,7,11,12,14]
music('Music/Menu.wav',92,[(41,0),(48,0),(50,1),(46,0)],8,False,5)
music('Music/Reef.wav',126,[(48,0),(43,0),(45,1),(41,0)],16,True,21)
music('Music/City.wav',118,[(45,1),(41,0),(43,0),(40,1)],16,True,34,(1,.5,.2,.2),.9,.06,.8,5,1300,mino)
music('Music/Cave.wav',122,[(41,0),(43,0),(40,1),(45,1)],16,True,47,(1,.05,.5,.35),.8,.06,1.3,8,2200,lyd)
music('Music/Abyss.wav',132,[(38,1),(34,0),(36,0),(33,1)],16,True,58,(1,.6,.45,.3),1.15,.07,.7,9,800,mino)
