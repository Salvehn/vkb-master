"""STECS Modern Mk.II Standard. Executed by studio.py, units in mm.

The 146 x 305 mm plate and ~194 mm overall height follow the STECS Standard
drawing. Interior and external moulding profiles are visual approximations.
https://vkbsimcontrollers.com/products/stecs-throttle-system-mk-ii-standard-us
https://cdn.shopify.com/s/files/1/0808/7827/2731/files/STECS-Standard.pdf?v=1772660043
"""
yaw,elevation=43,23
pad=mat('Red elastomer',(.32,.012,.009),0,.51,.28)
rib=mat('Red grip ridges',(.56,.032,.021),0,.61,.27)
shell=mat('Fine grain composite',(.021,.023,.03),.17,.47,.29)
switch=mat('Switch resin',(.024,.027,.035),0,.42,.23)
ring=mat('Metal trim',(.133,.138,.152),.56,.36,.15)
ivory=mat('Illuminated silicone',(.63,.68,.77),0,.36,.065)
brass=mat('Anodised detent cam',(.54,.28,.069),.72,.27)
grey=mat('Selector knobs',(.089,.103,.119),.18,.37,.09)
def fast(point,normal=Z,r=1.6):
    p=vec(point)
    cyl('Fastener well',p-normal*.25,p+normal*.22,r*1.25,groove,.09,24)
    screw=socket('Recessed socket cap',p+normal*.12,normal,r,.74)
    screw.data.materials[0]=phos

def printface(text,pos,size,side=False):
    legend(text,pos,size)
    ob=group.objects[-1]
    ob.rotation_euler.x=pi/2
    if side: ob.rotation_euler.z=pi/2

def tower(x,y,z,r,material=ivory):
    p=vec((x,y,z))
    turn('Encoder escutcheon',p,Z,[(-.4,r+2),(.9,r+2),(1.6,r+.9)],groove)
    turn('Encoder skirt',p,Z,[(1.45,r+.75),(3,r+.85),(4,r+.5),(4.5,r-.8)],material)
    fluted('Knurled encoder',p+Z*3,p+Z*15,r-.7,material,30,.67)
    turn('Encoder top',p,Z,[(14.68,r-1.6),(15.28,r-1.64),(15.54,r-2),(15.38,r-2.37)],material)
    box('Position index',(x,y+r*.45,z+15.58),(1.05,r*.57,.21),plastic,.09)

def button(p,v,r,material):
    p=vec(p)
    turn('Recessed bezel',p,v,[(-.44,r*1.34),(.7,r*1.34),(1.74,r*1.12),(1.75,r*.94)],black)
    turn('Switch cap',p,v,[(.9,r),(2.9,r),(3.45,r*.93),(3.76,r*.78),(3.96,r*.32)],material)

def centred(name,p,size,material,bevel):
    ob=box(name,(0,0,0),size,material,bevel)
    ob.location=coord(p)
    return ob

collection('Steel foot and moulded enclosures')
plate=[]
for x,y,a in [(67,146.5,0),(-67,146.5,90),(-67,-146.5,180),(67,-146.5,270)]:
    plate+=arc(x,y,6,a,a+90,8)
zplate('Rolled mounting flange',1.8,5.1,plate,powder,.58)
for x in (-55,55):
    for y in (-129,129):
        cyl('Isolating pad',(x,y,0),(x,y,2),8,rubber,.46)
        cyl('Mounting relief',(x,y,4.7),(x,y,5.13),3.7,groove,.12)
box('STEM lower shell',(0,-80,21.5),(133,122,33),plastic,3.8)
box('STEM gasket',(0,-80,36.8),(132,121.8,3),groove,1.3)
box('STEM fascia',(0,-80,39.3),(133,122,4.8),satin,2.1)
box('Throttle housing',(0,57,27),(133.4,150,44),plastic,4.1)
box('Deck reveal',(0,57,46.6),(132.9,149.5,1.6),black,.75)
box('Throttle deck',(0,57,49),(133.2,149.7,4.6),satin,2.15)
for side in (-1,1):
    for pos,count in [(-127,21),(-5,25)]:
        for i in range(count):
            y=pos+i*5.1
            box('Louvre shadow',(side*(66.47 if pos< -10 else 66.67),y,20),(1.05,1.75,19),groove,.48)
    for y in (-146,142):
        fast((side*55,y,5.14),Z,2.65)
    for y in (-135,-27,-12,125):
        fast((side*60,y,41.72 if y<-14 else 51.31))
