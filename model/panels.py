"""GNX SEM and FSM-GA, dimensioned from the faceplate in mm.
The two units use quite different moulds. SEM has an inclined front deck.
"""
from mathutils import Matrix

housing = mat('Moulded graphite',(.015,.0155,.017),.02,.52,.34)
panel = mat('Charcoal overlay',(.028,.029,.033),.08,.44,.18)
keymat = mat('Gunmetal switch cap',(.072,.081,.088),.02,.435,.22)
ivory = mat('PBT',(.70,.685,.655),0,.365,.095)
dark = mat('Recess',(.003,.0035,.004),0,.52)
off = mat('Smoked light pipe',(.064,.091,.11),.12,.28)
mark = mat('Printed layout',(.66,.68,.67),0,.54)
def led(name,rgb):
    m=mat(name,rgb,.04,.22)
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Emission Color'].default_value=(*rgb,1)
    p.inputs['Emission Strength'].default_value=2.1
    return m
green=led('Active mode',(.027,.71,.24))
orange=led('Warning',(.92,.165,.018))
ice=led('Power',(.042,.32,.88))

def slab(name,x,y,z0,z1,w,h,r,material,edge=.22):
    a,b=w/2-r,h/2-r
    path=[]
    for angle,dx,dy in [(0,a,b),(90,-a,b),(180,-a,-b),(270,a,-b)]:
        path+=arc(x+dx,y+dy,r,angle,angle+90,7)
    return zplate(name,z0,z1,path,material,edge)

def text(label,x,y,size=3.35,z=.045,material=mark):
    legend(label,(x,y,z),size)
    ob=group.objects[-1]
    ob.data.materials[0]=material
    ob.data.space_character=1.025
    ob.data.offset=.00032

def line(x,y,w,h,z=.036,color=mark):
    box('Silkscreen',(x,y,z),(w,h,.035),color)

def lens(x,y,colour,vertical=False):
    a,b=(1.68,5.25) if vertical else (5.25,1.68)
    slab('Lamp surround',x,y,-.09,.22,a+.69,b+.69,.68,dark,.135)
    slab('Acrylic light pipe',x,y,.17,.48,a,b,.42,colour,.14)

def face_screw(x,y,z=0,bright=True):
    cyl('Fastener recess',(x,y,z-.18),(x,y,z+.21),2.92,dark,.18)
    turn('Washer',(x,y,z+.12),Z,[(0,2.52),(.2,2.59),(.42,2.33),(.45,2.12)],phos)
    screw=socket('Socket cap',(x,y,z+.33),Z,1.98,1)
    if not bright: screw.data.materials[0]=oxide

def button(x,y,w=16,h=10,square=False,label=None):
    slab('Switch clearance',x,y,-.17,.45,w+2.03,h+1.9,1.53,dark,.28)
    slab('Plunger seat',x,y,.26,1.19,w+.36,h+.38,1.16,black,.33)
    if square:
        slab('Key body',x,y,1,4.35,w,h,1.25,plastic,.66)
        slab('Inset frame',x,y,4.27,4.48,w-1.42,h-1.42,1.02,groove,.09)
        slab('Inset face',x,y,4.39,4.72,w-1.94,h-1.94,.76,keymat if label else satin,.155)
        if label:text(label,x,y,3.8,4.77)
    else:
        # Convex crown across the short dimension and a return lip at either end.
        rings=[]
        for side in (-1,1):
            profile=[(0,.63),(.12,.29),(.34,.08),(.67,0)]
            for step,inset in (profile if side<0 else reversed(profile)):
                u=x+side*(w/2-step)
                ring=[(u,y-h/2+inset,1.03),(u,y+h/2-inset,1.03)]
                ring.extend((u,y+(h/2-.23-inset)*cos(pi*i/14),3.48-inset+1.13*sin(pi*i/14))
                            for i in range(15))
                rings.append(ring)
        loft('Crowned key',rings,keymat,smooth=True)

