"""VKB T-Rudder Mk.IV and Mk.V studio illustrations.

    blender --background --factory-startup --python-exit-code 1 --python mk4.py -- --quality

Add --mkv for the Mk.V. Pose ranges from -1 to 1 in steps of 1/16.
The model is constructed procedurally from front and side product photographs.
The dimensions below are approximate and must not be used for fabrication.
"""
import argparse
import hashlib
import json
import math
import sys
import uuid
from pathlib import Path
from math import sin, cos, pi, tau, radians
import bpy, bmesh
from mathutils import Vector

parser = argparse.ArgumentParser()
parser.add_argument('--quality', action='store_true')
parser.add_argument('--elevation', type=float, default=34)
parser.add_argument('--yaw', type=float, default=0)
parser.add_argument('--qa', type=Path)
parser.add_argument('--pose', type=float, default=0)
parser.add_argument('--directory', type=Path, default=Path(__file__).resolve().parent)
parser.add_argument('--save', action='store_true')
parser.add_argument('--gallery',action='store_true')
parser.add_argument('--mkv',action='store_true')
args=parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
assert bpy.app.background, 'Run in background mode'
assert -1 <= args.pose <= 1
base=args.directory.resolve()
base.mkdir(exist_ok=True,parents=True)
digest=hashlib.sha256(Path(__file__).read_bytes()+Path(__file__).with_name('parts.py').read_bytes()+str(args).encode()).hexdigest()[:12]
key=uuid.uuid4().hex+'_'+digest
out=base / (('mk5_' if args.mkv else 'mk4_')+('hero_' if args.quality else 'proof_')+f'{round(16+args.pose*16):02d}_'+key+'.png')
bpy.ops.wm.read_factory_settings(use_empty=True)
helpers=Path(__file__).with_name("parts.py")
exec(compile(helpers.read_bytes(),str(helpers),'exec'))
if args.mkv:
    # Mk.V has broad ribbed toe extrusions, two shoulder screws per
    # extrusion, light knurled tie rods and a revised sensor assembly.
    tread=mat('Clear anodised aluminium',(.48,.52,.53),.67,.31,.08)
    sleeve=mat('Satin rod sleeve',(.36,.42,.45),.58,.43,.19)
    brass=mat('Yellow zinc eye washers',(.73,.45,.12),.76,.29)
    tile=mat('Satin black heel rests',(.024,.026,.031),.4,.42,.15)
collection('Structural rails')
# 400 x 240 mm envelope, two widely separated grooved aluminium rails.
for y,half in [(-73,151 if args.mkv else 166),(108,190)]:
    cross=[(-11,2),(-11,5.1),(-10,6),(-10,7),(-11,8),(-11,10),(-9.8,11),(-9.8,12),(-11,13),(-11,17.2),
           (-3.4,17.2),(-3.4,14.7),(-6.5,14.7),(-6.5,11.8),(6.5,11.8),(6.5,14.7),(3.4,14.7),(3.4,17.2),
           (11,17.2),(11,12),(10,11),(10,9),(11,8),(11,2)]
    xplate('Slotted rail',-half,half,[(y+a,b) for a,b in cross],oxide,.42)
    for s in (-1,1):
        box('End stop',(s*(half+.5),y,9.3),(1.2,21.5,14.9),rubber,.5)
        box('Non-slip foot',(s*(half-16),y,1.05),(27,21,2.1),rubber,.65)
        box('Bridge pad',(s*29,y,17.74),(20,21,1.15),rubber,.36)
        if y>0:
            for dx in (74,174):
                box('Rail plug',(s*dx,y,17.55),(21,9,1.2),rubber,.39)

