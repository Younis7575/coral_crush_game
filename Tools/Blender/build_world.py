"""Builds CoralRush environments and props. Authoring space is Unity's: X right, Y up, Z forward.
Run: blender -b --factory-startup -P build_world.py -- <Art dir> <preview dir> [--envs]"""
import bpy, bmesh, sys, math, os, random
from mathutils import Vector as V, Matrix as M
from mathutils.bvhtree import BVHTree
OUT,PREV=sys.argv[sys.argv.index('--')+1:][:2]
C="""white f7f5f0|cream ffe9c9|sand f0d199|sandD dcb377|coral ff6f5e|coralD d94a48|orange ff9138|gold ffc13b|goldD dd8f1c|yellow ffd84d|turq 1fb5ad|turqD 12807f|teal 0e6e80|cyan 45d6ee|sky 9fdcf2|blue 3d7fd0|navy 22305c|purple 7a48c9|purpleD 4d2a8c|lilac b99cec|pink ff7fb0|rose d8648f|leaf 4fb866|leafD 2f8f58|lime 9bd84a|palm 3aa96b|trunk 9b6b43|trunkD 6b4028|wood c98d55|brick c4654d|brickD 97463c|asphalt 4a5064|asphaltD 3a3f52|road2 5a5f78|walk c9c3c6|walkD a9a3ad|curb e6e0dc|grey 8b93a7|greyD 5a6078|steel b7c0d0|black 1b1b26|dark 2a2c40|glass 6fb3cf|glassD 3c6f93|sea 1ea7b8|seaD 13869f|foam d8f6f2|rock 8d8794|rockD 6c6676|rust a8583a|nroad 23223c|nwalk 37315a|nbld 2c2750|nbld2 3a2f6b|nbld3 1f2b52|red e23b3b|green 35c46a|dsand e9d7a8|dsand2 dcc48f|dsand3 cbb07c|slab d8cfae|slab2 c9bd9a|slab3 b9ac8b|marb a9c4c9|marb2 8fb0ba|marb3 7898a6|marbD 587886|moss 4f9c84|csl 4b3f86|csl2 41367a|csl3 382d6c|crk 5a4a9c|crkD 3b2f72|crkL 7a68c4|asl 1b2c4c|asl2 172542|asl3 213556|ark 24375c|arkD 142039|arkL 35507c|hot ff4f9a|mag d63fae|vio 9a4fe0|tang ff7a2f|lem ffd23f|kelp 3f9d5a|kelpD 256f4d|kelpL 86cf5e|aqua 3fd0c0|bluf 3b9cf0|bluD 2c5fc0|shk 6f8fb0|shkD 4b678c|shkL dfe9f2|wreck 8a5f42|wreckD 5f3f2e|rustD 7d3f2a|ylw ffc21f|ylwD e0951a""".split('|')
G="gWarm ffd58a|gCyan 5ff0ff|gPink ff62b8|gPurple a77bff|gLamp fff0c0|gRed ff5148|gGreen 6bff9c|gGold ffc94a|gWhite f2fbff|gWin ffcf7d|gTeal 3dffd0|gBlue 58a8ff|gHot ff4fb0|gOrange ff9a4a".split('|')
PAL=[c.split() for c in C]+[c.split() for c in G]; IDX={n:i for i,(n,_) in enumerate(PAL)}; NG=len(C); N=16
def tex(name,f):
    S=128; img=bpy.data.images.new(name,S,S); px=[0.,0.,0.,1.]*(S*S); k=S//N
    for i,(n,h) in enumerate(PAL):
        c=f(i,[int(h[j:j+2],16)/255 for j in(0,2,4)])
        for y in range(k):
            for x in range(k): o=((i//N*k+y)*S+i%N*k+x)*4; px[o:o+3]=c
    img.pixels=px; img.filepath_raw=os.path.join(OUT,name+'.png'); img.file_format='PNG'; img.save(); img.pack(); return img
DIRS=[V((math.cos(i*2.39996)*math.sqrt(1-((i+.5)/14)**2),math.sin(i*2.39996)*math.sqrt(1-((i+.5)/14)**2),(i+.5)/14)) for i in range(14)]
def bake(me,reach,kinds):
    """Soft shadows in corners and under objects, stored as vertex colour."""
    tree=BVHTree.FromPolygons([v.co for v in me.vertices],[tuple(q.vertices) for q in me.polygons]); at=me.color_attributes.new('AO','BYTE_COLOR','CORNER'); memo={}
    for q,kind in zip(me.polygons,kinds):
        for l in q.loop_indices:
            i=me.loops[l].vertex_index; co=me.vertices[i].co
            if kind==1: a=.62+.38*min(1,max(0,co.z)/1.2)
            else:
                n=me.vertices[i].normal if q.use_smooth else q.normal; key=(i,round(n.x,1),round(n.y,1),round(n.z,1)); a=memo.get(key)
                if a is None:
                    rot=V((0,0,1)).rotation_difference(n); o=co+n*.03+(q.center-co)*.04; hit=0; w=0
                    for d in DIRS:
                        r=tree.ray_cast(o,rot@d,reach); c=.3+d.z; w+=c
                        if r[0] is not None: hit+=c*(1-r[3]/reach)**.5
                    a=memo[key]=max(.22,1-.95*hit/w)
            at.data[l].color=(a,a,a,1)
class B:
    def __init__(s): s.v=[];s.f=[];s.c=[];s.s=[];s.t=[];s.k=[0];s.x=M.Identity(4)
    def add(s,vs,fs,col,smooth=False):
        b=len(s.v); s.v+=[s.x@V(v) for v in vs]
        for i,f in enumerate(fs): s.f.append([b+j for j in f]); s.c.append(col[i] if isinstance(col,(list,tuple)) else col); s.s.append(smooth); s.t.append(s.k[0])
    def at(s,x=0,y=0,z=0,ry=0,k=1,rx=0,rz=0):
        o=B(); o.v,o.f,o.c,o.s,o.t,o.k=s.v,s.f,s.c,s.s,s.t,s.k; R=lambda a,ax:M.Rotation(math.radians(a),4,ax)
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
        if cap: # own vertices for a hard edge, wound so that both ends face outwards
            keep=s.k[0]; s.k[0]=keep or 3; s.add(vs[:n],[tuple(range(n-1,-1,-1))],col); s.add(vs[-n:],[tuple(range(n))],col); s.k[0]=keep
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
        me=bpy.data.meshes.new(name); me.from_pydata([(-v.x,-v.z,v.y) for v in s.v],[],s.f); me.materials.append(MAT); [me.materials.append(FLORA) for _ in(0,) if 1 in s.t]; uv=me.uv_layers.new(name='UV')
        for p,c,sm,ty in zip(me.polygons,s.c,s.s,s.t):
            p.use_smooth=sm; p.material_index=1 if ty==1 else 0; i=IDX[c]
            for l in p.loop_indices: uv.data[l].uv=((i%N+.5)/N,(i//N+.5)/N)
        bm=bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table(); bmesh.ops.recalc_face_normals(bm,faces=[f for f in bm.faces if s.t[f.index]!=3])
        # Lone quads have no inside, so orient them toward the road (up, then inward, then toward the runner).
        for f in bm.faces:
            if s.t[f.index]==2:
                if f.normal.z<0: f.normal_flip()
            elif s.t[f.index]==0 and all(len(e.link_faces)==1 for e in f.edges):
                n=f.normal; c=f.calc_center_median()
                if (n.z<-.5) or (abs(n.z)<=.5 and abs(n.x)>.5 and n.x*c.x>0 and abs(c.x)>3) or (abs(n.y)>.5 and n.y<0): f.normal_flip()
        bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4]); bm.to_mesh(me); bm.free(); bake(me,2.6 if name[:3]=='Env' else .7,[1 if q.material_index==1 else 0 for q in me.polygons])
        o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o); os.makedirs(os.path.join(OUT,sub),exist_ok=True)
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,sub,name+'.fbx'),use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,bake_anim=False,mesh_smooth_type='FACE',colors_type='LINEAR'); o.hide_render=True
        ALL[name]=(o,sum(len(p.vertices)-2 for p in me.polygons)); return o
ALL={}
# ---------------- items -----------------
def coin(b): b.tube([(0,0,-.055),(0,0,.055)],[.36,.36],'gold',26); b.ring(0,0,0,.355,.055,'gGold','z',26,8); b.k[0]=3; [b.add([(0,.24*1,s*.075)]+[(.24*math.sin(a)*k,.24*math.cos(a)*k,s*.08) for a,k in[(i*math.pi/5,1 if i%2==0 else .45) for i in range(10)]],[tuple(range(10,0,-1)) if s<0 else tuple(range(1,11))],'gGold') for s in(-1,1)]; b.k[0]=0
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
def gem(b):
    n=8; R=[(.0,.0),(.0,.42)]; ring=lambda r,y:[(r*math.cos(2*math.pi*(i+.5)/n),y,r*math.sin(2*math.pi*(i+.5)/n)) for i in range(n)]
    vs=[(0,-.44,0)]+ring(.4,.1)+ring(.25,.32); f=[(0,1+i,1+(i+1)%n) for i in range(n)]+[(1+i,1+n+i,1+n+(i+1)%n,1+(i+1)%n) for i in range(n)]+[tuple(1+n+i for i in range(n))]
    b.add(vs,f,[('gHot','mag')[i%2] for i in range(n)]+[('pink','gHot','hot')[i%3] for i in range(n)]+['gPink'])