def encoder(x,y,n):
    cyl('Encoder well',(x,y,-.24),(x,y,.43),10.99,dark,.27)
    turn('Encoder skirt',(x,y,.23),Z,[(0,10.31),(.68,10.36),(1.2,9.98),(1.43,9.9)],plastic)
    turn('Moulding seam',(x,y,1.6),Z,[(0,9.6),(.27,9.76),(.39,9.56)],phos)
    # The track knob has shallow scallops. The altitude knob has three wide finger flats.
    rings=[]
    for z,r,d in [(1.89,9.22,.19),(2.6,9.88,.27),(3.1,10,.37),(8.6,9.88,.83),
                  (11.4,9.75,1),(12.3,9.56,1),(13,9.09,.95),(13.5,8.48,.8),(13.7,7.88,.32),(13.85,7.16,0)]:
        ring=[]
        for i in range(132):
            t=tau*i/132
            cut=(.5+.5*cos(n*t))**2.25
            radius=r-d*cut*(1.68 if n==3 else .92)
            ring.append((x+radius*cos(t),y+radius*sin(t),1.89+(z-1.89)*.8))
        rings.append(ring)
    loft('Scalloped encoder',rings,keymat,smooth=True)

def front_switchboard():
    collection('FSM-GA chassis')
    # 180 mm nominal width. Cable and accessory fixings are on the reverse.
    shape=[(-90,-38),(-82,-54),(82,-54),(90,-38),(90,38),(82,54),(-82,54),(-90,38)]
    zplate('Rear casting',-28,-5.7,shape,housing,1.56)
    zplate('Case split',-6.36,-4.32,[(x*.994,y*.991) for x,y in shape],dark,.28)
    zplate('Face surround',-4.9,-.44,shape,plastic,.83)
    for s in (-1,1):
        for t in (-1,1):
            for j in range(5):
                x=s*(89.1-1.57*j)
                y=t*(39.7+3.16*j)
                cyl('Grip scallop',(x,y,-24),(x,y,-2.14),.86,housing,.3,20)
            socket('Side bolt',(90*s,t*28,-16),s*X,2.03,.96)
        for j in range(-4,5):
            box('Louver well',(90*s,4.85*j,-16),(.38,2.6,13),dark,.18)
            box('Louver edge',(90.1*s,4.85*j+.99,-16),(.63,.49,12.9),plastic,.15)
        for j in range(4):
            box('Front vent',(s*(59+4.4*j),-54,-16),(2.45,.42,11.86),dark,.19)
        socket('Rear screw',(s*77,-54,-16),-Y,1.97,.91)
        box('Locating tab',(s*49,-54,-20),(9.3,2.54,10.1),plastic,.89)
    box('Bus cover',(0,-54,-15.8),(20,1.3,12),plastic,.53)
    box('Port trim',(0,-54.78,-15.8),(10.9,.45,4.26),phos,.21)
    box('Port cavity',(0,-55.04,-15.8),(9.44,.37,3.43),dark,.14)
    box('Alignment tongue',(0,-55.25,-15.8),(6.73,.27,.68),keymat,.12)
    # Four semicircular ears around the panel fasteners.
    side=arc(66,-43.1,7.22,-90,70,12)+arc(71.21,-28.78,8,-110,-180,8)[1:]
    side += [(x,-y) for x,y in reversed(side)]
    rim=side+[(-x,y) for x,y in reversed(side)]
    zplate('Elastomer gasket',-.66,-.271,[(x*1.012,y*1.019) for x,y in rim],dark,.17)
    zplate('Autopilot face',-.266,0,rim,panel,.096)
    for s in (-1,1):
        for t in (-1,1):
            face_screw(66*s,43.1*t)
        for j,label in enumerate(('HDG','TRK','NAV','APR') if s<0 else ('ALT','LVL','VNAV','IAS')):
            y=24-16*j
            outer=8.95 if j in (0,3) else 0
            points=[(65.6,y-7.5),(89.86,y-7.5-(outer if j==3 else 0)),
                    (89.86,y+7.5+(outer if j==0 else 0)),(65.6,y+7.5)]
            zplate('Wing key housing',-.91,-.045,[(s*x,t) for x,t in points],housing,.38)
            button(s*78.6,y,10.6,9.86,True)
            lens(s*67.92,y,green if (s,j) in [(-1,0),(1,0)] else off,True)
            text(label,s*56.1,y,3.82)
        line(s*52.58,33.75,7.92,.77)
        line(s*56.19,31.8,.77,3.32)
        line(s*50.2,-28.7,22.64,.77)
        line(s*39.27,-14.53,.77,27.61)
        text('HDG/TRK' if s<0 else 'ALT SEL',s*38.54,33.75,3.55)
        encoder(s*39.27,16.3,10 if s<0 else 3)
        text('PUSH SYNC',s*39.27,1.86,2.83)
    collection('FSM-GA controls')
    text('VKB',-49,42.4,6.6)
    text('SIM',-38.9,42.5,3.55)
    text('FSM - GA',45,43.23,5.04)
    line(45,40.5,22,.34)
    text('GLADIATOR NXT',45,38.52,2.65)
    for x,y,label,on in [(-16,31.7,'AP',True),(16,31.7,'FD',True),(0,11.1,'YD',False),(-9.24,-13.1,'VS',False)]:
        text(label,x,y+13,3.96)
        lens(x,y+9.22,green if on else off)
        button(x,y)
    slab('Wheel seat',14.25,-13,-.33,.81,16.13,23.5,1.21,black,.38)
    slab('Roller gap',14.25,-13,.46,1.24,11.74,28.27,1,dark,.31)
    fluted('Pitch wheel',(9.12,-13,-2.46),(19.38,-13,-2.46),13.1,keymat,34,1.06)
    text('DN',25.7,1.65,3.27)
    text('UP',25.7,-28.7,3.27)
    line(25.7,-13.6,.64,15.2)
    for t in (-1,1):
        zplate('Pitch direction',.01,.066,[(25.7,-13.6+t*11.41),(24,-13.6+t*8.46),(27.4,-13.6+t*8.46)],mark)
    line(3.21,-13.1,4.16,.65)
    for x,label in zip((-42.9,-14.3,14.3,42.9),('AVIONIC','LANDING LIGHTS','STROBE','NAV LIGHTS')):
        text(label,x,-33.16,3.02)
        button(x,-42.08)
        if x<40:line(x+14.3,-42.08,8.1,.66)
