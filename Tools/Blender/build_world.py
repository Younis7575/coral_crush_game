"""Builds CoralRush environments and props. Authoring space is Unity's: X right, Y up, Z forward.
Run: blender -b --factory-startup -P build_world.py -- <Art dir> <preview dir>"""
import bpy, bmesh, sys, math, os, random
from mathutils import Vector as V, Matrix as M
OUT,PREV=sys.argv[sys.argv.index('--')+1:][:2]
C="""white f7f5f0|cream ffe9c9|sand f0d199|sandD dcb377|coral ff6f5e|coralD d94a48|orange ff9138|gold ffc13b|goldD dd8f1c|yellow ffd84d|turq 1fb5ad|turqD 12807f|teal 0e6e80|cyan 45d6ee|sky 9fdcf2|blue 3d7fd0|navy 22305c|purple 7a48c9|purpleD 4d2a8c|lilac b99cec|pink ff7fb0|rose d8648f|leaf 4fb866|leafD 2f8f58|lime 9bd84a|palm 3aa96b|trunk 9b6b43|trunkD 6b4028|wood c98d55|brick c4654d|brickD 97463c|asphalt 4a5064|asphaltD 3a3f52|road2 5a5f78|walk c9c3c6|walkD a9a3ad|curb e6e0dc|grey 8b93a7|greyD 5a6078|steel b7c0d0|black 1b1b26|dark 2a2c40|glass 6fb3cf|glassD 3c6f93|sea 1ea7b8|seaD 13869f|foam d8f6f2|rock 8d8794|rockD 6c6676|rust a8583a|nroad 23223c|nwalk 37315a|nbld 2c2750|nbld2 3a2f6b|nbld3 1f2b52|red e23b3b|green 35c46a""".split('|')
G="gWarm ffd58a|gCyan 5ff0ff|gPink ff62b8|gPurple a77bff|gLamp fff0c0|gRed ff5148|gGreen 6bff9c|gGold ffc94a|gWhite f2fbff|gWin ffcf7d".split('|')
PAL=[c.split() for c in C]+[c.split() for c in G]; IDX={n:i for i,(n,_) in enumerate(PAL)}; NG=len(C); N=16
def tex(name,f):
    S=128; img=bpy.data.images.new(name,S,S); px=[0.,0.,0.,1.]*(S*S); k=S//N
    for i,(n,h) in enumerate(PAL):
        c=f(i,[int(h[j:j+2],16)/255 for j in(0,2,4)])
        for y in range(k):
            for x in range(k): o=((i//N*k+y)*S+i%N*k+x)*4; px[o:o+3]=c
    img.pixels=px; img.filepath_raw=os.path.join(OUT,name+'.png'); img.file_format='PNG'; img.save(); img.pack(); return img
class B:
    def __init__(s): s.v=[];s.f=[];s.c=[];s.s=[];s.x=M.Identity(4)
    def add(s,vs,fs,col,smooth=False):
        b=len(s.v); s.v+=[s.x@V(v) for v in vs]
        for i,f in enumerate(fs): s.f.append([b+j for j in f]); s.c.append(col[i] if isinstance(col,(list,tuple)) else col); s.s.append(smooth)
    def at(s,x=0,y=0,z=0,ry=0,k=1,rx=0,rz=0):
        o=B(); o.v,o.f,o.c,o.s=s.v,s.f,s.c,s.s; R=lambda a,ax:M.Rotation(math.radians(a),4,ax)
        o.x=s.x@M.Translation((x,y,z))@R(ry,'Y')@R(rx,'X')@R(rz,'Z')@M.Scale(k,4); return o
    def quad(s,a,b,c,d,col): s.add([a,b,c,d],[(0,1,2,3)],col)
    def box(s,x,y,z,w,h,d,col,b=0.,top=None):
        """Centre x and z, base y; optional chamfer b."""
        hw,hd=w/2,d/2
        if b<=0:
            vs=[(x+i*hw,y+j*h,z+k*hd) for i in(-1,1) for j in(0,1) for k in(-1,1)]
            s.add(vs,[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],[col,col,col,top or col,col,col]); return
        b=min(b,hw*.95,hd*.95,h*.48); cy=y+h/2; hh=h/2; vs=[];
        for i in(-1,1):
            for j in(-1,1):
                for k in(-1,1): vs+=[(x+i*hw,cy+j*(hh-b),z+k*(hd-b)),(x+i*(hw-b),cy+j*hh,z+k*(hd-b)),(x+i*(hw-b),cy+j*(hh-b),z+k*hd)]
        ix=lambda i,j,k,a:(i*4+j*2+k)*3+a; f=[];cl=[]
        for q in(0,1):
            f+=[(ix(q,0,0,0),ix(q,0,1,0),ix(q,1,1,0),ix(q,1,0,0)),(ix(0,q,0,1),ix(0,q,1,1),ix(1,q,1,1),ix(1,q,0,1)),(ix(0,0,q,2),ix(0,1,q,2),ix(1,1,q,2),ix(1,0,q,2))]; cl+=[col,(top or col) if q else col,col]
        for p in(0,1):
            for q in(0,1): f+=[(ix(p,q,0,0),ix(p,q,1,0),ix(p,q,1,1),ix(p,q,0,1)),(ix(p,0,q,0),ix(p,1,q,0),ix(p,1,q,2),ix(p,0,q,2)),(ix(0,p,q,1),ix(1,p,q,1),ix(1,p,q,2),ix(0,p,q,2))]; cl+=[(top or col) if q else col,col,(top or col) if p else col]
        for i in(0,1):
            for j in(0,1):
                for k in(0,1): f.append((ix(i,j,k,0),ix(i,j,k,1),ix(i,j,k,2))); cl.append(col)
        s.add(vs,f,cl)
    def tube(s,pts,rs,col,n=8,cap=True):
        vs=[];m=len(pts); P=[V(p) for p in pts]
        for i in range(m):
            t=(P[min(i+1,m-1)]-P[max(i-1,0)]).normalized(); ref=V((0,0,1)) if abs(t.z)<.8 else V((1,0,0)); u=t.cross(ref).normalized(); w=u.cross(t)
            vs+=[P[i]+(u*math.cos(2*math.pi*k/n)+w*math.sin(2*math.pi*k/n))*rs[i] for k in range(n)]
        s.add(vs,[(i*n+k,i*n+(k+1)%n,(i+1)*n+(k+1)%n,(i+1)*n+k) for i in range(m-1) for k in range(n)],col,True)
        if cap: s.add(vs[:n],[tuple(range(n))],col); s.add(vs[-n:],[tuple(range(n))],col)
    def cyl(s,x,y,z,r,h,col,n=10,r2=None): s.tube([(x,y,z),(x,y+h,z)],[r,r if r2 is None else r2],col,n)
    def ball(s,x,y,z,rx,ry,rz,col,n=10,m=6):
        vs=[(x+math.cos(a)*math.cos(b)*rx,y+math.sin(a)*ry,z+math.cos(a)*math.sin(b)*rz) for a in[-1.45+2.9*i/m for i in range(m+1)] for b in[2*math.pi*k/n for k in range(n)]]
        s.add(vs,[(i*n+k,i*n+(k+1)%n,(i+1)*n+(k+1)%n,(i+1)*n+k) for i in range(m) for k in range(n)]+[tuple(range(n)),tuple(range(m*n,m*n+n))],col,True)
    def ring(s,x,y,z,R,r,col,ax='z',n=20,m=6,a0=0,a1=360):
        p=[]
        for i in range(n+1): a=math.radians(a0+(a1-a0)*i/n); c,d=math.cos(a)*R,math.sin(a)*R; p.append((x+c,y+d,z) if ax=='z' else (x+c,y,z+d) if ax=='y' else (x,y+c,z+d))
        s.tube(p,[r]*len(p),col,m,a1-a0<360)
    def prism(s,pts,x0,x1,col):
        """Extrudes a (z,y) outline along X."""
        n=len(pts); s.add([(x0,y,z) for z,y in pts]+[(x1,y,z) for z,y in pts],[tuple(range(n)),tuple(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],col)
    def obj(s,name,sub):
        me=bpy.data.meshes.new(name); me.from_pydata([(-v.x,-v.z,v.y) for v in s.v],[],s.f); me.materials.append(MAT); uv=me.uv_layers.new(name='UV')
        for p,c,sm in zip(me.polygons,s.c,s.s):
            p.use_smooth=sm; i=IDX[c]
            for l in p.loop_indices: uv.data[l].uv=((i%N+.5)/N,(i//N+.5)/N)
        bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
        # Lone quads have no inside, so orient them toward the road (up, then inward, then toward the runner).
        for f in bm.faces:
            if all(len(e.link_faces)==1 for e in f.edges):
                n=f.normal; c=f.calc_center_median()
                if (n.z<-.5) or (abs(n.z)<=.5 and abs(n.x)>.5 and n.x*c.x>0 and abs(c.x)>3) or (abs(n.y)>.5 and n.y<0): f.normal_flip()
        bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4]); bm.to_mesh(me); bm.free()
        o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o); os.makedirs(os.path.join(OUT,sub),exist_ok=True)
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,sub,name+'.fbx'),use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,bake_anim=False,mesh_smooth_type='FACE'); o.hide_render=True
        ALL[name]=(o,sum(len(p.vertices)-2 for p in me.polygons)); return o
