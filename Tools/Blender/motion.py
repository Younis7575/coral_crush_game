"""Animation clips for the shared runner skeleton: planted feet, two-bone IK, measured foot speed.
Run after build_characters.py: blender -b --factory-startup -P motion.py -- <Art/Characters> <preview folder>
The rig faces -Y. `f` is the distance forward, `z` the height, angles are degrees."""
import bpy, sys, os, math
from mathutils import Vector as V, Matrix as M
OUT, PREV = sys.argv[sys.argv.index('--')+1:][:2]; HERE=os.path.dirname(os.path.abspath(__file__)); os.makedirs(PREV,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=os.path.join(HERE,'characters.blend')); sc=bpy.context.scene; arm=bpy.data.objects['Rig']; FPS=60; sc.render.fps=FPS
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
for o in list(sc.objects):
    if o.type in('LIGHT','CAMERA'): bpy.data.objects.remove(o)
BN=arm.data.bones; REST={b.name:b.matrix_local.to_3x3() for b in BN}; HEAD={b.name:b.head_local.copy() for b in BN}; SIDE={'L':1,'R':-1}; TAU=2*math.pi
R=lambda d,a:M.Rotation(math.radians(d),3,a); sin=lambda x:math.sin(TAU*x); cos=lambda x:math.cos(TAU*x)
def ang(name,a):
    f,i,t=(tuple(a)+(0,0,0))[:3]; s=-1 if name[-1]=='R' and name[:-1]+'L' in HEAD else 1; return R(t*s,'Z')@R(-f,'X')@R(i*s,'Y')
def mix(a,b,t): return a+(b-a)*t
def smooth(t): t=max(0,min(1,t)); return t*t*(3-2*t)

# ---------------- legs ----------------
HIP,KNEE,ANK=(HEAD['UpperLegL'],HEAD['LowerLegL'],HEAD['FootL']); L1=(KNEE-HIP).length; L2=(ANK-KNEE).length; SOLE=ANK.z; BALL=.165   # pivot of the foot, forward of the ankle
def frame(d,lat): x=(lat-d*lat.dot(d)).normalized(); return M((x,d,x.cross(d))).transposed()
def leg(P,s,Wh,hips,target,pitch,out=4):
    """Bends one leg so that its ankle reaches `target`. pitch > 0 lifts the toes."""
    x=SIDE[s]; H=hips+Wh@(HEAD['UpperLeg'+s]-HEAD['Hips']); D=target-H; d=min(D.length,(L1+L2)*.9985); u=D.normalized(); a=(L1*L1-L2*L2+d*d)/(2*d); h=math.sqrt(max(0,L1*L1-a*a))
    fw=Wh@V((0,-1,0)); n=(fw-u*fw.dot(u)).normalized(); K=H+u*a+n*h; A=H+u*d; lat=Wh@V((1,0,0)); X=V((1,0,0))
    Wt=frame((K-H).normalized(),lat)@frame((HEAD['LowerLeg'+s]-HEAD['UpperLeg'+s]).normalized(),X).transposed(); Ws=frame((A-K).normalized(),lat)@frame((HEAD['Foot'+s]-HEAD['LowerLeg'+s]).normalized(),X).transposed()
    P['UpperLeg'+s]=Wh.transposed()@Wt; P['LowerLeg'+s]=Wt.transposed()@Ws; P['Foot'+s]=Ws.transposed()@(R(out*x,'Z')@R(-pitch,'X'))
def ankle(ball_f,heel): t=math.radians(heel); return ball_f-BALL*math.cos(t)+SOLE*math.sin(t), BALL*math.sin(t)+SOLE*math.cos(t)