if family=='fsm':
    yaw,elevation=16,64
    front_switchboard()

def banks(origin,slope,start):
    # Rotate the geometry of each bank as a rigid unit about its mounting plane.
    xf=Matrix.Translation(coord(origin)) @ Matrix.Rotation(radians(slope),4,'X')
    for ob in list(group.objects)[start:]:
        ob.location=xf @ ob.location
        ob.rotation_euler=(xf.to_3x3() @ ob.rotation_euler.to_matrix()).to_euler()

def rockers():
    slab('Rocker frame',-3,35,-.3,.77,65,41,1.8,plastic,.45)
    slab('Rocker well',-3,35,.55,.92,46,39,1.4,dark,.17)
    for s in (-1,1):
        x=-3+s*11.37
        path=[(17.2,1.02),(52.8,1.02),(52.8,8.6),(47,9.33),(40,7.88),
              (30,7.88),(23,9.33),(17.2,8.6)]
        xplate('K switch',x-9.83,x+9.83,path,ivory,.82)
        box('Centre push',(x,35,8.51),(11.3,8.1,2.52),keymat,.66)
        for t in (-1,1):
            box('Grip bar',(x,35+t*3.13,9.76),(9.74,.47,.31),satin,.116)
        for i,c in enumerate('SW1' if s<0 else 'SW2'):
            text(c,-3+s*27,40-i*5,4.14,.84)
    box('Separator',(-3,35,2.12),(1.6,37,3.54),housing,.55)

