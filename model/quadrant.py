"""GNX THQ, front quadrant with the interchangeable white, blue and red handles.
Estimated envelope 166 x 108 x 120 mm, from the VKB product photos. Studio illustration.
https://flightsimcontrols.com/product/gnx-thq-throttle-quadrant/
"""
from mathutils import Matrix
yaw=32
elevation=31
ivoryTHQ=mat('Pearl white ABS',(.57,.59,.63),.05,.41,.13)
blueTHQ=mat('Cobalt ABS',(.019,.084,.40),.05,.43,.16)
redTHQ=mat('Crimson ABS',(.43,.012,.007),.05,.41,.15)
shell=mat('Fine textured shell',(.021,.023,.028),.02,.52,.33)
rails=mat('Moulded keys',(.034,.037,.044),.08,.41,.18)
legendgrey=mat("Graphite legends",(.092,.10,.118),0,.46,.05)
mark=mat("Legible cap printing",(.83,.85,.86),0,.6)
rim=mat("Knurled hub",(.070,.073,.082),.32,.37)
# The raised side cheeks surround a sloped fascia and three separate curved gates.
collection('THQ casework')
outline=[(-54,2),(-54,12),(-33,40),(-29,42),(-1,46),(12,48),(33,46),(47,40),(54,2)]
xplate('Cast housing',-77,77,outline,plastic,1.28)
for side in [-1,1]:
    cheek=[(-54,1),(-54,12),(-34,42),(-30,44),(15,50),(33,48),(48,41),(54,1)]
    xplate('End cheek',side*76.6,side*83,cheek,black,1.15)
    xplate('Chamfered side insert',side*82.75,side*83.4,[(-49,4),(-49,12),(-32,40),(14,46),(44,39),(50,4)],satin,.31)
    for j in range(14):
        box('Louvre',(side*83.38,-31+5.25*j,18),(.74,2.7,18),plastic,.34)
        box('Inset',(side*83.78,-31+5.25*j,18),(.24,1.86,16.9),groove,.098)
    box('Mould mark',(side*83.48,2,33),(.43,62,7.6),plastic,.2)
    legend('GLADIATOR NXT',(side*83.77,2,33),5.5)
    group.objects[-1].rotation_euler=vec(side*X).to_track_quat('Z','Y').to_euler()
    group.objects[-1].data.materials[0]=rim
    for i in [-1,1]:
        box('EPDM foot',(side*64,i*39,1.3),(24,17,2.6),rubber,1)
    xplate('Fascia',side*.65,side*76,[(-54.5,2.38),(-54.5,12),(-33,41.5),(-29,43),(-6,46.6),(-6,43),(-52,2.38)],shell,.54)
    box('Register lip',(side*40,-54.23,6),(71,.9,6.6),plastic,.43)
def rotpart(obj,origin,rot):
    obj.matrix_world=Matrix.Translation(coord(origin))@rot.to_4x4()@obj.matrix_world
    return obj
def idtag(s,pt,size,angle):
    legend(s,(0,0,0),size)
    ob=group.objects[-1]
    ob.data.offset=.00016
    ob.data.materials[0]=mark
    rotpart(ob,pt,Matrix.Rotation(radians(angle),3,'X'))
idtag('GNX-THQ',(-58,-54.74,5.9),4.8,90)
box('Power lens',(0,-54.48,6.1),(1.96,.68,4.7),linkmat,.25)
box('Lens centre',(0,-54.85,6.25),(1.29,.21,3.54),alloy,.09)
collection('A controls')
for i,x in enumerate((-52,-20,20,52)):
    r=Matrix.Rotation(radians(8.9),3,'X')
    off=1.8 if i in (1,2) else -1.8
    p=(x,-19+off,44.56+off*.16)
    # One curved escutcheon surrounds each key and the label below.
    contour=[(-11,-11),(11,-11),(11,0)]+arc(0,0,11,5,175,26)+[(-11,0)]
    rotpart(zplate('A key plinth',-2,3.35,contour,black,.7),p,r)
    rotpart(turn('A socket',(0,.8,0),Z,[(2,8.6),(3.7,8.6),(4.15,8.1),(4.16,7.18)],groove,48,.17),p,r)
    rotpart(turn('A cap',(0,.8,3.3),Z,[(0,7),(2.9,7),(3.32,6.8),(3.63,6.15),(3.6,5.79),(3.18,5.32),(2.93,2)],legendgrey if i in (0,3) else plastic,64,.1),p,r)
    ledge=Matrix.Rotation(radians(39),3,'X')
    q=Vector((x,-31.2+off,42.85+off*.46))
    rotpart(box('A ledge',(0,0,-1.7),(21.72,12,6.8),black,.9),q,ledge)
    rotpart(box('Inset label',(0,0,1.58),(18.93,9.65,1.21),rails,.53),q,ledge)
    idtag('A'+str(i+1),q+ledge@Z*2.23,4.7,39)
box('Front cross rail',(0,-6,46.44),(151,1.8,1.78),black,.38)
for x in (-47,0,47):
    turn('Recessed insert',(x,-6,44),Z,[(0,5),(3.76,5),(4.05,4.6),(4.05,3.7),(3.15,3.37)],black)
    socket('M3 hex',(x,-6,47.1),Z,2.63,1.26)