def spline(ks,u):
    """Cubic curve through (time, values) without a stop at each key."""
    n=len(ks)
    for i in range(n-1):
        t0,a=ks[i][:2]; t1,b=ks[i+1][:2]
        if u<=t1 or i==n-2:
            h=t1-t0; w=max(0,min(1,(u-t0)/h)); out=[]
            for j in range(len(a)):
                m0=(b[j]-ks[i-1][1][j])/(t1-ks[i-1][0]) if i>0 else 0; m1=(ks[i+2][1][j]-a[j])/(ks[i+2][0]-t0) if i<n-2 else 0
                if len(ks[i])>2 and ks[i][2]: m0=ks[i][2][j]
                if len(ks[i+1])>2 and ks[i+1][2]: m1=ks[i+1][2][j]
                w2,w3=w*w,w*w*w; out.append((2*w3-3*w2+1)*a[j]+(w3-2*w2+w)*h*m0+(3*w2-2*w3)*b[j]+(w3-w2)*h*m1)
            return out

# ---------------- running ----------------
def gait_of(v):
    """Cycle time, contact share and posture for a ground speed in m/s."""
    k=max(0,min(1,(v-8)/18)); T=mix(.52,.36,k**.8); reach=mix(.60,.70,min(1,k*2)); return dict(v=v,T=T,duty=reach/v/T,reach=reach,front=reach*mix(.55,.54,k),lean=mix(7,13,k),k=k)
def run(v,dip=lambda p:0,flail=lambda p:0,pitch=lambda p:0):
    g=gait_of(v); k,d,T=g['k'],g['duty'],g['T']; sw=(1-d)*T
    def foot(p):
        p%=1
        if p<=d:
            u=p/d; heel=-4*(1-u)**2+36*smooth((u-.30)/.70); f,z=ankle(g['front']-g['v']*p*T,max(0,heel)); return f,z,-heel
        u=(p-d)/(1-d); f0,z0=ankle(g['front']-g['reach'],36); f1,z1=ankle(g['front'],0); e=.0012   # exact speed at both ends keeps the curve continuous
        far=mix(-.46,-.52,k); kick=mix(.42,.50,k); knee=mix(.36,.43,k)
        ks=[(0,(f0,z0,-36),(-g['v']*sw*.45,1.35,-90)),(.17,(far,kick-.06,-62)),(.36,(-.24,kick+.03,-58)),(.55,(.10,knee,-30)),(.73,(.35,knee-.10,-6)),(.89,(.405,.185,6)),(1,(f1,z1,3),(-g['v']*sw*.42,-.35,-10))]
        return spline(ks,u)
    def pose(p):
        P={}; q=p-d/2; low=dip(p); fl=flail(p); yaw=mix(7,10,k)*cos(q+.02); lst=mix(4.5,3.5,k)*cos(q)
        z=.752-mix(.020,.014,k)*cos(2*q)-low; hips=V((.013*cos(q),-.02,z)); Wh=R(-lst*.8,'Y')@R(g['lean']*.5+pitch(p)*.5,'X')@R(-yaw,'Z'); P['Hips']=Wh
        for s,o in(('L',0),('R',.5)):
            f,h,t=foot(p+o); x=SIDE[s]*mix(.075,.055,k); leg(P,s,Wh,hips,V((x,-f,h)),t)
        # The shoulders turn against the pelvis, the head stays level and looks ahead.
        tw=mix(9,12,k)*cos(q-.02); P['Spine']=(-g['lean']*.3-pitch(p)*.3,lst*.6,yaw+tw*.45); P['Chest']=(-g['lean']*.2-pitch(p)*.2-2*cos(2*q),lst*.3,tw*.55); P['Neck']=(g['lean']*.45+pitch(p)*.45,0,-tw*.45); P['Head']=(g['lean']*.5+pitch(p)*.4+1.5*cos(2*q),-lst*.2,-tw*.5)
        for s,o in(('L',0),('R',.5)):
            a=cos(q+o); back=max(0,a); fore=max(0,-a); lag=cos(q+o-.06)   # the arm is back while the same leg is forward
            P['UpperArm'+s]=(mix(-10-52*back+44*fore,55,fl),mix(12+5*back-10*fore,-58,fl),0); P['LowerArm'+s]=(mix(92-16*max(0,lag)+18*max(0,-lag),38,fl),mix(6*fore,0,fl),mix(-14-20*fore,0,fl)); P['Hand'+s]=(10-10*lag,0,0)
        return P,hips
    return round(T*FPS),pose,None