def drum():
    # The flap control is a hollow, ribbed barrel with a central connecting band.
    x,y,z=58,34,25
    slab('Flap housing',x,28,-.35,.97,29,60,2,plastic,.51)
    slab('Guide',x,y,.77,1.24,21,45,2,dark,.21)
    cyl('Pivot barrel',(x-9,y,-13.1),(x+9,y,-13.1),18.86,satin,.64)
    box('Connecting rod',(x,y,13),(7.7,9.7,23.2),keymat,.94)
    turn('Pivot band',(x-4,y,z),X,[(0,9.39),(.53,10.43),(1.1,10.76),(6.9,10.76),(7.47,10.43),(8,9.39)],satin)
    for side in (-1,1):
        start=x+side*3.82
        rings=[]
        for a,r,relief in [(0,9.64,0),(.4,10.21,.69),(1,10.32,1),(14.6,10.32,1),
                            (15.25,10.2,.92),(15.55,9.66,.47),(15.65,8.88,0),(15.51,8.07,0),
                            (15.15,7.8,0),(1.4,7.76,0)]:
            ring=[]
            for j in range(96):
                t=tau*j/96
                radi=r-relief*(.83,.82,.22,0,0,.2)[j%6]
                ring.append((start+side*a,y+radi*cos(t),z+radi*sin(t)))
            rings.append(ring)
        loft('Fluted grip',rings,keymat,smooth=True)
        cyl('Axle end',(x+side*5,y,z),(x+side*8.6,y,z),3.12,plastic,.42)
        socket('Hinge screw',(x+side*8.48,y,z),side*X,1.96,.97)
    text('FLAPS',x,5.4,4.12,1.05)

def top_bank():
    collection('SEM upper bank')
    for j in range(2):
        y=45-j*20
        button(-58,y,16.9,12.7,True,'A'+str(j+1))
        lens(-43.26,y,ice if j==0 else off,True)
    box('Key divider',(-58,35,.55),(21,1.33,1.49),plastic,.4)
    rockers()
    slab('Starter plate',-55,-6,-.24,1.26,36,32,1.6,plastic,.54)
    for i,c in enumerate('START'):
        text(c,-64.7,4.03-4.9*i,4.46,1.34)
    turn('Ignition shroud',(-49.3,-6,1.09),Z,[(0,9.5),(.57,9.45),(1.37,8.88),(1.48,8.22)],housing)
    cyl('Starter well',(-49.3,-6,2.43),(-49.3,-6,2.66),7.91,dark,.07)
    turn('Ignition button',(-49.3,-6,2.53),Z,[(0,6.83),(1.73,6.83),(2.47,6.52),
          (2.78,5.97),(2.79,5.67),(2.56,5.36),(2.56,5.15),(2.74,4.9),(2.91,3.21)],red)
    for k in range(3):
        x=-24+21*k
        slab('Function key surround',x,-8,-.25,.84,20.36,29,1.1,plastic,.33)
        button(x,-11,15.4,16,True,'B'+str(k+1))
        lens(x,.8,green if k==1 else off)
    drum()
    for x,y,col in [(58,-6.8,green),(51.35,-14.53,off),(64.65,-14.53,off)]:
        cyl('Gear indicator ring',(x,y,-.04),(x,y,.57),2.44,dark,.27)
        cyl('Gear indicator',(x,y,.39),(x,y,.91),1.96,col,.24)
    slab('Landing gear label',58,-23.53,-.14,.82,25,11,1.2,housing,.3)
    text('LANDING',58,-21.65,3.78,.91)
    text('GEAR',58,-25.5,3.78,.91)

