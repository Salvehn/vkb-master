"""Right-hand VKB sticks for studio.py. Approximate dimensions in mm, for illustration.
References: https://flightsimcontrols.com/product/gunfighter-iv-modern-combat-edition-ultimate/
https://flightsimcontrols.com/product/gladiator-evo-space-combat-edition/
The grip is built from transverse sections, with separate control and boot profiles.
"""
gf=family=='gunfighter'
yaw=32 if gf else -38
elevation=10 if gf else 16
grip=mat('Magnesium grip' if gf else 'Moulded nylon',(.022,.024,.029),.17 if gf else .01,.52,.39)
soft=mat('Thumb pads',(.041,.045,.051),.015,.53,.26)
boot=mat('Gaiter rubber',(.019,.021,.025),0,.39,.09)
bluegray=mat('Hat collars',(.084,.098,.114),.34,.34,.19)
inset=mat('Recessed parts',(.006,.007,.009),.07,.59)
rubberised=mat('Backstrap',(.013,.014,.017),0,.62,.22)
hardware=mat('Black chromate',(.069,.076,.085),.84,.32,.13)
grey=mat('Cap grey',(.48,.50,.53),.08,.32,.22)
# Moulded surface grain and fine irregularities in the painted cast metal.
for finish,scale,strength in ((grip,285,.58),(soft,340,.46),(rubberised,368,.61)):
    tree=finish.node_tree
    noise=next(node for node in tree.nodes if node.type=='TEX_NOISE')
    bump=next(node for node in tree.nodes if node.type=='BUMP')
    noise.inputs['Scale'].default_value=scale
    bump.inputs['Strength'].default_value=strength
    bump.inputs['Distance'].default_value=.0024
    ramp=tree.nodes.new('ShaderNodeMapRange')
    ramp.inputs['To Min'].default_value=.32
    ramp.inputs['To Max'].default_value=.69
    tree.links.new(noise.outputs['Fac'],ramp.inputs['Value'])
    tree.links.new(ramp.outputs['Result'],tree.nodes.get('Principled BSDF').inputs['Roughness'])

def bead(name,points,r,material):
    line=bpy.data.curves.new(name,'CURVE')
    line.dimensions='3D'
    line.bevel_depth=r*mm
    line.bevel_resolution=2
    trace=line.splines.new('POLY')
    trace.points.add(len(points)-1)
    for p,c in zip(trace.points,points):
        p.co=(*coord(c),1)
    item=bpy.data.objects.new(name,line)
    group.objects.link(item)
    line.materials.append(material)

def fastener(p,n,r=2.2):
    p=vec(p)
    turn('Screw seat',p,n,[(-4,r*1.35),(-.21,r*1.35),(.29,r*1.25),(.19,r)],inset)
    screw=socket('Black oxide screw',p,n,r,.86)
    screw.data.materials[0]=hardware

def led(name,col):
    lens=mat(name,col,.07,.2)
    shader=lens.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Emission Color'].default_value=(*col,1)
    shader.inputs['Emission Strength'].default_value=2.9
    return lens
ledblue=led('Blue LED',(.019,.384,1.0))
ledred=led('Red LED',(1,.023,.009))
def sections(name,rows,material,bevel=0,sub=0):
    # z, x and y centre, radii, exponent controlling the flat of each face.
    def ring(z,x,y,a,b,p):
        def power(t): return math.copysign(abs(t)**p,t)
        return [(x+a*power(cos(t*tau/56)),y+b*power(sin(t*tau/56)),z) for t in range(56)]
    obj=loft(name,[ring(*d) for d in rows],material,bevel,True)
    if sub:
        mod=obj.modifiers.new('Continuous casting','SUBSURF')
        mod.levels=mod.render_levels=sub
    return obj

def pad(name,x,y,width,depth,r,stack,material):
    pts=[]
    for i,(dx,dy) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]):
        pts.extend(arc(dx*(width/2-r),dy*(depth/2-r),r,90*i,90*i+90,8))
    return loft(name,[[(x+v*s,y+w*s,z) for v,w in pts] for z,s in stack],material,smooth=True)

def print_on(text,c,n,size,matl=ink):
    legend(text,c,size)
    obj=group.objects[-1]
    obj.rotation_euler=vec(n).to_track_quat('Z','Y').to_euler()
    obj.data.materials[0]=matl

