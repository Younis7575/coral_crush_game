"""Draws CoralRush's icons and UI shapes. Usage: python3 make_sprites.py <Sprites folder>"""
import sys,math
from PIL import Image,ImageDraw,ImageFilter
O=sys.argv[1]; K=4; S=256; W='white'
def mk(name,fn,w=S,h=S,blur=0):
    m=Image.new('L',(w*K,h*K),0); fn(ImageDraw.Draw(m)); 
    if blur: m=m.filter(ImageFilter.GaussianBlur(blur*K))
    m=m.resize((w,h),Image.LANCZOS); im=Image.new('RGBA',(w,h),(255,255,255,0)); im.putalpha(m); im.save(f'{O}/{name}.png')
s=lambda *a:[x*K for x in a]
P=lambda d,pts,c=255:d.polygon([(x*K,y*K) for x,y in pts],fill=c)
L=lambda d,pts,w,c=255:(d.line([(x*K,y*K) for x,y in pts],fill=c,width=int(w*K),joint='curve'),[C(d,x,y,w/2,c) for x,y in pts])
def C(d,x,y,r,c=255): d.ellipse(s(x-r,y-r,x+r,y+r),fill=c)
R=lambda d,a,b,c,e,r,f=255:d.rounded_rectangle(s(a,b,c,e),r*K,fill=f)
A=lambda d,x,y,r,a,b,w,c=255:d.arc(s(x-r,y-r,x+r,y+r),a,b,fill=c,width=int(w*K))
star=lambda x,y,r,q=.46,n=5:[(x+r*(1 if i%2==0 else q)*math.sin(math.pi*i/n),y-r*(1 if i%2==0 else q)*math.cos(math.pi*i/n)) for i in range(2*n)]
mk('ui_round',lambda d:R(d,1,1,127,127,44),128,128); mk('ui_soft',lambda d:R(d,1,1,63,63,20),64,64); mk('ui_circle',lambda d:C(d,128,128,126)); mk('ui_shadow',lambda d:R(d,34,34,158,158,40),192,192,14); mk('ui_glow',lambda d:C(d,128,128,64),blur=26)
mk('ui_ring',lambda d:(C(d,128,128,124),C(d,128,128,98,0)))
mk('ic_play',lambda d:(P(d,[(78,48),(212,128),(78,208)]),L(d,[(78,48),(212,128),(78,208),(78,48)],22)))
mk('ic_pause',lambda d:(R(d,60,44,110,212,16),R(d,146,44,196,212,16)))
mk('ic_home',lambda d:(L(d,[(34,128),(128,44),(222,128)],26),R(d,62,118,194,214,14),R(d,106,150,150,220,8,0)))
def gear(d):
    for i in range(8): a=math.pi*i/4; x,y=math.cos(a),math.sin(a); P(d,[(128+x*108-y*24,128+y*108+x*24),(128+x*108+y*24,128+y*108-x*24),(128+x*60+y*32,128+y*60-x*32),(128+x*60-y*32,128+y*60+x*32)])
    C(d,128,128,78); C(d,128,128,34,0)