ALL={}
# ---------------- props -----------------
def windows(b,x,z,w,d,h,side,wins,fl=3.1,cw=2.0,y0=3.6):
    """Window quads on the road-facing and runner-facing walls."""
    r=RN; ix=x-side*(w/2+.03)
    for f in range(int((h-y0-.6)/fl)):
        y=y0+f*fl
        k=max(1,int(d/cw))
        for i in range(k): zc=z-d/2+(i+.5)*d/k; hw=d/k*.33; b.quad((ix,y,zc-hw),(ix,y,zc+hw),(ix,y+1.7,zc+hw),(ix,y+1.7,zc-hw),r.choice(wins))
        k=max(1,int(w/cw)); zz=z-d/2-.03
        for i in range(k): xc=x-w/2+(i+.5)*w/k; hw=w/k*.33; b.quad((xc-hw,y,zz),(xc+hw,y,zz),(xc+hw,y+1.7,zz),(xc-hw,y+1.7,zz),r.choice(wins))
def building(b,side,z,w,d,h,col,trim,wins,shop=None,off=8.2,roof='flat'):
    x=side*(off+w/2); b.box(x,0,z,w,h,d,col); b.box(x,h,z,w+.5,.45,d+.5,trim); windows(b,x,z,w,d,h,side,wins)
    fx=x-side*w/2
    if shop:
        b.box(fx-side*.06,.2,z,.14,2.5,d*.82,shop[1]); b.box(fx-side*.7,2.8,z,1.5,.16,d*.88,shop[0]); 
        n=max(3,int(d*.88/.9))
        for i in range(0,n,2): zc=z-d*.44+(i+.5)*d*.88/n; b.box(fx-side*.72,2.83,zc,1.52,.17,d*.88/n,'white')
        b.box(fx-side*.1,3.05,z,.2,.55,d*.5,shop[2],.05)
    if roof=='tank': b.cyl(x,h+.4,z,1.1,2.0,'trunk',10); b.cyl(x,h+2.4,z,1.25,.9,'trunkD',10,.05)
    elif roof=='ac': b.box(x-w*.2,h+.45,z,1.6,.9,1.6,'steel',.08); b.box(x+w*.2,h+.45,z+1,1.1,.7,1.2,'grey',.08)
    elif roof=='garden':
        for i in range(3): b.ball(x+(i-1)*w*.27,h+1.0,z+RN.uniform(-1,1),1.0,.8,1.0,RN.choice(['leaf','leafD','lime']),8,5)
    elif roof=='mast': b.cyl(x,h+.4,z,.14,5,'steel',6,.04); b.ball(x,h+5.5,z,.2,.2,.2,'gRed',6,4)
