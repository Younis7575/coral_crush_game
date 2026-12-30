"""Shop portraits of every runner and outfit, from the scene saved by build_characters.py.
Run: blender -b --factory-startup -P render_portraits.py -- <Art/Characters> <Sprites folder>"""
import bpy, sys, os, math
ART, OUT = sys.argv[sys.argv.index('--')+1:][:2]
bpy.ops.wm.open_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)),'characters.blend')); sc=bpy.context.scene
arm=bpy.data.objects['Rig']; act=bpy.data.actions['Idle']; arm.animation_data.action=act; arm.animation_data.action_slot=act.slots[0]; sc.frame_set(8)
people=[o for o in sc.objects if o.type=='MESH' and o.parent==arm]
for o in list(sc.objects):
    if o.type in('LIGHT','CAMERA'): bpy.data.objects.remove(o)
cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'; cam.rotation_euler=(math.radians(87),0,0)
for r,e,c in(((52,8,-32),3.6,(1,.95,.86)),((64,0,142),3.4,(.35,.85,1)),((70,0,-150),1.6,(1,.45,.85))): l=bpy.data.objects.new('l',bpy.data.lights.new('l','SUN')); l.data.energy=e; l.data.color=c; l.rotation_euler=[math.radians(a) for a in r]; sc.collection.objects.link(l)
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; n=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); n.inputs[0].default_value=(.55,.7,.95,1); n.inputs[1].default_value=.7
sc.render.engine='BLENDER_EEVEE'; sc.view_settings.view_transform='Standard'; sc.render.film_transparent=True; sc.render.resolution_x=sc.render.resolution_y=360; arm.rotation_euler=(0,0,math.radians(18))
def shot(name,who,z,scale):
    for o in people: o.hide_render=o.name!=who
    cam.location=(0,-6,z+.3); cam.data.ortho_scale=scale; sc.render.filepath=os.path.join(OUT,name+'.png'); bpy.ops.render.render(write_still=True)
mat=people[0].active_material; tex=next(n for n in mat.node_tree.nodes if n.type=='TEX_IMAGE'); base=tex.image
for o in people: shot('char_'+o.name.lower(),o.name,1.33,1.02)
for s in('Original','Midnight','Sunset','Royal','Lumen'):
    tex.image=base if s=='Original' else bpy.data.images.load(os.path.join(ART,'CR_Palette_'+s+'.png')); tex.interpolation='Closest'; shot('skin_'+s.lower(),'Explorer',1.08,1.5)
print('DONE')
