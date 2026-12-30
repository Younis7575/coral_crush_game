"""Builds CoralRush's original runners, their shared rig and clips.
Run: blender -b --factory-startup -P build_characters.py -- <out_dir> <preview_dir>"""
import bpy, bmesh, sys, math, os
from mathutils import Vector as V, Matrix as M, Quaternion
OUT, PREV = sys.argv[sys.argv.index('--')+1:][:2]
PAL = {k:i for i,k in enumerate("skinA skinB skinC skinD white black coral coralD turq turqD teal cyan gold goldD purple purpleD orange navy grey pink lime brown hairDk lips silver denim cream skinE hoodie hoodieD cargo gCyan gPink gGreen gGold pearl pearlD steel steelD abyss abyssD sea seaD bronze aqua red auburn skinF".split())}
HEX = "f2b48c c98256 8a5232 ffd0ae f7f5f0 1b1b26 ff6f5e d94a48 1fb5ad 12807f 0e6e80 45d6ee ffc13b dd8f1c 7a48c9 4d2a8c ff9138 22305c 8b93a7 ff7fb0 9bd84a 6b4028 2a1c26 c4534f c3cbd8 3d64a0 ffe9c9 dba17a 343743 23252e 2a2c38 4dfcff ff5fc0 6dffb0 ffe27a f6f0ff cbbdea 8398bb 48597f 1a2547 0f1733 2fa58a 1b6b60 b87838 8ff0e4 e0394a a3452c e6ac79".split()
N=8
GLOW={'gCyan':1.,'gPink':1.,'gGreen':1.,'gGold':.8}
KEEP=set("skinA skinB skinC skinD skinE skinF white black brown hairDk auburn lips silver".split())
# Outfits recolour the clothes by brightness; skin, hair and eyes stay. Values: dark to light, then the accent for bright saturated parts, then how much the accent glows.
SKINS={'Midnight':(("0c1230","1b2a63","3f5fc0","b9cdff"),"7f6bff",0.),'Sunset':(("4a1530","b2334a","ff7a45","ffe0a3"),"ffc83d",0.),'Royal':(("2a0f4f","5a2aa0","9b5fe0","f3e6ff"),"ffcb45",0.),'Lumen':(("04121f","0a2b3f","10566a","9ff7ea"),"39ffd0",.85)}
def rgb(h): return [int(h[j:j+2],16)/255 for j in (0,2,4)]
def outfit(name):
    """Palette and glow colours of one outfit."""
    import colorsys
    cols=[rgb(h) for h in HEX]; glow=[[c*GLOW.get(k,0) for c in cols[i]] for k,i in PAL.items()]
    if name=='Original': return cols,glow
    ramp,acc,g=SKINS[name]; ramp=[rgb(h) for h in ramp]; acc=rgb(acc)
    for k,i in PAL.items():
        if k in KEEP: continue
        c=cols[i]; h,sat,v=colorsys.rgb_to_hsv(*c); l=.3*c[0]+.59*c[1]+.11*c[2]
        if k in GLOW or (l>.5 and sat>.45): cols[i]=[x*(.75+.25*v) for x in acc]; glow[i]=[x*(1. if k in GLOW else g) for x in acc]; continue
        t=min(.999,max(0,(l-.08)/.84))*3; a,b=ramp[int(t)],ramp[int(t)+1]; f=t-int(t); cols[i]=[x+(y-x)*f for x,y in zip(a,b)]
    return cols,glow
def swatches(name,cols):
    img=bpy.data.images.new(name,128,128); px=[0,0,0,1.]*(128*128)
    for i,c in enumerate(cols):
        cx,cy=i%N,i//N
        for y in range(16):
            for x in range(16): o=((cy*16+y)*128+cx*16+x)*4; px[o:o+3]=c
    img.pixels=px; img.filepath_raw=os.path.join(OUT,name+'.png'); img.file_format='PNG'; img.save(); return img
def palette():
    for k in SKINS: c,g=outfit(k); swatches('CR_Palette_'+k,c); swatches('CR_Glow_'+k,g)
    swatches('CR_Glow',outfit('Original')[1])
    img=bpy.data.images.new("CR_Palette",128,128); px=[1.0]*(128*128*4)
    for i,h in enumerate(HEX):
        c=[int(h[j:j+2],16)/255 for j in (0,2,4)]; cx,cy=i%N,i//N
        for y in range(16):
            for x in range(16):
                o=((cy*16+y)*128+cx*16+x)*4; px[o:o+3]=c
    img.pixels=px; img.filepath_raw=os.path.join(OUT,"CR_Palette.png"); img.file_format='PNG'; img.save(); img.pack()
    m=bpy.data.materials.new("CR_Character"); m.use_nodes=True; nt=m.node_tree
    t=nt.nodes.new("ShaderNodeTexImage"); t.image=img; t.interpolation='Closest'
    b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value=.6
    nt.links.new(t.outputs[0],b.inputs['Base Color']); return m

S={'L':1,'R':-1}
BONES={'Hips':(None,(0,0,.80),(0,0,.90)),'Spine':('Hips',(0,0,.90),(0,0,1.03)),'Chest':('Spine',(0,0,1.03),(0,0,1.22)),
 'Neck':('Chest',(0,0,1.22),(0,0,1.29)),'Head':('Neck',(0,0,1.29),(0,0,1.66))}
for s,x in S.items():
    BONES.update({'UpperArm'+s:('Chest',(x*.165,0,1.175),(x*.27,0,.965)),'LowerArm'+s:('UpperArm'+s,(x*.27,0,.965),(x*.36,-.015,.765)),
     'Hand'+s:('LowerArm'+s,(x*.36,-.015,.765),(x*.40,-.02,.67)),'UpperLeg'+s:('Hips',(x*.095,0,.80),(x*.10,-.008,.44)),
     'LowerLeg'+s:('UpperLeg'+s,(x*.10,-.008,.44),(x*.10,.01,.10)),'Foot'+s:('LowerLeg'+s,(x*.10,.01,.10),(x*.105,-.16,.03))})
def rig():
    a=bpy.data.armatures.new("Rig"); o=bpy.data.objects.new("Rig",a); bpy.context.collection.objects.link(o)
    bpy.context.view_layer.objects.active=o; bpy.ops.object.mode_set(mode='EDIT')
    for n,(p,h,t) in BONES.items():
        b=a.edit_bones.new(n); b.head=h; b.tail=t
        if p: b.parent=a.edit_bones[p]
    bpy.ops.object.mode_set(mode='OBJECT')
    for b in o.pose.bones: b.rotation_mode='QUATERNION'
    return o