# ---------------- keyed poses ----------------
def sym(d):
    r={}
    for k,v in d.items():
        for n in([k[:-1]+'L',k[:-1]+'R'] if k[-1]=='*' else [k]): r[n]=v
    return r
def flip(d):
    r={}
    for k,v in d.items(): n=k[:-1]+('R' if k[-1]=='L' else 'L') if k[-1] in'LR' and k!='Hips' else k; r[n]=v if n!=k else (v[0],)+tuple(-q for q in v[1:])
    return r
def keyed(sec,ks,ground=1,loop=False):
    """ks: (time, pose, lift, forward). Unused joints rest at zero."""
    ks=[(k[0],sym(k[1]),k[2] if len(k)>2 else 0,k[3] if len(k)>3 else 0) for k in ks]; J=sorted({j for k in ks for j in k[1]}); vec=lambda k:sum(((tuple(k[1].get(j,(0,)))+(0,0,0))[:3] for j in J),())+(k[2],k[3]); arr=[(k[0],vec(k)) for k in ks]
    def pose(p): v=spline(arr,p); return {j:v[i*3:i*3+3] for i,j in enumerate(J)},(v[-2],v[-1])
    return round(sec*FPS),pose,ground
REL={'UpperArm*':(4,13),'LowerArm*':(20,),'Hand*':(6,)}
PUSH={'Hips':(-9,0,-6),'Spine':(-3,0,10),'Chest':(-2,0,8),'Head':(9,0,-8),'UpperLegL':(-30,),'LowerLegL':(-10,),'FootL':(-34,),'UpperLegR':(66,),'LowerLegR':(-92,),'FootR':(-8,),'UpperArmL':(62,-4),'LowerArmL':(92,),'UpperArmR':(-48,14),'LowerArmR':(76,)}
LEAP={'Hips':(-7,0,-9),'Spine':(-6,0,8),'Chest':(-5,0,6),'Head':(10,0,-4),'UpperLegL':(-22,),'LowerLegL':(-74,),'FootL':(-42,),'UpperLegR':(92,),'LowerLegR':(-78,),'FootR':(-4,),'UpperArmL':(78,-26),'LowerArmL':(58,),'UpperArmR':(-30,-34),'LowerArmR':(48,)}
GATHER={'Hips':(-10,0,-3),'Spine':(-10,),'Chest':(-6,),'Head':(14,),'UpperLegL':(38,),'LowerLegL':(-98,),'FootL':(-30,),'UpperLegR':(78,),'LowerLegR':(-84,),'FootR':(2,),'UpperArmL':(34,-54),'LowerArmL':(40,),'UpperArmR':(20,-60),'LowerArmR':(42,)}
REACH={'Hips':(-5,0,2),'Spine':(-7,),'Chest':(-4,),'Head':(9,),'UpperLegL':(50,),'LowerLegL':(-52,),'FootL':(4,),'UpperLegR':(12,),'LowerLegR':(-66,),'FootR':(-24,),'UpperArmL':(8,-66),'LowerArmL':(34,),'UpperArmR':(14,-60),'LowerArmR':(38,)}
JUMP=[(0,PUSH),(.30,LEAP),(.68,GATHER),(1,REACH)]
def wave(sec,base,amp,h=0):
    b={k:(tuple(v)+(0,0,0))[:3] for k,v in sym(base).items()}
    def pose(p):
        d=dict(b)
        for k,(a,c,n,ph) in amp.items(): v=d.get(k,(0,0,0)); d[k]=(v[0]+a*sin(p*n+ph),v[1]+c*sin(p*n+ph+.2),v[2])
        return d,(h*(1+sin(p))/2,0)
    return round(sec*FPS),pose,0