collection('Heel platforms')
for side in (-1,1):
    x=side*(124 if args.mkv else 135)
    width=38 if args.mkv else 41
    a,b=x-width,x+width
    # Continuous rolled nose and flat landing with a folding lip.
    section=[(-26,21),(-100,21)]+arc(-100,1.9,19.1,94,180,22)+[(-116.1,1.9)]
    section+=arc(-100,1.9,16.1,176,90,22)+[(-26,18)]
    xplate('Heel platform',a,b,section,tile,.42)
    legend('T-RUDDER MKV' if args.mkv else 'T-RUDDER MKIV',(x,-33.5,21.04),6.42)
    box('Heel clamp',(x,-73,17.58),(77,19,1.03),oxide,.26)
    box('Heel support',(x,-102,8.75),(78,3.8,16.65),oxide,.6)
    box('Heel liner',(x,-101,1),(78.6,13,2),rubber,.75)
    # Thin, real grip ridges and a wider knurled roll across the front.
    for i in range(24):
        y=-41-2.31*i
        xplate('Upper tread',a+.55,b-.55,[(y-.85,20.8),(y-.5,21.49),(y+.4,21.49),(y+.85,20.8)],tile,.13)
    for i in range(10):
        t=radians(92+9*i)
        origin=vec((-100,1.9))
        normal=vec((cos(t),sin(t)))
        tangent=vec((-sin(t),cos(t)))
        shape=[tuple(origin+normal*r+tangent*u) for r,u in [(18.9,-1.3),(19.95,-.8),(19.95,.6),(18.9,1.28)]]
        xplate('Rounded tread',a+.44,b-.44,shape,tile,.24)
    for dx in (-15,15):
        c=vec((x+dx,-53,21.7))
        cyl('Heel retainer',c-Z*6,c,4.1,groove,.21)
        socket('Retainer bolt',c,Z,3.16,1.31)

collection('Folded steel housing and cam')
box('Lower plate',(0,8,19.82),(84,210,3.1),oxide,.54)
side_shape=[(-97,21.35),(-97,26.8),(-78,53.9),(92,53.9),(113,29),(113,21.35)]
for s in (-1,1):
    xplate('Side wall',39.3*s,42*s,side_shape,powder,.6)
    for y in (-72,105):
        center=vec((s*26,y,21.43))
        cyl('Tie washer',center-Z*.14,center+Z*.85,5.7,alloy,.2)
        socket('Rail mount',center+Z*.8,Z,4.45,3)
    box('Pivot reinforcement',(s*35.5,-59,35.6),(7.7,57,28),phos,1.3)
box('Top shell',(0,7,52.4),(79,170,3),powder,.62)
legend('NOSE',(0,80,53.94),7.8)
for s in (-1,1):
    arrow=[(16,79.55),(20,79.55),(20,78.08),(24.5,80),(20,81.92),(20,80.45),(16,80.45)]
    zplate('Direction marker',53.89,53.94,[(x*s,y) for x,y in arrow],ink)
    legend('NO STEP',(s*20,7,53.94),5.9,-90*s)
    if args.mkv:
        legend('LWD' if s<0 else 'RWD',(s*31,80,53.94),4.05)
box('Inner baffle',(0,-50,33),(64,3,23.3),oxide,1.2)
for s in (-1,1):
    socket('Baffle screw',(s*22,-51.5,34),-Y,3.8,2.15)
    cyl('Slotted link clearance',(s*28,41,53.81),(s*28,41,54.1),8.65,groove,.12)
    for dy in (-6.5,6.5):
        cyl('Rocker travel',(s*28,41+dy,53.72),(s*28,41+dy,54.09),6.2,groove,.1)

# Cam and guide are bolted between the bottom of the central plate and the
# transmission cover. The neutral roller and spring remain inside this housing.
box('Mechanism carrier',(0,10,16.2),(78,103,4.25),oxide,1.1)
cam=[(-34,28),(-20,42),(-7,39),(0,34),(7,39),(20,42),(34,28),(27,7),(0,13),(-27,7)]
zplate('Reversible cam',6,10,cam,zinc,1.8)
cyl('Cam bearing',(0,24,5),(0,24,14.6),9.2,phos,.5)
cyl('Tensioner pivot',(0,0,5),(0,0,14.9),8.6,alloy,.5)
for s in (-1,1):
    cyl('Spring anchors',(s*22,-20,4),(s*22,-20,14.7),3.1,zinc,.5)
curve=bpy.data.curves.new('Return spring','CURVE')
curve.dimensions='3D'
curve.resolution_u=1
curve.bevel_depth=.0082
curve.bevel_resolution=2
helix=curve.splines.new('POLY')
helix.points.add(240)
for i,p in enumerate(helix.points):
    a=i*tau/15
    p.co=(*coord((-20+40*i/240,-20+4.3*sin(a),8.8+4.3*cos(a))),1)
spring=bpy.data.objects.new('Return spring',curve)
curve.materials.append(steel)
group.objects.link(spring)

# Top plate hardware, including the offset spring tension fastener.
for x,y,r in [(0,32,8),(0,-15,4.8),(21,-28,5)]:
    cyl('Adjustment washer',(x,y,53.8),(x,y,55.25),r,alloy,.32)
    cyl('Adjustment spacer',(x,y,55.21),(x,y,56.15),r*.78,phos,.22)
    socket('Adjustment screw',(x,y,56.15),Z,r*.74,2.4)