class Mesh:
    def __init__(s): s.v=[];s.f=[];s.c=[];s.w=[]
    def loft(s,rings,col,seg=16):
        """rings: (centre,(ru,rv),weights[,colour of the band that follows])"""
        base=len(s.v); n=len(rings)
        for i,r in enumerate(rings):
            t=(V(rings[min(i+1,n-1)][0])-V(rings[max(i-1,0)][0])).normalized()
            ref=V((0,1,0)) if abs(t.y)<.8 else V((0,0,1))
            u=t.cross(ref).normalized(); w=u.cross(t).normalized()
            for k in range(seg):
                a=2*math.pi*k/seg; s.v.append(V(r[0])+u*math.cos(a)*r[1][0]+w*math.sin(a)*r[1][1]); s.w.append(r[2])
        c=col
        for i in range(n-1):
            if len(rings[i])>3: c=rings[i][3]
            for k in range(seg):
                a,b=base+i*seg+k,base+i*seg+(k+1)%seg; s.f.append((a,b,b+seg,a+seg)); s.c.append(c)
        for e,cc in((0,rings[0][3] if len(rings[0])>3 else col),(n-1,c)):
            s.f.append(tuple(base+e*seg+k for k in range(seg))); s.c.append(cc)
    def ball(s,c,r,col,bone,rot=(0,0,0),seg=16,rows=10,zmin=-1.):
        base=len(s.v); R=M.Rotation(math.radians(rot[2]),3,'Z')@M.Rotation(math.radians(rot[1]),3,'Y')@M.Rotation(math.radians(rot[0]),3,'X')
        a0=math.asin(zmin)+1e-3 if zmin>-1 else -math.pi/2+.12
        for i in range(rows+1):
            a=a0+(math.pi/2-.12-a0)*i/rows
            for k in range(seg):
                b=2*math.pi*k/seg; p=V((math.cos(a)*math.cos(b)*r[0],math.cos(a)*math.sin(b)*r[1],math.sin(a)*r[2]))
                s.v.append(V(c)+R@p); s.w.append({bone:1})
        for i in range(rows):
            for k in range(seg):
                a,b=base+i*seg+k,base+i*seg+(k+1)%seg; s.f.append((a,b,b+seg,a+seg)); s.c.append(col)
        for i in(0,rows): s.f.append(tuple(base+i*seg+k for k in range(seg))); s.c.append(col)
    def tube(s,pts,rs,col,bone,seg=10):
        s.loft([(p,(r,r),{bone:1}) for p,r in zip(pts,rs)],col,seg)
    def ring(s,c,R,r,col,bone,axis='Z',sq=(1,1),a0=0,a1=360,n=22):
        pts=[]
        for i in range(n+1):
            a=math.radians(a0+(a1-a0)*i/n); x,y=math.cos(a)*R*sq[0],math.sin(a)*R*sq[1]
            pts.append(V(c)+V({'Z':(x,y,0),'X':(0,x,y),'Y':(x,0,y)}[axis]))
        s.tube(pts,[r]*len(pts),col,bone,8)
    def obj(s,name,mat,arm):
        me=bpy.data.meshes.new(name); me.from_pydata(s.v,[],s.f); me.materials.append(mat)
        uv=me.uv_layers.new(name="UV")
        for p,c in zip(me.polygons,s.c):
            i=PAL[c]; p.use_smooth=True
            for l in p.loop_indices: uv.data[l].uv=((i%N+.5)/N,(i//N+.5)/N)
        bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4]); bm.to_mesh(me); bm.free()
        o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o)
        g={b:o.vertex_groups.new(name=b) for b in BONES}
        for i,w in enumerate(s.w):
            for b,x in w.items(): g[b].add([i],x,'REPLACE')
        o.parent=arm; o.modifiers.new("Armature",'ARMATURE').object=arm; return o

def body(m,skin,top,trim,legs,legtrim,shoe,sole,sleeve='long',shorts=False,baggy=1.,build=1.,belt='navy'):
    H,Sp,C={'Hips':1},{'Spine':1},{'Chest':1}
    m.loft([((0,0,.745),(.05,.05),H,legs),((0,0,.755),(.125*build,.095),H),((0,0,.82),(.155*build,.112),H),((0,0,.885),(.142*build,.104),H,belt),((0,0,.915),(.143*build,.105),{'Hips':.6,'Spine':.4},trim),
      ((0,0,.94),(.152*build,.112),{'Hips':.4,'Spine':.6},top),((0,0,1.0),(.145*build,.106),{'Spine':.8,'Chest':.2}),((0,0,1.08),(.158*build,.112),{'Spine':.25,'Chest':.75}),((0,0,1.15),(.172*build,.112),C),((0,0,1.2),(.145*build,.095),C),((0,.004,1.235),(.085,.075),C,trim),((0,.004,1.262),(.072,.068),C)],top,20)
    m.loft([((0,.004,1.2),(.05,.05),{'Chest':1}),((0,0,1.25),(.047,.047),{'Neck':1}),((0,0,1.32),(.047,.047),{'Head':1})],skin,12)
    for s,x in S.items():
        U,L,Hd='UpperArm'+s,'LowerArm'+s,'Hand'+s; up=top; lo=skin if sleeve=='short' else top
        p=lambda t:V((x*.165,0,1.175)).lerp(V((x*.27,0,.965)),t); q=lambda t:V((x*.27,0,.965)).lerp(V((x*.36,-.015,.765)),t)
        k=1. if sleeve=='short' else 1.12
        m.loft([(p(-.16),(.03,.035),{'Chest':.5,U:.5},up),(p(-.05),(.058,.062),{'Chest':.5,U:.5}),(p(.15),(.062,.064),{U:.85,'Chest':.15}),(p(.5),(.054*k,.055*k),{U:1},trim if sleeve=='short' else up),(p(.6),(.043,.043) if sleeve=='short' else (.055*k,.056*k),{U:1},lo),
          (p(.86),(.046*k,.046*k),{U:.85,L:.15}),(q(0),(.045*k,.045*k),{U:.5,L:.5}),(q(.14),(.045*k,.045*k),{U:.15,L:.85}),*([(q(.4),(.052,.052),{L:1},trim),(q(.52),(.051,.051),{L:1}),(q(.53),(.037,.037),{L:1},skin),(q(.86),(.033,.033),{L:1}),(q(.98),(.034,.034),{L:1}),(q(1.0),(.025,.025),{L:1})] if sleeve=='roll' else [(q(.55),(.042*k,.042*k),{L:1}),(q(.86),(.044*k,.044*k) if sleeve=='long' else (.032,.032),{L:1},trim),(q(.98),(.043*k,.043*k) if sleeve=='long' else (.034,.034),{L:1}),(q(1.0),(.025,.025),{L:1})])],up,14)
        m.ball((x*.385,-.018,.71),(.036,.045,.058),skin,Hd,(0,-24*x,0),12,8)
        m.tube([(x*.375,-.045,.735),(x*.372,-.075,.705),(x*.375,-.085,.68)],[.017,.017,.012],skin,Hd,8)
        for j in range(3): m.tube([(x*.405,-.044+j*.026,.685),(x*.418,-.046+j*.026,.648),(x*.408,-.05+j*.026,.622)],[.017,.017,.012],skin,Hd,8)
        U,L,F='UpperLeg'+s,'LowerLeg'+s,'Foot'+s
        p=lambda t:V((x*.085,0,.80)).lerp(V((x*.10,-.008,.44)),t); q=lambda t:V((x*.10,-.008,.44)).lerp(V((x*.10,.01,.10)),t); low=skin if shorts else legs; b=baggy
        rings=[(p(-.06),(.05,.06),{'Hips':.6,U:.4},legs),(p(.08),(.083,.096),{'Hips':.45,U:.55}),(p(.3),(.082*b,.09*b),{'Hips':.1,U:.9}),(p(.62),(.07*b,.075*b),{U:1},legtrim if shorts else legs)]
        rings+=[(p(.7),(.071*b,.076*b),{U:1}),(p(.71),(.052,.055),{U:1},skin)] if shorts else []
        kk=1. if shorts else b
        rings+=[(p(.88),(.058*kk,.062*kk),{U:.85,L:.15}),(q(0),(.055*kk,.06*kk),{U:.5,L:.5}),(q(.14),(.054*kk,.058*kk),{U:.15,L:.85}),(q(.42),(.055*kk,.062*kk),{L:1}),(q(.74),(.044*kk,.047*kk),{L:1},'white' if shorts else legtrim),(q(.9),(.044*kk,.046*kk),{L:1}),(q(1.0),(.036,.038),{L:1})]
        m.loft(rings,legs,14)
        # chunky sneaker: sole, upper, toe cap, tongue, side stripe
        m.loft([((x*.102,.085,.022),(.026,.02),{F:1}),((x*.102,.07,.022),(.046,.022),{F:1}),((x*.103,0,.022),(.05,.022),{F:1}),((x*.107,-.1,.022),(.06,.022),{F:1}),((x*.108,-.165,.024),(.05,.022),{F:1}),((x*.107,-.195,.028),(.025,.016),{F:1})],sole,14)
        m.loft([((x*.102,.082,.075),(.022,.03),{F:1}),((x*.102,.062,.08),(.044,.056),{F:1}),((x*.102,0,.085),(.048,.062),{F:1}),((x*.105,-.07,.068),(.052,.046),{F:1},trim),((x*.107,-.125,.056),(.053,.034),{F:1},'white'),((x*.107,-.17,.045),(.042,.024),{F:1}),((x*.107,-.187,.04),(.02,.013),{F:1})],shoe,14)
        m.tube([(x*.10,.012,.105),(x*.10,.012,.14)],[.05,.053],trim,F,14)
        m.ball((x*.154,-.02,.075),(.006,.042,.012),'white',F,(18,0,0),8,5)