def tower(b,side,z,w,h,col,trim,glow,off=9.5):
    x=side*(off+w/2); n=18; r=w/2; b.cyl(x,0,z,r*1.12,3.2,trim,n); b.cyl(x,3.2,z,r,h-3.2,col,n,r*.82)
    for y in range(5,int(h)-1,3): k=1-.18*(y-3.2)/(h-3.2); b.ring(x,y,z,r*k+.02,.13,glow if (y//3)%2 else trim,'y',n,4)
    b.cyl(x,h,z,r*.86,.5,trim,n); b.cyl(x,h+.5,z,r*.5,1.6,col,n,r*.1); b.cyl(x,h+2,z,.09,4,'steel',6,.03); b.ball(x,h+6,z,.2,.2,.2,'gRed',6,4)
def tree(b,x,z,k=1,cs=('leaf','leafD','lime')):
    b.tube([(x,0,z),(x+.05,1.1*k,z),(x,2.0*k,z)],[.17*k,.12*k,.1*k],'trunk',7)
    for dx,y,dz,r,c in((0,2.7,0,1.05,0),(.6,2.35,.3,.7,1),(-.55,2.45,-.3,.75,1),(.1,3.3,-.1,.7,2)): b.ball(x+dx*k,y*k,z+dz*k,r*k,r*.86*k,r*k,cs[c],9,6)
def palm(b,x,z,k=1,lean=.7):
    top=V((x+lean*k,5.2*k,z)); b.tube([(x,0,z),(x+lean*.2*k,1.8*k,z),(x+lean*.55*k,3.6*k,z),top],[.24*k,.17*k,.14*k,.12*k],'trunk',7)
    for i in range(8):
        a=i*math.pi/4+.2; d=V((math.cos(a),0,math.sin(a))); s=V((-d.z,0,d.x)); p=[top+d*r*k+V((0,y*k,0)) for r,y in((0,.05),(.9,.42),(1.8,.15),(2.5,-.7))]; w=[.12,.42,.36,.03]
        vs=[]; 
        for q,ww in zip(p,w): vs+=[q-s*ww*k-V((0,.13*k,0)),q,q+s*ww*k-V((0,.13*k,0))]
        fs=[(j*3+e,j*3+e+1,j*3+e+4,j*3+e+3) for j in range(3) for e in(0,1)]; c='palm' if i%2 else 'leaf'
        b.add(vs,fs,c); b.add([v-V((0,.03,0)) for v in vs],[f[::-1] for f in fs],'leafD')
    for i in range(3): b.ball(top.x+.2*k*math.cos(i*2.1),top.y-.15*k,top.z+.2*k*math.sin(i*2.1),.16*k,.17*k,.16*k,'trunkD',6,4)
def lamp(b,side,z,col='greyD',glow='gLamp',x=4.55):
    X=side*x; b.cyl(X,0,z,.16,.4,col,8); b.tube([(X,.3,z),(X,4.9,z),(X-side*.35,5.45,z),(X-side*1.2,5.6,z)],[.08,.065,.06,.05],col,7); b.box(X-side*1.35,5.46,z,.85,.14,.34,col,.04); b.box(X-side*1.35,5.4,z,.7,.07,.26,glow)
def bench(b,side,z,c='wood'):
    x=side*6.6
    for i in range(3): b.box(x+side*(i*.19-.2),.45,z,.15,.07,1.8,c)
    for i in range(2): b.box(x+side*.32,.7+i*.22,z,.06,.16,1.8,c)
    for e in(-.7,.7): b.box(x,0,z+e,.5,.45,.09,'greyD')
def planter(b,x,z,l=2.2,c='walk',f=('pink','gold','coral')):
    b.box(x,0,z,.95,.55,l,c,.07); n=int(l/.45)
    for i in range(n): b.ball(x+RN.uniform(-.12,.12),.72,z-l/2+(i+.5)*l/n,.34,.32,.3,RN.choice(['leaf','leafD','lime']),7,4); b.ball(x+RN.uniform(-.25,.25),1.0,z-l/2+(i+.5)*l/n,.1,.1,.1,RN.choice(f),6,3)
def billboard(b,side,z,style,y=5,glow=False):
    """Original abstract poster art."""
    x=side*8.6; b.cyl(x,0,z,.17,y,'greyD',8); g=b.at(x,y,z,side*24); w,h=5.6,3.2; g.box(0,0,.14,w+.3,h+.3,.22,'greyD',.05); f=lambda x0,y0,x1,y1,c,o:g.quad((x0,y0,-o),(x1,y0,-o),(x1,y1,-o),(x0,y1,-o),c)
    def disc(cx,cy,r,c,o,a0=0,a1=360): n=18; g.add([(cx,cy,-o)]+[(cx+r*math.cos(math.radians(a0+(a1-a0)*i/n)),cy+r*math.sin(math.radians(a0+(a1-a0)*i/n)),-o) for i in range(n+1)],[(0,i+1,i+2) for i in range(n)],c)
    L,Rr,Bt,T=-w/2,w/2,.15,h+.15
    if style==0: f(L,Bt,Rr,T,'gGold' if glow else 'gold',0); disc(0,1.3,1.15,'gPink' if glow else 'coral',.02,0,180); [f(L,Bt+i*.3,Rr,Bt+i*.3+.16,'turq' if i%2 else 'teal',.03) for i in range(4)]
    elif style==1: f(L,Bt,Rr,T,'purple',0); [disc(-1.7+i*1.15,1.75,.75-.1*i,c,.02+.01*i) for i,c in enumerate(['gCyan','gGold','gPink','gWhite'] if glow else ['cyan','gold','coral','white'])]
    elif style==2: f(L,Bt,Rr,T,'turq',0); [g.add([(L+i*1.4,Bt,-.02),(L+i*1.4+1.4,Bt,-.02),(L+i*1.4+.7,Bt+1.2+.5*(i%2),-.02)],[(0,1,2)],['coral','gold','pink','orange'][i]) for i in range(4)]; disc(1.7,2.6,.42,'white',.03)
    else: f(L,Bt,Rr,T,'navy',0); [g.add([(L+.5+i*1.1,Bt+.4,-.02),(L+1.2+i*1.1,Bt+.4,-.02),(L+2.0+i*1.1,1.75,-.02),(L+1.2+i*1.1,3.05,-.02),(L+.5+i*1.1,3.05,-.02),(L+1.3+i*1.1,1.75,-.02)],[(0,1,2,5),(5,2,3,4)],(['gPink','gPurple','gCyan'] if glow else ['coral','orange','gold'])[i]) for i in range(3)]
def sign(b,side,z,c='turq'): x=side*4.7; b.cyl(x,0,z,.05,2.7,'steel',6); b.box(x,2.3,z,.9,.9,.08,c,.03); b.add([(x-.22,2.5,z-.06),(x+.1,2.5,z-.06),(x+.28,2.75,z-.06),(x+.1,3.0,z-.06),(x-.22,3.0,z-.06),(x-.04,2.75,z-.06)],[(0,1,2,5),(5,2,3,4)],'white')
def rail(b,x,c='white',y=.9,n=8):
    b.box(x,y,20,.12,.1,40,c); b.box(x,y*.5,20,.08,.08,40,c)
    for i in range(n): b.box(x,0,2.5+i*40/n,.12,y,.12,c)
def container(b,x,y,z,c,l=6): b.box(x,y,z,2.4,2.5,l,c,.05); [b.box(x,y+.2,z-l/2+.5+i*.75,2.5,2.1,.18,c) for i in range(int(l/.75))]
def road(b,c='asphalt',line='white',walk='walk',curb='curb',edge='gold',ww=4.3,ground=None):
    b.quad((-3.75,0,0),(3.75,0,0),(3.75,0,40),(-3.75,0,40),c)
    for x in(-1.2,1.2):
        for i in range(10): b.quad((x-.06,.012,i*4+.8),(x+.06,.012,i*4+.8),(x+.06,.012,i*4+2.8),(x-.06,.012,i*4+2.8),line)
    for s in(-1,1):
        b.quad((s*3.52-.05,.012,0),(s*3.52+.05,.012,0),(s*3.52+.05,.012,40),(s*3.52-.05,.012,40),edge); b.box(s*3.87,0,20,.26,.17,40,curb)
        if walk:
            b.box(s*(4+ww/2),0,20,ww,.14,40,walk)
            for i in range(10): b.quad((s*(4+ww/2)-ww/2,.147,i*4),(s*(4+ww/2)+ww/2,.147,i*4),(s*(4+ww/2)+ww/2,.147,i*4+.07),(s*(4+ww/2)-ww/2,.147,i*4+.07),'walkD' if walk=='walk' else curb)
        if ground: b.quad((s*8,-.03,0),(s*60,-.03,0),(s*60,-.03,40),(s*8,-.03,40),ground)
def tracks(b,bed='rock',tie='trunkD',rl='steel'):
    b.quad((-3.75,0,0),(3.75,0,0),(3.75,0,40),(-3.75,0,40),bed)
    for l in(-2.4,0,2.4):
        for i in range(32): b.box(l,0,i*1.25+.4,1.75,.05,.34,tie)
        for e in(-.6,.6): b.box(l+e,.04,20,.09,.09,40,rl)
def parked(b,side,z,c): car(b.at(side*5.6,.14,z-2),c)
# ---------------- vehicles: near edge at z=0, nose toward the runner -----------------
def wheels(b,zs,hw,r=.42):
    for z in zs:
        for s in(-1,1): b.tube([(s*(hw-.3),r,z),(s*hw,r,z)],[r,r],'black',14); b.tube([(s*hw,r,z),(s*(hw+.03),r,z)],[r*.56,r*.5],'steel',10)
def lights(b,hw,y,z=-.02):
    for s in(-1,1): b.box(s*(hw-.3),y,z,.42,.22,.08,'gLamp',.03)
def car(b,c,taxi=False):
    b.box(0,.32,2.1,1.85,.62,4.2,c,.17); b.prism([(1.05,.9),(1.6,1.45),(3.0,1.45),(3.75,.9)],-.74,.74,'glassD'); b.box(0,1.42,2.3,1.42,.09,1.45,c,.04)
    for s in(-1,1):
        b.prism([(1.0,.9),(1.55,1.46),(1.68,1.46),(1.16,.9)],s*.7-.07,s*.7+.07,c); b.prism([(2.95,1.46),(3.05,1.46),(3.85,.9),(3.65,.9)],s*.7-.07,s*.7+.07,c); b.box(s*1.0,.95,1.25,.2,.14,.12,c,.03)
    wheels(b,(.85,3.35),.95,.36); lights(b,.93,.6); b.box(0,.38,-.03,1.0,.2,.08,'dark',.02); [b.box(s*.65,.65,4.2,.35,.16,.06,'gRed') for s in(-1,1)]
    if taxi: b.box(0,1.5,2.2,.55,.22,.25,'gGold',.04)
def bus(b,c,c2,glow='gWarm'):
    b.box(0,.35,4.5,2.12,2.25,9,c,.16); b.box(0,.72,4.5,2.17,.28,8.7,c2); b.quad((-.88,1.25,-.02),(.88,1.25,-.02),(.88,2.2,-.02),(-.88,2.2,-.02),'glassD'); b.box(0,2.24,-.01,1.35,.24,.07,glow,.02)
    for s in(-1,1):
        for i in range(6): z=1.0+i*1.36; b.box(s*1.05,1.3,z,.06,.82,1.12,'glass')
        b.box(s*1.2,1.7,.25,.14,.4,.1,'dark',.03)
    wheels(b,(1.7,7.2),1.08); lights(b,1.02,.72); b.box(0,.38,-.04,1.9,.2,.1,'dark',.03); b.box(0,2.58,5,1.4,.06,3.6,c2)
def truck(b,c,c2):
    b.box(0,.45,.95,2.05,1.95,1.85,c,.2); b.quad((-.82,1.3,-.02),(.82,1.3,-.02),(.82,2.05,-.02),(-.82,2.05,-.02),'glassD'); b.box(0,.42,5.4,1.7,.25,7,'dark'); b.box(0,.68,5.5,2.12,1.92,6.9,c2,.06)
    for i in range(8): b.box(0,.8,2.3+i*.86,2.18,1.68,.12,c2)
    b.box(0,.62,-.05,1.3,.45,.07,'dark',.02); [b.box(s*1.075,1.1,5.5,.06,.7,3.2,'white') for s in(-1,1)]; [b.box(s*1.1,1.35,5.5,.06,.2,3.2,c) for s in(-1,1)]; wheels(b,(1.0,6.4,7.5),1.06); lights(b,1.0,.66)
def tram(b,c,c2):
    b.prism([(0,.5),(0,1.1),(.55,2.45),(.8,2.6),(9,2.6),(9,.3),(.2,.3)],-1.05,1.05,c); b.add([(-.85,1.2,.02),(.85,1.2,.02),(.75,2.15,.41),(-.75,2.15,.41)],[(0,1,2,3)],'glassD'); b.box(0,.62,-.02,1.9,.14,.07,'gCyan')
    for s in(-1,1): b.box(s*1.05,1.3,5,.07,.75,7.3,'glass'); b.box(s*1.06,.75,5,.06,.2,7.9,c2); [b.box(s*1.07,.45,z,.05,1.75,.09,c2) for z in(2.6,3.9,6.2,7.5)]
    lights(b,1.0,.86,.02); b.box(0,.05,4.6,1.7,.3,7.6,'dark')
def rampv(b,c,c2,cont):
    n=8; b.prism([(0,0),(5,2.6),(5,2.2),(.6,0)],-1.02,1.02,c)
    for i in range(1,n): z=i*5/n; b.at(0,z*.52+.015,z,0,1,-27.5).box(0,0,0,1.7,.04,.16,c2)
    for s in(-1,1): b.prism([(0,.0),(0,.13),(5,2.73),(5,2.55)],s*1.02-.05,s*1.02+.05,c2); b.box(s*.85,0,4.4,.16,2.1,.16,'greyD')
    b.box(0,.45,9.5,2.1,.3,9,'dark',.04); b.box(0,.75,9.5,2.1,1.85,8.9,cont,.05,'walk'); [b.box(0,.85,5.6+i*.95,2.16,1.6,.14,cont) for i in range(9)]; wheels(b,(6.2,11.8,12.8),1.06)
def stripes(b,x,y,z,w,h,d,a,c,n=7):
    for i in range(n): b.box(x-w/2+(i+.5)*w/n,y,z,w/n,h,d,a if i%2 else c)
def jump_a(b): stripes(b,0,.42,.3,1.9,.42,.16,'white','coral'); [b.box(s*.75,0,.3,.13,.9,.13,'greyD',.02) for s in(-1,1)]; [b.box(s*.75,0,.3,.24,.09,.6,'greyD',.03) for s in(-1,1)]; [b.ball(s*.75,.98,.3,.1,.09,.1,'gGold',8,4) for s in(-1,1)]
def jump_b(b): b.box(0,0,.3,1.9,.5,.6,'curb',.12); b.box(0,.45,.3,1.75,.36,.34,'curb',.1); [b.box(-.7+i*.47,.52,.12,.24,.2,.05,'orange') for i in range(4)]
def jump_c(b):
    for x in(-.68,0,.68): b.box(x,0,.3,.52,.06,.52,'dark',.02); b.cyl(x,.05,.3,.2,.26,'orange',10,.14); b.cyl(x,.31,.3,.14,.17,'white',10,.1); b.cyl(x,.48,.3,.1,.3,'orange',10,.03)
    stripes(b,0,.6,.3,1.9,.16,.07,'gold','black',9)
def slide_a(b): [b.box(s*.98,0,.3,.16,2.45,.22,'greyD',.03) for s in(-1,1)]; b.box(0,1.12,.3,2.06,1.1,.18,'coral',.05); [b.add([(-.6+i*.5,1.4,.19),(-.35+i*.5,1.4,.19),(-.1+i*.5,1.67,.19),(-.35+i*.5,1.94,.19),(-.6+i*.5,1.94,.19),(-.35+i*.5,1.67,.19)],[(0,1,2,5),(5,2,3,4)],'cream') for i in range(3)]; b.box(0,2.3,.3,2.12,.18,.26,'gold',.04)
def slide_b(b): [b.box(s*.95,0,.3,.18,1.5,.3,'greyD',.03) for s in(-1,1)]; b.tube([(-1.12,1.5,.3),(1.12,1.5,.3)],[.36,.36],'turq',16); [b.tube([(x-.08,1.5,.3),(x+.08,1.5,.3)],[.43,.43],'gold',16) for x in(-.92,0,.92)]; b.box(0,1.95,.3,.1,.4,.1,'greyD'); b.ring(0,2.35,.3,.18,.05,'coral','z',12,5)
def slide_c(b): [b.box(s*.98,0,.3,.14,2.5,.16,'navy',.02) for s in(-1,1)]; [stripes(b,0,1.1+i*.44,.3,1.9,.2,.1,'gold','black',9) for i in range(3)]; [b.ball(s*.98,2.58,.3,.13,.13,.13,'gRed',8,5) for s in(-1,1)]
def block_a(b): [b.box(x,y,.8,w,h,1.4,c,.06) for x,y,w,h,c in((-.5,0,.98,1.15,'wood'),(.5,0,.98,1.15,'sandD'),(0,1.17,1.5,1.2,'wood'))]; [b.box(x,y+.12,.07,w-.2,.1,.04,'trunk') for x,y,w in((-.5,0,.98),(.5,0,.98),(-.5,.75,.98),(.5,.75,.98),(0,1.17,1.5),(0,2.0,1.5))]
def block_b(b): b.box(0,.1,.85,1.9,.5,1.5,'dark',.12); [b.tube([(s*.95,.33,.2),(s*.95,.33,1.5)],[.33,.33],'black',10) for s in(-1,1)]; b.box(0,.62,.9,1.6,1.0,1.2,'gold',.12); b.box(.2,1.6,1.0,1.0,.95,.9,'glassD',.05); b.box(.2,2.5,1.0,1.15,.12,1.05,'gold',.04); b.tube([(-.6,1.3,.6),(-.65,2.5,.45),(-.55,1.9,.05)],[.13,.11,.09],'goldD',8); b.box(-.55,1.35,.1,.55,.55,.35,'greyD',.06); b.ball(.2,2.72,1.0,.13,.13,.13,'gRed',8,4)
def block_c(b): b.box(0,0,.8,1.95,2.5,1.5,'purple',.12); b.quad((-.78,.5,.04),(.78,.5,.04),(.78,2.0,.04),(-.78,2.0,.04),'gCyan'); [b.box(-.52+(i%3)*.52,.62+(i//3)*.45,.03,.26,.32,.03,['coral','gold','lime','pink'][i%4]) for i in range(9)]; b.box(0,2.1,.03,1.5,.28,.06,'gPink',.02)
def coin(b): b.tube([(0,0,-.055),(0,0,.055)],[.36,.36],'goldD',26); b.ring(0,0,0,.355,.055,'gGold','z',26,8); [b.add([(0,.24*1,s*.075)]+[(.24*math.sin(a)*k,.24*math.cos(a)*k,s*.075) for a,k in[(i*math.pi/5,1 if i%2==0 else .45) for i in range(10)]],[(0,i+1,(i+1)%10+1) for i in range(0)]+[tuple(range(1,11))],'yellow') for s in(-1,1)]
def bubble(b,c): b.ring(0,.0,0,.62,.035,c,'z',28,6); b.ring(0,0,0,.62,.035,c,'y',28,6)
def magnet(b): b.ring(0,.05,0,.27,.105,'coral','z',14,10,180,360); [b.tube([(s*.27,.05,0),(s*.27,.24,0)],[.105,.105],'coral',10) for s in(-1,1)]; [b.tube([(s*.27,.24,0),(s*.27,.38,0)],[.107,.107],'white',10) for s in(-1,1)]
def jet(b): 
    for s in(-1,1): x=s*.17; b.cyl(x,-.28,0,.13,.5,'turq',14); b.ball(x,.24,0,.13,.17,.13,'coral',12,6); b.cyl(x,-.42,0,.13,.14,'greyD',12,.08); b.ring(x,.1,0,.133,.02,'gold','y',14,5)
    b.box(0,-.12,0,.16,.26,.14,'gold',.03); b.ball(0,.02,-.08,.05,.05,.03,'gCyan',8,4)
def boot(b,x=0): b.box(x,-.22,.1,.24,.16,.46,'gold',.06); b.box(x,-.1,-.04,.22,.36,.24,'purple',.06); b.box(x,.2,-.04,.26,.09,.28,'gold',.03); [b.ring(x,-.27-i*.07,.06,.1,.02,'steel','y',12,5) for i in range(3)]; b.box(x,-.5,.08,.28,.06,.46,'cyan',.02)
def x2(b):
    b.tube([(0,0,-.09),(0,0,.09)],[.42,.42],'purple',6); b.tube([(0,0,-.1),(0,0,.1)],[.33,.33],'purpleD',6)
    for s in(-1,1): z=s*.13; f=lambda pts,m=s:b.tube([(-m*p[0],p[1],z) for p in pts],[.035]*len(pts),'gGold',6); f([(-.22,.1),(-.06,-.12)]); f([(-.06,.1),(-.22,-.12)]); f([(.04,.09),(.1,.15),(.18,.12),(.18,.04),(.04,-.13),(.21,-.13)])
def board(b,style):
    c,c2,g=[('turq','gold','gCyan'),('coral','cream','gGold'),('purpleD','pink','gPink'),('gold','navy','gWhite'),('nbld3','cyan','gPurple')][style]; w=.36
    out=[]
    for i in range(24):
        a=2*math.pi*i/24; k=(1.0,.92,1.0,.88,1.0)[style]; x=math.copysign(abs(math.cos(a))**(.8 if style!=1 else 1.1),math.cos(a))*w; z=math.copysign(abs(math.sin(a))**.62,math.sin(a))*.92*k; out.append((x,z))
    lift=lambda z:.13*max(0,(abs(z)-.62)/.3)**2; m=24
    vs=[(x*q,lift(z)+y,z*q) for y,q in((0,.86),(.05,1),(.09,1),(.115,.93)) for x,z in out]
    b.add(vs,[(r*m+i,r*m+(i+1)%m,(r+1)*m+(i+1)%m,(r+1)*m+i) for r in range(3) for i in range(m)],[c2 if r<2 else c for r in range(3) for _ in range(m)],True); b.add(vs[:m],[tuple(range(m))],c2); b.add(vs[-m:],[tuple(range(m))],c)
    if style==0: [b.box(s*.13,.112,0,.05,.012,1.1,'gold') for s in(-1,1)]
    if style==1: [b.ball(0,.105,-.4+.4*i,.2-.03*i,.02,.14,('orange','gold','cream')[i],14,4) for i in range(3)]; b.box(0,-.2,-.6,.04,.22,.26,'cream',.01)
    if style==2: [b.box(s*.1,.112,-.45+i*.3,.24,.012,.05,'gPink') for i in range(4) for s in(-1,1)]
    if style==3: [b.prism([(-.5+i*.4,.115),(-.3+i*.4,.13),(-.15+i*.4,.115)],-.2,.2,'navy') for i in range(3)]; [b.box(s*.38,.03,-.62,.18,.05,.34,'navy',.02) for s in(-1,1)]
    if style==4: b.ring(0,.115,0,.2,.016,'gCyan','y',24,5); b.ring(0,.115,0,.1,.014,'gPurple','y',18,5); b.box(0,.112,.5,.03,.014,.5,'gCyan'); b.box(0,.112,-.5,.03,.014,.5,'gCyan')
    for z in(-.48,.48): b.cyl(0,-.09,z,.13,.09,'greyD',14,.18); b.cyl(0,-.105,z,.1,.02,g,14)
def drone(b):
    b.ball(0,0,0,.5,.34,.46,'navy',20,10); b.ball(0,.06,.02,.44,.32,.4,'white',20,8); b.box(0,-.06,.36,.62,.2,.22,'black',.07); [b.ball(s*.15,.04,.47,.07,.06,.03,'gRed',10,5) for s in(-1,1)]
    for s in(-1,1): b.tube([(s*.4,.05,0),(s*.78,.14,0)],[.07,.05],'greyD',8); b.ring(s*1.02,.16,0,.27,.045,'coral','y',20,7); b.cyl(s*1.02,.1,0,.07,.13,'greyD',8); b.box(s*1.02,.2,0,.5,.015,.05,'steel'); b.tube([(s*.22,-.28,.1),(s*.3,-.5,.22),(s*.18,-.62,.34)],[.045,.04,.03],'greyD',7)
    b.cyl(0,.32,0,.03,.2,'greyD',6); b.ball(0,.55,0,.07,.07,.07,'gCyan',8,5)
# ---------------- environments -----------------
def e_future(b,v):
    road(b,'road2','white','curb','white','gCyan',ground='leaf'); w=['glass','glass','glassD','sky','gWhite']
    for s in(-1,1):
        z=5
        for i in range(3):
            k=(i+v+(s>0))%3; zc=6.5+i*13
            if k==0: tower(b,s,zc,8,26+v*5,'white','turq','gCyan')
            elif k==1: building(b,s,zc,9,11,18+4*v,'sky','white',w,('turq','glass','coral'),roof='garden')
            else: building(b,s,zc,8,10.5,13,'cream','coral',w,('coral','glass','gold'),roof='garden'); building(b,s,zc+1,8,8,30,'glass','white',['sky','glassD','white'],off=17,roof='mast')
        for z in(3,23): lamp(b,s,z+(s>0)*8,'white','gWhite')
        for z in(9,19,31): tree(b,s*6.2,z+v,.95,('turq','leaf','lime') if v==1 else ('leaf','leafD','lime'))
        planter(b,s*4.9,14+v*3,3,'white')
    if v==1: b.tube([(-14,8.6,20),(14,8.6,20)],[1.5,1.5],'glass',14); [b.ring(x,8.6,20,1.56,.12,'white','x',18,5) for x in range(-12,13,4)]
    if v==2: billboard(b,1,20,1)
def e_down(b,v):
    road(b,ground='walkD'); cs=[('coral','cream'),('gold','white'),('brick','cream'),('turq','cream'),('rose','white'),('cream','brickD'),('lilac','white')]; w=['glassD','glass','gWarm','glassD']
    for s in(-1,1):
        z=0; i=0
        while z<39:
            d=min(RN.choice([8,9,10]),40-z); d=40-z if 40-z-d<6 else d; c,t=cs[(i*2+v*3+(s>0)*4)%7]; building(b,s,z+d/2,RN.uniform(7,9),d-.25,RN.choice([9.8,12.9,16]),c,t,w,(RN.choice(['coral','turq','purple','orange']),'glass',RN.choice(['gold','white','navy'])),roof=RN.choice(['tank','ac','garden','ac'])); z+=d; i+=1
        for z in(4,24): lamp(b,s,z+(s>0)*9)
        for z in(12,33): tree(b,s*5.3,z+(s>0)*3,.8)
        bench(b,s,18+v*2); parked(b,s,27+v*3-(s>0)*8,RN.choice(['blue','coral','white','lime','gold']))
    if v!=1: billboard(b,(-1)**v,30,v)
    if v==1:
        for zz in(12,28):
            b.tube([(-8.3,7.6,zz),(-4,6.5,zz),(0,6.1,zz),(4,6.5,zz),(8.3,7.6,zz)],[.03]*5,'dark',4)
            for i in range(13): x=-7.2+i*1.2; b.add([(x-.35,6.15+x*x*.022,zz),(x+.35,6.15+x*x*.022,zz),(x,5.4+x*x*.022,zz-.01)],[(0,1,2)],['coral','gold','turq','pink'][i%4])
    sign(b,1,2,'blue')
def e_coast(b,v):
    road(b,'asphalt','white',None,'curb','gold'); b.box(-5.6,-.05,20,3.4,.12,40,'sand'); rail(b,-7.1,'white'); b.quad((-150,-1.6,0),(-9.5,-1.6,0),(-9.5,-1.6,40),(-150,-1.6,40),'sea'); b.add([(-13,-1.55,0),(-7.2,-.05,0),(-7.2,-.05,40),(-13,-1.55,40)],[(0,1,2,3)],'sand')
    for i in range(6): z=i*7+RN.uniform(0,3); x=-RN.uniform(15,45); b.quad((x-3,-1.57,z),(x+3,-1.57,z),(x+2.4,-1.57,z+.35),(x-2.4,-1.57,z+.35),'foam')
    b.quad((-14.2,-1.56,0),(-12.4,-1.56,0),(-12.4,-1.56,40),(-14.2,-1.56,40),'foam')
    b.box(5.7,0,20,3.5,.12,40,'walk'); b.quad((7,.0,0),(60,.0,0),(60,.0,40),(7,.0,40),'leaf')
    for i in range(3): palm(b,-5.5,4+i*13+v,1,-.5); palm(b,5.6,9+i*13-v,1.1,.6)
    if v==0:
        for i in range(4): zz=4+i*10; c=['white','cream','coral','sky'][i]; b.box(13+i%2*2,0,zz,8,5.5,7.5,c); windows(b,13+i%2*2,zz,8,7.5,7,1,['glass','glassD'],2.6,2.2,1.4); b.box(13+i%2*2,5.5,zz,8.6,.4,8.1,'coral' if i%2 else 'turq'); b.box(8.3+i%2*2,3,zz,1.6,.15,6,'white')
    if v==1:
        for i in range(7): b.ball(14+RN.uniform(-2,9),RN.uniform(0,2),3+i*5.6,RN.uniform(4,6.5),RN.uniform(4,9),RN.uniform(4,6),RN.choice(['rock','rockD','leafD','rock']),7,5)
        b.cyl(-24,-2,20,3,2.4,'rock',9,2.2); b.cyl(-24,0,20,1.5,9,'white',14,1.0); b.cyl(-24,3,20,1.38,2.2,'coral',14,1.25); b.cyl(-24,9,20,1.35,.3,'coral',14); b.cyl(-24,9.3,20,.8,1.4,'gLamp',12); b.cyl(-24,10.7,20,1.1,1,'coral',12,.05)
    if v==2:
        billboard(b,1,26,0); [tree(b,12+i*2.2,5+i*8,1.3) for i in range(4)]
        for x,z,c in((-22,12,'coral'),(-33,28,'gold')): b.prism([(z-2.6,-.7),(z-1.9,-1.7),(z+1.9,-1.7),(z+3,-.6)],x-.9,x+.9,'white'); b.cyl(x,-.7,z,.07,6,'trunk',6); b.add([(x+.05,.0,z-.2),(x+.05,5.0,z-.2),(x+.05,.0,z-2.6)],[(0,1,2)],c); b.add([(x-.02,.0,z-.2),(x-.02,5.0,z-.2),(x-.02,.0,z-2.6)],[(2,1,0)],c); b.add([(x+.05,.0,z+.2),(x+.05,4.4,z+.2),(x+.05,.0,z+2.2)],[(2,1,0)],'cream'); b.add([(x-.02,.0,z+.2),(x-.02,4.4,z+.2),(x-.02,.0,z+2.2)],[(0,1,2)],'cream')
    for z,c in((8,'coral'),(21,'turq'),(33,'gold')):
        x=-9.6; b.cyl(x,-1,z+v,.05,2.6,'white',6); n=10
        for i in range(n): a,a2=2*math.pi*i/n,2*math.pi*(i+1)/n; b.add([(x,2.1,z+v),(x+1.3*math.cos(a),1.5,z+v+1.3*math.sin(a)),(x+1.3*math.cos(a2),1.5,z+v+1.3*math.sin(a2))],[(0,1,2)],c if i%2 else 'white')
    [lamp(b,1,z,'white') for z in(2,22)]
def e_tropic(b,v):
    road(b,'sandD','cream',None,'wood','trunk'); 
    for s in(-1,1):
        b.quad((s*3.9,.03,0),(s*60,.03,0),(s*60,.03,40),(s*3.9,.03,40),'leaf'); 
        for i in range(5): palm(b,s*RN.uniform(5.4,8.5),i*8+RN.uniform(1,6),RN.uniform(.95,1.5),-s*RN.uniform(.2,1.2))
        for i in range(10): r=RN.uniform(.5,1.2); b.ball(s*RN.uniform(4.9,8),.35,i*4+RN.uniform(0,3),r,r*.75,r,RN.choice(['leafD','leaf','lime','palm']),7,5)
        for i in range(9): x,z=s*RN.uniform(4.5,6.4),RN.uniform(1,39); b.cyl(x,0,z,.03,.6,'leafD',4); b.ball(x,.7,z,.17,.12,.17,RN.choice(['pink','coral','gold','lilac']),7,4)
        for i in range(5): b.ball(s*RN.uniform(17,30),0,i*8+4,RN.uniform(6,10),RN.uniform(6,17),RN.uniform(6,9),RN.choice(['leafD','palm','leaf']),8,6)
        for i in range(8): b.box(s*4.25,0,i*5+1,.14,.75,.14,'trunk')
        b.tube([(s*4.25,.66,z) for z in range(0,41,5)],[.035]*9,'wood',5)
    if v==0: x=11; b.box(x,1.2,20,6,.25,7,'wood'); [b.cyl(x+i*2.6,0,20+j*3,.14,4.2,'trunk',6) for i in(-1,1) for j in(-1,1)]; b.box(x+1,1.4,20,4,2.3,6,'sand'); b.cyl(x,3.9,20,5.2,3,'goldD',10,.3); b.box(x-1.05,1.45,20,.1,1.7,1.3,'trunkD')
    if v==1:
        x=-15; [b.box(x-i*1.6,i*2.4,20,7,2.5,18-i*4,'rock' if i%2 else 'rockD',.5) for i in range(5)]; b.add([(x+3.62,0,18),(x+3.62,0,22),(x+3.62-2,12,21.5),(x+3.62-2,12,18.5)],[(0,1,2,3)],'cyan'); [b.add([(x+3.7,0,18.6+i*1.3),(x+3.7,0,19+i*1.3),(x+1.7,12,19+i*1.2),(x+1.7,12,18.8+i*1.2)],[(0,1,2,3)],'foam') for i in range(3)]; b.ball(x+5,.0,20,3.4,.25,4.6,'sea',14,4)
    if v==2:
        for s in(-1,1): b.box(s*4.8,0,20,1.3,5.4,1.6,'rock',.2); b.box(s*4.8,1.6,19.15,.7,1.4,.1,'turq',.1); b.box(s*4.8,3.5,19.15,.5,.5,.1,'gGold',.05)
        b.box(0,5.4,20,11.6,1.3,1.9,'rockD',.25); b.ring(0,6.0,18.95,.5,.12,'gold','z',18,6); [b.ball(x,6.8,20,1.0,.45,1,'leaf',7,4) for x in(-4,-1.6,2,4.3)]
    tn=[b.box(s*4.9,0,z,.35,1.2,.35,'rock',.05) or b.box(s*4.9,1.2,z,.5,.4,.5,'gWarm',.05) or b.box(s*4.9,1.6,z,.7,.15,.7,'rockD',.05) for s in(-1,1) for z in(10,30)]
def e_metro(b,v):
    tracks(b,'greyD','asphaltD','steel'); a=['coral','turq','gold'][v]
    for s in(-1,1):
        b.box(s*7.2,0,20,6.4,1.0,40,'walk',0,'curb'); b.quad((s*4.05,1.012,0),(s*4.4,1.012,0),(s*4.4,1.012,40),(s*4.05,1.012,40),'gold'); X=s*10.4; b.quad((X,1,0),(X,1,40),(X,6.2,40),(X,6.2,0),'white')
        for i in range(20): b.quad((X-s*.02,1.0,i*2),(X-s*.02,1.0,i*2+1.9),(X-s*.02,2.3,i*2+1.9),(X-s*.02,2.3,i*2),a if i%2 else 'cream')
        b.box(X-s*.1,4.9,20,.12,.3,40,a)
        for i in range(4): z=5+i*10; b.cyl(s*5.6,1,z,.34,5.2,'white',12); b.cyl(s*5.6,1,z,.42,.6,a,12); b.cyl(s*5.6,5.3,z,.36,.9,a,12,.9)
        for i in range(2): z=10+i*20; b.box(s*8.8,1,z,.6,.45,2.4,'wood',.05); b.box(s*8.8+s*.3,1.4,z,.1,.6,2.4,'wood',.03)
        x=X-s*.06; z=20; b.box(x,2.6,z,.1,1.9,3.2,'navy',.03); b.add([(x-s*.08,2.8,z-1.4),(x-s*.08,2.8,z+1.4),(x-s*.08,4.3,z)],[(0,1,2)],['gGold','gCyan','gPink'][v]); b.box(s*8.9,1,29 if v else 3,1.1,2.1,1.0,'coral',.08); b.box(s*8.34,1.5,29 if v else 3,.04,1.3,.75,'gCyan')
    vs=[]; n=10
    for z in(0,40): vs+=[(math.cos(math.pi*i/n)*10.5,6.1+math.sin(math.pi*i/n)*2.4,z) for i in range(n+1)]
    b.add(vs,[(i,i+1,n+2+i,n+1+i) for i in range(n)],'sky' if v==1 else 'cream')
    for z in(4,14,24,34): b.tube([(math.cos(math.pi*i/n)*10.4,6.1+math.sin(math.pi*i/n)*2.3,z) for i in range(n+1)],[.16]*(n+1),'white',5)
    [b.box(x,7.6,9+i*20,.35,.12,9,'gWhite') for i in(0,1) for x in(-3,3)]
    b.box(0,5.8,1+v*10,3.4,.75,.2,'navy',.05); b.box(-.9,6.0,.88+v*10,1.0,.32,.04,'gGold'); b.box(.7,6.0,.88+v*10,1.6,.32,.04,'gCyan'); [b.cyl(x,6.5,1+v*10,.03,1.8,'steel',5) for x in(-1.4,1.4)]
def e_rail(b,v):
    tracks(b); cc=['coral','turq','gold','blue','rust','purple']
    for s in(-1,1):
        b.quad((s*3.75,-.01,0),(s*60,-.01,0),(s*60,-.01,40),(s*3.75,-.01,40),'sandD'); [b.ball(s*RN.uniform(4,7),.05,RN.uniform(0,40),.3,.2,.3,'rock',6,3) for _ in range(9)]
        for i in range(2): z=6+i*20; b.box(s*4.7,0,z,.26,6.6,.26,'greyD',.03)
        for i in range(5):
            if (i+v+(s>0))%3!=2: container(b,s*8.4,0,4+i*8,cc[(i+v*2)%6]); 
            if (i+v)%2==0: container(b,s*8.6,2.52,4+i*8,cc[(i+v+3)%6])
    for z in(6,26): b.box(0,6.3,z,9.6,.24,.24,'greyD',.03); [b.box(x,5.5,z,.08,.8,.08,'steel') for x in(-2.4,0,2.4)]; b.box(-2.4,5.0,z-.1,.3,.7,.2,'black',.04); b.ball(-2.4,5.5,z-.22,.1,.1,.05,'gGreen',8,4)
    [b.box(x,5.45,20,.04,.04,40,'black') for x in(-2.4,0,2.4)]
    if v==0: building(b,1,20,14,30,10,'brick','brickD',['glassD','gWarm','glass'],off=12); [b.cyl(17,10,12+i*8,1.0,9,'brickD',12,.8) for i in range(3)]; [b.cyl(17,18,12+i*8,.95,.8,'cream',12,.93) for i in range(3)]
    if v==1:
        for i in range(3): z=7+i*12; b.cyl(-15,0,z,4,8,'steel',18); b.cyl(-15,8,z,4,1.2,'white',18,.6); [b.ring(-15,y,z,4.03,.1,c,'y',20,4) for y,c in((2,'coral'),(5,'coral'))]
        tower(b,1,20,7,14,'grey','greyD','steel',14)
    if v==2:
        x=15; [b.box(x+i*2.2,0,20+j*2.2,.35,17,.35,'gold') for i in(-1,1) for j in(-1,1)]; [b.box(x,y,20,5,.25,5,'gold') for y in(4,8,12,16.8)]; b.box(x-6,17,20,26,.9,1.2,'gold',.06); b.box(x+5.5,15.4,20,3,1.8,2.2,'greyD',.1); b.box(x-1,17.9,20,2.2,1.9,2,'glass',.1); b.cyl(1,9.5,20,.05,7.5,'black',5); container(b.at(1,7,20,90),0,0,0,'coral')
        building(b,-1,20,12,26,9,'grey','rust',['glass','glassD'],off=12,roof='ac')
def neon(b,s,z,i):
    c=['gPink','gCyan','gPurple','gGold'][i%4]; x=s*7.95; b.box(x,4,z,.18,4.2,1.1,'black',.05); [b.box(x-s*.12,4.35+k*.95,z,.05,.62,.62,c if (k+i)%2 else 'gWhite',.04) for k in range(4)]; b.ring(x-s*.05,9,z,.65,.07,c,'x',18,5)
def e_neon(b,v):
    road(b,'nroad','gCyan','nwalk','purple','gPink',ground='nroad'); w=['nbld2','gCyan','nbld3','gPink','gPurple','nbld3','glassD','nbld2']
    for s in(-1,1):
        for i in range(4):
            z=5+i*10; k=(i+v+(s>0)*2)%4
            if k==3: tower(b,s,z,8,24+v*4,'nbld3','nbld2',['gPink','gCyan','gPurple'][v])
            else: building(b,s,z,RN.uniform(7,10),9.6,RN.choice([15,19,24]),['nbld','nbld2','nbld3'][k],['gPurple','gCyan','gPink'][k],w,('purple','gPurple',['gCyan','gPink','gGold'][k]),roof=['mast','ac','mast'][k])
            neon(b,s,z+3,i+v)
        for z in(8,28): lamp(b,s,z,'purpleD',['gCyan','gPink'][s>0])
        [b.box(s*5.4,.14,z,.7,.5,.7,'nbld2',.08) or b.ball(s*5.4,1.1,z,.5,.55,.5,['gPurple','turq'][z%2],8,5) for z in(3,15,22,35)]
    if v==0: b.box(0,7.4,20,17,.6,2.4,'nbld2',.1); b.box(0,7.3,18.75,17,.12,.1,'gCyan'); b.box(0,8,18.9,7,1.6,.2,'black',.05); [b.add([(-2.6+i*1.5,8.2,18.78),(-1.9+i*1.5,8.2,18.78),(-1.2+i*1.5,8.8,18.78),(-1.9+i*1.5,9.4,18.78),(-2.6+i*1.5,9.4,18.78),(-1.9+i*1.5,8.8,18.78)],[(0,1,2,5),(5,2,3,4)],['gPink','gGold','gCyan'][i]) for i in range(3)]
    if v==1: [b.ring(0,2.5,z,7.4,.14,c,'z',36,6,-15,195) for z,c in((8,'gPink'),(20,'gPurple'),(32,'gCyan'))]
    if v==2: billboard(b,-1,22,1,6,True); billboard(b,1,12,3,6,True)
def e_night(b,v):
    road(b,'asphaltD','white','nwalk','lilac','gWarm',ground='teal'); w=['gWin','navy','gWin','navy','navy']
    for s in(-1,1):
        z=0;i=0
        if not(v==1 and s<0):
            while z<39:
                d=RN.choice([7,8,9]); d=40-z if 40-z-d<6 else d; h=RN.choice([6.8,9.8]); c=['navy','purpleD','teal','nbld2'][(i+v)%4]; x=s*(8.2+3.6); building(b,s,z+d/2,7.2,d-.3,h,c,'nbld',w,(RN.choice(['coral','turq','goldD']),'gWarm','gGold')); r=['brickD','rose','turqD'][(i+v)%3]
                b.add([(x-4,h+.4,z),(x+4,h+.4,z),(x+4,h+.4,z+d),(x-4,h+.4,z+d),(x,h+3,z+.3),(x,h+3,z+d-.3)],[(0,1,4),(1,2,5,4),(2,3,5),(3,0,4,5)],r); z+=d;i+=1
        for z in(4,17,30): lamp(b,s,z+(s>0)*5,'dark','gWarm')
        for z in(11,24,37): tree(b,s*5.6,z,.85,('turqD','teal','turq'))
        bench(b,s,20)
    if v==1:
        b.quad((-100,.2,0),(-9,.2,0),(-9,.2,40),(-100,.2,40),'navy'); rail(b,-8.2,'lilac',1.1); [b.quad((x,.22,z),(x+.8,.22,z),(x+.8,.22,z+.12),(x,.22,z+.12),'gWin') for x,z in[(-RN.uniform(11,40),RN.uniform(0,40)) for _ in range(26)]]
        n=14; R=9; cx,cy,cz=-27,10.5,20
        g=b.at(cx,cy,cz,90); g.ring(0,0,0,R,.22,'gPink','z',36,6); g.ring(0,0,0,R*.62,.12,'gPurple','z',30,5)
        for i in range(n): a=2*math.pi*i/n; g.tube([(0,0,0),(R*math.cos(a),R*math.sin(a),0)],[.07,.07],'lilac',4); g.box(R*math.cos(a),R*math.sin(a)-1.5,0,1.1,1.1,1.0,['coral','gold','turq','lilac'][i%4],.15); g.box(R*math.cos(a),R*math.sin(a)-1.15,-.5,.8,.45,.06,'gWarm')
        [g.tube([(q,-10.4,k),(0,0,k*.4)],[.25,.18],'white',6) for q in(-5,5) for k in(-1.2,1.2)]
    if v!=1:
        for zz in(8,20,32):
            b.tube([(-8,6.6,zz),(-4,5.75,zz),(0,5.5,zz),(4,5.75,zz),(8,6.6,zz)],[.025]*5,'black',4)
            [b.ball(x,5.25+x*x*.0165,zz,.15,.19,.15,['gWarm','gPink','gGold','gCyan'][i%4],7,5) for i,x in enumerate([-6.6+q*1.2 for q in range(12)])]
    if v==2: b.box(-5.6,.14,14,1.5,1.0,2.6,'coral',.08); b.box(-5.6,2.4,14,2.0,.12,3.2,'gold',.04); [b.box(-5.6+i*.7,1.1,14+j*1.2,.07,1.35,.07,'white') for i in(-1,1) for j in(-1,1)]; [b.ball(-5.6+.3*(i%2),1.25,13.2+i*.32,.17,.17,.17,['orange','lime','red','gold'][i%4],7,4) for i in range(6)]
bpy.ops.wm.read_factory_settings(use_empty=True); os.makedirs(PREV,exist_ok=True); bpy.context.preferences.edit.use_global_undo=False
col=tex('CR_World',lambda i,c:c); glow=tex('CR_World_Glow',lambda i,c:c if i>=NG else [0,0,0])
MAT=bpy.data.materials.new('CR_World'); MAT.use_nodes=True; nt=MAT.node_tree; bs=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); bs.inputs['Roughness'].default_value=.7
for im,inp in((col,'Base Color'),(glow,'Emission Color')): t=nt.nodes.new('ShaderNodeTexImage'); t.image=im; t.interpolation='Closest'; nt.links.new(t.outputs[0],bs.inputs[inp])
bs.inputs['Emission Strength'].default_value=1.
ENV=[('Skyline',e_future),('Downtown',e_down),('Coast',e_coast),('Tropic',e_tropic),('Metro',e_metro),('RailYard',e_rail),('NeonCity',e_neon),('Moonlight',e_night)]
for i,(n,f) in enumerate(ENV):
    for v in range(3): RN=random.Random(i*10+v); b=B(); f(b,v); b.obj(f'Env_{n}_{v+1}','Environments')
RN=random.Random(1)
PR={'Veh_BusCoral':lambda b:bus(b,'coral','cream'),'Veh_BusTurq':lambda b:bus(b,'turq','gold'),'Veh_Truck':lambda b:truck(b,'blue','cream'),'Veh_TruckPurple':lambda b:truck(b,'gold','purple'),'Veh_Tram':lambda b:tram(b,'white','coral'),
'Veh_Car':lambda b:car(b,'coral'),'Veh_CarBlue':lambda b:car(b,'blue'),'Veh_Taxi':lambda b:car(b,'gold',True),'Veh_RampA':lambda b:rampv(b,'gold','coralD','turq'),'Veh_RampB':lambda b:rampv(b,'turq','gold','coral'),
'Obs_JumpA':jump_a,'Obs_JumpB':jump_b,'Obs_JumpC':jump_c,'Obs_SlideA':slide_a,'Obs_SlideB':slide_b,'Obs_SlideC':slide_c,'Obs_BlockA':block_a,'Obs_BlockB':block_b,'Obs_BlockC':block_c,
'Item_Coin':coin,'Pick_Magnet':lambda b:(bubble(b,'gPink'),magnet(b)),'Pick_Jetpack':lambda b:(bubble(b,'gCyan'),jet(b)),'Pick_Boots':lambda b:(bubble(b,'gGold'),boot(b.at(0,.12,-.05))),'Pick_X2':lambda b:(bubble(b,'gPurple'),x2(b)),
'Gear_Jetpack':jet,'Gear_Boot':lambda b:boot(b.at(0,0,0,0,.62)),'Gear_Magnet':lambda b:magnet(b.at(0,0,0,0,.6)),'Drone':drone,**{f'Board_{i+1}':(lambda b,i=i:board(b,i)) for i in range(5)}}
for n,f in PR.items(): b=B(); f(b); b.obj(n,'Props')
for n,(o,t) in ALL.items(): print('TRIS',n,t)
# ---------------- previews -----------------
sc=bpy.context.scene; cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.clip_end=400
L=bpy.data.objects.new('sun',bpy.data.lights.new('sun','SUN')); sc.collection.objects.link(L); W=bpy.data.worlds.new('w'); sc.world=W; W.use_nodes=True; bg=next(n for n in W.node_tree.nodes if n.type=='BACKGROUND')
sc.render.engine='BLENDER_EEVEE'; sc.view_settings.view_transform='Standard'; U=lambda x,y,z:V((-x,-z,y))
def look(p,t): cam.location=U(*p); cam.rotation_euler=(U(*t)-U(*p)).to_track_quat('-Z','Y').to_euler()
def render(cs,n,w,h): sc.render.resolution_x=w; sc.render.resolution_y=h; sc.render.filepath=os.path.join(PREV,n); bpy.ops.render.render(write_still=True); [bpy.data.objects.remove(c) for c in cs]
def put(n,x=0,y=0,z=0,ry=0): c=ALL[n][0].copy(); c.hide_render=False; c.location=U(x,y,z); c.rotation_euler=(0,0,math.radians(ry)); sc.collection.objects.link(c); return c
SK={'Skyline':(.55,.8,.95,3.4,1,.9),'Downtown':(.98,.74,.55,3.2,1,.8),'Coast':(.5,.83,.95,3.6,1,1),'Tropic':(.6,.88,.85,3.3,1,.9),'Metro':(.75,.8,.9,1.0,1,1.1),'RailYard':(.96,.7,.5,3.,1,.7),'NeonCity':(.14,.1,.3,.5,2,.8),'Moonlight':(.1,.16,.34,.7,2,.9)}
cam.data.angle=math.radians(62); L.rotation_euler=(math.radians(42),math.radians(12),math.radians(150))
for n,_ in ENV:
    r,g,bb,e,em,a=SK[n]; bg.inputs[0].default_value=(r**2.2,g**2.2,bb**2.2,1); bg.inputs[1].default_value=a; L.data.energy=e; bs.inputs['Emission Strength'].default_value=em*.8
    cs=[put(f'Env_{n}_{k%3+1}',0,0,k*40) for k in range(4)]+[put('Veh_BusCoral',-2.4,0,22),put('Obs_JumpA',0,0,17),put('Obs_SlideA',2.4,0,20)]+[put('Item_Coin',0,.85,8+i*1.6) for i in range(5)]
    look((0,3.9,1.0),(0,1.9,14)); render(cs,f'env_{n}.png',560,760)
bg.inputs[0].default_value=(.35,.42,.55,1); bg.inputs[1].default_value=.8; L.data.energy=3; bs.inputs['Emission Strength'].default_value=.7
cam.data.type='ORTHO'; cs=[]; row=[k for k in PR if k.startswith('Veh')]
for i,k in enumerate(row): cs.append(put(k,-13.5+(i%5)*6.2,(1-i//5)*5.6,0,0)); cs[-1].rotation_euler=(0,0,math.radians(-52))
cam.data.ortho_scale=33; look((0,10.5,-40),(0,4.4,0)); render(cs,'vehicles.png',1700,760)
cs=[put(k,-12+(i%9)*3.0,3.4*(1-i//9),0) for i,k in enumerate([k for k in PR if k.startswith('Obs')])]
for c in cs: c.rotation_euler=(0,0,math.radians(-25))
cam.data.ortho_scale=28; look((0,6,-40),(0,2.6,0)); render(cs,'obstacles.png',1700,560)
cs=[]
for i,k in enumerate([k for k in PR if k.split('_')[0] in('Item','Pick','Gear','Drone')]): cs.append(put(k,-6.8+i*1.7,2.3,0)); cs[-1].rotation_euler=(0,0,math.radians(-22 if k!='Drone' else 160))
for i in range(5): c=put(f'Board_{i+1}',-4.8+i*2.4,.2,0); c.rotation_euler=(math.radians(-55),0,math.radians(25)); cs.append(c)
cam.data.ortho_scale=16.4; look((0,2.4,-40),(0,1.25,0)); render(cs,'items.png',1700,520)
print('DONE')
