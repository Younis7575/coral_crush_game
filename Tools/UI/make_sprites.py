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
