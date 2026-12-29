"""Right-hand VKB sticks for studio.py. Approximate dimensions in mm, for illustration.
References: https://flightsimcontrols.com/product/gunfighter-iv-modern-combat-edition-ultimate/
https://flightsimcontrols.com/product/gladiator-evo-space-combat-edition/
The grip is built from transverse sections, with separate control and boot profiles.
"""
gf=family=='gunfighter'
yaw=-42 if gf else -36
elevation=13 if gf else 17
grip=mat('Magnesium grip' if gf else 'Moulded nylon',(.034,.038,.045),.28 if gf else .08,.456,.34)
soft=mat('Thumb pads',(.084,.088,.097),.06,.48,.25)
boot=mat('Gaiter rubber',(.019,.021,.025),0,.39,.09)
bluegray=mat('Hat collars',(.084,.098,.114),.34,.34,.19)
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
        for j in (-37,37): stud((i,j,59),Z,3.1)
    turn('Flange',(0,0,58),Z,[(0,44),(2,44),(3,43),(3,39)],plastic,80)
    bellows(0,0,61,[(-.3,41),(1.2,41),(3,36),(5,35),(7,40.5),(9,41),(11,40),(13,32),
                         (15,31),(18,34),(20,34),(22,32),(23,25),(24,24),(27,24),(29,23),(30,20)])
    turn('Lockable twist socket',(0,0,89),Z,[(0,19),(4,19),(5,18),(6,18),(7,21),(11,21)],oxide)
    h=95
else:
    collection('Gladiator NXT EVO • pedestal')
    pad('Table mounting plate',0,0,149,183,9,[(0,.987),(.6,1),(3,1),(3.8,.99)],powder)
    for s in (-1,1):
        for j in (-1,1):
            cyl('Mounting eye',(s*66,j*83,3.54),(s*66,j*83,3.91),3.1,groove)
    shape=[(-83,3),(-82,24),(-77,38),(-56,52),(-50,66),(-44,69),(44,69),(57,64),(70,43),(79,23),(79,3)]
    xplate('Yoke',-57,57,shape,plastic,4.4)
    for s in (-1,1):
        cheek=[(-52,3.5),(-51,16),(-34,42),(-21,45),(34,45),(44,42),(54,14),(54,3.5)]
        xplate('Expansion module cover',s*54,s*73,cheek,satin,2.4)
        for k in range(-6,7):
            box('Louvres',(s*73,4+k*4.4,21),(1,1.9,16),groove,.45)
        box('Nameplate',(s*73,4,36),(1,55,7.8),plastic,.46)
        print_on('GLADIATOR NXT',(s*73.65,4,36),s*X,4.8,soft)
    xplate('Control console',-47,47,[(-86,4),(-86,19),(-81,33),(-73,45),(-69,50),(-53,53),(-44,46),(-44,4)],satin,2.8)
    for k in (-1,0,1):
        x=k*29
        w=8 if k==0 else 4
        cyl('Encoder well',(x-w-2,-74,24),(x+w+2,-74,24),14.9,black,.6)
        fluted('Thumb wheel',(x-w,-75,24),(x+w,-75,24),15.3,soft,44,.95)
        if k<1:box('Index tab',(x,-90,26),(w*1.72,10,3),bluegray,1.15)
        box('Key well',(x,-61,52.1),(17,11,3.8),black,.9)
        box('F key',(x,-61,54),(13.8,8.5,4.8),soft,1.4)
        legend('F'+str(k+2),(x,-61,56.46),3.5)
        legend(['SW1','THR','EN1'][k+1],(x,-40,69.1),3.7)
    for i,col in enumerate((blue,red)):
        cyl('Light pipe',(-15+i*3,-61,51),(-15+i*3,-61,52.22),1,col)
    pad('Gimbal rim',0,0,82,74,14,[(64,1),(69,1),(75,.85),(76,.78)],satin)
    pad('Slotted gimbal',0,0,44,40,6,[(73,1),(76.4,1)],black)
    turn('Twist shaft',(0,0,74),Z,[(0,10),(22,10),(23,19),(31,19),(33,20)],oxide)
    stud((-19,0,100),-X,1.8)
    h=105

