"""Parametric modelling tools shared by all VKB Master illustrations. Units in mm."""
import math
from math import sin, cos, pi, tau, radians
import bpy, bmesh
from mathutils import Vector

scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.unit_settings.scale_length=.1
scene.unit_settings.length_unit='MILLIMETERS'
mm=.01
vec=Vector
def coord(p): return vec(p)*mm
def collection(name):
    global group
    group=bpy.data.collections.new(name)
    scene.collection.children.link(group)


def mat(name, rgb, metallic, rough, grain=0):
    m=bpy.data.materials.new(name)
    m.diffuse_color=(*rgb,1)
    m.use_nodes=True
    nodes=m.node_tree.nodes
    link=m.node_tree.links.new
    p=nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=(*rgb,1)
    p.inputs['Metallic'].default_value=metallic
    p.inputs['Roughness'].default_value=rough
    if grain:
        texture=nodes.new('ShaderNodeTexCoord')
        texture.location=(-900,0)
        noise=nodes.new('ShaderNodeTexNoise')
        noise.location=(-690,0)
        link(texture.outputs['Object'],noise.inputs['Vector'])
        noise.inputs['Scale'].default_value=155
        noise.inputs['Detail'].default_value=1.8
        bump=nodes.new('ShaderNodeBump')
        bump.location=(-415,0)
        bump.inputs['Strength'].default_value=grain
        bump.inputs['Distance'].default_value=.001
        link(noise.outputs['Fac'],bump.inputs['Height'])
        link(bump.outputs['Normal'],p.inputs['Normal'])
    return m

oxide=mat('Black anodised extrusions',(.031,.035,.043),.66,.35,.13)
powder=mat('Black powder coat',(.033,.037,.046),.39,.45,.29)
tile=mat('Heel shoe',(.034,.038,.047),.57,.37,.11)
rubber=mat('EPDM',(.011,.013,.017),.07,.59)
groove=mat('Socket',(.008,.010,.014),.58,.44)
toe=mat('Drawn aluminium',(.414,.448,.484),.83,.31,.08)
alloy=mat('Brushed aluminium',(.34,.38,.43),.78,.27,.11)
linkmat=mat('Anodised titanium',(.13,.15,.18),.71,.33)
steel=mat('Polished stainless',(.63,.65,.68),.90,.21)
zinc=mat('Zinc plated',(.55,.53,.49),.86,.28,.05)
phos=mat('Phosphate steel',(.10,.12,.15),.75,.34)
ink=mat('Silk screen',(.58,.595,.61),.12,.51)
partlist=[]

def legend(label,center,size,angle=0):
    # Small pad-printed legends, using only Blender's internal font.
    font=bpy.data.curves.new('Legend '+label,'FONT')
    font.body=label
    font.align_x='CENTER'
    font.align_y='CENTER'
    font.size=size*mm
    font.offset=.00079
    font.space_character=1.1
    font.resolution_u=4
    font.materials.append(ink)
    ob=bpy.data.objects.new('Ink '+label,font)
    group.objects.link(ob)
    ob.location=coord(center)
    ob.rotation_euler.z=radians(angle)

def part(name,verts,faces,material,bevel=0,segments=3,smooth=False):
    me=bpy.data.meshes.new(name)
    me.from_pydata([coord(p) for p in verts],[],faces)
    me.update()
    bm=bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(me)
    bm.free()
    me.materials.append(material)
    if smooth:
        for p in me.polygons: p.use_smooth=len(p.vertices)==4
    ob=bpy.data.objects.new(name,me)
    group.objects.link(ob)
    partlist.append(ob)
    if bevel:
        mod=ob.modifiers.new('Machined edges','BEVEL')
        mod.width=bevel*mm
        mod.segments=segments
        mod.limit_method='ANGLE'
        mod.angle_limit=radians(27)
        mod.harden_normals=True
        wn=ob.modifiers.new('Weighted normals','WEIGHTED_NORMAL')
        wn.keep_sharp=True
    return ob

def loft(name,rings,material,bevel=0,smooth=False):
    n=len(rings[0])
    verts=[p for ring in rings for p in ring]
    faces=[tuple(range(n-1,-1,-1))]
    for j in range(len(rings)-1):
        for i in range(n):
            a,b=j*n+i,j*n+(i+1)%n
            faces.append((a,b,b+n,a+n))
    faces.append(tuple(range(len(verts)-n,len(verts))))
    return part(name,verts,faces,material,bevel,smooth=smooth)