def head(m,skin,iris,brow,fem=True,soft=False):
    B='Head'; m.ball((0,-.005,1.465),(.172,.17,.19),skin,B,seg=24,rows=16); m.ball((0,-.045,1.385),(.115,.115,.09),skin,B)
    m.ball((0,-.178,1.432),(.019,.022,.017),skin,B,seg=10,rows=6)
    for x in(1,-1):
        m.ball((x*.172,.01,1.45),(.022,.034,.045),skin,B,seg=10,rows=6)
        m.ball((x*.066,-.146,1.475),(.041,.026,.052),'white',B,(0,0,x*18),14,8)
        m.ball((x*.064,-.163,1.473),(.027,.014,.036),iris,B,(0,0,x*16),12,7); m.ball((x*.063,-.172,1.473),(.015,.009,.021),'black',B,(0,0,x*16),10,6)
        m.ball((x*.063+.009,-.179,1.488),(.007,.005,.008),'white',B,seg=8,rows=5)
        m.tube([(x*.026,-.167,1.55),(x*.062,-.163,1.567),(x*.106,-.143,1.553)] if soft else [(x*.03,-.166,1.542),(x*.066,-.164,1.556),(x*.104,-.143,1.545)],[.007,.011,.006],brow,B,8)
        if fem: m.tube([(x*.03,-.17,1.517),(x*.066,-.172,1.53),(x*.108,-.143,1.512),(x*.122,-.132,1.522)],[.004,.007,.007,.003],'black',B,8)
    m.tube([(-.045,-.156,1.392),(-.022,-.164,1.38),(0,-.167,1.376),(.022,-.164,1.38),(.045,-.156,1.392)],[.004,.007,.008,.007,.004],'lips',B,8)
def hairshell(m,col,front=.0,k=1.):
    m.ball((0,.022,1.487),(.188*k,.182*k,.193*k),col,'Head',(-24+front,0,0),24,12,zmin=-.12)
def pack(m,c,flap,trim):
    B='Chest'
    m.loft([((0,.165,.93),(.07,.04),{B:1}),((0,.17,.945),(.115,.062),{B:1}),((0,.175,1.05),(.125,.07),{B:1}),((0,.17,1.14),(.12,.066),{B:1},flap),((0,.16,1.19),(.1,.05),{B:1}),((0,.155,1.205),(.05,.025),{B:1})],c,18)
    m.ball((0,.235,1.01),(.078,.03,.05),flap,B); m.tube([(-.055,.262,1.03),(.055,.262,1.03)],[.007,.007],trim,B,8)
    m.ring((0,.165,1.205),.03,.008,trim,B,'Y',a0=0,a1=180,n=10)
    for x in(1,-1): m.tube([(x*.085,.1,1.2),(x*.092,.02,1.243),(x*.1,-.08,1.205),(x*.108,-.122,1.12),(x*.115,-.112,1.02),(x*.14,-.03,.965),(x*.115,.1,.97)],[.016]*7,trim,B,8)

def zaya(m):
    body(m,'skinA','coral','gold','turqD','turq','white','coral'); head(m,'skinA','teal','purpleD'); hairshell(m,'purple'); pack(m,'gold','goldD','purpleD')
    m.ring((0,.2,1.56),.034,.014,'gold','Head','Y')
    m.tube([(0,.17,1.555),(0,.245,1.58),(.01,.3,1.52),(.02,.31,1.41),(.0,.285,1.3),(-.012,.3,1.22)],[.035,.056,.066,.06,.042,.008],'purple','Head',14)
    for x,z in((-.1,1.6),(-.03,1.63),(.06,1.62),(.12,1.58)): m.ball((x,-.115,z-.012),(.055,.045,.03),'purple','Head',(35,x*180,0),12,7)
    for x in(1,-1): m.tube([(x*.162,-.07,1.53),(x*.175,-.075,1.44),(x*.16,-.075,1.36)],[.02,.018,.004],'purple','Head')
def rio(m):
    body(m,'skinB','turq','white','orange','gold','coral','white','short',True,1.16,1.06); head(m,'skinB','brown','hairDk',False); hairshell(m,'hairDk')
    import random; r=random.Random(4)
    for i in range(46):
        a=r.uniform(0,2*math.pi); e=r.uniform(.15,1.45); d=V((math.cos(e)*math.cos(a),math.cos(e)*math.sin(a),math.sin(e)))
        if d.y<-.45 and d.z<.62: continue
        q=r.uniform(.04,.058); m.ball(V((0,.02,1.49))+V((d.x*.178,d.y*.172,d.z*.178)),(q,q,q),'hairDk','Head',seg=9,rows=6)
    m.ring((0,.005,1.555),.187,.016,'coral','Head',sq=(1,.99)); m.tube([(0,.195,1.55),(.03,.24,1.5),(.045,.235,1.42)],[.016,.02,.008],'coral','Head')
    m.ring((0,-.012,1.235),.09,.008,'cream','Chest'); m.ball((0,-.108,1.2),(.015,.01,.024),'white','Chest')
    m.ball((0,.112,1.1),(.075,.012,.075),'gold','Chest'); m.ball((0,.12,1.1),(.05,.012,.05),'coral','Chest')
def nova(m):
    body(m,'skinD','white','cyan','purpleD','cyan','purple','cyan'); head(m,'skinD','purple','teal'); hairshell(m,'cyan',k=1.03)
    for a in range(-25,206,21):
        t=math.radians(a); x,y=math.cos(t)*.168,math.sin(t)*.165+.01; m.tube([(x,y,1.52),(x*1.1,y*1.1,1.42),(x*1.04,y*1.04,1.325),(x*.9,y*.92,1.3)],[.045,.05,.04,.008],'cyan','Head')
    for x in(-.09,-.03,.03,.09): m.tube([(x,-.115,1.635),(x*1.1,-.17,1.59),(x*1.15,-.176,1.55)],[.03,.03,.008],'cyan','Head')
    m.ring((0,.01,1.48),.215,.014,'purple','Head','Y',a0=0,a1=180)
    for x in(1,-1): m.tube([(x*.178,.01,1.465),(x*.235,.01,1.465)],[.058,.052],'purpleD','Head',16); m.tube([(x*.234,.01,1.465),(x*.243,.01,1.465)],[.034,.03],'gold','Head',16)
    m.loft([((0,.14,.98),(.07,.035),{'Chest':1}),((0,.145,1.0),(.09,.045),{'Chest':1}),((0,.145,1.15),(.09,.045),{'Chest':1}),((0,.14,1.17),(.07,.03),{'Chest':1})],'purple',16); m.ball((0,.19,1.08),(.045,.014,.045),'cyan','Chest')
    m.tube([(0,-.116,1.19),(0,-.116,1.08),(0,-.112,.97)],[.008]*3,'cyan','Chest')