collection('MCG Ultimate • sculpted grip' if gf else 'SCG • moulded grip')
# Curved backstrap and forward sweep at the neck. All sections stay in true Z.
def shell(name,rows,material=grip,sub=2):
    return sections(name,[(h+z,x,y,a,b,p) for z,x,y,a,b,p in rows],material,0,sub)
length=138 if gf else 110
L=length
palm=shell('Palm swell',[(0,0,0,19,20,.89),(.7,0,0,21,23,.83),(4,0,0,22,25,.82),
 (17,0,-1,22.3,26,.76),(L*.32,1,-4,21,26,.81),(L*.5,1,-4,20,25,.9),
 (L*.63,0,-1,19,24,.88),(L*.74,-1,4,19,24,.88),(L*.85,-1,11,19.5,26,.85),
 (L-7,0,17,21,28,.77),(L-3,0,17,22,29,.68),(L,0,17,22,29,.68),
 (L+1.6,0,17,21,28,.68)])
# Raised chequering follows the actual subdivided side wall, including the
# curvature change at the heel. Build the pads as a single mesh.
surface=palm.evaluated_get(bpy.context.evaluated_depsgraph_get())
verts,faces=[],[]
for i in range(10):
    for j in range(10):
        x,y,z=-45,2+i*1.98+(j%2)*.85,h+L*.30+j*2.7
        if (i-4.5)**2/23+(j-4.5)**2/28>1: continue
        if abs(y-7)<3.8 and abs(z-h-L*.54)<3.5: continue
        ok,hit,n,idx=surface.ray_cast(coord((x,y,z)),X)
        if not ok:continue
        a=n.cross(Z).normalized()
        b=n.cross(a)
        k=len(verts)
        for height,radius in [(-.28,.94),(.31,.77)]:
            for dx,dy in [(1,0),(0,1.3),(-1,0),(0,-1.3)]:
                verts.append(hit/mm+n*height+(a*dx+b*dy)*radius)
        faces.extend([(k+3,k+2,k+1,k),(k+4,k+5,k+6,k+7)])
        for s in range(4):
            t=(s+1)%4
            faces.append((k+s,k+t,k+t+4,k+s+4))
part('Anti-slip pattern',verts,faces,plastic,.065,2)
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
    cyl('Brake pin',(-25,35,h+22),(-22.5,35,h+22),4.6,zinc,.5)
    print_on('BRAKE',(-22.15,16,h+25),-X,3.7)
else:
    xplate('SCG hand support',-26,-11,[(-22,h+4),(23,h+4),(25,h+28),(-17,h+31)],plastic,2.25)
    for y in (-15,17): stud((-26,y,h+10),-X,1.95)
    print_on('VKB-SIM',(-26.1,1,h+21),-X,3.75,soft)
    for i in range(10):
        z=h+12+i*3
        box('Backstrap checkering',(0,-27-i*.34,z),(12,2.2,1.6),plastic,.75)
for s in (-1,1):
    for y,z in [(7,L*.54),(4,L*.81)]:
        cyl('Grip fastener well',(s*10,y,h+z),(s*19.4,y,h+z),2.65,groove,.2,24)
        cyl('Grip fastener',(s*18,y,h+z),(s*19.56,y,h+z),1.75,oxide,.25,12)
# Forward trigger and folding guard.
top=h+L
xplate('Two-stage trigger',-13,9,[(39,top+9),(53,top+11),(53,top-5),(48,top-16),(49,top-25),(40,top-24),(37,top-11)],red,1.85)
xplate('Folding trigger',-10,9,[(58,top+14),(69,top+17),(69,top-8),(63,top-16),(59,top-16),(60,top+1)],oxide,1.8)
for z in range(3):
    box('Folding trigger rib',(0,68.6,top-6+3*z),(15,2,1.5),plastic,.55)