cyl('Second spring position',(30,-28,53.74),(30,-28,54.03),2.85,groove,.1)
if args.mkv:
    legend('NORM  HIGH',(25,-36,53.94),3.12)
    legend('FORCE',(25,-40,53.94),3.7)
    # BlackBox 3 bus receptacle, facing the back rail.
    pcb=mat('Sensor board',(.014,.11,.056),.21,.38)
    box('Sensor card',(0,73,23),(38,41,3.8),pcb,.42)
    box('RJ45 shield',(0,85,31.7),(16.4,18,14.2),zinc,.52)
    box('RJ45 socket',(0,94.08,31.5),(13.7,.45,10.6),groove,.21)
    box('Latch clearance',(0,94.06,37),(6,.54,2.1),groove,.23)
    for i in range(8):
        box('Contact',((i-3.5)*1.23,94.32,28.5),(.62,.27,2.8),brass,.085)
    for s in (-1,1):
        socket('Board screw',(s*14.5,89,24.86),Z,2.74,1.37)
        cyl('Tensioner recess',(s*41.8,-7,34),(s*42.08,-7,34),3.6,groove,.09)
    cyl('Return spring shroud',(-11,-20,8.8),(11,-20,8.8),5.72,rubber,.32)

for s in (-1,1):
    collection(('Port' if s<0 else 'Starboard')+' linkage')
    pivot=vec((s*59,-64,36))
    angle=-s*args.pose*radians(7.5)
    def arm(y,z):
        a,b=y+64,z-36
        return -64+a*cos(angle)-b*sin(angle),36+a*sin(angle)+b*cos(angle)
    # Pressed plate with a rounded elbow, ramp and two concentric eyes.
    profile=arc(-64,36,11,214,393,21)
    profile += [(-38.7,61.7),(-35,64),(-31,64.7)]
    if args.mkv:
        # All section points and both bolts follow the same lever pivot.
        pitch_toe=radians(15)
        def toe_point(u,v):
            return (78+u*cos(pitch_toe)-v*sin(pitch_toe),
                    79+u*sin(pitch_toe)+v*cos(pitch_toe))
        profile += [(42,64.7),toe_point(-24,-7.3)]
        profile += [toe_point(u,v) for u,v in arc(24,0,7.3,-90,90,18)]
        profile += [toe_point(-23,7.3),(42,80),(-38,80)]
    else:
        profile += [(44,64.7),(50,65.6),(83,80)]
        profile += arc(80,88,8.5,-66,113,18)
        profile += [(48,82),(41,80),(-38,80)]
    profile += arc(-38,61,19,95,147,10)
    xplate('Pedal lever',s*56,s*62,[arm(y,z) for y,z in profile],powder,.92)
    # Flanged bearing assembly. Side screws go through the two ears.
    flange=[(-87,31),(-69,23),(-57,23),(-42,30),(-40,36),(-42,41),(-58,49),(-70,49),(-86,41)]
    xplate('Bearing carrier',s*41.95,s*45.4,flange,alloy,1.42)
    for y in (-83,-45):
        socket('Carrier bolt',(s*45.4,y,36),s*X,4.45,3)
    turn('Pivot bearing',(s*45.3,-64,36),s*X,[(0,11.7),(1,12.7),(2.5,12.7),(3,10.5),(3.5,8.9),(10.9,8.9)],alloy,64,.23)
    cyl('Pivot seal',(s*49.7,-64,36),(s*55,-64,36),9.35,groove,.34)
    cyl('Pivot washer',(s*61.9,-64,36),(s*63.3,-64,36),8.2,alloy,.25)
    socket('Pivot cap',(s*63.3,-64,36),s*X,5.9,3.25)
    if args.mkv:
        # Rounded ends of a 62 mm deep extrusion. The top ridges are
        # continuous with the main cross-section, leaving no stacked faces.
        section=arc(-24,0,7,90,270,24)+arc(24,0,7,-90,90,24)
        for i in range(16):
            u=24-3*i
            section += [(u-.48,7.07),(u-.98,6.23),(u-1.73,6.23),(u-2.25,7.07)]
        xplate('Mk.V ribbed tread',s*61.96,s*196,
               [arm(*toe_point(u,v)) for u,v in section],tread,.17)
        for dx in (-24,24):
            y,z=arm(*toe_point(dx,0))
            cyl('Pad washer',(s*54.68,y,z),(s*56.05,y,z),5.48,phos,.26)
            socket('Pad screw',(s*54.7,y,z),-s*X,4.76,3.36)
    else:
        y,z=arm(80,88)
        fluted('Ribbed aluminium pedal',(s*61.93,y,z),(s*200,y,z),12.1,toe,57,.43)
        cyl('Pedal collar',(s*60.7,y,z),(s*64.5,y,z),9.3,phos,.51)
        cyl('Spool washer',(s*54.1,y,z),(s*56.1,y,z),6.8,alloy,.39)
        socket('Pedal fixing bolt',(s*54.12,y,z),-s*X,5.75,3.56)
    # The upper swivel follows a different, shorter radius than the foot bar.
    j,k=arm(-40,71)
    near=vec((s*47,j,k))
    # Cam and two joint centers move together about the central bearing.
    theta=.189*args.pose
    far=vec((s*28*cos(theta)-9*sin(theta),32+s*28*sin(theta)+9*cos(theta),63))
    cyl('Lever joint pin',(s*40,j,k),(s*62.4,j,k),3.6,steel,.26)
    socket('Lever ball screw',(s*62,j,k),s*X,5.02,3)
    turn('Rod spherical joint',near-s*X*6.4,s*X,[(0,6.1),(.6,7.8),(2.5,8.8),(9.8,8.8),(11.5,7.8),(12,6)],zinc,48,.26)
    cyl('Lever spacer',(s*52.4,j,k),(s*56.2,j,k),6,phos,.28)
    cyl('Eye nut',(s*38.1,j,k),(s*41,j,k),5.24,steel,.25,6)
    cyl('Rod anchor',far-Z*9.2,far+Z*6.4,4.2,steel,.22)
    turn('Link eye',far,Z,[(-5,6.45),(-3.3,8.95),(2.2,8.95),(4.5,7.35)],zinc,48,.47)
    cyl('Eye washer',far+Z*4.4,far+Z*5.8,6.42,steel,.23)
    cyl('Locking nut',far+Z*5.64,far+Z*10,5.3,steel,.4,6)
    if args.mkv:
        cyl('Rod end race',far+Z*4.25,far+Z*5.25,7.55,brass,.27)
    d=far-near
    cyl('Tie stud',near+d*.068,near+d*.94,3.1,steel,.41)
    for q in [.163,.821]:
        cyl('Jam nut',near+d*q,near+d*(q+.052),5.41,zinc,.42,6)
    if args.mkv:
        fluted('Turnbuckle sleeve',near+d*.214,near+d*.824,5.92,sleeve,41,.25)
    else:
        fluted('Turnbuckle sleeve',near+d*.214,near+d*.824,5.75,linkmat,34,.25)

