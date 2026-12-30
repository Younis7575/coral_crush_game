"""Store graphics from real game captures. Run: python3 make_store.py <hero.png> <all shots folder> <moment shots folder> <out folder>"""
import sys, os, glob
from PIL import Image, ImageDraw, ImageFilter, ImageFont
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../..'); F=R+'/Assets/_Game/UI/Fonts/Inter-SemiBold.ttf'
hero=Image.open(sys.argv[1]).convert('RGBA'); ALL,MOM,OUT=sys.argv[2:5]; os.makedirs(OUT,exist_ok=True)
def grad(w,h,a,b):
    g=Image.linear_gradient('L').resize((w,h)); return Image.composite(Image.new('RGB',(w,h),b),Image.new('RGB',(w,h),a),g)
def cover(im,w,h,cy=.5):
    s=max(w/im.width,h/im.height); im=im.resize((round(im.width*s),round(im.height*s)),Image.LANCZOS); x=(im.width-w)//2; y=int((im.height-h)*cy); return im.crop((x,y,x+w,y+h))
def title(text,size,top,bottom,edge=(8,24,74),skew=.18,fat=.05):
    """Slanted heavy lettering with an outline, like the in-game titles."""
    f=ImageFont.truetype(F,size); p=int(size*.35); l,t,r,b=f.getbbox(text); w,h=r-l+p*2,b-t+p*2; st=int(size*fat)
    m=Image.new('L',(w,h)); ImageDraw.Draw(m).text((p-l,p-t),text,255,font=f,stroke_width=st,stroke_fill=255); o=Image.new('L',(w,h)); ImageDraw.Draw(o).text((p-l,p-t),text,255,font=f,stroke_width=st+int(size*.075),stroke_fill=255)
    im=Image.new('RGBA',(w,h)); im.paste(edge,(0,int(size*.05)),o); im.paste(edge,(0,0),o); im.paste(grad(w,h,top,bottom),(0,0),m); e=int(h*skew); return im.transform((w+e,h),Image.AFFINE,(1,skew,-e,0,1,0),Image.BICUBIC)
def drop(bg,im,x,y,blur=18,alpha=130):
    a=Image.new('L',bg.size); a.paste(im.getchannel('A'),(x+8,y+16)); bg.paste((3,12,44),mask=a.filter(ImageFilter.GaussianBlur(blur)).point(lambda v:v*alpha//255)); bg.paste(im,(x,y),im)
W1,W2=(255,255,255),(150,225,255); Y1,Y2=(255,226,80),(255,140,20)
def icon():
    bg=cover(Image.open(ALL+'/w_reef.png').convert('RGB'),1024,1024,.42).filter(ImageFilter.GaussianBlur(7)); v=Image.radial_gradient('L').resize((1024,1024)); bg=Image.composite(Image.new('RGB',bg.size,(6,40,120)),bg,v.point(lambda q:max(0,q-70)))
    glow=Image.radial_gradient('L').resize((1100,1100)).point(lambda q:max(0,150-q)); bg.paste((190,250,255),(-30,-120),glow); drop(bg,hero,0,0,24,150); return bg
ic=icon(); ic.save(R+'/Assets/_Game/Art/Icon/AppIcon.png'); ic.resize((512,512),Image.LANCZOS).save(OUT+'/icon-512.png')
def feature():
    bg=cover(Image.open(ALL+'/w_reef.png').convert('RGB'),1024,500,.5).filter(ImageFilter.GaussianBlur(3)); sh=Image.linear_gradient('L').rotate(90).resize((1024,500)).point(lambda q:int(q*.55)); bg=Image.composite(Image.new('RGB',bg.size,(6,40,130)),bg,sh)
    h=hero.resize((600,600),Image.LANCZOS); drop(bg,h,440,-22); a,b=title('CORAL',138,W1,W2),title('RUSH',138,Y1,Y2); drop(bg,a,8,58,10); drop(bg,b,48,192,10); c=title('SWIM THE CURRENT',36,W1,W1,fat=.01); drop(bg,c,52,362,8); return bg
feature().save(OUT+'/feature-1024x500.png')
S=[(MOM+'/52_reef_current2',('SWIM THE','CURRENT'),(20,190,225),(6,60,150)),(MOM+'/53_abyss_hunt1',('ESCAPE THE','SHARK'),(200,40,70),(40,8,60)),(ALL+'/01_menu',('MEET YOUR','HERO'),(255,150,50),(190,40,90)),(MOM+'/51_city_trait',('PILLARS','WILL FALL'),(50,130,235),(14,36,120)),
   (MOM+'/51_cave_trait',('WAKE THE','CRYSTALS'),(190,70,240),(52,14,120)),(MOM+'/54_rush',('FILL THE','OCEAN RUSH'),(255,180,40),(200,70,20)),(MOM+'/56',('RESTORE','YOUR REEF'),(240,90,160),(90,20,120)),(ALL+'/02_heroes',('12 HEROES','12 PERKS'),(30,190,140),(6,70,110))]
for i,(p,(a,b),c,d) in enumerate(S,1):
    f=sorted(glob.glob(p+'*.png')); assert f,p
    bg=grad(1080,1920,c,d); a,b=title(a,104,W1,(235,248,255)),title(b,132,Y1,Y2); drop(bg,a,(1080-a.width)//2,24,10,110); drop(bg,b,(1080-b.width)//2,140,10,110)
    w=800; g=Image.open(f[0]).convert('RGB'); g=g.resize((w,round(g.height*w/g.width)),Image.LANCZOS); fr=Image.new('RGBA',(w+28,g.height+28)); ImageDraw.Draw(fr).rounded_rectangle((0,0,w+27,g.height+27),74,(10,18,44,255)); m=Image.new('L',g.size); ImageDraw.Draw(m).rounded_rectangle((0,0,w-1,g.height-1),60,255); fr.paste(g,(14,14),m)
    drop(bg,fr,(1080-w-28)//2,344,30,150); bg.save(f'{OUT}/phone-{i}.png')