def stud(c,n=Z,r=2.3):
    cyl('Recess',vec(c)-n*1.9,vec(c)+n*.06,r*1.28,groove,.13,24)
    socket('Allen cap',c,n,r,r*.44)

def bellows(x,y,z,levels):
    turn('Pleated gaiter',(x,y,z),Z,levels,boot,80)
    for h,r in [levels[0],levels[-1]]:
        turn('Retaining lip',(x,y,z+h),Z,[(-1,r-.2),(-.75,r+.4),(0,r+.6),(.75,r+.4),(1,r-.2)],black,80)

def button(p,n,r,cap,depth=7):
    n=vec(n).normalized()
    p=vec(p)
    turn('Switch surround',p,n,[(-9,r+3.1),(.1,r+3.1),(1.2,r+2.7),(1.8,r+1.25),(1.4,r+.1)],black)
    turn('Plunger',p,n,[(.6,r-.22),(depth-1.6,r),(depth-.6,r-.42),(depth-.1,r-1.15),(depth,r-1.95)],cap)
    turn('Button crown',p,n,[(depth-.25,r*.78),(depth+.13,r*.67),(depth+.35,r*.44)],cap)

if gf:
    collection('Gunfighter IV • chamfered steel plate and gimbal')
    # Feet and two notches in the left and right flanks.
    outline=[(-90,-101),(90,-101),(95,-96),(95,-40),(85,-34),(85,31),(95,38),(95,96),(90,101),(-90,101),(-95,96),(-95,38),(-85,31),(-85,-34),(-95,-40),(-95,-96)]
    zplate('Steel tabletop plate',1.8,4,outline,oxide,.88)
    zplate('Bright cut rim',3.65,4.23,outline,alloy,.24)
    zplate('Black upper surface',4.21,4.68,[(x*.993,y*.993) for x,y in outline],powder,.18)
    for sx in (-1,1):
        for sy in (-1,1):
            box('Foot',(sx*78,sy*84,1.1),(18,16,2.2),rubber,.95)
    pad('Gimbal housing',0,0,96,98,15,[(4.5,.985),(5,1),(52.5,1),(53.8,.989)],oxide)
    pad('Cover split',0,0,96,98,15,[(53.6,.982),(54.6,.982)],black)
    pad('Flanged cover',0,0,96,98,15,[(54.4,.996),(57,.996),(58,.98),(59,.945)],powder)
    box('Notice',(0,-49.1,39),(31,.22,6),ink,.1)
    print_on('CAUTION',(0,-49.28,39),-Y,4.2,black)
    print_on('TIGHTEN GRIP',(0,-49.14,32),-Y,3.8)
    print_on('BEFORE FLIGHT',(0,-49.14,27),-Y,3.45)
    legend('G U N F I G H T E R   I V',(0,-44,59.15),3)
    for i in (-37,37):
        for j in (-37,37):
            stud((i,j,59),Z,3.1)
            cyl('Foot recess',(i,j,4.42),(i,j,5.08),6.2,black,.18)
    pad('Lower seam',0,0,96.4,98.4,15,[(5,.99),(6.1,1),(8.2,1),(9,.995)],rubber)
    # Electrical connection on the rear, keeping the side panels clear.
    turn('BUS surround',(0,48.9,26),Y,[(-1,11),(.6,11),(1.2,10.6),(1.7,9.3)],hardware)
    turn('BUS insert',(0,50.3,26),Y,[(0,8.35),(.62,8.35)],inset)
    for i in range(5):
        ang=radians(28+i*31)
        c=vec((5.25*cos(ang),50.9,26+5.25*sin(ang)))
        cyl('Socket ring',c-Y*.21,c+Y*.16,1.17,phos,.08,24)
        cyl('Socket pin',c+Y*.08,c+Y*.23,.76,groove,.04,24)
    print_on('BUS',(0,49.12,41),Y,3.7)
    turn('Flange',(0,0,58),Z,[(0,44),(2,44),(3,43),(3,39)],plastic,80)
    bellows(0,0,61,[(-.3,41),(1.2,41),(3,36),(5,35),(7,40.5),(9,41),(11,40),(13,32),
                         (15,31),(18,34),(20,34),(22,32),(23,25),(24,24),(27,24),(29,23),(30,20)])
    turn('Lockable twist socket',(0,0,89),Z,[(0,19),(4,19),(5,18),(6,18),(7,21),(11,21)],oxide)
    turn('Lock ring',(0,0,97),Z,[(0,20.8),(1,21.5),(2,21.5),(3,19.5),(7,19.5)],hardware,64)
    for sign in (-1,1): fastener((sign*19.6,0,101),sign*X,2.15)
    h=103
