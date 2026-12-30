"""Composes the app icon. Run: python3 make_icon.py <hero.png> <Sprites folder> <AppIcon.png>"""
import sys, math, random
from PIL import Image, ImageDraw, ImageFilter
hero=Image.open(sys.argv[1]).convert('RGBA'); SP=sys.argv[2]; N=1024
im=Image.new('RGB',(N,N)); d=ImageDraw.Draw(im); mix=lambda a,b,t: tuple(int(x+(y-x)*t) for x,y in zip(a,b))
for y in range(N): t=y/N; d.line([(0,y),(N,y)],fill=mix((70,225,255),(18,120,215),t*2) if t<.5 else mix((18,120,215),(18,38,120),t*2-1))
ray=Image.new('L',(N,N)); r=ImageDraw.Draw(ray)
for a,w in((-34,60),(-14,90),(8,50),(26,100),(46,60)): x=N*.5+math.tan(math.radians(a))*1500; r.polygon([(N*.45,-200),(N*.55,-200),(x+w*2,1300),(x-w*2,1300)],fill=70)
im.paste((225,252,255),mask=ray.filter(ImageFilter.GaussianBlur(18))); random.seed(3)
def coral(x,h,c,w):
    def br(x,y,a,l,w):
        if l<34: return
        x2,y2=x+math.sin(a)*l,y-math.cos(a)*l; d.line([(x,y),(x2,y2)],fill=c,width=int(w)); d.ellipse([x2-w/2,y2-w/2,x2+w/2,y2+w/2],fill=c)
        for s in(-1,1): br(x2,y2,a+s*random.uniform(.35,.6),l*.72,w*.78)
    br(x,N+20,0,h,w)
coral(110,230,(255,94,108),60); coral(925,250,(150,84,245),62); coral(300,110,(255,170,60),44); coral(760,110,(255,98,192),44)
for x,y,q in((130,300,46),(890,210,60),(215,150,24),(820,420,26),(80,520,20)): b=Image.open(SP+'/fx_bubble.png').convert('RGBA').resize((q*2,q*2)); im.paste(b,(x-q,y-q),b)
sh=Image.new('RGBA',(N,N),(4,18,60,0)); sh.putalpha(hero.getchannel('A').point(lambda v:v*150//255)); sh=sh.filter(ImageFilter.GaussianBlur(22)); im.paste(sh,(14,26),sh); im.paste(hero,(0,0),hero); im.save(sys.argv[3])