def tariq(m):
    body(m,'skinC','cream','goldD','gold','goldD','brown','cream','short',False,1.2,1.14,'gold'); head(m,'skinC','brown','hairDk',False); hairshell(m,'navy',4,1.02)
    m.loft([((0,-.119,.9),(.09,.012),{'Spine':1}),((0,-.123,1.0),(.1,.012),{'Chest':.6,'Spine':.4}),((0,-.121,1.13),(.09,.012),{'Chest':1})],'gold',12); m.ball((0,-.138,1.05),(.045,.01,.035),'goldD','Chest')
    for x in(1,-1): m.tube([(x*.075,-.125,1.12),(x*.09,-.09,1.215),(x*.085,.0,1.25),(x*.06,.09,1.2),(-x*.02,.124,1.08),(-x*.07,.115,.93)],[.017]*6,'gold','Chest',8); m.ball((x*.075,-.142,1.12),(.013,.008,.013),'silver','Chest',seg=8,rows=5)
    m.ball((0,.16,1.45),(.115,.11,.014),'coral','Head',(-22,0,0)); m.ball((0,.01,1.685),(.02,.02,.012),'coral','Head')
    for x in(1,-1): m.ring((x*.062,-.17,1.592),.044,.013,'silver','Head','Y',n=14); m.ball((x*.062,-.168,1.592),(.04,.012,.04),'cyan','Head',seg=12,rows=6)
    m.ring((0,.005,1.59),.18,.011,'brown','Head',a0=-60,a1=240)
    m.ring((0,-.04,1.4),.13,.03,'hairDk','Head',sq=(1.05,.9),a0=180,a1=360); m.ball((0,-.135,1.345),(.07,.045,.04),'hairDk','Head')
    m.tube([(-.05,-.168,1.408),(0,-.18,1.412),(.05,-.168,1.408)],[.008,.014,.008],'hairDk','Head')
    m.tube([(.17,.03,.88),(.18,.05,.76)],[.014,.014],'silver','Hips'); m.ring((.183,.053,.735),.022,.009,'silver','Hips','X',n=10)
def koko(m):
    body(m,'skinC','pink','lime','navy','lime','lime','white','long',False,1.32,1.02,'pink'); head(m,'skinC','goldD','black'); hairshell(m,'hairDk')
    for x in(1,-1):
        m.ball((x*.135,.045,1.665),(.088,.085,.085),'hairDk','Head'); m.ring((x*.108,.035,1.61),.045,.014,'lime','Head')
        m.ring((x*.18,-.005,1.38),.027,.006,'gold','Head','X',n=14)
        m.tube([(x*.15,-.08,1.55),(x*.172,-.085,1.45),(x*.168,-.09,1.36),(x*.165,-.09,1.33)],[.013,.014,.012,.014],'hairDk','Head')
    m.ring((0,.02,1.262),.082,.026,'lime','Chest'); m.ball((0,.115,1.1),(.085,.012,.05),'lime','Chest'); m.ball((0,.123,1.1),(.06,.01,.03),'pink','Chest')
    m.loft([((-.15,.06,.88),(.04,.05),{'Hips':1}),((-.165,.02,.86),(.04,.055),{'Hips':1}),((-.17,-.07,.86),(.035,.05),{'Hips':1})],'gold',12)
def younis(m):
    """The studio's own coder: beard, zip hoodie with a code badge, cargo trousers, white sneakers."""
    body(m,'skinE','hoodie','hoodieD','cargo','hoodieD','white','white','roll',False,1.1,1.1,'black'); head(m,'skinE','brown','hairDk',False,True)
    hairshell(m,'hairDk',2,.985); m.ball((0,.042,1.435),(.166,.146,.125),'hairDk','Head',seg=20)  # faded sides and nape
    m.ball((0,-.005,1.622),(.152,.16,.072),'hairDk','Head',(6,0,0),20,10); m.ball((.012,-.1,1.645),(.128,.066,.052),'hairDk','Head',(0,-9,0),18,9)  # swept quiff
    for x,z in((-.085,1.668),(-.03,1.69),(.03,1.7),(.085,1.695)): m.tube([(x+.03,-.15,z-.045),(x+.012,-.125,z-.002),(x-.01,-.05,z+.012),(x-.03,.06,z-.02),(x-.03,.12,z-.07)],[.008,.024,.03,.026,.006],'hairDk','Head',10)
    m.ball((0,-.038,1.382),(.163,.137,.104),'hairDk','Head',seg=24,rows=14)
    for x in(1,-1):
        m.tube([(x*.163,-.025,1.54),(x*.163,-.05,1.47),(x*.149,-.07,1.41)],[.012,.017,.02],'hairDk','Head',10)
        m.tube([(0,-.186,1.415),(x*.034,-.184,1.413),(x*.068,-.166,1.394)],[.012,.015,.006],'hairDk','Head')
    m.ball((0,-.176,1.39),(.044,.013,.014),'white','Head',seg=16,rows=6); m.tube([(-.044,-.172,1.392),(-.024,-.183,1.378),(0,-.187,1.373),(.024,-.183,1.378),(.044,-.172,1.392)],[.004,.006,.007,.006,.004],'lips','Head',8)
    m.loft([((0,-.101,.93),(.05,.014),{'Spine':1}),((0,-.103,1.0),(.05,.014),{'Chest':.4,'Spine':.6}),((0,-.103,1.1),(.052,.014),{'Chest':1}),((0,-.092,1.2),(.06,.014),{'Chest':1}),((0,-.075,1.235),(.05,.012),{'Chest':1})],'black',12)
    for x in(1,-1):
        m.tube([(x*.052,-.11,.925),(x*.053,-.112,1.0),(x*.055,-.112,1.1),(x*.064,-.098,1.2),(x*.066,-.072,1.245)],[.006]*5,'silver','Chest',8)
        m.tube([(x*.082,-.098,1.205),(x*.084,-.114,1.13),(x*.084,-.116,1.06)],[.006]*3,'hoodieD','Chest',8); m.ball((x*.084,-.117,1.05),(.008,.008,.014),'white','Chest',seg=8,rows=5)
        m.ball((x*.187,-.004,.575),(.022,.056,.075),'hoodieD','UpperLeg'+('L' if x>0 else 'R'),seg=12,rows=8); m.ball((x*.192,-.004,.627),(.024,.06,.02),'cargo','UpperLeg'+('L' if x>0 else 'R'),seg=12,rows=6)
    m.ring((0,.022,1.25),.094,.03,'hoodie','Chest',a0=-35,a1=215); m.ball((0,.125,1.19),(.105,.052,.07),'hoodie','Chest'); m.ball((0,.142,1.215),(.07,.036,.035),'hoodieD','Chest')
    def code(cx,z,k,sg,t):
        y=lambda x:sg*(.119*math.sqrt(max(0,1-(x/.182)**2))+.001)
        for pts in([(-.5,.62),(-1.15,0),(-.5,-.62)],[(.22,.8),(-.22,-.8)],[(.5,.62),(1.15,0),(.5,-.62)]):
            q=[(cx-sg*a*k,b) for a,b in pts]; m.tube([(x,y(x),z+b*k) for x,b in q],[t]*len(q),'white','Chest',8)
    code(.122,1.125,.022,-1,.0042); code(0,1.06,.058,1,.0085)
    m.ring((.350,-.013,.79),.036,.011,'black','LowerArmL',n=14); m.ball((.383,-.02,.792),(.009,.024,.024),'silver','LowerArmL',seg=12,rows=6)
