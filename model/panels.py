"""GNX SEM and FSM-GA. Illustrative proportions, in mm, for studio.py."""

panel = mat('Textured ABS face', (.039, .046, .059), .13, .45, .22)
shell = mat('Graphite moulding', (.022, .027, .036), .09, .41, .18)
keymat = mat('Charcoal keycaps', (.083, .097, .112), .12, .39, .13)
ivory = mat('Ivory nylon', (.67, .7, .69), .02, .38, .08)
etch = mat('Cool grey print', (.34, .39, .43), .07, .5)

def diffused(name, rgb):
    lens = mat(name, rgb, .09, .23)
    p = lens.node_tree.nodes.get('Principled BSDF')
    p.inputs['Emission Color'].default_value = (*rgb, 1)
    p.inputs['Emission Strength'].default_value = 2.4
    return lens

green = diffused('Green indicator', (.035, .85, .32))
orange = diffused('Orange indicator', (1, .17, .013))
ice = diffused('Blue indicator', (.02, .37, .98))

def slab(name, x, y, bottom, top, w, h, r, material, edge=.25):
    a, b = w/2-r, h/2-r
    path = []
    for angle, dx, dy in [(0,a,b), (90,-a,b), (180,-a,-b), (270,a,-b)]:
        path += arc(x+dx, y+dy, r, angle, angle+90, 8)
    return zplate(name, bottom, top, path, material, edge)

def disc(name, x, y, z0, z1, r, material, edge=.12):
    return cyl(name, (x,y,z0), (x,y,z1), r, material, edge)

def print_at(label, x, y, size=3.4, z=.045):
    legend(label, (x,y,z), size)

def stripe(x, y, w, h, material=etch):
    box('Silkscreen rule', (x,y,.013), (w,h,.035), material)

def indicator(x, y, color):
    disc('Lens ring', x,y,-.15,.42,1.9,groove)
    turn('Indicator', (x,y,.34), Z, [(0,1.38),(.4,1.38),(.74,1.08),(.81,.8)], color)

def case(w, h, depth):
    collection('GNX enclosure')
    a, b = w/2, h/2
    slab('Lower shell', 0,0,-depth,-depth+4,w-2,h-2,6,rubber,.85)
    slab('Body', 0,0,-depth+3.4,-5.75,w,h,7,shell,1.6)
    slab('Base trim', 0,0,-depth+2.6,-depth+4.4,w+.7,h+.7,7.35,plastic,.6)
    slab('Parting line', 0,0,-6.1,-4.65,w-1.6,h-1.6,6.6,groove)
    slab('Rolled rim', 0,0,-5,-.4,w,h,7,plastic,1.1)
    slab('Reveal', 0,0,-1,-.16,w-4,h-4,5.6,groove)
    slab('Panel', 0,0,-.8,0,w-6,h-6,5,panel,.32)
    for sx in (-1,1):
        for sy in (-1,1):
            x, y = sx*(a-7.9), sy*(b-7.9)
            disc('Countersink', x,y,-.5,.15,2.52,groove)
            screw = socket('Face screw', (x,y,.06), Z,1.98,.83)
            screw.data.materials[0] = phos
            disc('Foot', x,y,-depth-1.4,-depth+.1,5.5,rubber,.46)
            socket('Side screw', (sx*a,sy*(b-14),-depth*.57), sx*X,2.2,1.05)
        for k in range(4):
            z = -depth*.55+3.1*(k-1)
            box('Side vents', (sx*a,0,z), (.54,h*.43,1.46), groove,.24)
            box('Vent lip', (sx*a,0,z+.91), (.64,h*.43,.5), plastic,.22)
        for dx in (-6.5,0,6.5):
            box('Front recess', (sx*(a-23)+dx,-b,-depth*.55), (3,.56,depth*.34), groove,.27)
        socket('Front screw', (sx*(a-11),-b,-depth*.55), -Y,2.1,1.15)
    box('Bus cover', (0,-b,-depth*.55), (19,1.4,depth*.47), rubber,.63)
    box('Bus bezel', (0,-b-.77,-depth*.55), (11,.65,4.7), phos,.3)
    box('USB-C', (0,-b-1.11,-depth*.55), (9.5,.45,3.54), groove,.21)
    box('Connector tongue', (0,-b-1.33,-depth*.55), (6.7,.3,.76), keymat,.11)