def shieldicon(b,z=0):
    P=[(0,.42),(.2,.36),(.36,.3),(.36,-.02),(.24,-.26),(0,-.44)]; O=P+[(-x,y) for x,y in P[-2:0:-1]]; n=len(O)
    for k,d,c,e in((1,.07,'white','steel'),(.8,.1,'bluf','bluD')): b.add([(x*k,y*k,z+s*d) for s in(-1,1) for x,y in O],[tuple(range(n)),tuple(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],[c,c]+[e]*n)
    for s in(-1,1): b.box(0,-.2,z+s*.11,.09,.42,.03,'gCyan'); b.box(0,-.03,z+s*.11,.34,.09,.03,'gCyan')
def rocket(b): b.tube([(0,-.3,0),(0,-.2,0),(0,.1,0),(0,.3,0),(0,.46,0)],[.12,.17,.18,.12,.01],'white',14); b.tube([(0,.22,0),(0,.32,0),(0,.47,0)],[.155,.11,.005],'coral',14); b.ring(0,-.18,0,.17,.03,'gold','y',14,5); b.ball(0,.08,-.17,.07,.07,.03,'gCyan',10,5); b.ball(0,.08,.17,.07,.07,.03,'gCyan',10,5); [b.prism([(-.0,-.3),(-.0,.0),(.0,.0)],0,0,'coral') if False else b.at(0,0,0,a).box(.23,-.32,0,.14,.26,.05,'coral',.02) for a in(0,120,240)]; b.tube([(0,-.3,0),(0,-.52,0)],[.1,.01],'gOrange',10)
# ---------------- reef life: static pieces and swaying plants -----------------
def R(a,c): return RN.uniform(a,c)
def rock(b,x,y,z,rx,ry,rz,c,n=7,m=4):
    """Faceted boulder."""
    q=[1+.32*(RN.random()-.5) for _ in range((m+1)*n)]; vs=[]
    for i in range(m+1):
        a=-1.3+2.6*i/m
        for k in range(n): t=2*math.pi*(k+.5*(i%2))/n; w=q[i*n+k]; vs.append((x+math.cos(a)*math.cos(t)*rx*w,y+math.sin(a)*ry*w,z+math.cos(a)*math.sin(t)*rz*w))
    b.add(vs,[(i*n+k,i*n+(k+1)%n,(i+1)*n+(k+1)%n,(i+1)*n+k) for i in range(m) for k in range(n)]+[tuple(range(n)),tuple(range(m*n,m*n+n))],c)
def branch(b,x,y,z,k,c,tip,d=3):
    """Staghorn coral."""
    def grow(p,dr,r,l,n):
        q=p+dr*l; b.tube([p,p.lerp(q,.5)+V((R(-.05,.05),0,R(-.05,.05)))*k,q],[r,r*.85,r*.66],c if n else tip,5,n==0)
        if n: [grow(q,(dr+V((R(-.9,.9),R(.0,.5),R(-.9,.9)))).normalized(),r*.68,l*R(.6,.82),n-1) for _ in range(2 if n<d else 3)]
    grow(V((x,y,z)),V((R(-.15,.15),1,R(-.15,.15))).normalized(),.15*k,.55*k,d)
def brain(b,x,y,z,k,c,c2): b.ball(x,y+.2*k,z,k,.8*k,k,c,12,6); [b.at(x,y+.2*k,z,i*45).ring(0,0,0,k*.985,.05*k,c2,'z',14,4,12,168) for i in range(4)]
def sponge(b,x,y,z,k,c,g):
    for i in range(RN.choice([3,4,5])): a=i*1.4+R(0,.6); r=R(.13,.2)*k; h=R(.6,1.7)*k; px,pz=x+math.cos(a)*.3*k,z+math.sin(a)*.3*k; b.tube([(px,y,pz),(px+math.cos(a)*.1*k,y+h*.6,pz+math.sin(a)*.1*k),(px+math.cos(a)*.16*k,y+h,pz+math.sin(a)*.16*k)],[r*.75,r,r*1.18],c,8); b.ball(px+math.cos(a)*.16*k,y+h,pz+math.sin(a)*.16*k,r*.85,.05*k,r*.85,g,8,3)
def table(b,x,y,z,k,c,c2):
    h=y
    for i in range(3): h+=R(.35,.55)*k; r=(1.1-.27*i)*k; q=R(-.2,.2)*k; b.tube([(x,h-.5*k,z),(x+q,h,z)],[.13*k,.1*k],c2,6); b.tube([(x+q,h,z),(x+q,h+.1*k,z)],[r*.85,r],c,11)
def fan(b,x,y,z,k,c,c2,ry=None):
    b.k[0]=1; g=b.at(x,y,z,R(-50,50) if ry is None else ry); n=9
    pts=[(math.sin(-1.15+2.3*i/n)*k*(1+.12*(i%2)),math.cos(-1.15+2.3*i/n)*k*1.25*(1+.12*(i%2))+.1,.06*math.sin(i*2)) for i in range(n+1)]
    for q,cc in((1,c),(.72,c2)): vs=[(0,0,0)]+[(px*q,py*q,pz-(.02 if q<1 else 0)) for px,py,pz in pts]; g.add(vs,[(0,i+1,i+2) for i in range(n)],cc)
    b.k[0]=0
def kelp(b,x,y,z,h,c,c2,w=.2):
    b.k[0]=1; a=R(0,3); dx,dz=math.cos(a)*w,math.sin(a)*w; n=max(4,int(h/.8)); vs=[]
    for i in range(n+1): t=i/n; q=1 if 0<i<n else .25; o=math.sin(i*1.3+a)*.14; vs+=[(x-dx*q+o,y+t*h,z-dz*q),(x+dx*q+o,y+t*h,z+dz*q)]
    b.add(vs,[(2*i,2*i+1,2*i+3,2*i+2) for i in range(n)],[(c,c2)[i%2] for i in range(n)]); b.k[0]=0
def grass(b,x,y,z,k,c,n=7):
    b.k[0]=1
    for i in range(n): a=R(0,6.28); d=R(.05,.3)*k; h=R(.35,.95)*k; px,pz=x+math.cos(a)*d,z+math.sin(a)*d; b.add([(px-.045*k,y,pz),(px+.045*k,y,pz),(px+math.cos(a)*.18*k,y+h,pz+math.sin(a)*.18*k)],[(0,1,2)],c if i%3 else 'kelpL')
    b.k[0]=0
def anemone(b,x,y,z,k,c,g):
    b.cyl(x,y,z,.26*k,.22*k,c,9,.32*k); b.k[0]=1
    for i in range(9): a=i*2.4; r=.24*k*math.sqrt((i+.5)/9); d=V((math.cos(a),0,math.sin(a))); p=V((x,y+.2*k,z))+d*r; q=p+d*.16*k+V((0,.42*k,0)); b.tube([p,(p+q)/2+d*.04*k,q],[.05*k,.045*k,.03*k],c,4,False); b.ball(q.x,q.y,q.z,.06*k,.06*k,.06*k,g,5,3)
    b.k[0]=0
def star(b,x,y,z,k,c): b.add([(x,y+.1*k,z)]+[(x+math.sin(i*math.pi/5)*k*(.42 if i%2==0 else .16),y+.02,z+math.cos(i*math.pi/5)*k*(.42 if i%2==0 else .16)) for i in range(10)],[(0,i+1,(i+1)%10+1) for i in range(10)],c)
def shell(b,x,y,z,k,c): [b.at(x,y,z,R(0,360),k,-35).ball((i-2)*.09,.16-.035*abs(i-2),0,.07,.2-.03*abs(i-2),.05,c if i%2 else 'white',6,4) for i in range(5)]
def crystal(b,x,y,z,h,r,c,c2,tilt=0,ry=0):
    g=b.at(x,y,z,ry,1,0,tilt); n=6; ring=lambda q,yy:[(q*math.cos(2*math.pi*i/n),yy,q*math.sin(2*math.pi*i/n)) for i in range(n)]
    g.add(ring(r*.8,-.2*h)+ring(r,h*.72)+[(0,h,0)],[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]+[(n+i,n+(i+1)%n,2*n) for i in range(n)]+[tuple(range(n))],[(c,c2)[i%2] for i in range(n)]+[(c2,c)[i%2] for i in range(n)]+[c2])
def cluster(b,x,y,z,k,c,c2,n=6):
    for i in range(n): a=i*2.4; d=.28*k*math.sqrt(i); crystal(b,x+math.cos(a)*d,y,z+math.sin(a)*d,k*R(.8,1.25)*(1.7-.16*i),k*.2*(1.25-.09*i),c,c2,-math.degrees(.09*i)*1.6,-math.degrees(a))
def column(b,x,y,z,h,c,c2,r=.42,broken=False):
    b.box(x,y,z,r*2.9,.28,r*2.9,c2,.04); b.cyl(x,y+.28,z,r*1.25,.2,c,12); b.tube([(x,y+.46,z),(x,y+h*.5,z),(x,y+h,z)],[r,r*.96,r*.84],c,12); [b.ring(x,y+.46+(h-.5)*i/4,z,r*(.99-.035*i),.035,c2,'y',12,4) for i in range(1,4)]
    if broken: rock(b,x,y+h,z,r*.85,.22,r*.85,c2,7,3)
    else: b.cyl(x,y+h,z,r*.9,.22,c2,12,r*1.4); b.box(x,y+h+.2,z,r*3,.25,r*3,c,.04)
def arch(b,z,c,c2,g,R0=5.6,y=6.0,w=1.5,runes=True):
    """Ruined arch across the whole track."""
    for s in(-1,1): b.box(s*R0,0,z,1.5,y,w+.3,c,.08,c2); b.box(s*R0,y-.2,z,1.9,.35,w+.6,c2,.06)
    n=13
    for i in range(n):
        a=math.pi*(i+.5)/n; h=b.at(math.cos(a)*R0,y+math.sin(a)*R0*.92,z,0,1,0,math.degrees(a)-90); h.box(0,-.62,0,1.3,1.22,w*(1.12 if i==n//2 else 1),c if i%2 else c2,.07)
        if runes and i%2: h.box(0,-.25,-w*.5-.03,.3,.42,.06,g,.02)
    h=b.at(0,y+R0*.92,z); h.box(0,-.2,0,1.8,1.1,w*1.3,c2,.1); h.tube([(0,.35,-w*.68),(0,.35,-w*.6)],[.34,.34],g,6)
def house(b,x,z,w,d,h,c,c2,g,side,roof=0):
    b.box(x,0,z,w,h,d,c,.06); b.box(x,h,z,w+.5,.35,d+.5,c2,.05); ix=x-side*(w/2+.03)
    for f in range(max(1,int((h-1.6)/2.3))):
        y=1.5+f*2.3
        for i in range(max(1,int(d/2.1))): k=max(1,int(d/2.1)); zc=z-d/2+(i+.5)*d/k; cc=g if RN.random()<.42 else 'marbD'; b.quad((ix,y,zc-.38),(ix,y,zc+.38),(ix,y+1.0,zc+.38),(ix,y+1.0,zc-.38),cc); b.add([(ix,y+1.0,zc-.38),(ix,y+1.0,zc+.38),(ix,y+1.42,zc)],[(0,1,2)],cc)
        for i in range(max(1,int(w/2.3))): k=max(1,int(w/2.3)); xc=x-w/2+(i+.5)*w/k; zz=z-d/2-.03; cc=g if RN.random()<.4 else 'marbD'; b.quad((xc-.38,y,zz),(xc+.38,y,zz),(xc+.38,y+1.2,zz),(xc-.38,y+1.2,zz),cc)
    if roof==0: r=min(w,d)*.46; b.tube([(x,h+.3+math.sin(a)*r*1.1,z) for a in[.0,.35,.7,1.05,1.35,1.55]],[r*math.cos(a)+.02 for a in[.0,.35,.7,1.05,1.35,1.55]],c2,14); b.cyl(x,h+.3+r*1.05,z,.12,1.5,'gold',6,.02)
    elif roof==1: b.tube([(x,h+.3,z),(x,h+.3+w*1.15,z)],[w*.56,.03],c2,8); b.ball(x,h+.4+w*1.15,z,.18,.18,.18,g,6,4)
    elif roof==2: [column(b,x+(i-.5)*w*.6,h+.3,z+(j-.5)*d*.6,2.2,c,c2,.22,RN.random()<.5) for i in(0,1) for j in(0,1)]
def spire(b,x,z,r,h,c,c2,g):
    b.tube([(x,0,z),(x,h*.7,z)],[r,r*.8],c,10); b.tube([(x,h*.7,z),(x,h*.74,z),(x,h*.76,z)],[r*.8,r*1.12,r*1.05],c2,10); b.tube([(x,h*.76,z),(x,h,z)],[r*1.0,.04],c2,10); b.ball(x,h,z,.22,.22,.22,g,6,4)
    for y in range(3,int(h*.66),3): [b.box(x+math.cos(a)*r*.93,y,z+math.sin(a)*r*.93,.34,.95,.34,g if RN.random()<.6 else 'marbD') for a in(0,1.57,3.14,4.71)]
# ---------------- ground -----------------
def hgt(x,z,amp):
    t=2*math.pi*z/40; d=max(0,abs(x)-5.2); return amp*(min(1,d/7)*(.55+.45*math.sin(t*2+x*.55)+.35*math.cos(t*3-x*.31))+max(0,abs(x)-13)*.17*(1.1+.5*math.sin(t+x*.21)))-.06
def terrain(b,cs,amp=1.):
    """Dunes beside the track. The height repeats every 40 m, so all pieces join without a seam."""
    xs=[3.7,4.4,5.4,6.8,8.6,11,14,18,23,30,40]; nz=16; b.k[0]=2
    for s in(-1,1):
        vs=[(s*x,hgt(s*x,40*j/nz,amp) if i else -.02,40*j/nz) for i,x in enumerate(xs) for j in range(nz+1)]; w=nz+1; fs=[];cl=[]
        for i in range(len(xs)-1):
            for j in range(nz): fs.append((i*w+j,i*w+j+1,(i+1)*w+j+1,(i+1)*w+j)); cl.append(cs[(i*7+j*5+(i*j)%3+(s>0))%len(cs)])
        b.add(vs,fs,cl,True)
    b.k[0]=0
def path(b,cs,gap,line,edge,kerb,glow):
    b.quad((-3.75,-.03,0),(3.75,-.03,0),(3.75,-.03,40),(-3.75,-.03,40),gap); b.k[0]=2
    for l in(-1,0,1):
        for j in range(16):
            z=j*2.5; o=.03; e=.1; c=cs[(j*5+l*3+j//3)%len(cs)]; q=[[(l*2.4-1.2+m,y,z+m),(l*2.4+1.2-m,y,z+m),(l*2.4+1.2-m,y,z+2.5-m),(l*2.4-1.2+m,y,z+2.5-m)] for m,y in((o,-.045),(e,0))]
            b.add(q[0]+q[1],[(4,5,6,7)]+[(i,(i+1)%4,4+(i+1)%4,4+i) for i in range(4)],c)
            if (j*7+l*5)%9==0: # carved ornament
                cx,cz=l*2.4,z+1.25; r=lambda k,n:[(cx+math.sin(6.2832*i/n)*k*(1 if i%2==0 else .5),.008,cz+math.cos(6.2832*i/n)*k*(1 if i%2==0 else .5)) for i in range(n)]
                b.add([(cx,.008,cz)]+r(.72,16),[(0,i+1,(i+1)%16+1) for i in range(16)],kerb[0]); b.add([(cx,.014,cz)]+r(.34,8),[(0,i+1,(i+1)%8+1) for i in range(8)],glow)
    for s in(-1,1):
        for j in range(10): b.quad((s*1.2-.055,.014,j*4+.7),(s*1.2+.055,.014,j*4+.7),(s*1.2+.055,.014,j*4+2.6),(s*1.2-.055,.014,j*4+2.6),line)
        b.quad((s*3.62-.12,.012,0),(s*3.62+.12,.012,0),(s*3.62+.12,.012,40),(s*3.62-.12,.012,40),edge)
    b.k[0]=0
    for s in(-1,1):
        for j in range(16): b.box(s*(4.0+R(-.04,.04)),-.05,j*2.5+1.25,R(.42,.56),R(.24,.4),2.35,RN.choice(kerb),.07)
        for j in range(5): b.box(s*4.0,.3,j*8+4,.26,.16,.26,glow,.05)
CORAL=[('coral','cream'),('hot','pink'),('vio','lilac'),('tang','gold'),('lem','white'),('mag','pink'),('aqua','white')]
def at_ground(x,z,amp): return hgt(x,z,amp)-.05
def garden(b,s,n,near,far,amp,big=1.):
    for i in range(n):
        x=s*R(near,far); z=R(.6,39.4); y=at_ground(x,z,amp); c,t=RN.choice(CORAL); k=R(.7,1.3)*big*(1+max(0,abs(x)-7)*.07); q=RN.random()
        if q<.24: branch(b,x,y,z,k,c,t,2 if abs(x)>9 else 3)
        elif q<.36: brain(b,x,y,z,k*.62,c,t)
        elif q<.5: sponge(b,x,y,z,k*.95,c,'gGold' if q<.43 else 'gPink')
        elif q<.6: table(b,x,y,z,k*.8,c,t)
        elif q<.76: fan(b,x,y,z,k*1.05,c,t)
        elif q<.86: anemone(b,x,y,z,k*1.1,c,RN.choice(['gGold','gPink','gTeal']))
        else: grass(b,x,y,z,k*1.3,'kelp',9)
def e_reef(b,v):
    A=1.; path(b,['slab','slab2','slab','slab3'],'dsand3','white','aqua',['slab2','slab3','dsand','coral'],'gGold'); terrain(b,['dsand','dsand','dsand2','dsand','dsand2'],A)
    for s in(-1,1):
        garden(b,s,17,5.0,8.6,A); garden(b,s,9,9.5,17,A,1.5)
        for i in range(7): x=s*R(4.7,8); z=R(0,40); (star if i%2 else shell)(b,x,at_ground(x,z,A)+.07,z,R(.7,1.1),RN.choice(['coral','tang','hot','lem']))
        for i in range(9): x=s*R(7,15); z=R(1,39); kelp(b,x,at_ground(x,z,A),z,R(3,7.5),'kelp','kelpD' if i%2 else 'kelpL',R(.18,.3))
        for i in range(6): x=s*R(15,27); z=i*6.8+R(0,4); rock(b,x,1.5,z,R(3,5),R(3.5,8.5),R(3,5),RN.choice(['turqD','teal','marbD'])); garden(b.at(0,0,z-20),s,1,abs(x)-4,abs(x)-3,A,2)
        for i in range(6): x=s*R(4.9,9); z=R(0,40); rock(b,x,.1,z,R(.4,.9),R(.3,.7),R(.4,.9),RN.choice(['marb2','marb3','dsand3']))
    if v==0: arch(b,20,'marb','marb2','gCyan'); [branch(b,s*6.4,1.8,18.9,1.1,'hot','pink') for s in(-1,1)]; [branch(b,x,11.4,20,.8,c,'white') for x,c in((-1.6,'coral'),(1.9,'vio'))]
    if v==1:
        g=b.at(-10.5,.5,20,14,1.25,0,-13); wreckhull(g,0,0,0,15,3.4,3.6); g.cyl(0,3,1,.16,7,'wreckD',7,.1); g.box(0,7.2,1,.16,.16,4.5,'wreckD'); [branch(b,-8.2+R(-.5,.5),.3,14+i*3,1.2,*CORAL[i]) for i in range(4)]
    if v==2:
        for z in(8,31): table(b,9.2,.4,z,2.4,'vio','lilac'); table(b,-9.6,.4,z+4,2.2,'tang','gold')
        b.at(8.7,.4,20,-30).ball(0,.9,0,1.9,.75,1.5,'lilac',12,5); b.at(8.7,.4,20,-30,1,-38).ball(0,1.7,1.2,1.9,.75,1.5,'pink',12,5); b.ball(8.2,1.45,19.7,.5,.5,.5,'gWhite',10,6)
def reef_more(b,v):
    if v==3: # coral gate
        for s in(-1,1):
            P=[(s*6.2,-.3,20),(s*6.8,4,20.2),(s*5.9,8.0,19.8),(s*3.2,11.0,20),(s*.1,11.9,20.1)]; b.tube(P,[1.05,.85,.72,.62,.55],'coral',9); [b.ring(x,y,z,.82,.09,'cream','y',12,4) for x,y,z in P[1:3]]; [branch(b,x,y-.1,z,1.25,*CORAL[(i+(s>0)*2)%5]) for i,(x,y,z) in enumerate(P[1:])]; sponge(b,s*7.6,.2,21,1.9,'vio','gPink'); sponge(b,s*7.2,.2,18,1.5,'lem','gGold')
        for i in range(5): b.tube([(-2.4+i*1.2,11.6,20),(-2.4+i*1.2,11.0-(i%2)*.4,20)],[.025,.025],'kelpD',4); b.ball(-2.4+i*1.2,10.9-(i%2)*.4,20,.2,.26,.2,('gPink','gGold','gTeal')[i%3],8,5)
    if v==4: # kelp forest and giant anemones
        for s in(-1,1):
            for i in range(26): x=s*R(5.2,12); z=R(.5,39.5); kelp(b,x,at_ground(x,z,1),z,R(6,12),'kelp','kelpD' if i%2 else 'kelpL',R(.25,.42))
            for i in range(3): anemone(b,s*R(6,8.5),.1,6+i*13+R(0,3),4.2,('hot','lem','aqua')[i],('gPink','gGold','gTeal')[i])
    if v==5: # research station
        g=b.at(-10.5,.4,20); g.cyl(0,0,0,4.3,.7,'white',18,4.0); g.ball(0,.8,0,3.6,3.5,3.6,'aqua',18,8); [g.ring(0,.9,0,3.68,.12,'white','y',20,5)]; [g.at(0,.9,0,a).ring(0,0,0,3.7,.11,'white','z',18,5,0,180) for a in(0,60,120)]; g.cyl(0,4.2,0,.45,.9,'tang',10); g.ball(0,5.4,0,.35,.35,.35,'gOrange',10,6)
        g.tube([(3.4,1.3,0),(5.2,1.2,-5),(5.0,1.1,-12)],[.75,.75,.75],'white',10); [g.ring(4.2,1.25,-2.5-i*3,.82,.1,'tang','z',12,5) for i in range(3)]; [g.ball(math.cos(a)*3.45,1.9,math.sin(a)*3.45,.42,.42,.42,'gWin',9,5) for a in(-1.1,-.4,.3)]
        h=b.at(9.5,1.0,17,-14); sub(h.at(0,0,-3),'ylw','ylwD','gCyan',7); [b.cyl(9.5+e*1.2,-.2,z,.14,1.5,'greyD',7) for e in(-1,1) for z in(15,20)]
def wreckhull(b,x,y,z,L,W,H,c='wreck',c2='wreckD'):
    """Broken wooden ship with planks and ribs; bow toward -Z."""
    n=9; m=7; prof=lambda t:min(1,.25+t*1.9)*(1 if t<.8 else 1-(t-.8)*1.1); rows=[]
    for i in range(n):
        t=i/(n-1); w=W/2*prof(t); up=H*(1+.35*(1-t)**3+.2*t**4); rows.append([(x+math.sin(a)*w*(1 if abs(a)<1.35 else 1.02),y+up*(1-math.cos(a))/1.22*1.0,z-L/2+L*t) for a in[-1.8+3.6*k/(m-1) for k in range(m)]])
    vs=[p for r in rows for p in r]; hole=lambda i,k:(i in(4,5) and k==4)
    b.add(vs,[(i*m+k,i*m+k+1,(i+1)*m+k+1,(i+1)*m+k) for i in range(n-1) for k in range(m-1) if not hole(i,k)],[(c,c2,c)[(k+i)%3] for i in range(n-1) for k in range(m-1) if not hole(i,k)])
    b.add([(p[0]*.97+x*.03,p[1]+.05,p[2]) for p in vs],[(i*m+k,(i+1)*m+k,(i+1)*m+k+1,i*m+k+1) for i in range(n-1) for k in range(m-1)],'wreckD'); b.box(x,y+H*.72,z+L*.08,W*.86,.12,L*.7,c); b.box(x,y+H*.72,z+L*.36,W*.8,H*.42,L*.2,c2,.05)
def city_more(b,v):
    if v==3: # arena
        for s in(-1,1):
            for i in range(9):
                a=math.radians(-72+i*18); x,z=s*(3.6+math.cos(a)*6.2),20+math.sin(a)*13
                if abs(x)>5.3: column(b,x,-.1,z,6.4,'marb','marb2',.42,RN.random()<.25)
            for k in range(3): b.ring(s*3.6,.2+k*.8,20,7.6+k*1.1,.5,('marb2','marb3','marb')[k],'y',18,4,-68 if s>0 else 112,68 if s>0 else 248)
            b.tube([(s*8.6,2.6,20),(s*8.6,4.2,20)],[.3,.7],'gold',10); b.ball(s*8.6,4.5,20,.5,.6,.5,'gCyan',9,6)
    if v==4: # shell fountains
        for s in(-1,1):
            x=s*8.4; b.cyl(x,-.1,20,3.0,.8,'marb2',18,2.7); b.cyl(x,.68,20,2.4,.08,'gCyan',18); b.cyl(x,.6,20,.5,2.2,'marb',10,.34); b.cyl(x,2.7,20,.5,.4,'marb',14,1.5); b.cyl(x,3.08,20,1.3,.06,'gCyan',14); [b.at(x,3.1,20,i*72).ball(0,.55,.45,.42,.75,.16,('pink','white')[i%2],9,5) for i in range(5)]; b.ball(x,3.9,20,.42,.42,.42,'gWhite',10,6)
            for z in(9,31): b.box(s*6.3,-.1,z,1.3,1.1,1.3,'marb2',.08); seahorse(b.at(s*6.3,2.5,z,90 if s<0 else -90,1.7),'gold','goldD')
    if v==5: # market street with lanterns
        for s in(-1,1):
            for i in range(4):
                z=5+i*9.6; x=s*6.7; c=('hot','aqua','tang','vio')[(i+(s>0))%4]; [b.cyl(x+e*1.1,-.1,z+f*1.3,.09,2.7,'gold',6) for e in(-1,1) for f in(-1,1)]; b.box(x,-.1,z,2.0,1.0,2.4,'wood',.05); [b.box(x+s*-.05,2.5+.12*(k%2),z-1.5+k*.6,2.9,.12,.6,c if k%2 else 'white',.03) for k in range(6)]; [b.ball(x-.6+k*.6,1.05,z+R(-.8,.8),.24,.24,.24,('coral','lem','gPink')[k],8,5) for k in range(3)]
        for z in(8,18,28,38):
            n=9; pts=[(-6.6+13.2*i/n,11.8-math.sin(math.pi*i/n)*1.1,z) for i in range(n+1)]; b.tube(pts,[.03]*(n+1),'greyD',4); [b.ball(x,y-.26,z,.2,.24,.2,('gGold','gPink','gCyan')[i%3],7,5) for i,(x,y,_) in enumerate(pts[1:-1])]; [b.cyl(s*6.6,-.1,z,.12,12.0,'marb2',7) for s in(-1,1)]
def e_city(b,v):
    A=.55; path(b,['marb','marb2','marb','marb3'],'marbD','gCyan','gold',['marb','marb2','moss'],'gCyan'); terrain(b,['marb3','moss','marb3','marbD','dsand3'],A)
    for s in(-1,1):
        for i in range(3):
            k=(i+v+(s>0))%3; z=6.6+i*13.3; h=[9,12.5,7][k]+R(0,2)
            house(b,s*(12.6+k),z,7,9,h,['marb2','marb','marb3'][k],['bluD','teal','turqD'][k],'gCyan' if (i+v)%2 else 'gWin',s,k)
            if k!=2: spire(b,s*(20+k*2),z+3,1.8,19+k*5+R(0,4),'marb3','bluD','gCyan')
        for i in range(4): column(b,s*5.7,-.1,3+i*10+(v%2)*2,[4.6,2.1,4.6,3.2][(i+v)%4],'marb','marb2',.38,(i+v)%4 in(1,3))
        for i in range(8): x=s*R(4.8,8); z=R(0,40); rock(b,x,.05,z,R(.3,.8),R(.25,.5),R(.3,.8),RN.choice(['marb2','marb3','moss']))
        garden(b,s,8,4.9,8.2,A,.9)
        for i in range(6): x=s*R(6.4,9); z=R(1,39); kelp(b,x,-.1,z,R(2.5,5.5),'kelpD','moss',.2)
    if v==0: arch(b,20,'marb','marb2','gCyan'); arch(b,23.2,'marb2','marb3','gGold',5.6,6.0,.8,False)
    if v==1:
        for s in(-1,1): # guardian statues
            x=s*8.0; b.box(x,-.1,20,3,1.5,3,'marb2',.1); b.tube([(x,1.4,20),(x,3.4,20),(x,5.1,20),(x,5.6,20)],[1.1,.8,1.15,.45],'marb',10); b.ball(x,6.4,20,.62,.78,.62,'marb',10,7); [b.at(x,6.95,20,a*60).box(.42,0,0,.16,.7,.16,'gold',.03) for a in range(6)]; b.tube([(x-s*1.35,1.4,19.3),(x-s*1.35,8.2,19.3)],[.09,.08],'gold',6); [b.tube([(x-s*1.35,7.6,19.3),(x-s*1.35+e*.5,7.9,19.3),(x-s*1.35+e*.5,9.1,19.3)],[.08,.08,.02],'gold',6) for e in(-1,1)]; b.tube([(x-s*1.35,8.1,19.3),(x-s*1.35,9.5,19.3)],[.08,.02],'gold',6); b.tube([(x-s*1.0,4.9,20),(x-s*1.35,4.0,19.4)],[.32,.22],'marb',7); [b.ball(x+e*.22,6.45,19.45,.1,.08,.06,'gCyan',6,4) for e in(-1,1)]
    if v==2:
        for z in(10,20,30): b.box(0,11.6,z,15,.7,1.6,'marb2',.08); [column(b,s*6.7,-.1,z,11.4,'marb','marb2',.55) for s in(-1,1)]; [b.box(x,11.1,z-.5,.5,.7,.06,'gCyan',.02) for x in(-3,0,3)]
        b.prism([(9,12.3),(31,12.3),(20,12.5)],-7.2,7.2,'marb3')
def mush(b,x,y,z,k,c,c2):
    b.tube([(x,y,z),(x+.12*k,y+1.4*k,z),(x,y+2.6*k,z)],[.34*k,.25*k,.22*k],'crkL',9); b.tube([(x,y+2.35*k,z),(x,y+2.55*k,z),(x,y+3.0*k,z),(x,y+3.45*k,z),(x,y+3.65*k,z)],[1.2*k,1.5*k,1.3*k,.75*k,.05*k],c2,14); b.cyl(x,y+2.34*k,z,1.2*k,.05*k,c,14); [b.ball(x+math.cos(a)*1.02*k,y+3.12*k,z+math.sin(a)*1.02*k,.2*k,.1*k,.2*k,c,7,4) for a in[i*1.05 for i in range(6)]]
def cave_more(b,v,G):
    if v==3: # open geodes
        for s in(-1,1):
            g=b.at(s*9.6,2.4,20,0 if s<0 else 180); vs=[]; n=12; m=7
            for i in range(m+1):
                a=math.pi*i/m-math.pi/2
                for k in range(n+1): t=math.pi*.5+math.pi*k/n; w=1+.12*((i*3+k)%2); vs.append((math.cos(a)*math.cos(t)*3.4*w,math.sin(a)*3.4*w,math.cos(a)*math.sin(t)*4.6*w))
            g.add(vs,[(i*(n+1)+k,i*(n+1)+k+1,(i+1)*(n+1)+k+1,(i+1)*(n+1)+k) for i in range(m) for k in range(n)],'crkL'); g.add([(q[0]*.86+.05,q[1]*.86,q[2]*.86) for q in vs],[(i*(n+1)+k,(i+1)*(n+1)+k,(i+1)*(n+1)+k+1,i*(n+1)+k+1) for i in range(m) for k in range(n)],'vio' if s<0 else 'bluf')
            for i in range(11): a=R(-1.1,1.1); t=R(2.0,4.3); crystal(g,math.cos(a)*math.cos(t)*2.7,math.sin(a)*2.7,math.cos(a)*math.sin(t)*3.6,R(.9,1.7),.26,*G[(i+(s>0))%4],-90+R(-25,25),math.degrees(-t)+180)
    if v==4: # mushroom forest
        for s in(-1,1): [mush(b,s*x,-.2,z,k,*c) for x,z,k,c in((7.4,7,1.5,('gTeal','aqua')),(9.8,15,2.3,('gHot','hot')),(6.6,22,1.1,('gBlue','bluf')),(8.8,29,2.0,('gPurple','vio')),(6.9,36,1.35,('gTeal','aqua')))]
    if v==5: # crystal bridge
        for i in range(12): a=math.pi*(i+.5)/12; b.at(math.cos(a)*9.6,2.4+math.sin(a)*9.8,20,0,1,0,math.degrees(a)-90).box(0,-.6,0,2.7,1.3,3.4+R(-.3,.5),('crk','crkL','csl')[i%3],.14)
        for i,a in enumerate((.35,.8,1.25,1.57,1.9,2.35,2.8)): cluster(b.at(math.cos(a)*8.9,2.4+math.sin(a)*9.1,18.6,0,.7,0,math.degrees(a)+90),0,0,0,1,*G[i%4],n=4)
        [crystal(b,s*8.2,-.3,z,R(4.5,6.5),.8,*G[(z//9)%4],s*-16,0) for s in(-1,1) for z in(6,33)]
def e_cave(b,v):
    A=.9; path(b,['csl','csl2','csl','csl3'],'crkD','gPink','gPurple',['crk','crkD','crkL'],'gHot'); terrain(b,['crk','crkD','crk','csl2'],A); G=[('gPink','hot'),('gCyan','bluf'),('gPurple','vio'),('gTeal','aqua')]
    for s in(-1,1):
        for i in range(7): z=i*6.2+R(0,2); rock(b,s*R(14,17),4,z,R(4,5.5),R(7,11),R(4,5.5),RN.choice(['crk','crkD','csl2']),8,5)
        for i in range(8): x=s*R(5.2,10); z=i*5+R(0,3); cluster(b,x,at_ground(x,z,A),z,R(.6,1.35)*(1+(abs(x)-5)*.16),*RN.choice(G),n=RN.choice([4,5,6]))
        for i in range(5): x=s*R(5,8); z=R(0,40); rock(b,x,.1,z,R(.4,1),R(.4,.9),R(.4,1),'crkL')
        for i in range(6):
            x,z=s*R(4.8,8.5),R(0,40); y=at_ground(x,z,A); k=R(.5,1.2); b.tube([(x,y,z),(x+.05,y+.7*k,z)],[.09*k,.07*k],'crkL',6); b.tube([(x+.05,y+.62*k,z),(x+.05,y+.7*k,z),(x+.05,y+1.0*k,z)],[.46*k,.44*k,.08*k],RN.choice(['gTeal','gBlue','gHot']),9)
        for i in range(7): x,z=s*R(4,13),R(0,40); h=R(1.8,4.6); y=11.5+R(0,2)-abs(x)*.12; b.tube([(x,y,z),(x,y-h*.5,z),(x,y-h,z)],[.65,.36,.02],'crk',7)
    b.k[0]=0; n=8; pts=[(math.cos(math.pi*i/n)*15.5,8.8+math.sin(math.pi*i/n)*5+.6*(i%2)) for i in range(n+1)]
    b.add([(x,y,z) for z in(0,10,20,30,40) for x,y in pts],[(j*(n+1)+i,j*(n+1)+i+1,(j+1)*(n+1)+i+1,(j+1)*(n+1)+i) for j in range(4) for i in range(n)],['crkD','csl2','crkD','csl3']*8)
    if v==0: [crystal(b,s*7.6,-.3,z,8.5,1.15,*G[k],-s*22 if False else s*24,0) for s,z,k in((-1,12,0),(1,28,1))]
    if v==1: [b.ring(0,1.6,20,9.7,.4,'crkL','z',22,6,-8,188)]+[crystal(b,math.cos(a)*6.3,1+math.sin(a)*6.3,20,1.7,.3,*G[i%4],0,0) if False else cluster(b.at(math.cos(a)*9.4,1.6+math.sin(a)*9.4,20,0,.62,0,math.degrees(a)+90),0,0,0,1,*G[i%4],n=4) for i,a in enumerate([.25,.7,1.15,1.6,2.05,2.5,2.9])]
    if v==2: b.box(-9.6,-.2,20,5,.5,22,'gTeal') if False else b.at(-8.8,.12,20).ball(0,0,0,3.0,.12,7,'gBlue',14,3); [cluster(b,-8.8+math.cos(a)*3.3,-.1,20+math.sin(a)*7.2,1.0,*G[i%4],n=4) for i,a in enumerate([.3,1.4,2.4,3.6,4.6,5.6])]
def abyss_more(b,v):
    if v==3: # tentacles of something large
        for s in(-1,1):
            for z,h in((8,8.4),(20,10.4),(32,8.8)):
                n=11; P=[]
                for i in range(n): t=i/(n-1); a=t*3.5; P.append((s*(8.8-2.6*math.sin(a*.75)*(1-.2*t)-t*1.2),-.4+h*math.sin(min(1.57,a*.72)),z+math.sin(a)*1.6)) if t<.75 else P.append((P[-1][0]+s*.42*math.cos((t-.75)*22),P[-1][1]-.42*math.sin((t-.75)*22+.6),P[-1][2]))
                r=[1.05*(1-i/(n-1))**.8+.08 for i in range(n)]; b.tube(P,r,'mag' if z==20 else 'purpleD',10)
                for i in range(1,n-3): b.ball(P[i][0]-s*r[i]*.86,P[i][1]-.1,P[i][2],r[i]*.22,r[i]*.34,r[i]*.34,'gHot' if i%2 else 'pink',7,4)
    if v==4: # trees of light
        for s in(-1,1):
            for z,k in((7,1.0),(20,1.35),(33,1.1)):
                x=s*8.4; b.tube([(x,-.3,z),(x-s*.3*k,2.6*k,z),(x-s*.9*k,5.2*k,z)],[.55*k,.36*k,.22*k],'arkL',8)
                for i in range(7): a=i*.9; q=V((x-s*.9*k+math.cos(a)*2.0*k,5.6*k+math.sin(i*2)*.5*k,z+math.sin(a)*2.0*k)); b.tube([(x-s*.9*k,5.0*k,z),q],[.16*k,.06*k],'arkL',5,False); b.tube([q,q-V((0,1.3*k,0))],[.025,.02],'bluD',4,False); g=('gTeal','gBlue','gPurple','gHot')[i%4]; b.ball(q.x,q.y,q.z,.36*k,.26*k,.36*k,g,8,5); b.ball(q.x,q.y-1.4*k,q.z,.16*k,.22*k,.16*k,g,7,4)
    if v==5: # sunken platform
        for s in(-1,1):
            for z in(12,28): b.cyl(s*7.2,-.3,z,.6,12.6,'rust',10); [b.ring(s*7.2,y,z,.64,.1,'rustD','y',12,4) for y in(2,5,8)]
            b.tube([(s*7.2,1,12),(s*7.2,9,28)],[.18,.18],'greyD',6); b.tube([(s*7.2,9,12),(s*7.2,1,28)],[.18,.18],'greyD',6); b.tube([(s*6.6,9.8,12),(s*5.4,8.9,12),(s*5.4,8.4,12)],[.07,.07,.07],'greyD',5); b.ball(s*5.4,8.2,12,.34,.3,.34,'gOrange',9,5)
            chain=[(s*(9.6+math.sin(i*.6)*.5),.1+i*.55,20+i*.12) for i in range(18)]; [b.at(*q,i%2*90).ring(0,0,0,.3,.08,'greyD','z',9,4) for i,q in enumerate(chain)]
        b.box(0,12.1,20,17,.6,19,'rustD',.1); [b.box(x,11.85,20,.4,.35,18.6,'rust') for x in(-6,-3,0,3,6)]; [b.box(x,11.7,z,.7,.12,.7,'gOrange',.03) for x in(-4.5,4.5) for z in(14,20,26)]
def e_abyss(b,v):
    A=1.15; path(b,['asl','asl2','asl','asl3'],'arkD','gTeal','gBlue',['ark','arkD','arkL'],'gTeal'); terrain(b,['ark','arkD','ark','asl2'],A)
    for s in(-1,1):
        for i in range(6): x=s*R(14,24); z=i*7+R(0,3); rock(b,x,2,z,R(3,5),R(5,12),R(3,5),RN.choice(['ark','arkD','arkL']),7,5)
        for i in range(4): # hydrothermal vents
            x,z=s*R(6.4,11),i*10+R(1,8); y=at_ground(x,z,A); h=R(1.6,4); b.tube([(x,y,z),(x+.1,y+h*.5,z),(x,y+h,z)],[.85,.5,.38],'arkL',7); b.ball(x,y+h,z,.3,.08,.3,'gOrange',7,3); b.tube([(x+.8,y,z+.5),(x+.8,y+h*.5,z+.5)],[.4,.24],'ark',6); b.ball(x+.8,y+h*.5,z+.5,.18,.06,.18,'gRed',6,3)
        for i in range(8): # lantern stalks
            x,z=s*R(4.8,10),R(0,40); y=at_ground(x,z,A); h=R(1.2,4.2); b.k[0]=1; b.tube([(x,y,z),(x+.1,y+h*.6,z),(x-s*.35,y+h,z)],[.07,.05,.035],'arkL',5,False); b.ball(x-s*.4,y+h-.12,z,.2,.26,.2,RN.choice(['gTeal','gBlue','gHot','gPurple']),7,5); b.k[0]=0
        for i in range(7): x,z=s*R(4.8,9),R(0,40); anemone(b,x,at_ground(x,z,A),z,R(.8,1.6),RN.choice(['bluD','purpleD','teal']),RN.choice(['gTeal','gBlue','gHot']))
        for i in range(6): x,z=s*R(4.8,12),R(0,40); branch(b,x,at_ground(x,z,A),z,R(.8,1.5),RN.choice(['purpleD','bluD','vio']),RN.choice(['gHot','gTeal','gBlue']),2)
        for i in range(6): x=s*R(4.9,9); z=R(0,40); rock(b,x,.05,z,R(.4,1),R(.3,.8),R(.4,1),'arkL')
    if v==0: # whale bones over the track
        for i in range(6):
            z=7+i*5; k=1-.05*abs(i-2)
            for s in(-1,1): b.tube([(s*5.9*k,-.2,z),(s*6.9*k,5.0,z+.3),(s*4.8*k,10.2*k,z+.4),(s*.4,12.4*k,z)],[.13,.24,.27,.22],'shkL',7)
        b.tube([(0,12.0,3),(0,12.5,20),(0,11.7,37)],[.35,.46,.3],'cream',7)
    if v==1: g=b.at(10.2,.2,20,-12,1.3,0,16); sub(g.at(0,0,-6),'rust','rustD','gOrange',12); [branch(b,8+R(-1,1),.2,13+i*4,1.1,'purpleD','gTeal',2) for i in range(4)]
    if v==2: arch(b,20,'arkL','ark','gTeal'); [b.ball(s*5.6,5.0,19,.3,.4,.3,'gHot',7,5) for s in(-1,1)]
# ---------------- obstacles: near edge at z=0 -----------------
def loft(b,rings,cf,n=12,smooth=True):
    """rings: (z, centre y, half width, half height); cf(ring, angle index) returns the colour. Capped."""
    vs=[(math.cos(2*math.pi*k/n)*rx,cy+math.sin(2*math.pi*k/n)*ry,z) for z,cy,rx,ry in rings for k in range(n)]; m=len(rings)
    b.add(vs,[(i*n+k,i*n+(k+1)%n,(i+1)*n+(k+1)%n,(i+1)*n+k) for i in range(m-1) for k in range(n)],[cf(i,k) for i in range(m-1) for k in range(n)],smooth); b.add(vs[:n],[tuple(range(n))],cf(0,0)); b.add(vs[-n:],[tuple(range(n))],cf(m-2,0))
def sub(b,c,c2,g,L=9):
    """Research submarine, 2.1 m wide and 2.6 m high."""
    loft(b,[(0,1.15,.35,.35),(.18,1.15,.72,.72),(.7,1.15,.98,.98),(1.6,1.15,1.04,1.04),(L-2.6,1.15,1.04,1.04),(L-1.2,1.2,.72,.75),(L-.35,1.25,.3,.32)],lambda i,k:c2 if i in(3,) and k in(0,5,6,11) else c,16)
    b.tube([(0,1.15,-.06),(0,1.15,.24)],[.58,.66],'greyD',18); b.ball(0,1.15,.1,.52,.52,.26,'gCyan',14,7); b.ring(0,1.15,.02,.6,.07,'gold','z',18,6)
    b.box(0,2.0,L*.42,.95,.6,2.3,c,.16); b.cyl(.2,2.55,L*.42,.05,.5,'steel',6); b.box(.2,3.0,L*.42-.1,.1,.1,.28,'steel'); b.box(0,.02,L*.45,1.3,.2,L*.6,'greyD',.05)
    for s in(-1,1):
        for i in range(4): z=2.4+i*1.35; b.tube([(s*.98,1.3,z),(s*1.06,1.3,z)],[.3,.3],'gold',12); b.tube([(s*1.05,1.3,z),(s*1.075,1.3,z)],[.22,.22],g,12)
        b.box(s*.75,1.05,L-.8,.85,.1,.8,c2,.03); b.ball(s*.62,.62,.35,.16,.16,.1,'gLamp',8,5)
    b.box(0,1.3,L-.8,.1,1.15,.8,c2,.03); b.ring(0,1.25,L-.12,.55,.06,'gold','z',16,5); [b.at(0,1.25,L-.1,0,1,0,a).box(0,.0,0,.18,.5,.05,'steel') for a in(0,120,240)]
def boat(b):
    wreckhull(b,0,0,4.5,9,2.1,2.15); b.box(0,1.9,4.9,1.6,.7,3.4,'wreckD',.05); b.box(0,2.5,4.9,1.8,.12,3.7,'wreck'); [b.box(s*.82,2.0,4.9,.06,.35,.6,'gWarm') for s in(-1,1)]; b.box(0,.6,.35,.2,1.6,.5,'gold',.08); [branch(b,s*.7,2.5,z,.3,c,'white',2) for s,z,c in((-1,3.4,'hot'),(1,6,'tang'))]
def wallrun(b,c,c2,g,moss='moss'):
    """Aqueduct wall, 9 m."""
    b.box(0,0,4.5,2.0,.4,9,c2,.05); [b.box(0,.4,.6+i*2.6,1.85,1.8,1.05,c,.06) for i in range(4)]; [b.box(0,1.3,1.9+i*2.6,1.7,.9,1.7,c2,.03) for i in range(3)]; b.box(0,2.15,4.5,2.1,.45,9,c,.07,c2); [b.box(0,.9,.06,.5,.7,.06,g,.02)]; [b.box(s*.95,2.2,.8+i*2.4,.08,.24,.7,g,.02) for s in(-1,1) for i in range(4)]
    [b.ball(R(-.8,.8),2.58,1+i*1.7,.35,.1,.5,moss,6,3) for i in range(4)]
def geode(b,c,c2,G):
    [rock(b,R(-.12,.12),.75,1.0+i*1.4,.98,1.0,1.0,(c,c2)[i%2],8,5) for i in range(6)]
    for i in range(9): crystal(b,(-.45,.1,.5)[i%3],1.15,.7+i*.95,1.35,.24,*G[i%len(G)],(14,0,-14)[i%3],0)
def ramp(b,c,c2,g,deck):
    b.prism([(0,0),(5,2.6),(5,0)],-1.0,1.0,c)
    for i in range(1,11): z=i*.5; b.at(0,z*.52+.0,z,0,1,-27.5).box(0,-.02,0,1.9,.07,.12,c2)
    for s in(-1,1): b.prism([(0,0),(0,.15),(5,2.75),(5,2.4)],s*1.0-.06,s*1.0+.06,c2)
    [b.at(0,1.3+k*.68,2.5+k*1.3,0,1,-27.5).add([(-.35,.06,-.3),(0,.06,.1),(.35,.06,-.3),(.35,.06,-.05),(0,.06,.35),(-.35,.06,-.05)],[(0,1,4,5),(1,2,3,4)],g) for k in(-1,0,1)]; deck(b.at(0,0,5))
def chest(b):
    b.box(0,0,.3,1.5,.42,.56,'wreck',.05); b.tube([(-.75,.44,.3),(.75,.44,.3)],[.29,.29],'wreck',12); [b.box(x,0,.3,.13,.44,.6,'gold',.02) or b.tube([(x-.065,.44,.3),(x+.065,.44,.3)],[.31,.31],'gold',12) for x in(-.6,0,.6)]; b.box(0,.3,0,.26,.28,.08,'gGold',.04); [b.tube([(x,.02,z),(x,.07,z)],[.12,.12],'gGold',8) for x,z in((-.86,.1),(.88,.12),(.8,.4))]
def hedge(b): [branch(b,-.75+i*.3,0,.3+(i%2)*.1,.5,*CORAL[i%7],d=2) for i in range(6)]; [rock(b,x,.12,.3,.3,.24,.26,'marb2') for x in(-.65,0,.65)]
def fallen(b,c='marb',c2='marb2'): b.tube([(-.95,.42,.3),(.95,.42,.3)],[.4,.4],c,12); [b.ring(x,.42,.3,.4,.05,c2,'x',12,4) for x in(-.6,0,.6)]; [b.tube([(s*.8,.42,.3),(s*.98,.42,.3)],[.47,.47],c2,12) for s in(-1,1)]; b.box(-.5,-.02,.32,.4,.12,.6,c2); b.box(.5,-.02,.32,.4,.12,.6,c2)
def urns(b): [(b.tube([(x,0,.3),(x,.18,.3),(x,.45,.3),(x,.66,.3),(x,.72,.3),(x,.84,.3)],[.13,.25,.29,.14,.12,.18],c,10),b.ring(x,.45,.3,.285,.025,'gold','y',12,4)) for x,c in((-.64,'tang'),(0,'bluD'),(.64,'tang'))]
def lowcrystal(b): [crystal(b,-.8+i*.32,0,.3+.08*(i%2),(.6,.85,.7)[i%3],.17,*[('gPink','hot'),('gCyan','bluf'),('gPurple','vio')][i%3],(8,-8)[i%2],0) for i in range(6)]; b.box(0,-.02,.3,1.9,.16,.6,'crkL',.06)
def ridge(b): [rock(b,-.68+i*.45,.25,.3,.36,.42,.32,('crkL','crk')[i%2]) for i in range(4)]; [(b.tube([(x,.4,.2),(x,.68,.2)],[.05,.05],'crkL',5),b.tube([(x,.64,.2),(x,.84,.2)],[.2,.03],'gTeal',8)) for x in(-.6,.15,.65)]
def urchins(b):
    for x in(-.62,0,.62):
        b.ball(x,.42,.3,.22,.22,.22,'purpleD',9,6)
        for i in range(16): a=math.acos(1-2*(i+.5)/16); t=i*2.4; d=V((math.sin(a)*math.cos(t),math.cos(a),math.sin(a)*math.sin(t))); p=V((x,.42,.3)); b.tube([p+d*.18,p+d*.45],[.035,.004],'gHot' if i%4==0 else 'vio',4,False)
def pipe(b): b.tube([(-1,.45,.3),(1,.45,.3)],[.32,.32],'rust',12); [b.tube([(x-.07,.45,.3),(x+.07,.45,.3)],[.41,.41],'rustD',12) for x in(-.85,0,.85)]; [b.box(x,0,.3,.2,.3,.4,'greyD',.03) for x in(-.55,.55)]; b.ball(.42,.62,.06,.12,.12,.06,'gTeal',8,4); b.ball(-.42,.62,.06,.12,.12,.06,'gTeal',8,4)
def posts(b,f): [f(s) for s in(-1,1)]
def sl_coral(b): posts(b,lambda s:b.tube([(s*1.0,0,.3),(s*1.05,1.2,.3),(s*.92,2.0,.3),(s*.5,2.42,.3)],[.17,.14,.13,.12],'coral',8)); b.tube([(-.6,2.42,.3),(0,2.52,.3),(.6,2.42,.3)],[.13,.14,.13],'coral',8); b.tube([(-1.0,1.32,.3),(0,1.22,.3),(1.0,1.32,.3)],[.12,.13,.12],'hot',8); [b.tube([(x,1.25,.3),(x+.05,1.9,.3),(x,2.45,.3)],[.09,.07,.08],('hot','tang','vio','lem')[i%4],6) for i,x in enumerate((-.66,-.22,.22,.66))]; [b.ball(x,1.62+.3*(i%2),.24,.15,.15,.1,('gGold','gPink')[i%2],7,4) for i,x in enumerate((-.44,0,.44))]
def sl_wood(b): posts(b,lambda s:b.box(s*.98,0,.3,.17,2.55,.2,'wreckD',.03)); [b.box(0,1.12+i*.46,.3,2.1,.32,.12,('wreck','wood','wreck')[i],.03) for i in range(3)]; b.box(0,2.5,.3,2.3,.16,.26,'wreckD',.03); b.ring(0,1.75,.2,.32,.07,'white','z',16,6); [b.at(0,1.75,.2,0,1,0,a).box(.32,-.09,0,.17,.18,.17,'coral',.03) for a in(0,90,180,270)]
def sl_stone(b): posts(b,lambda s:(b.box(s*.95,0,.3,.24,1.15,.4,'marb2',.04),b.box(s*.95,1.1,.3,.32,.12,.5,'gold',.02))); b.box(0,1.14,.3,2.14,1.1,.42,'marb',.06); b.box(0,2.2,.3,2.3,.24,.56,'marb2',.05); b.tube([(0,1.7,.07),(0,1.7,.1)],[.36,.36],'gold',16); b.tube([(0,1.7,.05),(0,1.7,.1)],[.26,.26],'gCyan',16); [b.box(s*.7,1.38,.07,.14,.64,.05,'gCyan',.02) for s in(-1,1)]
def sl_banner(b): posts(b,lambda s:(b.cyl(s*.98,0,.3,.09,2.6,'gold',8),b.ball(s*.98,2.68,.3,.14,.14,.14,'gGold',8,5))); b.box(0,2.35,.3,2.0,.12,.14,'gold',.02); [b.add([(-.88+i*.44,2.36,.25),(-.88+i*.44+.44,2.36,.25),(-.88+i*.44+.44,1.35,.25),(-.88+i*.44+.22,1.08,.25),(-.88+i*.44,1.35,.25)],[(0,1,2,3,4)],('bluD','vio')[i%2]) or b.add([(-.88+i*.44,2.36,.35),(-.88+i*.44+.44,2.36,.35),(-.88+i*.44+.44,1.35,.35),(-.88+i*.44+.22,1.08,.35),(-.88+i*.44,1.35,.35)],[(4,3,2,1,0)],('bluD','vio')[i%2]) for i in range(4)]; [b.box(-.66+i*.44,1.7,.23,.16,.22,.03,'gGold',.02) for i in range(4)]
def sl_stal(b): posts(b,lambda s:[rock(b,s*.98,.3+i*.6,.3,.2,.4,.24,('crk','crkL')[i%2],6,3) for i in range(4)]); rock(b,0,2.25,.3,1.15,.34,.34,'crkL',9,4); [crystal(b,-.75+i*.3,2.25,.3,(1.0,1.12,.9)[i%3],.13,*[('gPink','hot'),('gCyan','bluf')][i%2],180,0) for i in range(6)]
def sl_eel(b): posts(b,lambda s:(b.cyl(s*1.0,0,.3,.13,2.4,'arkL',8,.1),b.ball(s*1.0,2.5,.3,.17,.17,.17,'gTeal',8,5))); b.tube([(-1.0,1.5,.3),(-.6,1.72,.25),(-.2,1.4,.3),(.2,1.7,.3),(.6,1.42,.28),(.95,1.62,.2)],[.06,.15,.19,.2,.21,.17],'teal',9); b.tube([(-1.0,1.62,.3),(-.6,1.88,.25),(-.2,1.58,.3),(.2,1.9,.3),(.6,1.62,.28)],[.02,.05,.06,.06,.03],'gTeal',5); b.ball(.95,1.62,.12,.2,.17,.22,'teal',9,6); [b.ball(.95+e*.09,1.7,-.06,.05,.05,.03,'gGold',6,4) for e in(-1,1)]; b.box(0,2.2,.3,2.0,.12,.12,'arkL',.02); b.box(0,1.08,.3,2.0,.07,.1,'gTeal')
def sl_chain(b): posts(b,lambda s:b.box(s*.98,0,.3,.2,2.5,.24,'rustD',.03)); b.box(0,2.3,.3,2.1,.2,.26,'rust',.03); b.box(0,1.08,.3,2.1,.18,.2,'rust',.03); [b.ring(x,1.36+j*.24,.3,.09,.03,'steel','z' if j%2 else 'x',8,4) for x in(-.65,0,.65) for j in range(4)]; [b.box(-.33+i*.66,1.5,.24,.34,.4,.05,'gOrange',.02) for i in range(2)]
def octopus(b):
    b.ball(0,1.55,.85,.72,.85,.68,'vio',14,9); b.ball(0,.72,.8,.62,.4,.58,'vio',12,6); [b.ball(s*.27,1.45,.2,.2,.24,.12,'white',10,6) or b.ball(s*.25,1.43,.1,.1,.14,.06,'black',8,5) or b.ball(s*.22,1.5,.05,.035,.04,.02,'gWhite',5,3) for s in(-1,1)]; b.tube([(-.16,1.12,.2),(0,1.05,.16),(.16,1.12,.2)],[.03,.035,.03],'purpleD',5)
    for i in range(8): a=i*math.pi/4+.39; c,s_=math.cos(a),math.sin(a); b.tube([(c*.4,.65,.8+s_*.32),(c*.75,.28,.8+s_*.5),(c*.9,.12,.8+s_*.62),(c*.82,.34,.8+s_*.66)],[.2,.15,.11,.05],('vio','hot')[i%2],7)
    [b.ball(x,2.05+y,.34+z,.1,.07,.05,'pink',6,4) for x,y,z in((-.3,0,.05),(.05,.12,0),(.35,-.05,.08))]
def clam(b): b.ball(0,.55,.85,.95,.5,.7,'lilac',12,6); b.at(0,.75,1.2,0,1,-52).ball(0,.75,0,.95,.5,.7,'pink',12,6); b.ball(0,.95,.7,.75,.16,.5,'hot',12,4); b.ball(0,1.25,.6,.32,.32,.32,'gWhite',12,8); [b.ball(x,.62,.2,.16,.4,.14,'white',7,5) for x in(-.7,-.35,0,.35,.7)]
def head(b): b.box(0,0,.8,1.9,.35,1.45,'marb2',.06); b.box(0,.35,.8,1.55,1.35,1.2,'marb',.22); b.box(0,1.5,.8,1.75,.8,1.35,'marb2',.2); b.box(0,.95,.12,.3,.62,.28,'marb',.08); [b.box(s*.42,1.25,.17,.38,.24,.1,'gCyan',.04) for s in(-1,1)]; b.box(0,.55,.17,.75,.16,.1,'marbD',.03); b.box(0,2.2,.8,.34,.4,1.5,'gold',.08); b.ball(.6,.4,.1,.3,.14,.14,'moss',7,4)
def stump(b): column(b,0,0,.8,1.9,'marb','marb2',.62,True); [b.ring(0,y,.8,.64,.05,'gCyan','y',14,4) for y in(.9,1.4)]; b.box(0,.1,.8,1.9,.3,1.4,'marb3',.06)
def bigcrystal(b): cluster(b,0,.1,.8,1.25,'gPink','hot',7); b.box(0,-.05,.8,1.8,.3,1.4,'crkL',.1); cluster(b,-.55,.1,.5,.7,'gCyan','bluf',4); cluster(b,.6,.1,1.0,.7,'gPurple','vio',4)
def crystalrock(b): rock(b,0,.95,.8,.98,1.35,.72,'crk',9,6); [crystal(b,x,y,.35,.9,.2,*c,t,0) for x,y,c,t in((-.5,1.0,('gCyan','bluf'),35),(.45,1.4,('gTeal','aqua'),-30),(.05,1.9,('gPink','hot'),0),(.2,.5,('gPurple','vio'),-50))]
def vent(b): b.tube([(0,0,.8),(.05,.8,.8),(-.05,1.7,.8),(0,2.35,.8)],[.95,.72,.55,.5],'arkL',9); b.ball(0,2.35,.8,.42,.12,.42,'gOrange',9,4); [b.tube([(x,y,.8-.62+.05*y),(x*1.1,y+.35,.8-.6+.05*y)],[.07,.05],'gRed',5) for x,y in((-.3,.4),(.2,.7),(-.1,1.2),(.32,1.3))]; b.tube([(.6,0,.5),(.65,1.1,.5)],[.38,.26],'ark',7); b.ball(.65,1.1,.5,.2,.07,.2,'gOrange',7,3)
def mine(b):
    b.ball(0,1.35,.8,.82,.82,.7,'greyD',14,9); b.ring(0,1.35,.8,.83,.07,'rust','y',18,5); b.cyl(0,0,.8,.07,.6,'steel',6); b.box(0,0,.8,1.2,.2,1.0,'rustD',.05)
    for i in range(12): a=math.acos(1-2*(i+.5)/12); t=i*2.4; d=V((math.sin(a)*math.cos(t),math.cos(a),math.sin(a)*math.sin(t)*.85)); p=V((0,1.35,.8)); b.tube([p+d*.76,p+d*1.0],[.1,.07],'steel',6); q=p+d*1.02; b.ball(q.x,q.y,q.z,.08,.08,.08,'gRed',6,4)
def shark(b,c='shk',c2='shkL',L=4.2,y=.85,mouth=True,eye='white'):
    k=L/4.2; bl=lambda i,q:c2 if 7<=q%12<=10 else c
    loft(b,[(0,y+.12*k,.1*k,.1*k),(.22*k,y+.1*k,.32*k,.28*k),(.8*k,y+.04*k,.56*k,.5*k),(1.5*k,y,.62*k,.58*k),(2.4*k,y+.02*k,.42*k,.44*k),(3.3*k,y+.1*k,.17*k,.2*k),(3.8*k,y+.14*k,.07*k,.1*k)],bl,12)
    b.prism([(1.35*k,y+.45*k),(1.95*k,y+1.2*k),(2.15*k,y+1.12*k),(2.2*k,y+.38*k)],-.045*k,.045*k,c); b.prism([(3.5*k,y+.12*k),(4.15*k,y+.95*k),(4.32*k,y+.88*k),(3.95*k,y+.12*k),(4.2*k,y-.4*k),(4.02*k,y-.42*k)],-.04*k,.04*k,c)
    for s in(-1,1): b.add([(s*.45*k,y-.15*k,1.05*k),(s*1.25*k,y-.5*k,1.75*k),(s*1.15*k,y-.52*k,1.9*k),(s*.42*k,y-.2*k,1.65*k),(s*.45*k,y-.25*k,1.05*k),(s*.42*k,y-.3*k,1.65*k)],[(0,1,2,3),(4,5,2,1),(0,4,1),(3,2,5),(0,3,5,4)],c); b.ball(s*.36*k,y+.2*k,.42*k,.09*k,.11*k,.09*k,eye,8,6); b.ball(s*.4*k,y+.2*k,.35*k,.055*k,.075*k,.05*k,'black',7,5); [b.box(s*.6*k,y-.08*k,(1.0+.13*i)*k,.03,.28*k,.035*k,'shkD') for i in range(3)]; b.at(s*.36*k,y+.33*k,.42*k,0,1,0,-s*22).box(0,0,0,.22*k,.05*k,.2*k,c)
    if mouth: b.ball(0,y-.17*k,.36*k,.29*k,.15*k,.24*k,'coralD',10,5); [b.at(-.2*k+i*.08*k,y-.08*k,(.16+.05*abs(i-2.5))*k).add([(-.035*k,0,0),(.035*k,0,0),(0,-.1*k,-.01),(0,0,.05*k)],[(0,1,2),(0,2,3),(1,3,2),(0,3,1)],'white') for i in range(6)]
def minisub(b,c,c2,g): loft(b,[(0,.8,.3,.3),(.15,.8,.6,.58),(.7,.8,.85,.68),(2.6,.8,.85,.68),(3.6,.85,.4,.4),(4.0,.85,.2,.2)],lambda i,k:c2 if i==2 and k in(0,1,6,7) else c,14); b.ball(0,.95,.35,.58,.5,.5,'gCyan',12,7); b.ring(0,.9,.45,.66,.07,'gold','z',18,5); b.box(0,1.35,1.9,.5,.22,1.0,c2,.07); [b.box(s*.7,.75,3.4,.6,.08,.6,c2,.03) or b.ball(s*.6,.42,.3,.15,.15,.1,'gLamp',7,4) or b.tube([(s*.78,.35,1.0),(s*.78,.35,3.0)],[.17,.14],'greyD',8) for s in(-1,1)]; b.ring(0,.85,4.05,.42,.05,'gold','z',14,5)
def turtle(b,y=.75,k=1.):
    b=b.at(0,y,0,0,k); loft(b,[(1.0,.0,.3,.15),(1.3,.06,.75,.3),(2.1,.12,.92,.45),(2.9,.06,.68,.3),(3.3,.0,.22,.12)],lambda i,q:('moss','kelpD','kelp','moss')[(i+q//2)%4] if q<6 else 'dsand',12); b.tube([(0,.02,1.15),(0,.1,.7)],[.24,.2],'kelpL',9); b.ball(0,.16,.45,.27,.25,.34,'kelpL',11,7); [b.ball(s*.2,.24,.3,.06,.09,.06,'black',7,5) or b.ball(s*.22,.27,.26,.02,.025,.02,'gWhite',5,3) for s in(-1,1)]
    for s in(-1,1): b.add([(s*.6,.02,1.35),(s*1.7,-.12,1.9),(s*1.55,-.14,2.35),(s*.7,.0,1.9),(s*.6,-.06,1.35),(s*.7,-.08,1.9)],[(0,1,2,3),(4,5,2,1),(0,4,1),(3,2,5),(0,3,5,4)],'kelpL'); b.add([(s*.5,.0,2.8),(s*1.0,-.08,3.35),(s*.8,-.08,3.5),(s*.35,.0,3.1),(s*.5,-.07,2.8),(s*.35,-.07,3.1)],[(0,1,2,3),(4,5,2,1),(0,4,1),(3,2,5),(0,3,5,4)],'kelpL')
def manta(b,y=0,c='bluD',c2='shkL',g=None,k=1.):
    b=b.at(0,y,0,0,k); P=[(0,.0),(.35,.12),(.9,.55),(2.3,1.5),(1.2,1.6),(.55,2.2),(.12,2.6)]; O=P+[(-x,z) for x,z in P[:0:-1]]; n=len(O); hh=lambda x:.24*max(0,1-abs(x)/2.3)**1.2
    top=[(0,.3,1.1)]+[(x,hh(x)*.5,z) for x,z in O]; bot=[(0,-.2,1.1)]+[(x,-hh(x)*.35,z) for x,z in O]; b.add(top,[(0,i+1,(i+1)%n+1) for i in range(n)],c,True); b.add(bot,[(0,(i+1)%n+1,i+1) for i in range(n)],c2,True)
    b.tube([(0,.02,2.5),(0,.05,3.6),(0,.12,4.6)],[.06,.035,.01],c,5); [b.tube([(s*.22,.05,.15),(s*.3,.0,-.3)],[.09,.04],c,6) or b.ball(s*.42,.16,.35,.07,.07,.07,'black',6,4) for s in(-1,1)]
    if g: [b.ball(s*x,.13,z,.09,.03,.09,g,6,3) for s in(-1,1) for x,z in((.5,.9),(.9,1.1),(1.4,1.3),(.35,1.5))]
# ---------------- swimming animals: nose toward +Z -----------------
def fish(b,c,c2,st,k=1.):
    """Body is built along +Z, then the shader moves the tail."""
    cf=lambda i,q:st if i in(1,3) else (c2 if q>=6 else c); loft(b.at(0,0,0,0,k),[(.5,0,.03,.05),(.38,.0,.1,.17),(.18,.01,.14,.25),(-.02,.01,.13,.26),(-.2,0,.09,.18),(-.36,0,.035,.07)],cf,10); g=b.at(0,0,0,0,k)
    g.prism([(-.32,.0),(-.62,.24),(-.55,.0),(-.62,-.24)],-.015,.015,c2); g.prism([(.15,.22),(-.05,.42),(-.22,.36),(-.2,.15)],-.012,.012,c2); g.prism([(.05,-.22),(-.12,-.38),(-.2,-.17)],-.012,.012,c2)
    for s in(-1,1): g.ball(s*.1,.06,.34,.035,.05,.05,'white',7,5); g.ball(s*.125,.06,.355,.02,.032,.03,'black',6,4); g.add([(s*.12,-.04,.12),(s*.3,-.12,-.06),(s*.12,-.12,.02)],[(0,1,2),(2,1,0)],c2)
def school(b,c,c2,st,n=7): [fish(b.at(R(-1.5,1.5),R(-.9,.9),R(-1.8,1.8)+i*.1,R(-6,6),R(.75,1.15)),c,c2,st) for i in range(n)]
def jelly(b,c,g,k=1.):
    b=b.at(0,0,0,0,k); A=[1.5,1.15,.8,.45,.1,-.12]; b.tube([(0,math.sin(a)*.62,0) for a in A],[math.cos(a)*.75+.01 for a in A],c,14); b.ring(0,-.04,0,.74,.05,g,'y',18,5); b.ball(0,.14,0,.38,.3,.38,g,10,6)
    for i in range(8): a=i*math.pi/4; x,z=math.cos(a)*.6,math.sin(a)*.6; b.tube([(x,-.05,z),(x*1.05,-.7,z*1.05),(x*.8,-1.3,z*.8),(x*.95,-1.9,z*.95)],[.03,.025,.02,.006],c,4,False)
    for i in range(4): a=i*math.pi/2+.4; x,z=math.cos(a)*.2,math.sin(a)*.2; b.tube([(x,.0,z),(x*1.4,-.5,z*1.4),(x*.8,-1.1,z*.8)],[.11,.08,.02],g,5,False)
def seahorse(b,c,c2): b.tube([(0,-.75,.0),(0,-.62,.2),(0,-.45,.22),(0,-.25,.08),(0,.05,.0),(0,.35,.05),(0,.58,.12)],[.03,.05,.08,.13,.2,.15,.13],c,9); b.ball(0,.68,.18,.15,.16,.18,c,10,7); b.tube([(0,.65,.28),(0,.6,.55)],[.07,.055],c2,8); [b.ball(s*.12,.74,.24,.04,.05,.05,'black',6,4) for s in(-1,1)]; b.prism([(-.12,.25),(-.38,.15),(-.34,-.1),(-.12,-.12)],-.012,.012,c2); [b.box(0,.82-i*.18,.02-.05*i,.05,.12,.06,c2,.02) for i in range(5)]
def angler(b): b=b.at(0,0,0,0,1.5); loft(b,[(.7,-.05,.1,.12),(.55,.0,.4,.42),(.2,.02,.52,.55),(-.3,.02,.36,.4),(-.75,.02,.1,.14)],lambda i,q:'purpleD' if q<6 else 'arkL',12); b.prism([(-.65,.02),(-1.15,.4),(-1.0,.02),(-1.15,-.35)],-.02,.02,'vio'); b.prism([(.1,.5),(-.15,.8),(-.4,.35)],-.02,.02,'vio'); b.ball(0,-.18,.58,.32,.12,.14,'black',9,5); [b.tube([(x,-.12,.68-abs(x)*.4),(x,-.26,.7-abs(x)*.4)],[.025,.003],'white',4) for x in(-.22,-.11,0,.11,.22)]; [b.ball(s*.28,.2,.5,.1,.1,.08,'gGold',7,5) for s in(-1,1)]; b.tube([(0,.5,.3),(0,.85,.65),(0,.7,1.0)],[.035,.025,.02],'vio',5); b.ball(0,.62,1.05,.13,.13,.13,'gTeal',8,6)
def flipz(f):
    """Obstacles face the runner (-Z). Swimmers face +Z, so they are turned around."""
    def g(b): f(b.at(0,0,0,180))
    return g
def sphere(b): b.ball(0,0,0,1,1,1,'white',28,16)
bpy.ops.wm.read_factory_settings(use_empty=True); os.makedirs(PREV,exist_ok=True); bpy.context.preferences.edit.use_global_undo=False
col=tex('CR_World',lambda i,c:c); glow=tex('CR_World_Glow',lambda i,c:c if i>=NG else [0,0,0])
MAT=bpy.data.materials.new('CR_World'); MAT.use_nodes=True; nt=MAT.node_tree; bs=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); bs.inputs['Roughness'].default_value=.7
for im,inp in((col,'Base Color'),(glow,'Emission Color')): t=nt.nodes.new('ShaderNodeTexImage'); t.image=im; t.interpolation='Closest'; nt.links.new(t.outputs[0],bs.inputs[inp])
vc=nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name='AO'; mx=nt.nodes.new('ShaderNodeVectorMath'); mx.operation='MULTIPLY'; src=bs.inputs['Base Color'].links[0].from_socket; nt.links.new(src,mx.inputs[0]); nt.links.new(vc.outputs[0],mx.inputs[1]); nt.links.new(mx.outputs[0],bs.inputs['Base Color'])
bs.inputs['Emission Strength'].default_value=1.; FLORA=MAT.copy(); FLORA.name='CR_Flora'
G3=[('gPink','hot'),('gCyan','bluf'),('gPurple','vio')]
ENV=[('Reef',e_reef),('City',e_city),('Cave',e_cave),('Abyss',e_abyss)]
for i,(n,f) in enumerate(ENV):
    for v in range(6):
        RN=random.Random(i*10+v+3); b=B(); f(b,v); [reef_more,city_more,lambda b,v:cave_more(b,v,[('gPink','hot'),('gCyan','bluf'),('gPurple','vio'),('gTeal','aqua')]),abyss_more][i](b,v); b.obj(f'Env_{n}_{v+1}','Environments')
PR={
'Jump_Reef1':chest,'Jump_Reef2':hedge,'Slide_Reef1':sl_coral,'Slide_Reef2':sl_wood,'Block_Reef1':octopus,'Block_Reef2':clam,'Long_Reef1':lambda b:sub(b,'ylw','ylwD','gCyan'),'Long_Reef2':boat,'Move_Reef1':turtle,'Move_Reef2':lambda b:minisub(b,'tang','cream','gCyan'),
'Ramp_Reef':lambda b:ramp(b,'wreck','wreckD','gGold',lambda d:(wreckhull(d,0,0,4.5,9,2.05,1.7),d.box(0,2.3,4.5,2.1,.28,9,'wood',.04),[d.box(s*.95,.2,.6+i*2.6,.14,2.2,.2,'wreckD') for s in(-1,1) for i in range(4)])),
'Jump_City1':fallen,'Jump_City2':urns,'Slide_City1':sl_stone,'Slide_City2':sl_banner,'Block_City1':head,'Block_City2':stump,'Long_City1':lambda b:wallrun(b,'marb','marb2','gCyan'),'Long_City2':lambda b:sub(b,'bluf','bluD','gGold'),'Move_City1':shark,'Move_City2':lambda b:minisub(b,'ylw','bluD','gCyan'),'Ramp_City':lambda b:ramp(b,'marb2','marb','gCyan',lambda d:wallrun(d,'marb','marb2','gCyan')),
'Jump_Cave1':lowcrystal,'Jump_Cave2':ridge,'Slide_Cave1':sl_stal,'Slide_Cave2':lambda b:(sl_stal(b),b.box(0,1.12,.3,2.0,.1,.14,'gTeal')),'Block_Cave1':bigcrystal,'Block_Cave2':crystalrock,'Long_Cave1':lambda b:geode(b,'crk','crkL',G3),'Long_Cave2':lambda b:sub(b,'vio','purpleD','gPink'),'Move_Cave1':lambda b:shark(b,'vio','lilac',eye='gPink'),'Move_Cave2':lambda b:minisub(b,'hot','purpleD','gPink'),
'Ramp_Cave':lambda b:ramp(b,'crk','crkL','gPink',lambda d:([rock(d,0,.9,1.1+i*1.7,1.0,1.1,1.1,('crk','csl')[i%2],8,4) for i in range(5)],d.box(0,2.25,4.5,2.1,.33,9,'crkL',.08),[d.box(s*1.02,2.33,1+i*1.75,.05,.16,.8,'gCyan') for s in(-1,1) for i in range(5)])),
'Jump_Abyss1':urchins,'Jump_Abyss2':pipe,'Slide_Abyss1':sl_eel,'Slide_Abyss2':sl_chain,'Block_Abyss1':vent,'Block_Abyss2':mine,'Long_Abyss1':lambda b:sub(b,'rust','rustD','gOrange'),'Long_Abyss2':lambda b:(b.box(0,.1,4.5,2.05,2.45,8.8,'arkL',.08),[b.box(0,.2,.5+i*.9,2.12,2.25,.16,'ark') for i in range(10)],b.box(0,1.0,.04,1.3,.9,.08,'gTeal',.04),[b.box(s*1.07,1.7,4.5,.04,.14,8,'gTeal') for s in(-1,1)]),'Move_Abyss1':lambda b:shark(b,'arkL','shk',eye='gRed'),'Move_Abyss2':lambda b:minisub(b,'greyD','rust','gOrange'),
'Ramp_Abyss':lambda b:ramp(b,'greyD','rust','gTeal',lambda d:(d.box(0,.1,4.5,2.05,2.5,9,'arkL',.06),[d.box(0,.2,.5+i*.95,2.12,2.2,.16,'ark') for i in range(9)],[d.box(s*1.07,1.8,4.5,.04,.14,8.4,'gTeal') for s in(-1,1)])),
'Life_Clown':lambda b:school(b,'tang','tang','white',6),'Life_Tang':lambda b:school(b,'bluf','bluD','lem',7),'Life_Gold':lambda b:school(b,'lem','tang','lem',6),'Life_Glow':lambda b:school(b,'arkL','bluD','gTeal',7),'Life_Puff':lambda b:fish(b.at(0,0,0,0,1.5),'hot','vio','pink'),'Life_JellyPink':lambda b:jelly(b,'hot','gPink'),'Life_JellyBlue':lambda b:jelly(b,'bluf','gCyan',1.15),'Life_JellyViolet':lambda b:jelly(b,'vio','gPurple',1.4),
'Life_Turtle':flipz(lambda b:turtle(b.at(0,0,-2),0)),'Life_Shark':flipz(lambda b:shark(b.at(0,0,-2.6),'shk','shkL',5.4,0)),'Life_Manta':flipz(lambda b:manta(b.at(0,0,-1.6),0,'bluD','shkL')),'Life_MantaGlow':flipz(lambda b:manta(b.at(0,0,-1.6),0,'arkD','bluD','gTeal',1.25)),'Life_Seahorse':lambda b:seahorse(b.at(0,0,0,0,1.5),'lem','tang'),'Life_Angler':angler,
'Chaser_Shark':flipz(lambda b:shark(b.at(0,0,-1.5),'bluf','shkL',3.3,0)),'Fx_Sphere':sphere,
'Sp_Ring':lambda b:(b.ring(0,0,0,1.12,.11,'gCyan','z',30,8),b.ring(0,0,0,1.32,.045,'gWhite','z',30,6),[b.at(0,0,0,0,1,0,a).ball(0,1.22,0,.15,.15,.15,'gGold',10,6) for a in range(0,360,60)]),
'Sp_Bubble':lambda b:(b.cyl(0,.0,0,1.0,.16,'coral',20,.86),b.ring(0,.16,0,.84,.1,'gCyan','y',24,6),[b.at(0,.18,0,a).ball(0,0,.62,.13,.1,.13,'gWhite',8,4) for a in range(0,360,45)],b.ball(0,.16,0,.66,.62,.66,'aqua',18,9)),
'Sp_Crystal':lambda b:(crystal(b,0,-.6,0,1.35,.26,'gHot','hot'),crystal(b,.2,-.5,0,.8,.16,'gPurple','vio',-28),crystal(b,-.2,-.5,0,.75,.16,'gCyan','bluf',28)),
'Sp_Lantern':lambda b:(b.ball(0,0,0,.34,.4,.34,'gGold',14,8),b.ring(0,.36,0,.24,.05,'gold','y',14,5),b.ring(0,-.36,0,.24,.05,'gold','y',14,5),[b.at(0,0,0,a).tube([(0,-.38,.22),(0,0,.42),(0,.38,.22)],[.035]*3,'goldD',5) for a in(0,90,180,270)],b.ring(0,.56,0,.14,.03,'gold','z',12,5)),
'Sp_Pearl':lambda b:([b.at(0,-.12,0,0,1,q).ball(0,y,.08,.56,.12,.44,'pink' if y>0 else 'lilac',14,5) for q,y in((12,-.18),(-52,.3))],b.ball(0,.06,-.1,.27,.27,.27,'gWhite',16,9)),
'Fx_Tunnel':lambda b:b.tube([(0,0,i*9) for i in range(12)],[7.4]*12,'white',28,False),'Fx_Lane':lambda b:[b.quad((-1.05,0,z),(1.05,0,z),(1.05,0,z+1.5),(-1.05,0,z+1.5),'white') for z in[i*1.5 for i in range(24)]],
'Item_Coin':coin,'Item_Gem':gem,'Pick_Magnet':lambda b:(bubble(b,'gPink'),magnet(b)),'Pick_Jetpack':lambda b:(bubble(b,'gCyan'),jet(b)),'Pick_Boots':lambda b:(bubble(b,'gGold'),boot(b.at(0,.12,-.05))),'Pick_X2':lambda b:(bubble(b,'gPurple'),x2(b)),'Pick_Shield':lambda b:(bubble(b,'gBlue'),shieldicon(b.at(0,0,0,0,.95))),'Pick_Boost':lambda b:(bubble(b,'gOrange'),rocket(b.at(0,0,0,0,.95,0,-22))),
'Gear_Jetpack':jet,'Gear_Boot':lambda b:boot(b.at(0,0,0,0,.62)),'Gear_Magnet':lambda b:magnet(b.at(0,0,0,0,.6)),**{f'Board_{i+1}':(lambda b,i=i:board(b,i)) for i in range(5)}}
for n,f in PR.items(): RN=random.Random(len(n)*7+sum(map(ord,n))); b=B(); f(b); b.obj(n,'Props')
for n,(o,t) in ALL.items(): print('TRIS',n,t)
print('BOUNDS',{n:tuple(round(x,2) for v in (o.bound_box[0],o.bound_box[6]) for x in v) for n,(o,_) in ALL.items() if n.split('_')[0] in('Jump','Slide','Block','Long','Move','Ramp')})
# ---------------- previews -----------------
sc=bpy.context.scene; cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.clip_end=400
L=bpy.data.objects.new('sun',bpy.data.lights.new('sun','SUN')); sc.collection.objects.link(L); W=bpy.data.worlds.new('w'); sc.world=W; W.use_nodes=True; bg=next(n for n in W.node_tree.nodes if n.type=='BACKGROUND')
sc.render.engine='BLENDER_EEVEE'; sc.view_settings.view_transform='Standard'; U=lambda x,y,z:V((-x,-z,y))
def look(p,t): cam.location=U(*p); cam.rotation_euler=(U(*t)-U(*p)).to_track_quat('-Z','Y').to_euler()
def render(cs,n,w,h): sc.render.resolution_x=w; sc.render.resolution_y=h; sc.render.filepath=os.path.join(PREV,n); bpy.ops.render.render(write_still=True); [bpy.data.objects.remove(c) for c in cs]
def put(n,x=0,y=0,z=0,ry=0): c=ALL[n][0].copy(); c.hide_render=False; c.location=U(x,y,z); c.rotation_euler=(0,0,math.radians(ry)); sc.collection.objects.link(c); return c
SK={'Reef':(.1,.62,.78,3.4,1,1.),'City':(.08,.4,.68,2.6,1,.9),'Cave':(.16,.08,.36,1.6,1.6,.9),'Abyss':(.02,.07,.17,1.0,2,.9)}
bg.inputs[0].default_value=(.35,.55,.7,1); bg.inputs[1].default_value=.9; L.data.energy=3; bs.inputs['Emission Strength'].default_value=.7
if '--envs' in sys.argv:
    cam.data.angle=math.radians(62); L.rotation_euler=(math.radians(42),math.radians(12),math.radians(150))
    for n,_ in ENV:
        r,g,bb,e,em,a=SK[n]; bg.inputs[0].default_value=(r,g,bb,1); bg.inputs[1].default_value=a; L.data.energy=e; bs.inputs['Emission Strength'].default_value=em*.8
        cs=[put(f'Env_{n}_{k%6+1}',0,0,k*40) for k in range(4)]+[put('Item_Coin',0,.85,8+i*1.6) for i in range(5)]+[put(f'Jump_{n}1',-2.4,0,14),put(f'Slide_{n}1',0,0,18),put(f'Block_{n}1',2.4,0,16)]
        look((0,3.9,1.0),(0,1.9,14)); render(cs,f'env_{n}.png',560,760)
        for q in(3,4,5): cs=[put(f'Env_{n}_{(q+k)%6+1}',0,0,k*40) for k in range(3)]; look((0,3.9,.5),(0,2.7,14)); render(cs,f'more_{n}_{q}.png',560,760)
L.rotation_euler=(math.radians(42),math.radians(12),math.radians(-20)); cam.data.type='ORTHO'
def sheet(keys,cols,dx,dy,scale,fn,w,h,ry=-28):
    cs=[]
    for i,k in enumerate(keys): c=put(k,(i%cols-(cols-1)/2)*dx,-(i//cols)*dy,0); c.rotation_euler=(0,0,math.radians(ry)); cs.append(c)
    rows=(len(keys)-1)//cols; cam.data.ortho_scale=scale; look((0,5-rows*dy/2,-40),(0,.9-rows*dy/2,0)); render(cs,fn,w,h)
K=lambda *p:[k for k in PR if k.split('_')[0] in p]
sheet(K('Jump','Slide','Block'),8,2.9,3.4,24.5,'obstacles.png',1800,820); sheet(K('Long','Ramp'),4,8,4.9,33,'long.png',1800,950,-58); sheet(K('Move','Life','Chaser'),8,4.4,4.2,36,'life.png',1800,680,-150)
sheet(K('Item','Pick','Gear','Sp')+[f'Board_{i+1}' for i in range(5)],8,1.8,1.8,15,'items.png',1800,560)
if '--pics' in sys.argv:
    # Transparent shop pictures.
    D=sys.argv[sys.argv.index('--pics')+1]; RN=random.Random(5)
    def heart(b,c='hot',c2='coral'): b.ball(-.2,.16,0,.26,.26,.17,c,16,10); b.ball(.2,.16,0,.26,.26,.17,c,16,10); b.prism([(.0,.0)]*3,0,0,c) if False else [b.at(0,-.02,0,0,1,0,45).box(0,-.23,0,.44,.44,.27,c,.1)]; b.ball(-.24,.27,-.13,.07,.05,.04,'gWhite',8,5); b.box(0,.02,-.17,.09,.3,.05,'white',.02); b.box(0,.125,-.17,.3,.09,.05,'white',.02)
    def bolt(b): P=[(.12,.5),(-.3,-.06),(-.03,-.06),(-.14,-.5),(.3,.1),(.04,.1)]; b.add([(x,y,z) for z in(-.09,.09) for x,y in P],[tuple(range(6)),tuple(range(6,12))]+[(i,(i+1)%6,6+(i+1)%6,6+i) for i in range(6)],['gGold','gGold']+['orange']*6)
    def bubbles(*c):
        def f(b): [b.ball(x,y,z,r,r,r,c[i%len(c)],16,10) or b.ball(x-r*.35,y+r*.4,z-r*.75,r*.18,r*.14,r*.1,'gWhite',7,4) for i,(x,y,z,r) in enumerate(((.12,.12,0,.27),(-.26,-.1,.05,.18),(.02,-.33,0,.13),(.34,-.22,.05,.1),(-.18,.33,.05,.1),(-.38,.2,.05,.06),(.36,.4,.05,.07)))]
        return f
    def loot(*top):
        def f(b): chest(b.at(0,-.35,-.3,0,.62)); [g(b.at(x,y,.05,0,k)) for g,x,y,k in top]
        return f
    PIC={'pearl':PR['Sp_Pearl'],'coin':coin,'gem':gem,'magnet':magnet,'jetpack':jet,'boots':lambda b:boot(b.at(0,.1,-.05)),'double':x2,'shield':shieldicon,'boost':bolt,'magnet_range':lambda b:(magnet(b.at(0,.05,0,0,.75)),[b.ring(0,.05,.1,r,.022,'gCyan','z',26,5,20,160) for r in(.46,.58)]),'start_boost':lambda b:rocket(b.at(0,0,0,0,.95,0,-28)),
     'revive':heart,'board_charge':lambda b:(board(b.at(0,-.05,0,55,.62,0,0),0),bolt(b.at(.22,.2,-.4,0,.5))),'head_start':lambda b:(rocket(b.at(-.16,.05,.1,0,.8,0,-24)),bolt(b.at(.24,-.15,-.2,0,.55))),
     'bundle_starter':loot((coin,-.22,.2,.5),(heart,.2,.22,.5)),'bundle_diver':loot((heart,-.25,.2,.5),(rocket,.02,.3,.5),(coin,.28,.18,.45)),'bundle_treasure':loot((coin,-.3,.16,.5),(coin,0,.3,.55),(coin,.3,.16,.5)),
     'trail_bubbles':bubbles('gCyan','white'),'trail_gold':bubbles('gGold','gold'),'trail_petals':bubbles('gPink','hot'),'trail_neon':bubbles('gTeal','gPurple','gBlue'),'trail_pearl':bubbles('white','lilac','gGold'),**{f'board_{i+1}':(lambda b,i=i:board(b.at(0,0,0,62,.62,0,-24),i)) for i in range(5)}}
    sc.render.film_transparent=True; bg.inputs[0].default_value=(.75,.85,1,1); bg.inputs[1].default_value=.9; L.data.energy=3.4; L.rotation_euler=(math.radians(38),math.radians(-18),math.radians(-24)); bs.inputs['Emission Strength'].default_value=.55; bs.inputs['Roughness'].default_value=.35
    PALS=['Clown','Puff','Turtle','Seahorse','JellyPink','MantaGlow','Angler']
    for n,f in list(PIC.items())+[('pal_'+x.lower(),x) for x in PALS]:
        if isinstance(f,str): c=put('Life_'+f,0,0,0); c.rotation_euler=(math.radians(-42 if f in('MantaGlow','Turtle') else 0),0,math.radians(-55))
        else: b=B(); f(b); o=b.obj('Pic_'+n,'Pics'); c=put('Pic_'+n,0,0,0); c.rotation_euler=(0,0,math.radians(-20 if n[:5] not in('board','trail') else 0))
        bpy.context.view_layer.update(); pts=[c.matrix_world@V(q) for q in c.bound_box]; mid=sum(pts,V())/8
        w=max(max(p.x for p in pts)-min(p.x for p in pts),max(p.z for p in pts)-min(p.z for p in pts)); cam.data.ortho_scale=w*1.12; cam.location=mid+V((0,6,1.4)); cam.rotation_euler=(mid-cam.location).to_track_quat('-Z','Y').to_euler(); sc.render.resolution_x=sc.render.resolution_y=256; sc.render.filepath=os.path.join(D,'pic_'+n+'.png'); bpy.ops.render.render(write_still=True); bpy.data.objects.remove(c)
print('DONE')