def xplate(name,left,right,shape,material,bevel=0):
    return loft(name,[[(x,y,z) for y,z in shape] for x in (left,right)],material,bevel)

def zplate(name,bottom,top,shape,material,bevel=0):
    return loft(name,[[(x,y,z) for x,y in shape] for z in (bottom,top)],material,bevel)

def box(name,center,size,material,bevel=0):
    x,y,z=center
    a,b,c=(v/2 for v in size)
    return xplate(name,x-a,x+a,[(y-b,z-c),(y+b,z-c),(y+b,z+c),(y-b,z+c)],material,bevel)

X,Y,Z=vec((1,0,0)),vec((0,1,0)),vec((0,0,1))
def frame(direction):
    w=vec(direction).normalized()
    u=w.cross(Y if abs(w.y)<.8 else X).normalized()
    v=w.cross(u)
    return u,v,w

def turn(name,origin,direction,profile,material,n=48,bevel=0,smooth=True):
    u,v,w=frame(direction)
    origin=vec(origin)
    radial=[u*cos(i*tau/n)+v*sin(i*tau/n) for i in range(n)]
    return loft(name,[[origin+w*s+t*r for t in radial] for s,r in profile],material,bevel,smooth)

def cyl(name,a,b,r,material,bevel=0,n=48):
    return turn(name,a,vec(b)-vec(a),[(0,r),((vec(b)-vec(a)).length,r)],material,n,bevel,n>12)

def socket(name,center,normal,r,h):
    # Counterbored hexagon, recessed below a rounded pan head.
    u,v,w=frame(normal)
    c=vec(center)
    rings=[]
    n=48
    for height,radius in [(-.22,1),(.48,.99),(.72,.93),(.9,.77),(1,.57),(1,.46),(.88,.40),(.2,.40)]:
        ring=[]
        for k in range(n):
            angle=tau*k/n
            size=radius*r
            if radius<=.46:
                size*=cos(pi/6)/cos(angle%(pi/3)-pi/6)
            ring.append(c+w*(h*height)+(u*cos(angle)+v*sin(angle))*size)
        rings.append(ring)
    ob=loft(name,rings,steel,smooth=True)
    ob.data.materials.append(groove)
    for i,face in enumerate(ob.data.polygons):
        if i>n*6: face.material_index=1
    return ob

def fluted(name,a,b,r,material,count,depth):
    # Rounded channels are cut longitudinally, parallel to the spool's axis.
    u,v,w=frame(vec(b)-vec(a))
    length=(vec(b)-vec(a)).length
    cross=[]
    for j in range(count):
        for f,d in [(0,1),(.22,.12),(.39,0),(.61,0),(.78,.12)]:
            t=(j+f)*tau/count
            cross.append((cos(t)*u+sin(t)*v)*(r-depth*d))
    rings=[[vec(a)+w*y+p*k for p in cross] for y,k in [(0,.948),(.31,.987),(.64,1),(length-.64,1),(length-.31,.987),(length,.948)]]
    return loft(name,rings,material,smooth=True)

def arc(y,z,r,a,b,k):
    return [(y+r*cos(radians(a+(b-a)*i/k)), z+r*sin(radians(a+(b-a)*i/k))) for i in range(k+1)]


collection('Studio')
def aim(obj,target):
    obj.rotation_euler=(coord(target)-obj.location).to_track_quat('-Z','Y').to_euler()
def light(name,position,target,power,width,height,color):
    data=bpy.data.lights.new(name,'AREA')
    data.shape='RECTANGLE'
    data.energy=power
    data.color=color
    data.size=width*mm
    data.size_y=height*mm
    ob=bpy.data.objects.new(name,data)
    group.objects.link(ob)
    ob.location=coord(position)
    aim(ob,target)

world=bpy.data.worlds.new('Studio environment')
scene.world=world
world.use_nodes=True
bg=world.node_tree.nodes.get('Background')
bg.inputs[0].default_value=(.52,.62,.79,1)
bg.inputs[1].default_value=.24
light('Left softbox',(-298,-247,433),(0,0,35),370,360,260,(1,.96,.91))
light('Right strip',(355,-23,214),(0,0,53),206,105,334,(.82,.9,1))
light('White rim',(-270,280,149),(0,5,45),218,170,57,(.83,.9,1))
light('Top foil',(99,301,230),(0,0,45),74,370,76,(.82,.9,1))
light('Front strip',(-15,-368,86),(0,-24,36),87,455,39,(.84,.9,1))
light('Edge',(-389,95,83),(-55,0,35),152,182,89,(.76,.86,1))