def tanks(m,c,cap,glow=None):
    for x in(1,-1): m.tube([(x*.062,.165,.92),(x*.062,.17,.94),(x*.062,.175,1.0),(x*.062,.175,1.13),(x*.062,.17,1.185),(x*.062,.165,1.205)],[.025,.05,.06,.06,.045,.02],c,'Chest',14); m.tube([(x*.062,.175,1.04),(x*.062,.175,1.065)],[.063,.063],glow or cap,'Chest',14); m.tube([(x*.062,.165,1.2),(x*.062,.165,1.24)],[.018,.018],cap,'Chest',8)
    m.tube([(-.062,.165,1.235),(.062,.165,1.235)],[.012,.012],cap,'Chest',8)
    for x in(1,-1): m.tube([(x*.085,.1,1.2),(x*.092,.02,1.243),(x*.1,-.08,1.205),(x*.108,-.122,1.12),(x*.115,-.112,1.02),(x*.14,-.03,.965),(x*.115,.1,.97)],[.014]*7,cap,'Chest',8)
def mask(m,z,frame,glass,y=-.165,t=0):
    m.ring((0,y,z),.082,.015,frame,'Head','Y',sq=(1.25,.62),n=22); m.ball((0,y+.004,z),(.098,.018,.047),glass,'Head',(t,0,0),18,6); m.ring((0,.0,z),.186,.012,frame,'Head',sq=(1,.98),a0=-35,a1=215)
def pauldron(m,c,trim,k=1.):
    for s,x in S.items(): m.ball((x*.2,0,1.165),(.082*k,.085*k,.07*k),c,'UpperArm'+s,(0,x*28,0),16,9,zmin=-.25); m.ring((x*.212,0,1.148),.08*k,.01,trim,'UpperArm'+s,'Z',n=16)
def cuffs(m,c,g):
    for s,x in S.items(): a,b=V((x*.27,0,.965)),V((x*.36,-.015,.765)); m.tube([a.lerp(b,.42),a.lerp(b,.5),a.lerp(b,.86),a.lerp(b,.92)],[.047,.06,.054,.045],c,'LowerArm'+s,12); m.tube([a.lerp(b,.62),a.lerp(b,.7)],[.0605,.0595],g,'LowerArm'+s,12)
def shins(m,c,g):
    for s,x in S.items(): m.tube([(x*.1,-.004,.36),(x*.1,-.006,.33),(x*.1,.002,.2),(x*.1,.006,.15)],[.052,.07,.063,.05],c,'LowerLeg'+s,12); m.tube([(x*.1,-.002,.27),(x*.1,0,.245)],[.0695,.068],g,'LowerLeg'+s,12); m.ball((x*.1,-.045,.415),(.045,.035,.045),c,'LowerLeg'+s,seg=10,rows=6)
def fin(m,pts,r,c,b): m.tube(pts,r,c,b,8)
def explorer(m):
    """Coral Explorer: reef guide with mask, snorkel and yellow tanks."""
    body(m,'skinF','coral','gold','turqD','turq','gold','white','short',False,1.04,1.04,'goldD'); head(m,'skinF','sea','auburn',False,True); hairshell(m,'auburn',2)
    import random; r=random.Random(9)
    for i in range(24): a=r.uniform(.1,math.pi-.1); e=r.uniform(.35,1.4); d=V((math.cos(e)*math.cos(a),math.cos(e)*math.sin(a)*.95,math.sin(e))); q=V((0,.02,1.49))+d*.185; m.tube([q,q+d*.03+V((.015,-.01,.01)),q+d*.05+V((.035,-.02,.0))],[.042,.03,.005],'auburn','Head',7)
    for x in(-.1,-.045,.015,.075,.12): m.tube([(x,-.06,1.655),(x+.012,-.13,1.625),(x+.03,-.168,1.575)],[.035,.034,.006],'auburn','Head',8)
    mask(m,1.612,'turq','cyan',-.158); m.tube([(-.19,-.03,1.45),(-.2,-.02,1.56),(-.2,.0,1.7),(-.19,.03,1.76)],[.015]*4,'gold','Head',9); m.tube([(-.192,.024,1.745),(-.186,.034,1.785)],[.019,.019],'coral','Head',9)
    tanks(m,'gold','turqD'); m.tube([(0,-.118,1.1),(0,-.128,1.1)],[.034,.034],'goldD','Chest',14); m.tube([(0,-.128,1.1),(0,-.132,1.1)],[.025,.025],'white','Chest',14); m.tube([(-.01,-.134,1.088),(.01,-.134,1.112)],[.004,.004],'red','Chest',6)
    cuffs(m,'turqD','gold')
def neon(m):
    """Neon Diver: night suit with light lines and a halo visor."""
    body(m,'skinA','abyss','gCyan','abyss','gPink','abyssD','gCyan','long',False,.98,1.0,'gPink'); head(m,'skinA','cyan','purpleD'); hairshell(m,'abyssD',-2,1.06)
    m.ball((0,.05,1.43),(.182,.155,.13),'abyssD','Head',seg=20); m.ring((0,-.07,1.475),.158,.014,'gCyan','Head','Y',sq=(1,1.05),n=30); m.tube([(0,-.12,1.655),(0,-.02,1.695),(0,.1,1.67),(0,.19,1.56),(0,.2,1.45)],[.016,.02,.022,.02,.008],'gPink','Head',8)
    for x in(1,-1): m.tube([(x*.18,.005,1.465),(x*.222,.005,1.465)],[.056,.046],'purpleD','Head',16); m.tube([(x*.22,.005,1.465),(x*.23,.005,1.465)],[.034,.03],'gPink','Head',16); m.tube([(x*.05,-.112,1.2),(x*.08,-.122,1.1),(x*.04,-.118,.98)],[.007]*3,'gCyan','Chest',7)
    for s,x in S.items(): m.tube([(x*.17,-.01,.7),(x*.166,-.005,.6),(x*.16,-.005,.5)],[.008]*3,'gCyan','UpperLeg'+s,7); m.tube([(x*.156,.0,.38),(x*.15,.0,.28),(x*.147,.004,.2)],[.008]*3,'gPink','LowerLeg'+s,7)
    m.ball((0,-.118,1.09),(.03,.012,.03),'gCyan','Chest',seg=14,rows=7); tanks(m,'purpleD','abyssD','gCyan'); cuffs(m,'purpleD','gPink')
def ninja(m):
    """Aqua Ninja: hooded current runner with twin wave blades."""
    body(m,'skinB','turqD','aqua','navy','aqua','turqD','aqua','long',False,1.14,1.0,'aqua'); head(m,'skinB','cyan','hairDk',False); hairshell(m,'turqD',6,1.07); m.ball((0,.045,1.43),(.186,.16,.14),'turqD','Head',seg=20)
    m.ball((0,-.03,1.385),(.166,.152,.09),'navy','Head',seg=22,rows=12); m.ring((0,-.002,1.56),.193,.02,'aqua','Head',sq=(1,1.0)); m.tube([(0,-.196,1.56),(0,-.208,1.56)],[.032,.026],'gCyan','Head',12)
    for x,l in((.03,.22),(-.02,.17)): m.tube([(x,.19,1.55),(x*2,.26,1.52),(x*3,.3+l*.3,1.45),(x*4,.3+l*.5,1.36)],[.018,.026,.022,.004],'aqua','Head',8)
    m.ring((0,.0,1.255),.105,.034,'aqua','Chest'); m.tube([(.03,.1,1.24),(.05,.19,1.16),(.06,.22,1.02)],[.03,.03,.006],'aqua','Chest',8)
    for x in(1,-1): a,b=V((x*.14,.15,.9)),V((-x*.16,.17,1.3)); m.tube([a,a.lerp(b,.68)],[.018,.02],'navy','Chest',8); m.tube([a.lerp(b,.7),a.lerp(b,.73)],[.034,.034],'gold','Chest',10); m.tube([a.lerp(b,.73),b],[.014,.016],'gCyan','Chest',8); m.tube([(x*.11,-.118,1.19),(-x*.06,-.126,.98)],[.012,.012],'aqua','Chest',8)
    cuffs(m,'navy','gCyan'); shins(m,'turqD','aqua')