else:
    collection('Gladiator NXT EVO • pedestal')
    pad('Table mounting plate',0,0,149,183,9,[(0,.987),(.6,1),(3,1),(3.8,.99)],powder)
    for s in (-1,1):
        for j in (-1,1):
            cyl('Mounting eye',(s*66,j*83,3.54),(s*66,j*83,3.91),3.1,groove)
    shape=[(-83,3),(-82,20),(-79,29),(-75,37),(-62,48),(-56,53),(-51,62),(-47,66),(-40,68),(37,68),(46,67),(53,64),(59,58),(70,42),(79,23),(79,3)]
    xplate('Yoke',-57,57,shape,grip,4.4)
    for s in (-1,1):
        cheek=[(-52,3.5),(-51,16),(-34,42),(-21,45),(34,45),(44,42),(54,14),(54,3.5)]
        xplate('Cover seal',s*56,s*60.7,[(y*1.03,z*1.04) for y,z in cheek],inset,1.6)
        xplate('Expansion module cover',s*59,s*73,cheek,grip,2.4)
        for k in range(-6,7):
            box('Louvres',(s*73,4+k*4.4,21),(1,2.15,16),inset,.45)
            box('Vent web',(s*73.24,2.6+k*4.4,21),(.73,.65,15),plastic,.26)
        box('Nameplate',(s*73,4,36),(1,55,7.8),inset,.46)
        print_on('GLADIATOR NXT',(s*73.65,4,36),s*X,4.8,bluegray)
        bead('Housing part line',[(s*57.1,y,z-4.5) for y,z in shape[2:-2]],.49,inset)
        for y in (-39,41): fastener((s*73,y,12),s*X,1.76)
    console=[(-86,4),(-86,19),(-84,27),(-79,36),(-73,45),(-69,50),(-53,53),(-44,46),(-44,4)]
    xplate('Control console',-47,47,console,grip,2.8)
    for x in (-17,17):
        xplate('Module split',x-.49,x+.49,[(y-.18,z+.19) for y,z in console],inset,.17)
    for k in (-1,0,1):
        x=k*29
        w=8 if k==0 else 4
        cyl('Encoder well',(x-w-2,-74,24),(x+w+2,-74,24),14.9,black,.6)
        fluted('Thumb wheel',(x-w,-75,24),(x+w,-75,24),15.3,soft,44,.95)
        if k<1:
            box('Index tab',(x,-91,25),(w*1.9,13,3.5),satin,.88)
            for d in range(4):box('Tab grip',(x,-96+d*1.6,26.8),(w*1.58,.74,.72),soft,.24)
        box('Key well',(x,-61,52.1),(17,11,3.8),black,.9)
        box('F key',(x,-61,54),(13.8,8.5,4.8),soft,1.4)
        legend('F'+str(k+2),(x,-61,56.46),3.5)
        legend(['SW1','THR','EN1'][k+1],(x,-40,68.12),3.7)
        for i in range(7):
            z=11+4*i
            y=-86 if z<19 else -86+.25*(z-19) if z<27 else -84+5*(z-27)/9
            a=vec((x-w-4.1,y-.14,z))
            cyl('Printed scale',a-X*(2.3 if i%3==0 else .9),a+X*.3,.24,ink,0,12)
    for i,col in enumerate((ledblue,ledred)):
        cyl('Light pipe',(-15+i*3,-61,51),(-15+i*3,-61,52.22),1,col)
    pad('Gimbal rim',0,0,82,74,14,[(64,1),(68,1),(71,.955),(74,.85),(75,.79)],grip)
    for k in range(5):
        pad('Gimbal moulding',0,0,65-k*3.7,59-k*3.6,9,[(74.12+.11*k,1),(75.2+k*.12,1),(75.36+k*.12,.97)],black if k%2==0 else satin)
    pad('Slotted gimbal',0,0,44,40,6,[(73,1),(76.4,1)],inset)
    turn('Twist shaft',(0,0,74),Z,[(0,10),(22,10),(23,19),(31,19),(33,20)],oxide)
    stud((-19,0,100),-X,1.8)
    h=105