def panel_key(label, x, y, w, h, color=keymat, size=3.25):
    slab('Key bezel', x,y,-.3,.63,w+2.7,h+2.7,2.3,oxide,.39)
    slab('Clearance', x,y,.4,.75,w+1.5,h+1.5,1.9,groove,.13)
    slab('Plunger', x,y,.59,3.36,w,h,1.65,black,.55)
    slab('Key '+label, x,y,2.34,4.32,w-.35,h-.35,1.6,color,.74)
    print_at(label,x,y,size,4.37)

def selector(x, y, mode=False):
    disc('Rotary seat',x,y,-.24,.68,13.2,groove,.33)
    disc('Encoder skirt',x,y,.54,2.48,12.4,plastic,.56)
    disc('Index ring',x,y,2.32,3.15,11.86,phos)
    pigment = ivory if mode else keymat
    fluted('Knurled encoder', (x,y,2.85),(x,y,17.1),11.37,pigment,32,.92)
    turn('Cap',(x,y,16.78),Z,[(0,10.6),(.72,10.6),(1.54,9.52),(1.8,8.35)],pigment)
    if mode:
        for i in range(4):
            t = radians(207+42*i)
            print_at(str(i+1),x+17.9*cos(t),y+17.9*sin(t),4.6)
        cyl('Mode marker',(x-1.6,y-4,18.5),(x-3.4,y-8.5,18.5),1.02,black,.26)
        print_at('MODE',x+11,y+17.8,4.2)
    else:
        disc('Cap reveal',x,y,18.48,18.85,8.08,black,.13)
        disc('Press pad',x,y,18.79,19.82,7.48,plastic,.41)
        print_at('PUSH',x,y+1.6,3.05,19.89)
        print_at('SYNC',x,y-1.65,3.05,19.89)
        for k in range(17):
            t = radians(-29+15*k)
            disc('Scale',x+15*cos(t),y+15*sin(t),-.01,.055,.58 if k%4==0 else .32,ink,.01)

def paddle(x, y, label, sign):
    slab('Switch seat',x,y,-.3,.86,13,21,3.6,black,.36)
    slab('Switch opening',x,y,.63,.94,9.5,18,3.1,groove,.14)
    end = vec((x,y+sign*4,15))
    axis = (end-vec((x,y,.75))).normalized()
    turn('Toggle',(x,y,.6),axis,[(0,3.65),(2,3.65),(4.5,2.5),(9,2.22)],steel)
    turn('Toggle tip',end,-axis,[(0,3.24),(.6,3.85),(6.1,3.66),(8.2,2.88)],ivory)
    print_at(label,x,y-14,4)