def guardian(m):
    """Ocean Guardian: keeper of the sunken city with coral crown and trident."""
    body(m,'skinC','sea','gold','seaD','gold','gold','seaD','short',False,1.02,1.04,'gold'); head(m,'skinC','gGreen','hairDk'); hairshell(m,'aqua',0,1.03)
    for a in range(-10,191,18): t=math.radians(a); x,y=math.cos(t)*.165,math.sin(t)*.165+.01; m.tube([(x,y,1.53),(x*1.12,y*1.12,1.4),(x*1.06,y*1.1,1.25),(x*1.15,y*1.2,1.12),(x*1.02,y*1.12,1.04)],[.045,.052,.046,.034,.005],'aqua','Head',8)
    for x in(-.1,-.04,.03,.09): m.tube([(x,-.1,1.645),(x*1.15,-.165,1.6),(x*1.4,-.17,1.55)],[.032,.03,.006],'aqua','Head',8)
    m.ring((0,.0,1.592),.186,.014,'gold','Head')
    for i,(a,h) in enumerate(((-90,.13),(-55,.09),(-125,.09),(-22,.07),(-158,.07))): t=math.radians(a); x,y=math.cos(t)*.186,math.sin(t)*.186; m.tube([(x,y,1.59),(x*1.03,y*1.03,1.6+h*.6),(x*.98,y*.98,1.6+h)],[.017,.014,.003],'coral' if i else 'gold','Head',8)
    m.ball((0,-.2,1.605),(.02,.014,.022),'gGreen','Head',seg=10,rows=6); pauldron(m,'gold','sea',1.02)
    m.loft([((0,-.108,.99),(.06,.018),{'Chest':1}),((0,-.118,1.05),(.11,.022),{'Chest':1}),((0,-.118,1.14),(.125,.024),{'Chest':1}),((0,-.095,1.21),(.1,.018),{'Chest':1})],'gold',16)
    m.ball((0,-.145,1.12),(.026,.014,.03),'gGreen','Chest',seg=10,rows=6); cuffs(m,'gold','sea'); shins(m,'gold','sea')
    a,b=V((.24,.24,.66)),V((-.27,.27,1.5)); d=(b-a).normalized(); n=V((-d.z,0,d.x)); m.tube([a,b],[.013,.013],'goldD','Chest',8); m.tube([b-n*.075,b+n*.075],[.013,.013],'gold','Chest',8); [m.tube([b+n*o,b+n*o+d*.1,b+n*o+d*(.18 if o==0 else .14)],[.012,.015,.002],'gGreen' if o==0 else 'gold','Chest',8) for o in(-.075,0,.075)]
def knight(m):
    """Deep Sea Knight: abyss armour with a lamp crest and round shield."""
    body(m,'skinD','steelD','gCyan','abyss','steel','steel','steelD','long',False,1.12,1.14,'bronze'); head(m,'skinD','navy','hairDk',False); hairshell(m,'steel',-3,1.1); m.ball((0,.045,1.43),(.196,.165,.15),'steel','Head',seg=20)
    for x in(1,-1): m.tube([(x*.165,-.075,1.56),(x*.17,-.095,1.45),(x*.125,-.135,1.35)],[.03,.032,.02],'steel','Head',8); m.tube([(x*.18,.0,1.52),(x*.25,.02,1.6),(x*.27,.05,1.72)],[.034,.028,.003],'bronze','Head',9)
    m.ring((0,-.02,1.575),.2,.017,'bronze','Head'); m.tube([(0,-.17,1.6),(0,-.1,1.72),(0,.03,1.775),(0,.16,1.72),(0,.24,1.58),(0,.26,1.44)],[.014,.03,.038,.036,.028,.004],'gCyan','Head',9)
    m.loft([((0,-.112,.95),(.09,.02),{'Chest':.5,'Spine':.5}),((0,-.122,1.02),(.12,.026),{'Chest':1}),((0,-.122,1.12),(.13,.03),{'Chest':1}),((0,-.1,1.2),(.1,.02),{'Chest':1})],'steel',16); m.ball((0,-.152,1.09),(.034,.016,.042),'gCyan','Chest',seg=12,rows=7); m.ring((0,0,1.245),.11,.028,'bronze','Chest')
    pauldron(m,'steel','bronze',1.22); cuffs(m,'steel','gCyan'); shins(m,'steel','bronze')
    m.tube([(0,.15,1.06),(0,.19,1.06),(0,.215,1.06)],[.185,.18,.12],'steelD','Chest',22); m.ring((0,.18,1.06),.182,.016,'bronze','Chest','Y',n=26); m.ball((0,.21,1.06),(.055,.03,.055),'gCyan','Chest',seg=14,rows=7); [m.tube([(math.cos(a)*.06,.215,1.06+math.sin(a)*.06),(math.cos(a)*.165,.198,1.06+math.sin(a)*.165)],[.012,.01],'bronze','Chest',6) for a in(.78,2.36,3.93,5.5)]
def pearl(m):
    """Legendary Pearl Hero: light of the deep with glowing ray wings."""
    body(m,'skinA','pearl','gold','pearl','gold','pearl','gold','long',False,1.0,1.02,'gold'); head(m,'skinA','purple','pearlD'); hairshell(m,'pearlD',0,1.02)
    m.tube([(0,.16,1.6),(0,.25,1.64),(.02,.33,1.55),(.03,.35,1.38),(.0,.31,1.2),(-.03,.33,1.05),(-.05,.31,.93)],[.04,.062,.074,.07,.056,.036,.005],'pearlD','Head',12); m.ring((0,.2,1.612),.042,.015,'gold','Head','Y')
    for x in(-.1,-.04,.04,.1): m.tube([(x*.4,-.06,1.67),(x*1.0,-.14,1.63),(x*1.5,-.155,1.55)],[.03,.036,.005],'pearlD','Head',8)
    for x in(1,-1): m.tube([(x*.16,-.075,1.54),(x*.18,-.08,1.42),(x*.165,-.08,1.3)],[.022,.022,.004],'pearlD','Head',8); m.tube([(x*.03,-.195,1.6),(x*.09,-.182,1.625),(x*.15,-.13,1.66),(x*.2,-.06,1.73)],[.012,.013,.014,.002],'gold','Head',8)
    m.ball((0,-.196,1.61),(.026,.02,.026),'gGold','Head',seg=14,rows=8); m.ball((0,-.125,1.12),(.04,.024,.04),'gGold','Chest',seg=16,rows=9); m.ring((0,-.12,1.12),.05,.01,'gold','Chest','Y',n=18); pauldron(m,'pearl','gold',.98); cuffs(m,'gold','pearl'); shins(m,'pearl','gold')
    for x in(1,-1):
        for j,(l,z,c) in enumerate(((.5,1.5,'pearl'),(.46,1.3,'gPink'),(.38,1.1,'pearl'),(.28,.95,'gCyan'))): m.loft([((x*.05,.15,1.1),(.02,.012),{'Chest':1}),((x*(.05+l*.4),.19,1.1+(z-1.1)*.55+.03),(.045,.01),{'Chest':1}),((x*(.05+l*.8),.24,1.1+(z-1.1)*.95),(.035,.008),{'Chest':1}),((x*(.05+l),.27,z),(.004,.004),{'Chest':1})],c,8)