collection('MCG Ultimate • sculpted grip' if gf else 'SCG • moulded grip')
# Curved backstrap and forward sweep at the neck. All sections stay in true Z.
def shell(name,rows,material=grip,sub=2):
    return sections(name,[(h+z,x,y,a,b,p) for z,x,y,a,b,p in rows],material,0,sub)
length=142 if gf else 111
L=length
palm=shell('Palm swell',[(0,0,0,19,20,.89),(.7,0,0,21,23,.83),(4,0,0,22,25,.82),
 (17,0,-1,22.3,26,.76),(L*.32,1,-4,21,26,.81),(L*.5,1,-4,20,25,.9),
 (L*.63,0,-1,18.3,24,.88),(L*.74,-1,5,18.7,23,.88),(L*.85,-1,11,19.5,26,.85),
 (L-7,0,17,21,28,.77),(L-3,0,17,22,29,.68),(L,0,17,22,29,.68),
 (L+4.6,0,17,22,29,.68)])
# Raised chequering follows the actual subdivided side wall, including the
# curvature change at the heel. Build the pads as a single mesh.
surface=palm.evaluated_get(bpy.context.evaluated_depsgraph_get())
def contact(p,v):
    ok,hit,n,idx=surface.ray_cast(coord(p),v)
    if not ok: raise ValueError('Grip outline missed at '+str(p))
    return hit/mm,n
# Mould break lines and palm panel follow the actual curved grip surface.
for start,direction in [((0,-70),Y),((0,84),-Y)]:
    points=[]
    for dz in range(3,L+3):
        point,n=contact((*start,h+dz),direction)
        points.append(point-.14*n)
    bead('Split line',points,.53,inset)
    bead('Parting edge',[p+X*.71 for p in points],.34,grip)
for side in (-1,1):
    points=[]
    for dz in range(8,L-3):
        x=side*(11.2+3.1*sin(dz*pi/L))
        p,n=contact((x,-62,h+dz),Y)
        points.append(p-.19*n)
    bead('Backstrap outline',points,.57,inset)
for i in range(0 if gf else 15):
    height=h+(56 if gf else 13)+i*2.15
    for sign in (-1,1):
        rib=[]
        for x in range(2,13):
            p,n=contact((sign*x,-64,height+.17*x),Y)
            rib.append(p-.024*n)
        bead('Palm texture',rib,.55,rubberised)
studs=[]
for s in (-1,1):
    for dy,dz in [(8,L*.46),(8,L*.91),(-8,L*.71)]:
        p,n=contact((s*47,dy,h+dz),-s*X)
        studs.append((p,n))
verts,faces=[],[]
for i in range(11 if gf else 10):
    for j in range(23 if gf else 10):
        if gf:
            x,y,z=49,-16+i*2.65+(j%2)*1.25+j*.46,h+62+j*2.84
            if ((i-5)/5.65)**4+((j-11)/11.36)**4>1:continue
        else:
            x,y,z=-45,2+i*1.98+(j%2)*.85,h+L*.30+j*2.7
            if (i-4.5)**2/23+(j-4.5)**2/28>1: continue
            if abs(y-7)<3.8 and abs(z-h-L*.54)<3.5: continue
        ok,hit,n,idx=surface.ray_cast(coord((x,y,z)),-X if gf else X)
        if not ok:continue
        a=n.cross(Z).normalized()
        b=n.cross(a)
        k=len(verts)
        for height,radius in ([(-.45,1.26),(1.04,.67)] if gf else [(-.28,.94),(.31,.77)]):
            for dx,dy in [(1,0),(0,1.3),(-1,0),(0,-1.3)]:
                verts.append(hit/mm+n*height+(a*dx+b*dy)*radius)
        faces.extend([(k+3,k+2,k+1,k),(k+4,k+5,k+6,k+7)])
        for s in range(4):
            t=(s+1)%4
            faces.append((k+s,k+t,k+t+4,k+s+4))