collection('B keys and C rockers')
r=Matrix.Rotation(radians(54.4),3,'X')
for side in (-1,1):
    label='1' if side<0 else '2'
    for b in [True,False]:
        p=Vector((side*(53 if b else 19),-44.18,26.83))
        def fit(obj):
            return rotpart(obj,p,r)
        if b:
            fit(box('B bezel',(0,0,0),(16,15,3.6),black,1.5))
            fit(box('B key',(0,0,1.58),(13.7,12.7,3.8),legendgrey,1.1))
            fit(box('B key pad',(0,0,3.42),(11.83,10.77,.57),rim,.25))
        else:
            fit(box('C surround',(0,0,.2),(19,24,4),black,1.5))
            fit(box('C retainer',(0,0,1.9),(16,20,2.6),plastic,.85))
            fit(xplate('C rocker',-7,7,[(-8,2),(-8,4.62),(-1,4.35),(7,6.1),(7,2)],black,.55))
            fit(box('C centre pad',(0,-1.2,4.8),(11.5,11,1.71),rails,.58))
            for a in [-1,1]:
                fit(cyl('C pivot socket',(a*7.15,9.2,1.4),(a*7.15,9.2,3.45),1.96,groove,.2,24))
                fit(socket('C pivot screw',(a*7.15,9.2,3.38),Z,1.42,.61)).data.materials[0]=phos
        idtag(('B' if b else 'C')+label,p+r@Vector((0,0 if b else -1,3.76 if b else 5.73)),4.67,54.4)
collection('Quadrant and stems')
for i,x in enumerate((-45,0,45)):
    pivot=Vector((x,18,9))
    xplate('Gate drum',x-22,x+22,arc(18,9,40,47,128,40)+[(0,31),(40,30)],black,.36)
    for a,b in [(-21.7,-5.7),(5.7,21.7)]:
        shape=arc(18,9,42,49,126,40)+[(0,33),(40,32)]
        xplate('Gate moulding',x+a,x+b,shape,plastic,.45)
    track=arc(18,9,40.5,49,126,40)+[(0,33),(40,32)]
    for d in (-1,1):
        u=x+d*5.98
        xplate('Gate slot lip',u-.53,u+.53,arc(18,9,42.24,49,126,36)+arc(18,9,41.1,126,49,36),black,.2)
    if i<2:
        xplate('Raised guard',x+21.53,x+23.47,arc(18,9,43.9,49,126,36)+arc(18,9,39.2,126,49,36),rails,.57)
    xplate('Sliding dust cover',x-5.73,x+5.73,track,black,.25)
    r=Matrix.Rotation(radians((8,1,-7)[i]),3,'X')
    def fit(obj): return rotpart(obj,pivot,r)
    length=[101,87,74][i]
    cap=[ivoryTHQ,blueTHQ,redTHQ][i]
    fit(xplate('Shuttle',-5.64,5.64,[(-10,39),(-9.8,45),(-7,49),(7,49),(9.8,44),(10,39)],black,1.2))
    fit(box('Shuttle seal',(0,0,48.88),(8.44,11.3,1.8),rubber,.67))
    fit(box('Column',(0,0,(42+length)/2),(5.8,8.5,length-42),oxide,.53))
    fit(box('Locking insert',(0,-4.18,56.32),(4.3,.33,13.4),black,.15))
    fit(box('Cap pedestal',(0,0,length-12.4),(10.2,12.5,13.02),cap,1.17))
    for d in (-1,1):
        fit(box('Clamp well',(d*5,0,length-14),(1.06,8.22,7.92),groove,.45))
        fit(cyl('Side lock',(d*5.19,0,length-14),(d*5.84,0,length-14),3.12,black,.21))
        fit(socket('Hex key',(d*5.76,0,length-14),X*d,2.08,.97)).data.materials[0]=linkmat
    # Hollow mouldings, with a different tactile pattern on each handle.
    ringcount=192
    def handle(t,radius,teeth=0):
        points=[]
        for j in range(ringcount):
            a=tau*j/ringcount
            rr=radius
            if i==1:
                rr*=((abs(cos(a))**4+abs(sin(a))**4)**(-.25))*(1-.066*teeth*(.5+.5*cos(a*16))**3)
            if i==2 and teeth:rr-=1.5*(.5+.5*cos(a*12))**2
            if i==0:rr+=.8*(abs(t)/13)**2
            points.append((t,rr*cos(a),length+rr*sin(a)))
        return points
    half=11.4 if i==1 else 13
    rings=[(.68,7.15,0),(half-.7,7.57,0),(half-.18,7.63,0),(half,7.96,0),(half,9.7,1),(half-.24,10.36,1),(half-.75,10.59,1),(half-2,10.62,1)]
    sections=[(-x,y,t) for x,y,t in rings]+[(0,10.55,1)]+rings[::-1]
    fit(loft('Interchangeable grip',[handle(*a) for a in sections],cap,smooth=True))
    for d in (-1,1):
        fit(cyl('Cap interior boss',(d*.53,0,length),(d*3.2,0,length),3.3,cap,.28))