# Cockpit control deck incl protective cowl. Front panel leans upward to face the thumb.
shell('Cowl joint',[(L-.8,0,17,21.5,28,.65),(L+2,0,17,21.5,28,.65)],black,0)
shell('Flared head',[(L+.2,0,17,21.8,29,.64),(L+2,0,17,22,29,.64),
 (L+6,-2,25,24,36,.67),(L+10,-5,32,31,42,.61),(L+15,-6,32,34,43,.56),
 (L+31,-6,31,35,39,.52),(L+47,-6,27,35,31,.51),(L+56,-6,22,34,24,.51),
 (L+61,-6,19,31,19,.58),(L+63,-6,19,22,14,.64)])
face=vec((0,-1,.218)).normalized()
up=X.cross(-face)
origin=vec((-6,-6.8,top+35))
def deck(x,z,d=0): return origin+X*x+up*z+face*d
def bezel(scale,depth,matl):
    poly=[(-34,-19),(-28,-26),(-8,-26),(0,-22),(18,-15),(31,-9),(35,-4),(35,15),(30,24),(17,28),(-21,28),(-31,24),(-35,17)]
    loft('Instrument surround',[[deck(x*scale,z*scale,k) for x,z in poly] for k in depth],matl,1.5)
bezel(1,(-10,3.5),grip)
bezel(.934,(-5,4.2),black)
def hat(c,normal,r,style,material=soft):
    n=vec(normal).normalized()
    p=vec(c)
    turn('Joystick bezel',p,n,[(-8,r+2.7),(1,r+2.7),(1.6,r+2),(1.7,r+.65),(1.25,r+.35)],plastic)
    turn('Bellows',p,n,[(1,r),(2,r),(3,.73*r),(6,r*.47),(8,r*.45)],black)
    turn('Hat button',p,n,[(6,r*.58),(8,r*.98),(9,r),(10.4,r*.96),(11,r*.86)],material)
    if style=='wheel':
        fluted('Grip notches',p+n*7.7,p+n*11.4,r*1.05,material,22,1.5)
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
        for i in range(5):
            radius=r*(.89-.16*i)
            z=11+(.39*i if style=='cone' else .063*i)
            turn('Grip rings',p,n,[(z-1,radius),(z+.18,radius),(z+.57,radius-.4),(z+.16,radius-.84)],material,36)
if gf:
    button(deck(-26,15,6),face,6.35,red)
    hat(deck(-4,15,4),face,10.75,'cone')
    button(deck(21,15,6),face,6.4,white)
    button(deck(24,-6,6),face,5.9,white)
    hat(deck(-19,-9,4),face,10.7,'dish')
    hat(deck(6,-6,4.52),face,8.55,'wheel',plastic)
    print_on('MASTER',deck(8,3,4.6),face,2.8)
    print_on('GATE',(-41.1,24,top+34),-X,4.2)
    print_on('CONT',(-41.1,24,top+29),-X,4.2)
else:
    hat(deck(-18,10,4),face,9.3,'cone')
    hat(deck(16,12,4),face,9.5,'wheel')
    hat(deck(5,-9,4.5),face,9.2,'cross')
    button(deck(-20,-13,6),face,6.1,red)
    for x,z,t in [(-29,20,'A1'),(27,1,'A4'),(-28,-4,'B1')]:
        print_on(t,deck(x,z,4.47),face,3.3,soft)
for i,col in enumerate((blue,alloy)):
    c=deck(-3+4*i,23,4.25) if not gf else deck(-29+4*i,3,4.25)
    cyl('Indicator',c-face,c+.42*face,1.15,col,.25)
# Outboard thumb control with sculpted transition into the palm swell.
shell('Thumb ledge',[(L-49,-11,-4,5,8,.95),(L-37,-14,-4,9,13,.83),
 (L-24,-15,-3,13,16,.91),(L-10,-12,-1,11,17,.87),(L-5,-9,0,7,9,.79)])
hat((-22,-11,top-24),(-.83,-.4,.48),8.35,'wheel',soft if gf else white)