SQ={'UpperLeg*':(76,-8),'LowerLeg*':(-108,),'Foot*':(30,),'Hips':(-16,),'Spine':(-14,),'UpperArm*':(-42,4),'LowerArm*':(42,),'Head':(22,)}
SLD={'Hips':(50,4,10),'Spine':(-16,-2,-6),'Chest':(-14,0,-6),'Neck':(-6,),'Head':(-14,0,2),'UpperLegL':(46,2),'LowerLegL':(-8,),'FootL':(12,),'UpperLegR':(62,-16),'LowerLegR':(-104,),'FootR':(-10,),'UpperArmL':(48,-30),'LowerArmL':(26,),'UpperArmR':(-66,-20),'LowerArmR':(8,),'HandR':(-30,)}
DROP={**GATHER,'Hips':(14,),'UpperLegL':(64,),'LowerLegL':(-70,),'UpperArmR':(-40,-20)}
RISE={'Hips':(-14,0,-4),'Spine':(-12,),'Chest':(-6,),'Head':(16,),'UpperLegL':(64,),'LowerLegL':(-86,),'FootL':(16,),'UpperLegR':(4,),'LowerLegR':(-82,),'FootR':(-34,),'UpperArmL':(-46,10),'LowerArmL':(78,),'UpperArmR':(44,2),'LowerArmR':(96,)}
BALLP={'UpperLeg*':(120,4),'LowerLeg*':(-138,),'Foot*':(-10,),'Spine':(-30,),'Chest':(-28,),'Neck':(-22,),'Head':(-26,),'UpperArm*':(66,8),'LowerArm*':(104,)}
def ball(a): return {**BALLP,'Hips':(-a,)}
HIT={'Hips':(16,0,8),'Spine':(20,),'Chest':(14,),'Neck':(-16,),'Head':(-26,),'UpperArm*':(82,-38),'LowerArm*':(24,),'UpperLegL':(48,-6),'LowerLegL':(-30,),'UpperLegR':(26,-12),'LowerLegR':(-52,)}
FLYB={'Hips':(48,4,6),'Spine':(-10,),'Chest':(-10,),'Neck':(-14,),'Head':(-16,),'UpperArm*':(70,-60),'LowerArm*':(18,),'UpperLegL':(62,-8),'LowerLegL':(-24,),'UpperLegR':(44,-14),'LowerLegR':(-58,)}
DOWN={'Hips':(84,),'Head':(-10,0,18),'UpperArmL':(6,-72),'LowerArmL':(26,),'UpperArmR':(-6,-58),'LowerArmR':(44,),'UpperLegL':(10,-12),'LowerLegL':(-14,),'UpperLegR':(38,-12),'LowerLegR':(-72,)}
SITUP={**DOWN,'Head':(-30,0,-14),'Neck':(-14,),'Chest':(-14,),'UpperArmR':(60,-20),'LowerArmR':(112,)}
CHEER={'UpperArmL':(170,-16),'LowerArmL':(18,),'UpperArmR':(158,-24),'LowerArmR':(46,),'UpperLegL':(54,),'LowerLegL':(-84,),'FootL':(-20,),'UpperLegR':(-4,),'LowerLegR':(-18,),'FootR':(-34,),'Head':(14,),'Chest':(10,),'Spine':(4,)}
PUMP={'UpperArmL':(-10,10),'LowerArmL':(96,),'UpperArmR':(104,4),'LowerArmR':(96,),'Hips':(-6,0,12),'Spine':(-6,0,8),'UpperLeg*':(20,-6),'LowerLeg*':(-34,),'Foot*':(14,),'Head':(6,0,-10)}
BRD={'Hips':(-6,0,60),'Spine':(-9,0,-14),'Chest':(-5,0,-16),'Head':(8,0,-28),'UpperLegL':(36,-20),'UpperLegR':(34,-20),'LowerLegL':(-60,),'LowerLegR':(-56,),'Foot*':(20,-10),'UpperArmL':(14,-56),'UpperArmR':(4,-46),'LowerArm*':(30,)}
JET={'Hips':(-34,),'Spine':(-4,),'Chest':(6,),'Neck':(12,),'Head':(20,),'UpperLegL':(-4,),'LowerLegL':(-24,),'UpperLegR':(14,),'LowerLegR':(-52,),'Foot*':(-38,),'UpperArm*':(-28,-18),'LowerArm*':(24,)}

