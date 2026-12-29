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
parser.add_argument('--exposure',type=float,default=-.47)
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
plastic=mat('Graphite ABS',(.026,.030,.037),0,.41,.13)
satin=mat('Soft touch',(.047,.052,.061),0,.34,.11)
black=mat('Carbon black',(.012,.014,.017),0,.46,.085)
red=mat('Vermilion button',(.67,.034,.014),0,.29,.05)
blue=mat('Propeller blue',(.017,.168,.63),0,.32,.05)
amber=mat('Safety orange',(.91,.18,.018),0,.33,.06)
white=mat('Ivory polymer',(.71,.74,.77),0,.36,.065)
yaw=27
elevation=22 if family in ('gladiator','gunfighter') else 28 if family=='stecs' else 42
exec(compile(model.read_bytes(),str(model),'exec'))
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
# Keep the pedal studio's direction and reflection widths at the new centre of mass.
target=rot@Vector(mid)
for lamp in [piece for piece in scene.objects if piece.type=='LIGHT']:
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
scene.cycles.samples=104 if args.quality else 12
scene.cycles.use_denoising=True
scene.cycles.adaptive_threshold=.008 if args.quality else .045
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
