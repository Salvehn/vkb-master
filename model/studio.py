"""Headless product studio. Run blender -b --factory-startup --python-exit-code 1 --python studio.py -- --family stecs --quality"""
import argparse, sys, json, hashlib, uuid, math
from pathlib import Path
import bpy
from mathutils import Vector

assert bpy.app.background
models=dict(gladiator='sticks',gunfighter='sticks',stecs='stecs',sem='panels',fsm='panels',gnx='quadrant')
parser=argparse.ArgumentParser()
parser.add_argument('--family',required=True,choices=models)
parser.add_argument('--directory',type=Path,required=True)
parser.add_argument('--quality',action='store_true')
parser.add_argument('--elevation',type=float)
parser.add_argument('--yaw',type=float)
parser.add_argument('--qa',type=Path)
parser.add_argument('--save',action='store_true')
parser.add_argument('--exposure',type=float,default=-.63)
args=parser.parse_args(sys.argv[sys.argv.index('--')+1:])
family=args.family
base=args.directory.resolve()
base.mkdir(exist_ok=True,parents=True)
root=Path(__file__).resolve().parent
helpers=root/'parts.py'
model=root/(models[family]+'.py')
key=uuid.uuid4().hex+'-'+hashlib.sha256(helpers.read_bytes()+model.read_bytes()+Path(__file__).read_bytes()+str(args).encode()).hexdigest()[:12]
out=base/(family+'-'+key+'.png')
assert not out.exists()
bpy.ops.wm.read_factory_settings(use_empty=True)
exec(compile(helpers.read_bytes(),str(helpers),'exec'))
collection(family.upper())
plastic=mat('Graphite ABS',(.020,.022,.026),0,.445,.24)
satin=mat('Soft touch',(.037,.041,.046),0,.395,.19)
black=mat('Carbon black',(.010,.011,.013),0,.48,.12)
red=mat('Vermilion button',(.57,.022,.009),0,.32,.075)
blue=mat('Propeller blue',(.012,.104,.43),0,.36,.09)
amber=mat('Safety orange',(.81,.125,.01),0,.36,.08)
white=mat('Ivory polymer',(.64,.655,.67),0,.39,.09)
yaw=27
elevation=22 if family in ('gladiator','gunfighter') else 28 if family=='stecs' else 42
exec(compile(model.read_bytes(),str(model),'exec'))
# Fine injection-mould texture is sampled in local space at the same physical
# scale on each part. Vary roughness as well as the normal at grazing angles.
for material in bpy.data.materials:
    if not material.node_tree: continue
    nodes=material.node_tree.nodes
    surface=nodes.get('Principled BSDF')
    grain=next((node for node in nodes if node.type=='TEX_NOISE'),None)
    if surface is None or grain is None or surface.inputs['Metallic'].default_value>.4: continue
    strength=next((node for node in nodes if node.type=='BUMP'),None)
    if strength is None: continue
    grain.inputs['Scale'].default_value=113
    grain.inputs['Detail'].default_value=2.3
    strength.inputs['Distance'].default_value=.0021
    rough=surface.inputs['Roughness']
    variation=nodes.new('ShaderNodeMapRange')
    variation.location=(-405,310)
    variation.inputs['To Min'].default_value=rough.default_value-.125
    variation.inputs['To Max'].default_value=rough.default_value+.125
    material.node_tree.links.new(grain.outputs['Fac'],variation.inputs['Value'])
    material.node_tree.links.new(variation.outputs['Result'],rough)