part('Anti-slip pattern',verts,faces,bluegray if gf else rubberised,.1 if gf else .065,2)
if gf:
    boundary=[]
    for i in range(97):
        t=tau*i/96
        xx=math.copysign(abs(cos(t))**.5,cos(t))
        zz=math.copysign(abs(sin(t))**.5,sin(t))
        p,n=contact((48,2.8+15.99*xx+zz*5.26,h+93.25+34.07*zz),-X)
        boundary.append(p+.05*n)
    bead('Grip inset edge',boundary,.81,inset)
    studs=[(p,n) for p,n in studs if p.x<0]
for p,n in studs: fastener(p,n,2.18)
# Heel support with its adjustable bracket.
zrest=h+(42 if gf else 5)
pad('Palm shelf',11,0,73,55,13,[(zrest,.82),(zrest+3,1),(zrest+6,1),(zrest+7,.93)],plastic)
pad('Rubber inlay',32,0,27,45,9,[(zrest+5,.9),(zrest+7.6,1),(zrest+8,.94)],rubber)
for j in range(11):
    box('Grip rib',(32,j*3-15,zrest+8),(19,1,1),plastic,.4)
xplate('Palm rest clamp',17,30,[(-17,zrest-1),(-7,max(h+1,zrest-17)),(14,max(h+1,zrest-17)),(19,zrest+3),(11,zrest+6),(-16,zrest+5)],grip,1.7)
if gf:
    xplate('Brake hinge',-22,15,[(5,h+5),(41,h+9),(47,h+15),(46,h+30),(39,h+35),(-5,h+38)],grip,3.6)
    xplate('Brake paddle',-8,8,[(32,h+17),(42,h+18),(50,h+57),(58,h+73),(66,h+82),(65,h+86),(60,h+85),(49,h+74),(42,h+56)],oxide,1.75)
    cyl('Paddle axle',(-24,35,h+22),(-19,35,h+22),7,black,.65)
    cyl('Brake pin',(-25,35,h+22),(-22.5,35,h+22),4.6,phos,.5)
    fastener((-25,35,h+22),-X,2.51)
    for s in (-1,1):
        box('Paddle cheek',(s*7.9,42,h+48),(1.6,5.6,14),hardware,.73)
    for i in range(6):
        t=i/5
        cyl('Brake finger ribs',(-7,50+9*t,h+74+9*t),(7,50+9*t,h+74+9*t),.55,rubber,.23)
    for z in (12,29):fastener((-22,8,h+z),-X,1.8)
    box('Rest height adjuster',(-20,1,h+38),(5,18,19),grip,1.3)
    fastener((-22.5,1,h+38),-X,2.74)
    print_on('BRAKE',(-22.15,16,h+25),-X,3.7)
else:
    xplate('SCG hand support',-26,-11,[(-22,h+4),(23,h+4),(25,h+28),(-17,h+31)],plastic,2.25)
    for y in (-15,17): stud((-26,y,h+10),-X,1.95)
    print_on('VKB-SIM',(-26.1,1,h+21),-X,3.75,soft)
    bead('Rest mould split',[(-26,-21,h+7),(-26,-17,h+29),(-26,22,h+26)],.61,inset)
# Forward trigger and folding guard.
top=h+L
xplate('Two-stage trigger',-13,9,[(39,top+9),(54,top+11),(54,top-3),(51,top-10),(51,top-16),(55,top-24),(53,top-28),(44,top-27),(38,top-13)],red,1.85)
xplate('Folding trigger',-10,9,[(57,top+18),(68,top+23),(70,top+8),(69,top-8),(64,top-16),(60,top-16),(63,top+1)],oxide,1.8)
for s in (-1,1):
    cyl('Trigger axle',(s*8,62,top+15),(s*16,62,top+15),5.5,hardware,.56)
    fastener((s*16,62,top+15),s*X,2.46)
for z in range(3):
    box('Folding trigger rib',(0,68.6,top-6+3*z),(15,2,1.5),plastic,.55)
# Cockpit control deck incl protective cowl. Front panel leans upward to face the thumb.
shell('Cowl joint',[(L-.8,0,17,21.5,28,.65),(L+2,0,17,21.5,28,.65)],black,0)
if gf:
    rows=[(L+.2,0,17,21.8,29,.64),(L+2,-1,19,22,31,.64),
      (L+7,-7,26,29,37,.67),(L+12,-9,30,32,40,.64),(L+20,-8,32,34,43,.61),
      (L+33,-6,29,35,39,.69),(L+51,-4,21,34,27,.66),(L+59,-5,18,32,20,.62),
      (L+64,-6,16,24,17,.62),(L+66,-6,15,20,15,.74)]