printface('STEM',(-26,-141.13,27),8.65)
printface('STANDARD THROTTLE',(6,-141.13,28.8),3.04)
printface('EXTENSION MODULE',(6,-141.13,25.2),3.04)
printface('VKB',(-52,-141.13,27),6.2)
for x in (-40,26): box('Divider',(x,-141.11,27),(.39,.21,8.5),ink,.067)
printface('STECS',(43,-141.13,27),9)
printface('BUS',(0,-141.13,16.3),3.5)
box('I/O surround',(0,-141.35,12.1),(10.7,1.2,4.2),phos,.54)
box('I/O port',(0,-141.99,12.1),(9.5,.4,3.25),groove,.16)
box('Port tongue',(0,-142.22,12.1),(6.56,.21,.65),alloy,.075)
for x in (-57,57):
    fast((x,-141.14,13),-Y,1.81)
for y,t in [(12,'CHANGE'),(57,'1 - CALIBRATION'),(103,'END')]:
    printface(t,(66.74,y,40.5),3.46,True)
for i,t in enumerate(('2 - STOP AUTOCONFIG','3 - DETENT SELECTION')):
    printface(t,(66.74,57,36.8-i*3.6),3.08,True)
for side in (-1,1):
    y=57+side*25
    box('Procedure separator',(66.74,y,37.5),(.17,.57,14.4),ink,.05)
    box('Procedure rule',(66.74,y-side*6.8,30.55),(.19,14.11,.57),ink,.05)
    box('Pointer',(66.74,y+side*2,43.72),(.18,4,.63),ink,.05)
    printface('ON / PROFILE' if side<0 else 'CALIBRATION',(66.74,57+side*45,36.4),3.2,True)
for y in (-131,-23,-10,124):fast((66.72,y,11.3),X,1.58)

collection('STEM switches and silk screen')
for x,w in [(-25,35),(16,44)]:
    box('Engraved border',(x,-89,41.75),(w+1.4,94,1.4),ink,.64)
    box('Recessed panel',(x,-89,42.5),(w,93.1,1.25),oxide,.56)
    for dx in (-1,1):
        for dy in (-1,1): fast((x+dx*(w*.5-3),-89+dy*43.2,43.2),Z,1.18)
for y,caption in [(-113,'MODE'),(-63,'RADIO')]:
    tower(-25,y,43.13,8.05)
    for j in range(13):
        a=radians(-40+j*22)
        x1,y1=-25+12.4*cos(a),y+12.4*sin(a)
        centred('Encoder pip',(x1,y1,43.17),(2.45 if j%3==0 else 1.33,.68,.16),white,.05).rotation_euler.z=a
    legend(caption,(-25,y-16.5,43.19),3.4)
for i in range(6):
    y=-124+i*14.1
    box('Button socket',(51,y,42.6),(19.7,13,2.8),black,.9)
    box('Function key',(51,y,44.34),(16.7,10.8,3.7),plastic,1.3)
    legend('B'+str(6-i),(51,y,46.24),4.56)
    box('Key light',(42.39,y,44),(1,5,1.6),linkmat,.43)
for x in (6,26):
    for i,y in enumerate((-106,-91)):
        box('Sealed button well',(x,y,43.8),(18.6,13.4,2.4),black,.84)
        box('Sealed button',(x,y,45.55),(16.8,11.45,3.7),grey,1.3)
        legend(('A' if x==6 else 'C')+str(2-i),(x,y,47.48),3.88)
    box('Rocker frame',(x,-66,44),(18.7,31.8,3.43),black,1.1)
    for side in (-1,1):
        centred('Rocker paddle',(x,-66+side*7.4,47.3),(15.8,14,6.1),ivory,1.43).rotation_euler.x=side*.19
    box('Rocker bridge',(x,-66,49.06),(9,6.5,2.52),plastic,.68)
    for j in range(4):
        box('Paddle knurl',(x,-68.3+1.53*j,50.34),(7.7,.73,.58),satin,.26)
button((12,-124,43.13),Z,6.6,red)
legend('STOP',(27,-124,43.2),3.65)
for i in range(3):
    box('Recessed thumb switch',(-53,-108+i*17,42),(17,15.2,2.6),groove,1.1)
    box('Thumb paddle',(-53,-108+i*17,44.4),(12.4,12.6,6),ivory if i==2 else satin,1.66)
    if i<2:legend('D'+str(2-i),(-53,-108+i*17,47.48),3.64)