collection('Camera')
camera=bpy.data.cameras.new('Product lens')
ob=bpy.data.objects.new('Hero camera',camera)
group.objects.link(ob)
scene.camera=ob
camera.lens=107
camera.sensor_width=36
camera.dof.use_dof=False
pitch,az=radians(args.elevation),radians(args.yaw)
target=vec((0,0,41 if args.mkv and not args.gallery else 36))
distance=(482 if args.gallery else 430)*camera.lens/camera.sensor_width
ob.location=coord(target+vec((sin(az)*cos(pitch),-cos(az)*cos(pitch),sin(pitch)))*distance)
aim(ob,target)

render=scene.render
render.engine='CYCLES'
render.resolution_percentage=100
render.resolution_x,render.resolution_y=(905,495) if args.quality else (724,396)
if args.gallery:render.resolution_x=render.resolution_y=896
render.image_settings.file_format='PNG'
render.image_settings.color_mode='RGBA'
render.image_settings.color_depth='8'
render.film_transparent=True
render.filepath=str(out)
render.use_overwrite=False
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
scene.view_settings.exposure=-.73
scene.cycles.samples=144 if args.quality else 20
scene.cycles.use_denoising=True
scene.cycles.adaptive_threshold=.006 if args.quality else .032
scene.cycles.max_bounces=6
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
print('PARTS',len(partlist),'FRAME',render.resolution_x,render.resolution_y)
if args.save:
    bpy.ops.wm.save_as_mainfile(filepath=str(base/(('T-Rudder_Mk_V_' if args.mkv else 'T-Rudder_Mk_IV_')+key+'.blend')))
if args.qa:
    sys.path.insert(0,str(args.qa.resolve()))
    import qa_check
    test=qa_check.run(objects=[p.name for p in partlist],profile='render',uv=False,eps=.000015,tol=.0015,max_tris=440000)
    print('QA',test['pass'],test['errors'][:20],test['skipped'])
    (base/('qa_'+key+'.json')).write_text(json.dumps(test,indent=2))
assert not out.exists()
bpy.ops.render.render(write_still=True)
print('OUTPUT:',out)