if args.elevation is not None:elevation=args.elevation
if args.yaw is not None:yaw=args.yaw
bpy.context.view_layer.update()
# Find the projected silhouette of every evaluated part. Fit to a common square frame.
scene=bpy.context.scene
render=scene.render
render.engine='CYCLES'
render.resolution_percentage=100
render.resolution_x=render.resolution_y=896 if args.quality else 560
camera=bpy.data.cameras.new('Studio 105 mm')
ob=bpy.data.objects.new('Hero camera',camera)
scene.collection.objects.link(ob)
scene.camera=ob
camera.lens=105
camera.sensor_width=36
camera.dof.use_dof=False
pitch,az=radians(elevation),radians(yaw)
back=Vector((sin(az)*cos(pitch),-cos(az)*cos(pitch),sin(pitch)))
rot=(-back).to_track_quat('-Z','Y')
ob.rotation_euler=rot.to_euler()
import numpy as np
dg=bpy.context.evaluated_depsgraph_get()
allpts=[]
for piece in scene.objects:
    if piece.type!='MESH' or piece.hide_render: continue
    ev=piece.evaluated_get(dg)
    arr=np.empty(len(ev.data.vertices)*3,dtype=np.float32)
    ev.data.vertices.foreach_get("co",arr)
    xf=np.array(rot.inverted().to_matrix().to_4x4() @ ev.matrix_world)
    allpts.append(arr.reshape(-1,3) @ xf[:3,:3].T+xf[:3,3])
points=np.concatenate(allpts,axis=0)
mid=(points.min(axis=0)+points.max(axis=0))*.5
dist=np.ptp(points,axis=0)[:2].max()*camera.lens/camera.sensor_width
for i in range(8):
    q=(points-mid)
    uv=q[:,:2]*(camera.lens/camera.sensor_width)/(dist-q[:,2:])
    mid[:2]+=(uv.min(axis=0)+uv.max(axis=0))*.5*dist*camera.sensor_width/camera.lens
    dist*=np.ptp(uv,axis=0).max()/.923
ob.location=rot@Vector(mid)+float(dist)*back
# Sculpt the sidewalls with a narrow edge light. Lower the fill to separate
# black controls and keep the front panel from reflecting a broad white strip.
target=rot@Vector(mid)
bg.inputs[0].default_value=(.62,.68,.78,1)
bg.inputs[1].default_value=.155
power={'Left softbox':1.32,'Right strip':.81,'White rim':1.14,
       'Top foil':.64,'Front strip':.41,'Edge':.44}
for lamp in [piece for piece in scene.objects if piece.type=='LIGHT']:
    lamp.data.energy*=power.get(lamp.name,1)
    if lamp.name=='Left softbox':
        lamp.data.size=295*mm
        lamp.data.size_y=225*mm
        lamp.data.color=(1,.965,.925)
    if lamp.name=='Right strip':
        lamp.data.size=69*mm
        lamp.data.color=(.84,.93,1)
    lamp.location+=target-coord((0,0,42))
    lamp.rotation_euler=(target-lamp.location).to_track_quat('-Z','Y').to_euler()
render.image_settings.file_format='PNG'
render.image_settings.color_mode='RGBA'
render.image_settings.color_depth='8'
render.film_transparent=True
render.filepath=str(out)
render.use_overwrite=False
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
scene.view_settings.exposure=args.exposure
scene.cycles.samples=144 if args.quality else 20
scene.cycles.use_denoising=True
scene.cycles.adaptive_threshold=.006 if args.quality else .028
scene.cycles.max_bounces=5
scene.cycles.sample_clamp_indirect=4
try:
    prefs=bpy.context.preferences.addons['cycles'].preferences
    prefs.compute_device_type='OPTIX'
    prefs.refresh_devices()
    if any(d.type=='OPTIX' for d in prefs.devices):
        for d in prefs.devices: d.use=d.type=='OPTIX'
        scene.cycles.device='GPU'
except Exception as error:
    print('CPU fallback:',error)
bpy.context.view_layer.update()
print('PARTS',len(partlist),'FRAME',render.resolution_x,render.resolution_y,'BOUNDS',uv.min(axis=0),uv.max(axis=0))
if args.save:
    bpy.ops.wm.save_as_mainfile(filepath=str(base/(family+'-'+key+'.blend')))
if args.qa:
    sys.path.insert(0,str(args.qa.resolve()))
    import qa_check
    test=qa_check.run(objects=[p.name for p in partlist],profile='render',uv=False,eps=.00001,tol=.0015,max_tris=1100000)
    print('QA',test['pass'],test['errors'][:20],test['skipped'])
    (base/('qa-'+family+'-'+key+'.json')).write_text(json.dumps(test,indent=2))
bpy.ops.render.render(write_still=True)
print('OUTPUT:',out)