box('Rudder selector',(-53,-74,49.56),(11,6.4,12),ivory,1.35)
p=vec((-53,-45,41.69))
turn('Toggle retaining nut',p,Z,[(0,6),(2,6),(2.33,4.8)],zinc,6,.25,False)
turn('Toggle',p+Z*2,(0,.26,1),[(0,3.3),(3,2.1),(14,2.45),(15,2.24),(15.42,1.5)],steel)
legend('ARM',(-53,-57.7,41.76),3.3)
for x,y,t in [(-55,18,'L'),(55,18,'R')]:
    tower(x,y,51.25,8.5,ivory if x>0 else grey)
    legend('MODE '+t,(x,3,51.4),3.6)
    button((x,43,51.3),Z,6.27,red if x>0 else black)
    for j in range(4):
        box('LED bezel',(x,67+j*11,51.64),(12,4.24,1.28),black,.54)
        box('Diffuser',(x,67+j*11,52.3),(7.7,2.36,.52),ink if j==0 else phos,.19)

collection('Independent throttle sectors')
cy=53
def band(name,x1,x2,rad,t0,t1,material,inside=1,steps=34):
    shape=arc(cy,5,rad,t0,t1,steps)+arc(cy,5,rad-inside,t1,t0,steps)
    return xplate(name,x1,x2,shape,material,.09)
band('Quadrant shroud',-45,45,71,38,142,plastic,23)
for side in (-1,1):
    s=side
    def sector(name,l,r,rad,t0,t1,material,depth=1):
        return band(name,min(s*l,s*r),max(s*l,s*r),rad,t0,t1,material,depth,2 if t1-t0<1 else 34)
    sector('Quadrant return',37.5,44.85,72.1,41,139,satin,2.65)
    sector('Travel channel',19.7,35,71.45,43,137,groove)
    sector('Rotating drum',21.4,33.2,71.91,46,134,black)
    sector('Centre slot',.6,5.2,71.53,42,138,groove)
    for j in range(21):
        a=130-j*4
        sector('Graduation',8.4 if j%5==0 else 11.6,17.5,71.5,a-.36,a+.36,white,.6)
    for j in range(3):
        a=radians(128-j*20)
        legend(str(j*25),(s*10.4,cy+71.47*cos(a),5+71.47*sin(a)),2.84)
        group.objects[-1].rotation_euler.x=a-pi/2
    x=27*s
    box('Lever shank',(x,cy,95),(13.7,26.8,56),black,2.45)
    box('Forward actuator guide',(x,cy-13.59,94),(10.7,2.1,42),shell,.9)
    box('Forward rail',(x,cy-14.74,95),(6,.54,30.43),oxide,.26)
    for z in (83,106):fast((x,cy-15.04,z),-Y,1.45)
    box('Upper hinged socket',(x,cy,112),(16.78,30.1,12),shell,1.81)
    fast((x+s*8.46,cy,110),X*s,2.7)
    for dy in range(-9,10,3):
        box('Lever reinforcing rib',(x+s*6.86,cy+dy,95),(1,1.2,44),plastic,.44)
    box('Link bar',(s*15.25,cy-4,89),(20,13,16),plastic,1.85)
    cyl('Friction spindle',(s*1.72,cy-13,84),(s*15,cy-13,84),3.41,brass,.55)
    fluted('Detent nut',(s*5.25,cy-13,84),(s*10.1,cy-13,84),4.43,oxide,22,.58)
    for dx in (2,12):
        cyl('Spindle washer',(s*dx,cy-13,84),(s*(dx+2),cy-13,84),4.2,steel,.17)
    tower(s*24,119,51.35,6.32,alloy)
    legend('FRICTION',(s*24,106,51.47),3.53)

collection('Split MTG grip and tactile palm inserts')
# The inclined cylindrical crown is continuous across the two grip halves.
def grip(name,a,b,section,m,edge):
    return loft(name,[[(x,cy+y,z+.147*x) for y,z in section] for x in (a,b)],m,edge)
outline=[(-24,117),(-26,132),(-33,143)]+arc(-1,150,33,180,4,43)+[(31,144),(24,133),(21,114),(-12,114)]
for a,b in [(-49,-1.7),(1.7,53)]:
    grip('Ergonomic split shell',a,b,outline,shell,1.65)
    grip('Palm liner',a+2,b-2,arc(-1,150,33.68,70,178,42)+arc(-1,150,32,178,70,42),black,.5)
    grip('Elastomer insert',a+3.1,b-3.1,arc(-1,150,34.44,74,175,40)+arc(-1,150,33.45,175,74,40),pad,.34)
    for j in range(23):
        theta=74.65+j*4.38
        strip=arc(-1,150,34.96,theta,theta+3.82,5)+arc(-1,150,34.18,theta+3.82,theta,5)
        grip('Rounded grip rib',a+3.52,b-3.52,strip,rib,.28)
    grip('Upper screw rail',a+1.85,b-1.85,[(-33,143),(-34,143),(-34.2,151),(-32,151)],plastic,.24)
    for x in (a+6,b-6):
        fast((x,cy-34.24,147+.147*x),-Y,1.63)
    x=(a+b)*.5
    printface('TRG '+('L' if x<0 else 'R'),(x,cy-27.55,131+.147*x),3.18)
    grip('Trigger',-18 if a<0 else 2,-2 if a<0 else 18,[(-31,142),(-42,138),(-43,135.2),(-27,137)],black,.64)
    for j in range(5):
        x0=-10 if a<0 else 10
        centred('Trigger traction',(x0,cy-40+j*1.84,138.9+j*.63+.147*x0),(13,1.03,1.2),satin,.34).rotation_euler.y=-.147
    button((x,cy+31.54,151+.147*x),Y,6.54,grey)