SWM={'Hips':(-70,),'Spine':(6,),'Chest':(10,),'Neck':(18,),'Head':(30,),'UpperLeg*':(2,-3),'LowerLeg*':(-16,),'Foot*':(-42,),'UpperArm*':(150,-14),'LowerArm*':(16,),'Hand*':(-6,)}

# ---------------- standing, feet stay where they are ----------------
def stand(sec,extra=None):
    def pose(p):
        sh=sin(p); br=sin(p*2); P={'Spine':(1.2*br,1.6*sh,2*sin(p+.1)),'Chest':(1.8*br,1.2*sh,2*sin(p+.15)),'Neck':(-1*br,-1*sh,0),'Head':(-1.5*br+1,-1.4*sh,5*sin(p+.3)),'UpperArmL':(4+2*sin(p*2+.1),13+1.2*br,0),'UpperArmR':(3+2*sin(p*2+.22),13+1.2*br,0),'LowerArmL':(20+3*sin(p*2+.2),),'LowerArmR':(24+3*sin(p*2+.3),),'HandL':(6,),'HandR':(8,)}
        Wh=R(-2.2*sh,'Y')@R(1*br,'X')@R(3*sin(p+.05),'Z'); hips=V((.024*sh,0,.765-.006*(1-br)-.004*sh*sh)); P['Hips']=Wh
        for s,f,o in(('L',.05,9),('R',-.03,14)): leg(P,s,Wh,hips,V((SIDE[s]*.115,-f,SOLE)),0,o)
        if extra:
            for k,v in extra(p).items(): a=(tuple(P.get(k,(0,)))+(0,0,0))[:3]; P[k]=tuple(x+y for x,y in zip(a,v))
        return P,hips
    return round(sec*FPS),pose,None
env=lambda p,a,b,c,d:smooth((p-a)/(b-a))*(1-smooth((p-c)/(d-c)))
def look(p): a=env(p,.06,.2,.36,.48); b=env(p,.44,.58,.76,.94); return {'Head':(-4*a+16*b,0,38*a-8*b),'Neck':(0,0,16*a),'Chest':(8*b,0,14*a),'UpperArmL':(150*b,-14*b,0),'UpperArmR':(140*b,-20*b,0),'LowerArmL':(24*b,0,0),'LowerArmR':(40*b,0,0)}
def hello(p): a=env(p,.04,.22,.78,.98); return {'UpperArmR':(38*a,-112*a,0),'LowerArmR':(62*a,28*a*sin(p*4),0),'HandR':(0,16*a*sin(p*4+.1),0),'Head':(3*a,7*a,-6*a),'Chest':(3*a,4*a,-6*a),'Spine':(0,3*a,0)}