else:
    rows=[(L+.2,0,17,21.8,29,.64),(L+2,0,17,22,29,.69),
      (L+8,-2,25,22,35,.76),(L+13,-5,32,28,40,.72),(L+19,-6,32,32,41,.77),
      (L+26,-6,31,33,40,.72),(L+39,-6,23,34,31,.72),(L+49,-6,17,34,22,.71),
      (L+58,-6,13,30,16,.68),(L+61,-6,11,21,12,.64)]
head=shell('Flared head',rows)
surface=head.evaluated_get(bpy.context.evaluated_depsgraph_get())
seams=[]
for s in (-1,1):
    for dz,y in [(19,41),(34,22)]:
        p,n=contact((s*58,y,top+dz),-s*X)
        seams.append((p,n))
    for y in (11,):
        edge=[]
        for dz in range(10,58):
            p,n=contact((s*60,y+.041*(dz-30),top+dz),-s*X)
            edge.append(p-.1*n)
        bead('Control pod seam',edge,.63,inset)
for p,n in seams:fastener(p,n,2.12)
face=vec((0,-1,.218)).normalized()
up=X.cross(-face)
origin=vec((-6,-6.8,top+35))
def deck(x,z,d=0): return origin+X*x+up*z+face*d
def bezel(scale,depth,matl):
    if gf:
        poly=[(-34,-21),(-29,-25),(-12,-27),(0,-22),(18,-20),(31,-16),(35,-9),(35,15),(30,24),(17,29),(-21,29),(-31,24),(-35,17)]
    else:
        poly=[(-34,-16),(-31,-22),(-24,-26),(-17,-26),(-10,-23),(-6,-18),
              (6,-20),(14,-18),(21,-12),(22,-1),(30,-1),(34,6),(34,15),(29,22),
              (21,26),(12,27),(-14,27),(-24,25),(-31,20),(-35,11)]
    loft('Instrument surround',[[deck(x*scale,z*scale,k) for x,z in poly] for k in depth],matl,1.5)
bezel(1,(-12,3.5),grip)
bezel(.96,(-4.32,4.2),inset)
bezel(.921,(-3.23,4.55),soft)
def guard(points,forward=10.6,material=grip):
    loft('Moulded guard',[[deck(x,z,d) for x,z in points] for d in (-4.65,forward)],material,.86)
if gf:
    guard([(-36,2),(-36,17),(-32,24),(-26,27),(-18,27),(-14,24),(-17,22),(-25,24),(-31,21),(-33,15),(-33,2)],12)
    guard([(9,28),(14,30),(25,28),(33,22),(35,12),(32,12),(29,20),(23,24),(14,26)],11)
    guard([(-35,-16),(-37,-6),(-36,2),(-33,1),(-33,-6),(-31,-16)],9)
    guard([(9,9),(12,13),(13,20),(18,24),(16,27),(10,22),(8,16),(7,10)],9)
else:
    guard([(-36,-9),(-36,10),(-33,18),(-27,24),(-15,28),(12,28),(22,27),(30,23),
           (35,15),(35,2),(32,2),(31,14),(27,20),(20,23),(11,24),(-14,24),
           (-25,21),(-30,16),(-33,9),(-33,-9)],11.7)
    guard([(-7,26),(6,26),(4,22),(1,19),(-2,4),(-4,4),(-4,19),(-6,21)],10.6)
    guard([(-32,-7),(-30,-16),(-25,-22),(-21,-24),(-18,-24),(-12,-21),(-10,-18),(-14,-18),(-19,-21),(-23,-20),(-27,-17),(-29,-7)],8)
    # Rear index-finger switch recessed in a round boss in the cowl.
    button((-33,28,top+34),(-.88,.45,.06),5.5,black,4.4)
for x,z in ([(-29,4),(27,3),(-5,-19)] if gf else [(-30,1),(24,1),(-6,-12)]):
    fastener(deck(x,z,4.61),face,1.23)