grip('Left finger fence',-53.7,-48.3,arc(-1,150,39,184,-8,40)+[(26,132),(-23,131)],black,1.13)
fluted('Pinky encoder',(-59,cy,148),(-50,cy,148),13.3,grey,32,.74)
button((-58,cy,148),-X,8.24,plastic)
box('Coupling latch',(-34,cy-26,123),(29,6,6.4),black,.92)
printface('GRIP LOCK',(-34,cy-29.1,123),3.22)
v=vec((.37,-1,-.17)).normalized()
p=vec((39,cy-24,128))
turn('Rocker spindle',p,v,[(-3,6.6),(7,6.6),(10,7.3),(15,7.3)],plastic,32,.46)
fluted('Throttle trim',p+v*12,p+v*23,8.6,grey,16,1.58)
cyl('Trim core',p+v*22,p+v*23.4,5.46,phos,.42)
turn('Trim button',p,v,[(22.77,4.7),(23.9,4.7),(24.12,4.2),(24.16,3.6),(23.86,3.12)],grey)
grip('Thumb switch pod',49,56.2,arc(-1,150,34.7,178,6,40)+[(31,145),(15,115),(-13,116),(-35,140)],black,1.43)
grip('Thumb fascia',55,57,arc(-1,150,32.6,170,7,40)+[(29,144),(13,118),(-11,118),(-31,142)],plastic,.63)
for y,z in [(-27,151),(-6,184),(25,151),(-1,131)]:
    fast((57,cy+y,z),X,1.37)
for i,(y,z,t) in enumerate([(-15,161,'RADIO'),(10,171,'OTS'),(12,147,'HAT'),(-10,139,'SW')]):
    p=vec((56.8,cy+y,z))
    turn('Thumb collar',p,X,[(-.5,10.24),(2,10.24),(3,9),(3.2,7.5),(4,7.1)],black)
    turn('Selector bezel',p,X,[(1.27,10.54),(2.09,10.51),(2.89,9.87),(3.05,9.57),(2.86,9.36)],oxide)
    cyl('Gaiter',p+X*3,p+X*8,5.49,rubber,1.24)
    if i==0:
        fluted('Radio wheel',p+X*6,p+X*12,8.6,switch,24,.94)
        for j in range(-4,5):
            l=math.sqrt(8**2-(j*1.72)**2)
            a=p+X*11.87+Z*j*1.72
            cyl('Radio ridges',a-Y*l,a+Y*l,.69,switch,.23,18)
    elif i==1:
        turn('Ministick',p,X,[(6,4.2),(9,7.35),(10.8,8),(12,7.3),(12.5,6.2),(11.72,2)],switch)
        for j in range(4):
            r=6-j*1.36
            h=12.4-j*.12
            turn('Grip ring',p,X,[(h-1,r),(h+.1,r),(h+.34,r-.31),(h-.1,r-.62)],switch)
    elif i==2:
        turn('Castle collar',p,X,[(6,4.5),(8,7.48),(10,7.64),(10.52,6.91)],switch)
        for j in range(4):
            a=tau*j/4
            radial=Y*cos(a)+Z*sin(a)
            side=radial.cross(X)
            shape=[(1.7,-1.23),(5,-4),(7.22,-2.8),(7.22,2.8),(5,4),(1.7,1.23)]
            loft('Castle teeth',[[p+radial*u+side*v+X*k for u,v in shape] for k in (9.5,13.7)],switch,.8)
        cyl('Hat centre',p+X*10,p+X*12,1.75,phos,.28)
    else:
        turn('Selector cap',p,X,[(6,5.75),(8.2,5.83),(9.6,5.56),(10,5.02),(10.05,4.33),(9.62,3.8)],grey)
    printface(t,(57.16,cy+y,z+11.24),2.88,True)