CH={'Younis':younis,'Explorer':explorer,'Neon':neon,'Ninja':ninja,'Guardian':guardian,'Knight':knight,'Pearl':pearl,'Zaya':zaya,'Rio':rio,'Nova':nova,'Tariq':tariq,'Koko':koko}

# ---- animation: angles are (forward, inward, twist) in degrees ----
def setpose(arm,P,loc=(0,0,0)):
    for b in arm.pose.bones:
        f,i,t=(tuple(P.get(b.name,(0,)))+(0,0,0))[:3]; s=-1 if b.name[-1]=='R' and b.name[:-1]+'L' in BONES else 1
        Q=(M.Rotation(math.radians(t*s),3,'Z')@M.Rotation(math.radians(-f),3,'X')@M.Rotation(math.radians(i*s),3,'Y')).to_quaternion()
        r=b.bone.matrix_local.to_quaternion(); q=r.inverted()@Q@r
        if q.dot(b.rotation_quaternion)<0: q=-q
        b.rotation_quaternion=q; b.location=(0,0,0)
    h=arm.pose.bones['Hips']; h.location=h.bone.matrix_local.to_3x3().inverted()@V(loc)
def lowest(o):
    dg=bpy.context.evaluated_depsgraph_get(); dg.update(); e=o.evaluated_get(dg); me=e.to_mesh(); z=min(v.co.z for v in me.vertices); e.to_mesh_clear(); return z
def sym(d):
    r={}
    for k,v in d.items():
        if k[-1]=='*': r[k[:-1]+'L']=r[k[:-1]+'R']=v
        else: r[k]=v
    return r
def run(p,amp=1.):
    P={}; tau=2*math.pi
    for s,o in(('L',0),('R',.5)):
        a=tau*(p+o); P['UpperLeg'+s]=(12+44*amp*math.sin(a),3); P['LowerLeg'+s]=(-(18+46*(1+math.cos(a+.35))),); P['Foot'+s]=(-4+22*math.sin(a+.2),)
        P['UpperArm'+s]=(-5-48*math.sin(a),17); P['LowerArm'+s]=(88+12*math.sin(-a),0); P['Hand'+s]=(8,)
    y=math.sin(tau*p); P.update(Hips=(-5,0,9*y),Spine=(-6,0,-8*y),Chest=(-4,0,-12*y),Neck=(5,0,5*y),Head=(8,0,6*y)); return P,.075*(1-math.cos(2*tau*p))/2
def keys(ks):
    def f(p):
        for (t0,A,h0,l0),(t1,B,h1,l1) in zip(ks,ks[1:]):
            if p<=t1:
                u=(p-t0)/(t1-t0); u=u*u*(3-2*u); g=lambda d,k:(tuple(d.get(k,(0,)))+(0,0,0))[:3]
                return {k:tuple(a+(b-a)*u for a,b in zip(g(A,k),g(B,k))) for k in set(A)|set(B)},h0+(h1-h0)*u,tuple(a+(b-a)*u for a,b in zip(l0,l1))
        return ks[-1][1],ks[-1][2],ks[-1][3]
    return f
def K(t,d,h=0,l=(0,0)): return (t,sym(d),h,l)
STAND={'UpperArm*':(0,17),'LowerArm*':(14,),'UpperLeg*':(2,2),'LowerLeg*':(-4,)}
R0=run(0)[0]; R1=run(.5)[0]
TUCK={'UpperLegL':(82,),'LowerLegL':(-95,),'UpperLegR':(28,),'LowerLegR':(-88,),'Foot*':(-20,),'UpperArm*':(40,-45),'LowerArm*':(60,),'Spine':(-8,),'Head':(8,)}
FALL={'UpperLegL':(42,),'LowerLegL':(-50,),'UpperLegR':(10,),'LowerLegR':(-48,),'Foot*':(-12,),'UpperArm*':(12,-72),'LowerArm*':(35,),'Spine':(-6,)}
SQ={'UpperLeg*':(72,-6),'LowerLeg*':(-105,),'Foot*':(30,),'Hips':(-14,),'Spine':(-14,),'UpperArm*':(-35,2),'LowerArm*':(50,),'Head':(18,)}
SLD={'Hips':(48,0,0),'Spine':(-12,),'Chest':(-12,),'Head':(-18,),'UpperLegL':(48,),'LowerLegL':(-12,),'UpperLegR':(58,-4),'LowerLegR':(-92,),'FootL':(15,),'UpperArmL':(38,-28),'LowerArmL':(30,),'UpperArmR':(-62,-12),'LowerArmR':(12,)}
BALL={'UpperLeg*':(118,),'LowerLeg*':(-135,),'Spine':(-28,),'Chest':(-26,),'Neck':(-20,),'Head':(-24,),'UpperArm*':(62,6),'LowerArm*':(98,)}
def rolled(a): d=dict(BALL); d['Hips']=(-a,); return d
def dodge(s):
    d=dict(R0); d['Hips']=(-8,18*s,-20*s); d['Spine']=(-6,8*s,-8*s); d['Chest']=(-4,4*s,-6*s); d['Head']=(8,-18*s,8*s); o='L' if s>0 else 'R'; d['UpperArm'+o]=(8,-50); d['LowerArm'+o]=(45,); return d
STB={'Hips':(-24,),'Spine':(-20,),'Head':(26,),'UpperLegL':(66,),'LowerLegL':(-42,),'UpperLegR':(-26,),'LowerLegR':(-58,),'UpperArmL':(82,-32),'UpperArmR':(38,-78),'LowerArm*':(28,)}
HIT={'Hips':(24,),'Spine':(16,),'Head':(-26,),'UpperArm*':(74,-34),'LowerArm*':(22,),'UpperLeg*':(38,-8),'LowerLeg*':(-32,)}
DOWN={'Hips':(82,),'Head':(-14,),'UpperArm*':(4,-68),'LowerArm*':(32,),'UpperLegL':(12,-12),'LowerLegL':(-18,),'UpperLegR':(36,-10),'LowerLegR':(-64,)}
CHEER={'UpperArm*':(168,-14),'LowerArm*':(24,),'UpperLegL':(58,),'LowerLegL':(-84,),'UpperLegR':(4,),'LowerLegR':(-14,),'Head':(12,),'Chest':(7,)}
BRD={'Hips':(-4,0,62),'Spine':(-7,0,-14),'Chest':(-4,0,-16),'Head':(6,0,-30),'UpperLegL':(30,-20),'UpperLegR':(30,-20),'LowerLeg*':(-50,),'Foot*':(18,-10),'UpperArmL':(12,-52),'UpperArmR':(6,-46),'LowerArm*':(32,)}
def wave(base,amp,h=0.,ground=True):
    def f(p):
        s,c=math.sin(2*math.pi*p),math.cos(2*math.pi*p); d={k:(tuple(v)+(0,0,0))[:3] for k,v in sym(base).items()}
        for k,(a,b) in amp.items(): v=d.get(k,(0,0,0)); d[k]=(v[0]+a*s,v[1]+b*c,v[2])
        return d,h*(1+s)/2,(0,0)
    return f