mk('ic_gear',gear)
mk('ic_shop',lambda d:(A(d,128,92,44,180,360,18),P(d,[(52,92),(204,92),(220,220),(36,220)]),L(d,[(52,92),(204,92),(220,220),(36,220),(52,92)],14),C(d,96,122,9,0),C(d,160,122,9,0),A(d,128,134,42,20,160,14,0)))
mk('ic_star',lambda d:(P(d,star(128,136,108)),L(d,star(128,136,104)+[star(128,136,104)[0]],14)))
mk('ic_mission',lambda d:(R(d,46,40,210,226,22),R(d,92,22,164,62,14),R(d,92,62,164,68,2,0),[(L(d,[(70,y),(84,y+14),(106,y-12)],11,0),R(d,124,y-6,188,y+8,6,0)) for y in(104,148,192)]))
mk('ic_gift',lambda d:(R(d,30,84,226,128,12),R(d,46,136,210,226,14),R(d,114,84,142,226,1,0),R(d,120,84,136,226,1),A(d,94,60,30,40,330,16),A(d,162,60,30,210,500,16)))
mk('ic_coin',lambda d:(C(d,128,128,116),C(d,128,128,92,0),C(d,128,128,82),P(d,star(128,132,56),0)))
mk('ic_heart',lambda d:(C(d,84,98,56),C(d,172,98,56),P(d,[(36,126),(220,126),(128,226)]),C(d,128,120,46)))
mk('ic_magnet',lambda d:(A(d,128,126,92,0,180,48),R(d,36,48,84,128,4),R(d,172,48,220,128,4),R(d,30,82,90,92,1,0),R(d,166,82,226,92,1,0)))
mk('ic_jet',lambda d:[(R(d,x,70,x+58,176,16),d.pieslice(s(x,30,x+58,118),180,360,fill=255),P(d,[(x+8,186),(x+50,186),(x+29,238)])) for x in(56,142)]+[R(d,110,104,146,136,4)])
mk('ic_boot',lambda d:(P(d,[(82,34),(154,34),(154,120),(214,140),(222,176),(82,176)]),R(d,72,24,164,56,10),L(d,[(92,190),(208,190)],8),L(d,[(92,208),(208,208)],8),R(d,72,218,224,238,8)))
mk('ic_x2',lambda d:(L(d,[(44,96),(108,168)],24),L(d,[(108,96),(44,168)],24),A(d,176,98,38,170,395,24),L(d,[(208,118),(142,188),(216,188)],24)))
mk('ic_board',lambda d:(L(d,[(36,96),(60,120),(196,120),(220,96)],30),C(d,84,160,20),C(d,172,160,20),L(d,[(58,204),(110,204)],10),L(d,[(146,204),(198,204)],10)))
mk('ic_lock',lambda d:(A(d,128,98,48,180,360,24),R(d,80,96,104,130,0),R(d,152,96,176,130,0),R(d,52,120,204,224,22),C(d,128,164,16,0),R(d,120,164,136,196,6,0)))
mk('ic_check',lambda d:L(d,[(48,134),(104,190),(210,74)],34)); mk('ic_close',lambda d:(L(d,[(64,64),(192,192)],32),L(d,[(192,64),(64,192)],32)))
mk('ic_sound',lambda d:(P(d,[(34,96),(78,96),(130,48),(130,208),(78,160),(34,160)]),A(d,132,128,44,-52,52,18),A(d,132,128,84,-52,52,18)))
mk('ic_music',lambda d:(C(d,82,190,34),C(d,186,168,34),R(d,96,56,116,190,2),R(d,200,34,220,168,2),P(d,[(96,56),(220,34),(220,80),(96,102)])))
mk('ic_up',lambda d:(P(d,[(128,34),(214,130),(42,130)]),L(d,[(128,34),(214,130),(42,130),(128,34)],14),R(d,98,120,158,220,12)))
mk('ic_run',lambda d:(C(d,152,44,26),L(d,[(138,88),(112,148)],38),L(d,[(114,150),(152,178),(142,228)],24),L(d,[(110,150),(88,192),(38,196)],24),L(d,[(140,90),(178,122),(212,108)],18),L(d,[(132,88),(84,96),(66,134)],18)))
mk('ic_trophy',lambda d:(P(d,[(70,36),(186,36),(178,112),(150,146),(106,146),(78,112)]),A(d,70,78,36,90,270,16),A(d,186,78,36,-90,90,16),R(d,116,140,140,188,2),R(d,74,186,182,222,12)))
mk('ic_retry',lambda d:(A(d,128,134,78,-40,240,28),P(d,[(170,30),(222,102),(140,108)])))

# ---- premium glass kit: nine-slice frames and extra icons ----
def frame(d): R(d,2,2,126,126,34); R(d,7,7,121,121,29,0)
mk('ui_frame',frame,128,128)
def halo():
    m=Image.new('L',(192*K,192*K),0); R(ImageDraw.Draw(m),30,30,162,162,36); m=m.filter(ImageFilter.GaussianBlur(11*K)); ImageDraw.Draw(m).rounded_rectangle(s(36,36,156,156),30*K,fill=0); m=m.resize((192,192),Image.LANCZOS); im=Image.new('RGBA',(192,192),(255,255,255,0)); im.putalpha(m); im.save(f'{O}/ui_halo.png')
halo()
def grad(name,w,h,r,f):
    """Rounded plate whose opacity changes from top to bottom."""
    m=Image.new('L',(w*K,h*K),0); R(ImageDraw.Draw(m),1,1,w-1,h-1,r); g=Image.new('L',(1,h*K)); [g.putpixel((0,y),int(255*max(0,min(1,f(y/(h*K)))))) for y in range(h*K)]
    from PIL import ImageChops
    m=ImageChops.multiply(m,g.resize((w*K,h*K))).resize((w,h),Image.LANCZOS); im=Image.new('RGBA',(w,h),(255,255,255,0)); im.putalpha(m); im.save(f'{O}/{name}.png')
