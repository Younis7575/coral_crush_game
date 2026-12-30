"""Hero cut-out for the app icon. Run: blender -b --factory-startup -P render_icon.py -- <out.png>"""
import bpy, sys, os, math
bpy.ops.wm.open_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)),'characters.blend')); sc=bpy.context.scene
arm=bpy.data.objects['Rig']; act=bpy.data.actions['Jump']; arm.animation_data.action=act; arm.animation_data.action_slot=act.slots[0]; sc.frame_set(9); arm.rotation_euler=(0,math.radians(8),math.radians(28))
for o in list(sc.objects):
    if o.type in('LIGHT','CAMERA'): bpy.data.objects.remove(o)
    elif o.type=='MESH': o.hide_render=o.name!='Younis'
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.location=(.17,-4,1.40); c.rotation_euler=(math.radians(89),0,0); c.data.type='ORTHO'; c.data.ortho_scale=1.12
for r,e,k in(((50,8,-32),4.2,(1,.95,.86)),((62,0,142),5,(.3,.85,1)),((66,0,-140),3,(1,.5,.85))): l=bpy.data.objects.new('l',bpy.data.lights.new('l','SUN')); l.data.energy=e; l.data.color=k; l.rotation_euler=[math.radians(a) for a in r]; sc.collection.objects.link(l)
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; n=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); n.inputs[0].default_value=(.55,.7,.95,1); n.inputs[1].default_value=1
sc.render.engine='BLENDER_EEVEE'; sc.view_settings.view_transform='Standard'; sc.render.film_transparent=True; sc.render.resolution_x=sc.render.resolution_y=1024; sc.render.filepath=sys.argv[-1]; bpy.ops.render.render(write_still=True)