def hat(c,normal,r,style,material=soft):
    n=vec(normal).normalized()
    p=vec(c)
    turn('Joystick bezel',p,n,[(-8,r+2.7),(1,r+2.7),(1.6,r+2),(1.7,r+.65),(1.25,r+.35)],hardware if gf else plastic)
    turn('Bellows',p,n,[(1,r),(2,r),(3,.73*r),(6,r*.47),(8,r*.45)],black)
    turn('Hat button',p,n,[(6,r*.58),(8,r*.98),(9,r),(10.4,r*.96),(11,r*.86)],material)
    if style=='wheel':
        fluted('Grip notches',p+n*7.7,p+n*11.4,r*1.05,material,28,1.25)
        u,v,w=frame(n)
        for i in range(-4,5):
            l=math.sqrt(r*r-(i*1.67)**2)*.92
            c=p+n*11.32+u*i*1.67
            cyl('Rocker rib',c-v*l,c+v*l,.63,material,.18,18)
    elif style=='cross':
        u,v,w=frame(n)
        for k in range(4):
            t=tau*k/4
            a=u*cos(t)+v*sin(t); b=n.cross(a)
            shape=[(2,-1),(r*.64,-r*.42),(r*.98,-r*.32),(r,.32*r),(.64*r,.42*r),(2,1)]
            loft('Castle hat key',[[p+a*x+b*y+n*d for x,y in shape] for d in (10,13)],material,.72)
    else:
        fluted('Crown serrations',p+n*7.71,p+n*10.77,r*1.027,material,28,.76)
        # Concentric grooves on the MCG. The SCG analogue stick has a
        # concave, dimpled thumb surface inside a raised peripheral lip.
        if style=='stick':
            turn('Stick rim',p,n,[(10.92,r*.92),(11.8,r*.94),(12.48,r*.82),(12.55,r*.74),(11.35,r*.68)],rubberised,48)
            u,v,w=frame(n)
            for i in range(-3,4):
                for j in range(-3,4):
                    if i*i+j*j>10: continue
                    q=p+u*i*1.95+v*j*1.95+n*11.34
                    cyl('Texture pip',q-.15*n,q+.58*n,.68,soft,.22,14)
        else:
            for i in range(5):
                radius=r*(.89-.16*i)
                z=11+(.39*i if style=='cone' else .063*i)
                turn('Grip rings',p,n,[(z-1,radius),(z+.18,radius),(z+.57,radius-.4),(z+.16,radius-.84)],material,36)
if gf:
    button(deck(-26,15,6),face,6.35,red)
    hat(deck(-4,15,4),face,10.75,'cone')
    button(deck(21,15,6),face,6.4,grey)
    button(deck(24,-6,6),face,5.9,grey)
    hat(deck(-19,-9,4),face,10.7,'dish')
    hat(deck(6,-6,4.52),face,8.55,'wheel',plastic)
    print_on('MASTER',deck(8,3,4.66),face,2.5)
    # Protective side casting around the mode switch, with flat legend pad.
    xplate('Master switch casting',-42,-30,[(3,top+12),(25,top+13),(37,top+23),
           (36,top+37),(23,top+49),(6,top+49)],grip,2.27)
    print_on('GATE',(-42.12,15,top+33),-X,4.2)
    print_on('CONT',(-42.12,15,top+28),-X,4.2)
    fastener((-42,28,top+22),-X,2.18)
    fastener((-42,12,top+42),-X,1.66)
    hat((20,41,top+24),(.89,.46,.03),6.9,'wheel',plastic)
    fastener((26,20,top+27),X,1.87)
    fastener((26,11,top+27),X,1.87)
else:
    hat(deck(-18,10,4),face,9.3,'stick',black)
    hat(deck(16,12,4),face,9.5,'wheel')
    hat(deck(5,-9,4.5),face,9.2,'cross')
    button(deck(-20,-13,6),face,6.1,red)
    print_on('SCG',deck(0,23,10.69),face,2.8,grey)
for i,col in enumerate((ledblue,ledred)):
    c=deck(-3+4*i,25.86,11.77) if not gf else deck(-28+4*i,3,4.64)
    cyl('Indicator',c-face,c+.42*face,1.15,col,.25)
# Outboard thumb control with sculpted transition into the palm swell.
shell('Thumb ledge',[(L-49,-11,-4,5,8,.95),(L-37,-14,-4,9,13,.83),
 (L-24,-15,-3,13,16,.91),(L-10,-12,-1,11,17,.87),(L-5,-9,0,7,9,.79)])
hat((-22,-11,top-24),(-.83,-.4,.48),8.35,'wheel',soft if gf else white)