def inclined_bank():
    collection('SEM sloped bank')
    slab('Selector plaque',-45,0,-.17,.54,53,35,1.82,plastic,.32)
    for i,c in enumerate('MODE'):
        text(c,-66,10.15-6.84*i,4.29,.62)
    for i in range(4):
        t=radians(213-22*i)
        text(str(i+1),-35.3+22.5*cos(t),22.5*sin(t),4.55,.65)
    cyl('Selector recess',(-35.3,0,.36),(-35.3,0,1.16),12.8,dark,.33)
    turn('Mode selector',(-35.3,0,.95),Z,[(0,11.67),(.84,12.04),(7.32,11.83),
          (8.14,11.62),(8.64,11.1),(8.94,10.25)],ivory)
    start=len(group.objects)
    slab('Raised pointer',0,0,8.1,15.32,9,22.69,1.89,ivory,1.35)
    slab('Finger ridge',0,0,15.24,15.63,3.41,19.24,.82,ivory,.17)
    banks((-35.3,0,0),0,start)
    for ob in list(group.objects)[start:]:
        ob.rotation_euler.z=radians(44)
    slab('C1 frame',5,0,-.2,1.25,24.5,34,1.43,plastic,.47)
    slab('C1 recess',5,-.4,.95,1.55,20,20,1.47,black,.19)
    for s in (-1,1):
        face_screw(5+8*s,13,1.27,False)
        face_screw(5+8*s,-13,1.27,False)
    button(5,-.4,15,15,True,'C1')
    slab('Travel plate',58,0,-.33,1.08,23,36,2.4,plastic,.48)
    slab('Lever cutout',58,0,.86,1.41,16.27,33.66,1.3,dark,.24)
    cyl('Lever barrel',(51,0,-10.7),(65,0,-10.7),15.55,satin,.55)
    box('Gear strut',(58,0,8.25),(7.9,9.8,12),plastic,.75)
    for n in (-1,1):
        text('UP' if n>0 else 'DN',29,n*10.54,4.77)
        line(39.8,n*10.54,8.37,.66)
    line(34.56,0,19,.78)
    for z,w,h in [(12,19,6),(15,21,5),(18,18,4)]:
        box('Gear lever grip',(58,0,z),(w,h,4.13),keymat,.84)
    for t in (-1,1):box('Gear detent',(58,t*1.25,20),(14.3,.44,.49),satin,.17)
    banks((0,-45.14,-20.4),50,0)

def side_extension():
    collection('SEM injection moulded base')
    path=[(-64,-47.6),(65,-47.6),(65,-37.32),(58.29,-4.41),(54.6,0),
          (-27.98,0),(-63.1,-41.85)]
    xplate('Core housing',-77.1,77.1,path,housing,1.68)
    box('Base pan',(0,.5,-49.2),(182.7,129.39,4.51),plastic,1.47)
    box('Case seam',(0,.5,-46.8),(182.35,129.05,.69),dark,.22)
    xplate('Switch deck',-76.6,76.6,[(-27.95,-.53),(54,-.53),(54,.01),(-27.95,.01)],panel,.22)
    for s in (-1,1):
        xplate('End moulding',s*77.64,s*91.42,path,plastic,1.39)
        xplate('Reveal',s*76.8,s*78,[(y*.99,z-.46) for y,z in path],dark,.28)
        for j in range(13):
            y=(j-6)*5.66+10
            box('Intake',(s*91.42,y,-30.7),(.48,2.78,20.04),dark,.224)
            box('Slot edge',(s*91.6,y-.95,-30.7),(.66,.49,19.21),keymat,.19)
        box('Moulded nameplate',(s*91.39,10,-12.84),(.61,70,10.62),satin,.29)
        text('GLADIATOR NXT',0,0,6.02,0,plastic)
        ob=group.objects[-1]
        ob.rotation_euler=(radians(90),0,s*radians(90))
        ob.location=coord((s*91.78,10,-12.84))
        for t in (-1,1):
            socket('Side screw',(91.38*s,t*45+4,-37),s*X,2.04,.94)
            cyl('Non-skid pad',(s*75,t*53,-53),(s*75,t*53,-51.1),6.2,rubber,.51)
    box('Front apron',(0,-63.17,-45.4),(153.5,2.1,6.42),plastic,.61)
    text('GNX-SEM',0,0,4.61)
    ob=group.objects[-1]
    ob.location=coord((-54,-64.27,-45.63))
    ob.rotation_euler.x=radians(90)
    box('Power light',(0,-64,-45.66),(1.76,.51,4.23),ice,.23)
    top_bank()
    inclined_bank()

if family=='sem':
    yaw,elevation=24,43
    side_extension()
for component in scene.objects:
    if component.type in ('MESH','FONT'):
        component.location.z += mm * (53 if family=='sem' else 28)