grad('ui_gloss',128,128,44,lambda y:.42*(1-y/.5) if y<.5 else 0); grad('ui_fade',64,64,1,lambda y:y); grad('ui_shade',128,128,44,lambda y:max(0,(y-.45)/.55)*.55)
mk('ic_gem',lambda d:(P(d,[(70,40),(186,40),(236,104),(128,226),(20,104)]),L(d,[(24,104),(232,104)],9,0),L(d,[(72,44),(96,104),(128,220),(160,104),(184,44)],8,0),L(d,[(96,104),(128,44),(160,104)],8,0)))
SH=[(128,22),(214,54),(214,128),(184,188),(128,234),(72,188),(42,128),(42,54)]
mk('ic_shield',lambda d:(P(d,SH),P(d,[(128+(x-128)*.76,126+(y-126)*.76) for x,y in SH],0),P(d,[(128+(x-128)*.56,126+(y-126)*.56) for x,y in SH])))
mk('ic_bolt',lambda d:(P(d,[(150,18),(54,146),(116,146),(98,238),(204,104),(138,104)]),L(d,[(150,18),(54,146),(116,146),(98,238),(204,104),(138,104),(150,18)],8)))
mk('ic_globe',lambda d:(C(d,128,128,104),C(d,128,128,88,0),d.ellipse(s(82,26,174,230),outline=255,width=13*K),R(d,30,121,226,135,1),R(d,48,72,208,84,1),R(d,48,172,208,184,1)))
mk('ic_shirt',lambda d:(P(d,[(86,40),(170,40),(238,84),(208,130),(182,116),(182,220),(74,220),(74,116),(48,130),(18,84)]),C(d,128,34,30,0)))
mk('ic_trail',lambda d:[(C(d,x,y,r),C(d,x,y,r-12,0),C(d,x-r*.35,y-r*.35,r*.18)) for x,y,r in((178,82,58),(82,136,42),(150,196,34))]+[C(d,52,214,16),C(d,72,60,14)])
mk('ic_bag',lambda d:(A(d,128,78,40,180,360,16),R(d,42,74,214,226,38),R(d,74,134,182,198,16,0),R(d,84,144,172,188,10),R(d,60,108,196,118,3,0)))
mk('ic_calendar',lambda d:(R(d,34,46,222,224,24),R(d,52,98,204,206,10,0),[R(d,x,24,x+18,72,8) for x in(74,164)],[R(d,66+i*46,114+j*46,98+i*46,146+j*46,7) for i in range(3) for j in range(2)]))
mk('ic_crown',lambda d:(P(d,[(30,76),(84,126),(128,42),(172,126),(226,76),(204,196),(52,196)]),R(d,52,204,204,226,8),C(d,30,70,14),C(d,226,70,14),C(d,128,38,16)))
mk('ic_info',lambda d:(C(d,128,128,108),C(d,128,72,17,0),R(d,112,104,144,196,12,0)))
mk('ic_bundle',lambda d:(P(d,[(128,24),(224,72),(128,120),(32,72)]),P(d,[(28,86),(120,132),(120,236),(28,188)]),P(d,[(228,86),(136,132),(136,236),(228,188)])))
mk('ic_user',lambda d:(C(d,128,84,50),d.pieslice(s(40,146,216,322),180,360,fill=255)))
mk('ic_back',lambda d:L(d,[(162,46),(80,128),(162,210)],34)); mk('ic_plus',lambda d:(R(d,108,40,148,216,14),R(d,40,108,216,148,14)))
mk('ic_vibrate',lambda d:(R(d,86,34,170,222,20),R(d,100,58,156,184,4,0),[L(d,[(x,86),(x,170)],14) for x in(58,198)],[L(d,[(x,106),(x,150)],14) for x in(28,228)]))
mk('ic_motion',lambda d:(C(d,176,128,52),L(d,[(28,88),(112,88)],16),L(d,[(12,128),(104,128)],16),L(d,[(28,168),(112,168)],16)))
mk('ic_quality',lambda d:[R(d,36+i*50,176-i*46,72+i*50,220,8) for i in range(4)])
mk('ic_clock',lambda d:(C(d,128,128,106),C(d,128,128,86,0),L(d,[(128,72),(128,130),(168,156)],18)))
mk('ic_range',lambda d:(C(d,128,128,22),A(d,128,128,56,0,360,14),A(d,128,128,100,0,360,14)))
def caustics(n=512,cells=9):
    """Seamless light network of a water surface."""
    import numpy as np
    rg=np.random.default_rng(3); y,x=np.mgrid[0:n,0:n]/n; p=(np.stack(np.meshgrid(range(cells),range(cells)),-1).reshape(-1,2)+rg.uniform(.1,.9,(cells*cells,2)))/cells
    x=x+.018*np.sin(2*np.pi*(y*3+.2)); y=y+.018*np.sin(2*np.pi*(x*2)); d1=np.full((n,n),9.); d2=d1.copy()
    for a,b in p: dx=np.abs(x-a)%1; dy=np.abs(y-b)%1; d=np.hypot(np.minimum(dx,1-dx),np.minimum(dy,1-dy)); d2=np.where(d<d1,d1,np.minimum(d2,d)); d1=np.minimum(d1,d)
    e=(d2-d1)*cells; v=np.clip(np.exp(-e*7)*1.05+.12*np.exp(-e*1.6),0,1); im=Image.fromarray((v*255).astype('uint8')); im=im.filter(ImageFilter.GaussianBlur(.8)); im.save(f'{O}/../../Art/CR_Caustics.png')
caustics()
mk('fx_bubble',lambda d:(C(d,128,128,120,150),C(d,128,128,106,34),A(d,128,128,86,190,262,16,255),C(d,84,84,9)))
def grain():
    """Soft tileable noise for the surface of stone, sand and wood."""
    import numpy as np
    r=np.random.default_rng(12); n=256; f=np.hypot(*np.meshgrid(np.fft.fftfreq(n)*n,np.fft.fftfreq(n)*n)); f[0,0]=1; a=np.fft.ifft2(np.fft.fft2(r.standard_normal((n,n)))/f**1.05*(f>2)).real; a=(a-a.mean())/a.std()*.17+.5; Image.fromarray((np.clip(a,0,1)*255).astype('uint8')).save(f'{O}/../../Art/CR_Grain.png')
grain()