JET={'Hips':(-34,),'Spine':(-4,),'Chest':(6,),'Neck':(12,),'Head':(20,),'UpperLegL':(-4,),'LowerLegL':(-24,),'UpperLegR':(14,),'LowerLegR':(-52,),'Foot*':(-38,),'UpperArm*':(-28,-18),'LowerArm*':(24,)}
# name: (frames, fn, grounded)
CLIPS={'Idle':(60,wave(STAND,{'Chest':(2,0),'Spine':(-1,1),'Head':(-2,1),'UpperArmL':(3,2),'UpperArmR':(-3,2)}),1),'Run':(20,lambda p:(*run(p),(0,0)),1),
'Jump':(18,keys([K(0,R0),K(.25,TUCK),K(.65,TUCK),K(1,FALL)]),0),'Fall':(24,wave(FALL,{'UpperArmL':(9,6),'UpperArmR':(-9,6),'UpperLegL':(6,0)}),0),
'Land':(10,keys([K(0,FALL),K(.35,SQ),K(1,R0)]),1),'Slide':(24,keys([K(0,R0),K(.22,SLD),K(.8,SLD),K(1,R0)]),1),
'Roll':(20,keys([K(0,R0)]+[K(.14+.72*i/8,rolled(45*i+10)) for i in range(8)]+[K(.86,rolled(350)),(1,{**R0,'Hips':(-365,)},0,(0,0))]),1),
'DodgeLeft':(12,keys([K(0,R0),K(.4,dodge(1)),K(1,R1)]),1),'DodgeRight':(12,keys([K(0,R1),K(.4,dodge(-1)),K(1,R0)]),1),
'Stumble':(20,keys([K(0,R0),K(.3,STB),K(.6,{**SQ,'Hips':(-28,)}),K(1,R0)]),1),'Crash':(30,keys([K(0,R0),K(.15,HIT,.16,(0,.12)),K(.42,DOWN,.1,(0,.4)),K(.55,DOWN,0,(0,.48)),K(.68,{**DOWN,'Hips':(74,)},.05,(0,.52)),K(.8,DOWN,0,(0,.55)),K(1,DOWN,0,(0,.55))]),1),
'Victory':(40,keys([K(0,STAND),K(.15,SQ),K(.35,CHEER,.28),K(.5,SQ),K(.7,{**CHEER,'UpperLegL':(4,),'LowerLegL':(-14,),'UpperLegR':(58,),'LowerLegR':(-84,)},.28),K(.85,SQ),K(1,STAND)]),1),
'Hoverboard':(48,wave(BRD,{'UpperArmL':(8,7),'UpperArmR':(-8,7),'Spine':(3,3),'LowerLegL':(-5,0),'LowerLegR':(-5,0),'UpperLegL':(3,0),'UpperLegR':(3,0)}),1),
'Jetpack':(40,wave(JET,{'UpperLegL':(9,0),'UpperLegR':(-9,0),'UpperArmL':(6,5),'UpperArmR':(-6,5),'Hips':(3,3)},.05),0)}
def animate(arm,ref):
    sc=bpy.context.scene; arm.animation_data_create()
    for n,(fr,fn,gr) in CLIPS.items():
        act=bpy.data.actions.new(n); act.use_fake_user=True; arm.animation_data.action=act
        for b in arm.pose.bones: b.rotation_quaternion=(1,0,0,0)
        for i in range(fr+1):
            P,h,l=fn(i/fr); setpose(arm,P,(l[0],l[1],0)); z=-lowest(ref)+h if gr else h
            setpose(arm,P,(l[0],l[1],z))
            for b in arm.pose.bones: b.keyframe_insert('rotation_quaternion',frame=i)
            arm.pose.bones['Hips'].keyframe_insert('location',frame=i)
    arm.animation_data.action=None
def export(objs,name,anim):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,name+'.fbx'),use_selection=True,apply_scale_options='FBX_SCALE_ALL',add_leaf_bones=False,bake_anim=anim,bake_anim_use_all_actions=anim,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0.05,object_types={'ARMATURE','MESH'},mesh_smooth_type='OFF')

bpy.ops.wm.read_factory_settings(use_empty=True); os.makedirs(PREV,exist_ok=True)
sc=bpy.context.scene; sc.render.fps=30; mat=palette(); arm=rig(); objs={}
for n,f in CH.items():
    m=Mesh(); f(m); objs[n]=m.obj(n,mat,arm); print('TRIS',n,sum(len(p.vertices)-2 for p in objs[n].data.polygons))
for n,o in objs.items(): export([arm,o],'CR_'+n,False)
animate(arm,objs['Zaya']); export([arm],'CR_Animations',True); print('CLIPS',len(CLIPS))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)),'characters.blend'))

# ---- preview sheets: static copies of evaluated poses ----
def snap(o,x,y=0,rot=0):
    dg=bpy.context.evaluated_depsgraph_get(); dg.update(); me=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); c=bpy.data.objects.new('s',me); c.location=(x,y,0); c.rotation_euler=(0,0,math.radians(rot)); sc.collection.objects.link(c); return c
def shot(cs,path,w,h,cx,span):
    cam.location=(cx,-9,1.35); cam.rotation_euler=(math.radians(86.5),0,0); cam.data.ortho_scale=span; sc.render.resolution_x=w; sc.render.resolution_y=h; sc.render.filepath=path; bpy.ops.render.render(write_still=True)
    for c in cs: bpy.data.objects.remove(c)
cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); cam.data.type='ORTHO'; sc.collection.objects.link(cam); sc.camera=cam
for rot,e,c in(((50,10,-35),3.2,(1,.93,.82)),((60,0,140),1.6,(.6,.8,1))):
    l=bpy.data.objects.new('l',bpy.data.lights.new('l','SUN')); l.data.energy=e; l.data.color=c; l.rotation_euler=[math.radians(a) for a in rot]; sc.collection.objects.link(l)
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True
bg=next((n for n in w.node_tree.nodes if n.type=='BACKGROUND'),None)
if bg: bg.inputs[0].default_value=(.42,.5,.62,1); bg.inputs[1].default_value=.7
sc.render.engine='BLENDER_EEVEE'; sc.view_settings.view_transform='Standard'
for b in arm.pose.bones: b.rotation_quaternion=(1,0,0,0); b.location=(0,0,0)
P,h,l=CLIPS['Idle'][1](0); setpose(arm,P)
cs=[snap(o,i*1.0,0,22) for i,o in enumerate(objs.values())]+[snap(o,i*1.0,0,180-20) for i,o in enumerate(objs.values())]
for o in objs.values(): o.hide_render=True
[setattr(c.location,'z',0 if i>=len(objs) else 2.05) for i,c in enumerate(cs)]; cam.location=(5.5,-9,1.95); cam.rotation_euler=(math.radians(90),0,0); cam.data.ortho_scale=12.2; sc.render.resolution_x=2000; sc.render.resolution_y=680; sc.render.filepath=os.path.join(PREV,'cast.png'); bpy.ops.render.render(write_still=True); [bpy.data.objects.remove(c) for c in cs]
z=objs['Zaya']; row=[('Run',0),('Run',.125),('Run',.25),('Run',.375),('Jump',.4),('Fall',0),('Land',.35),('Slide',.5),('Roll',.4),('DodgeLeft',.4),('Stumble',.3),('Crash',.15),('Crash',1),('Victory',.35),('Hoverboard',0),('Jetpack',0)]
for tag,rot in(('side',90),('back',180)):
    cs=[]
    for i,(n,p) in enumerate(row):
        fr,fn,gr=CLIPS[n]; P,h,l=fn(p); setpose(arm,P); zz=-lowest(z)+h if gr else h; setpose(arm,P,(0,0,zz)); cs.append(snap(z,(i%8)*1.5,0,rot)); cs[-1].location.z=(1-i//8)*2.1
    cam_z=2.0
    cam.data.ortho_scale=12.4; cam.location=(5.25,-9,1.95); cam.rotation_euler=(math.radians(90),0,0); sc.render.resolution_x=2000; sc.render.resolution_y=720; sc.render.filepath=os.path.join(PREV,f'poses_{tag}.png'); bpy.ops.render.render(write_still=True)
    for c in cs: bpy.data.objects.remove(c)
print('DONE')