SPEEDS=(8,11,14,18,22,26,32); CLIPS={'Idle':stand(4),'IdleLook':stand(3.4,look),'Wave':stand(2,hello)}
for v in SPEEDS: CLIPS[f'Run{v}']=run(v)
for v in(11,18,26): CLIPS[f'Land{v}']=run(v,lambda p:.095*math.exp(-p*4.2)*min(1,.55+p*8),lambda p:.75*(1-smooth(p/.55)),lambda p:9*(1-smooth(p/.6)))
for v in(8,18): CLIPS[f'Stumble{v}']=run(v,lambda p:.10*env(p,0,.2,.45,1),lambda p:env(p,-.01,.14,.5,1),lambda p:26*env(p,-.01,.18,.42,1))
CLIPS.update(Jump=keyed(.42,JUMP,0),JumpR=keyed(.42,[(t,flip(sym(d))) for t,d in JUMP],0),Fall=wave(.9,REACH,{'UpperArmL':(9,7,1,0),'UpperArmR':(9,7,1,.5),'UpperLegL':(5,0,1,.2),'UpperLegR':(5,0,1,.7),'Spine':(2,0,1,.1)}),
 Slide=keyed(.72,[(0,DROP),(.16,SLD),(.42,{**SLD,'Hips':(53,5,12),'UpperArmL':(54,-36)}),(.74,{**SLD,'Hips':(47,3,8)}),(1,RISE)]),
 Roll=keyed(.62,[(0,{**SQ,'Hips':(-34,),'UpperArm*':(74,2)})]+[(.12+.70*i/8,ball(38+45*i*.86)) for i in range(9)]+[(1,{**RISE,'Hips':(-374,)})]),
 Crash=keyed(1.15,[(0,{'UpperLegL':(40,),'LowerLegL':(-30,),'UpperLegR':(-14,),'LowerLegR':(-60,),'UpperArm*':(30,-10),'LowerArm*':(70,)}),(.09,HIT,.05,-.05),(.24,FLYB,.26,-.30),(.40,{**DOWN,'Hips':(80,)},.0,-.52),(.49,{**DOWN,'Hips':(74,),'UpperLegL':(34,-12)},.075,-.60),(.60,DOWN,0,-.68),(.80,SITUP,0,-.70),(1,{**SITUP,'Head':(-24,0,12)},0,-.70)]),
 Victory=keyed(1.6,[(0,REL),(.12,SQ),(.28,CHEER,.30),(.42,{**SQ,'UpperArm*':(110,-20)}),(.54,PUMP),(.64,{**PUMP,'UpperArmR':(142,-4),'LowerArmR':(60,)}),(.74,PUMP),(.86,{**PUMP,'UpperArmR':(142,-4),'LowerArmR':(60,)}),(1,REL)]),
 Hoverboard=wave(1.6,BRD,{'UpperArmL':(8,8,1,0),'UpperArmR':(8,8,1,.5),'Spine':(3,3,1,.1),'Chest':(2,2,1,.2),'LowerLegL':(6,0,1,.25),'LowerLegR':(6,0,1,.25),'UpperLegL':(4,0,1,.75),'UpperLegR':(4,0,1,.75)}),
 Swim=wave(.8,SWM,{'UpperLegL':(16,0,1,0),'UpperLegR':(16,0,1,.5),'LowerLegL':(13,0,1,.86),'LowerLegR':(13,0,1,.36),'FootL':(10,0,1,.75),'FootR':(10,0,1,.25),'UpperArmL':(5,5,1,.1),'UpperArmR':(5,5,1,.6),'Hips':(3,5,1,.2),'Chest':(3,4,1,.45)},.04),
 Jetpack=wave(1.3,JET,{'UpperLegL':(10,0,1,0),'UpperLegR':(10,0,1,.5),'LowerLegL':(8,0,1,.9),'LowerLegR':(8,0,1,.4),'UpperArmL':(6,6,1,0),'UpperArmR':(6,6,1,.5),'Hips':(3,3,1,.3)},.05))
CLIPS['Hoverboard']=CLIPS['Hoverboard'][:2]+(1,)

REF=bpy.data.objects['Zaya']
def lowest(o=REF): dg=bpy.context.evaluated_depsgraph_get(); dg.update(); e=o.evaluated_get(dg); me=e.to_mesh(); z=min(v.co.z for v in me.vertices); e.to_mesh_clear(); return z
LAST={}
def apply(P,loc):
    for b in arm.pose.bones:
        a=P.get(b.name,(0,0,0)); W=a if isinstance(a,M) else ang(b.name,a); r=REST[b.name].to_quaternion(); q=r.inverted()@W.to_quaternion()@r
        if b.name in LAST and q.dot(LAST[b.name])<0: q=-q
        LAST[b.name]=q; b.rotation_quaternion=q; b.location=(0,0,0)
    arm.pose.bones['Hips'].location=REST['Hips'].inverted()@(V(loc)-HEAD['Hips'])
def place(clip,p):
    n,fn,gr=clip; P,l=fn(p)
    if gr is None: apply(P,l); return
    base=V((0,-l[1],HEAD['Hips'].z+l[0])); apply(P,base)
    if gr: base.z-=lowest()-l[0]; apply(P,base)
