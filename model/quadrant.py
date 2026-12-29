"""GNX THQ, front quadrant with the interchangeable white, blue and red handles.
Estimated envelope 166 x 108 x 120 mm, from the VKB product photos. Studio illustration.
https://flightsimcontrols.com/product/gnx-thq-throttle-quadrant/
"""
from mathutils import Matrix
yaw=28
elevation=28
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
        box('Louvre',(side*83.46,-27+5.25*j,17),(1.4,2.4,17),black,.55)
        box('Inset',(side*84.16,-27+5.25*j,17),(.12,1.66,15),groove,.05)
    for i in [-1,1]:
        box('EPDM foot',(side*64,i*39,1.3),(24,17,2.6),rubber,1)
    xplate('Fascia',side*.65,side*76,[(-54.5,2.38),(-54.5,12),(-33,41.5),(-29,43),(-6,46.6),(-6,43),(-52,2.38)],plastic,.54)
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
collection('A controls')
for i,x in enumerate((-52,-20,20,52)):
    r=Matrix.Rotation(radians(8.9),3,'X')
    p=(x,-19,44.38)
    rotpart(box('A key block',(0,-.7,1),(22,18,4),satin,1.5),p,r)
    rotpart(turn('A socket',(0,1.5,0),Z,[(1,9.3),(3.4,9.3),(4,8.7),(4.1,7.3)],black,48,.23),p,r)
    rotpart(turn('A cap',(0,1.5,4),Z,[(0,7.2),(1.35,7.2),(2.05,6.5),(2.15,5.6),(1.85,4.7),(1.6,2)],legendgrey if i in (0,3) else plastic,48,.15),p,r)
    rotpart(box('A ledge',(0,0,0),(19,10,3.8),satin,.9),(x,-31.3,42),Matrix.Rotation(radians(34),3,'X'))
    idtag('A'+str(i+1),(x,-32.45,43.72),4.3,34)
for x in (-47,0,47):
    cyl('Recessed insert',(x,-6,44),(x,-6,47.51),5.35,black,.3)
    socket('Black M3 hex',(x,-6,47.42),Z,3,1.42)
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
        else:
            fit(box('C surround',(0,0,.2),(19,24,4),black,1.5))
            fit(box('C retainer',(0,0,1.9),(16,20,2.6),plastic,.85))
            fit(xplate('C rocker',-7,7,[(-9,2),(-9,4.2),(-1,3.8),(8,5.1),(8,2)],black,.55))
            for a in [-1,1]:
                fit(box('C contact',(a*7.6,9,2.1),(2.4,2.9,1.8),rim,.45))
        idtag(('B' if b else 'C')+label,p+r@Vector((0,0,3.54 if b else 4.21)),4.36,54.4 if b else 59.6)
collection('Quadrant and stems')
for i,x in enumerate((-45,0,45)):
    pivot=Vector((x,18,9))
    xplate('Gate drum',x-22,x+22,arc(18,9,40,47,128,40)+[(0,31),(40,30)],black,.36)
    for a,b in [(-21.7,-5.7),(5.7,21.7)]:
        shape=arc(18,9,42,49,126,40)+[(0,33),(40,32)]
        xplate('Gate moulding',x+a,x+b,shape,plastic,.45)
    track=arc(18,9,40.5,49,126,40)+[(0,33),(40,32)]
    xplate('Sliding dust cover',x-5.73,x+5.73,track,black,.25)
    r=Matrix.Rotation(radians((8,1,-7)[i]),3,'X')
    def fit(obj): return rotpart(obj,pivot,r)
    length=[101,87,74][i]
    cap=[white,blue,red][i]
    fit(box('Shuttle',(0,0,40.5),(12,12,10),black,1.2))
    fit(box('Tapered column',(0,0,(42+length)/2),(6.1,7.8,length-42),plastic,.48))
    fit(box('Column keyway',(0,-3.91,(43+length)/2),(2.1,.2,length-44),black,.067))
    fit(box('Cap pedestal',(0,0,length-11),(10.2,12.5,14),cap,1.45))
    fit(cyl('Side lock',(4.92,0,length-13.2),(5.76,0,length-13.2),2.65,black,.21))
    # Hollow mouldings, with a different tactile pattern on each handle.
    ringcount=96
    def handle(t,radius,teeth=0):
        points=[]
        for j in range(ringcount):
            a=tau*j/ringcount
            rr=radius
            if i==1 and teeth:
                rr*=((abs(cos(a))**4+abs(sin(a))**4)**(-.25))*(1-.052*(.5+.5*cos(a*16))**3)
            if i==2 and teeth:rr-=1.22*(.5+.5*cos(a*12))**2
            if i==0:rr+=.8*(abs(t)/13)**2
            points.append((t,rr*cos(a),length+rr*sin(a)))
        return points
    sections=[(-4,7,0),(-12,7,0),(-12.6,7.55,0),(-12.6,9.8,1),(-12,10.36,1),(-10,10.5,1),(10,10.5,1),(12,10.36,1),(12.6,9.8,1),(12.6,7.55,0),(12,7,0),(4,7,0)]
    fit(loft('Interchangeable grip',[handle(*a) for a in sections],cap,smooth=True))