def lever(y, gear):
    x = 25
    slab('Travel bezel',x,y,-.17,.73,15,37,5,plastic,.38)
    slab('Travel slot',x,y,.67,.95,11,34,4,groove,.1)
    for side in (-1,1):
        for k in range(-2,3):
            stripe(x+side*11,y+6.85*k,4 if k%2==0 else 2,.74)
    print_at('UP',x+17,y+14,3.6)
    print_at('DN',x+17,y-14,3.6)
    print_at('LANDING GEAR' if gear else 'FLAPS',x,y+(22 if gear else -23),4.15)
    offset = -6 if gear else -1
    xplate('Lever stem',x-3.68,x+3.68,[(y-6,.78),(y+6,.78),
        (y+offset+4,20),(y+offset-4,20)],keymat,.74)
    y += offset
    if gear:
        # The gear control is shaped like a miniature landing wheel.
        cyl('Axle',(x-10,y,19),(x+10,y,19),5,steel,.48)
        for side in (-1,1):
            turn('Wheel',(x+side*4,y,19),side*X,[(0,8.7),(.35,9.34),(1.2,9.96),(1.85,10),
                 (2.05,9.49),(2.43,9.49),(2.55,10),(3.68,10),(3.8,9.49),(4.18,9.49),
                 (4.38,10),(5.03,9.96),(5.88,9.34),(6.2,9)],rubber)
            cyl('Hub',(x+side*9.85,y,19),(x+side*10.56,y,19),6.82,ivory,.27)
            socket('Axle cap',(x+side*10.46,y,19),side*X,3.1,1.3)
    else:
        slab('Flap handle',x,y,16,24,32,14,3.2,ivory,1.54)
        for dy in (-3,0,3):
            cyl('Grip ridge',(x-12,y+dy,23.91),(x+12,y+dy,23.91),.54,ivory,.24)

def side_extension():
    case(106,174,42)
    collection('SEM switches')
    stripe(0,0,.62,154)
    for s in (-1,1):
        x = -24+10*s
        panel_key('A1' if s<0 else 'A2',x,64,14,12)
        indicator(x,74,ice if s<0 else green)
        paddle(x,37,'SW1' if s<0 else 'SW2',s)
    stripe(-24,17,40,.5)
    disc('Starter rim',-25,3,-.25,1.93,11.44,black,.56)
    disc('Starter well',-25,3,1.66,2.1,10.2,groove)
    disc('Ignition',-25,3,1.95,6.18,9.27,red,1.52)
    print_at('START',-25,3,4.08,6.25)
    indicator(-9,3,orange)
    for k in range(3):
        x = -39+14*k
        panel_key('B'+str(k+1),x,-21,10.9,11.5)
        indicator(x,-11,green)
    stripe(-24,-30,40,.45)
    selector(-25,-55,True)
    lever(44,False)
    lever(-48,True)
    panel_key('C1',24,0,14,12)
    for x, color in [(11,green),(37,orange)]:
        indicator(x,0,color)

def front_switchboard():
    case(182,98,31)
    collection('FSM-GA autopilot')
    for sign, label in [(-1,'HDG / TRK'),(1,'ALT SEL')]:
        x = 65*sign
        print_at(label,x,33,4.5)
        selector(x,9)
        stripe(45*sign,10,.63,54)
    for row, labels in enumerate([('NAV','AP','YD','FD','ALT','LVL'),
                                  ('APR','HDG','TRK','VS','VNAV','IAS')]):
        for i, label in enumerate(labels):
            x = (-36,-25,-14,14,25,36)[i]
            y = 24-row*25
            panel_key(label,x,y,8.66,12,size=2.76)
            indicator(x,y+9.84,green if i in (0,1,3,4) and row==0 else etch)
    slab('Wheel bezel',0,11,-.3,.84,14,32,2.4,plastic,.42)
    slab('Thumbwheel gap',0,11,.62,1.09,12,29,1.9,groove,.17)
    fluted('Pitch wheel',(-5,11,-2),(5,11,-2),13.1,keymat,29,1.1)
    print_at('DN',0,32,3.7)
    print_at('UP',0,-10,3.7)
    stripe(0,-16,166,.6)
    for x, label in zip((-60,-20,20,60),('AVIONIC','LANDING LIGHTS','STROBE','NAV LIGHTS')):
        panel_key(label,x,-30,29,13,keymat,3.0 if len(label)>10 else 3.76)

if family == 'sem':
    yaw, elevation = 28, 53
    side_extension()
elif family == 'fsm':
    yaw, elevation = 19, 57
    front_switchboard()

# The layout is dimensioned from the upper face. Set the feet down at Z=0.
for component in scene.objects:
    if component.type in ('MESH','FONT'):
        component.location.z += mm * (43.4 if family == 'sem' else 32.4)