arm.animation_data_create()
for name,c in CLIPS.items():
    act=bpy.data.actions.new(name); act.use_fake_user=True; arm.animation_data.action=act; LAST.clear()
    for i in range(c[0]+1):
        place(c,i/c[0])
        for b in arm.pose.bones: b.keyframe_insert('rotation_quaternion',frame=i)
        arm.pose.bones['Hips'].keyframe_insert('location',frame=i)
arm.animation_data.action=None
bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); bpy.context.view_layer.objects.active=arm
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,'CR_Animations.fbx'),use_selection=True,apply_scale_options='FBX_SCALE_ALL',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,object_types={'ARMATURE'},mesh_smooth_type='OFF')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE,'characters.blend')); print('CLIPS',{k:c[0] for k,c in CLIPS.items()}); print('GAITS',{v:(round(gait_of(v)['T'],3),round(gait_of(v)['duty'],3)) for v in SPEEDS})

# ---------------- review sheets ----------------
cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); cam.data.type='ORTHO'; sc.collection.objects.link(cam); sc.camera=cam; cam.rotation_euler=(math.radians(90),0,0)
for rot,e,c in(((50,10,-35),3.2,(1,.93,.82)),((60,0,140),1.8,(.6,.8,1))): l=bpy.data.objects.new('l',bpy.data.lights.new('l','SUN')); l.data.energy=e; l.data.color=c; l.rotation_euler=[math.radians(a) for a in rot]; sc.collection.objects.link(l)
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.42,.5,.62,1); sc.render.engine='BLENDER_EEVEE'; sc.view_settings.view_transform='Standard'
for o in sc.objects:
    if o.type=='MESH': o.hide_render=True
def sheet(name,rows,rot,who='Zaya',gap=1.25):
    o=bpy.data.objects[who]; cs=[]; n=max(len(r) for r in rows)
    for j,r in enumerate(rows):
        for i,(c,p) in enumerate(r):
            place(CLIPS[c],p); dg=bpy.context.evaluated_depsgraph_get(); dg.update(); k=bpy.data.objects.new('s',bpy.data.meshes.new_from_object(o.evaluated_get(dg))); k.location=(i*gap,0,-j*2.05); k.rotation_euler=(0,0,math.radians(rot)); sc.collection.objects.link(k); cs.append(k)
        g=bpy.data.objects.new('g',bpy.data.meshes.new('g')); g.data.from_pydata([(-1,-1,0),(n*gap,-1,0),(n*gap,1,0),(-1,1,0)],[],[(0,1,2,3)]); g.location.z=-j*2.05-.002; sc.collection.objects.link(g); cs.append(g)
    W=n*gap+.2; H=len(rows)*2.05; cam.data.ortho_scale=max(W,H); cam.location=((n-1)*gap/2,-9,1.9-H/2); sc.render.resolution_x=1900; sc.render.resolution_y=round(1900*H/W); sc.render.filepath=os.path.join(PREV,name+'.png'); bpy.ops.render.render(write_still=True)
    for c in cs: bpy.data.objects.remove(c)
sheet('run',[[('Run11',i/10) for i in range(10)],[('Run26',i/10) for i in range(10)]],90); sheet('run_front',[[('Run11',i/10) for i in range(10)],[('Run18',i/10) for i in range(10)]],0,'Younis')
sheet('moves',[[('Jump',i/9) for i in range(10)],[('Slide',i/9) for i in range(10)],[('Roll',i/9) for i in range(10)],[('Crash',i/9) for i in range(10)]],90)
sheet('moves2',[[('Land18',i/9) for i in range(10)],[('Stumble18',i/9) for i in range(10)],[('Victory',i/9) for i in range(10)]],50); sheet('idle',[[('Idle',i/4) for i in range(4)]+[('IdleLook',i/8) for i in(2,3,5,6)]+[('Wave',i/8) for i in(2,4)]],0,'Younis')
sheet('swim',[[('Swim',i/8) for i in range(8)],[('Jetpack',i/8) for i in range(8)]],90)
print('DONE')
