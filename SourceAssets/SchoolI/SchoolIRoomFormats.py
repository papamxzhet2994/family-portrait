"""Eight physically authored School I room formats; legacy rooms untouched.
Runtime fits the inherited shell. Furniture and its colliders stay metre-sized.
"""
import math,re
import SchoolIAuthor as a
from SchoolILibrary import dimensions
from SchoolIFinishes import painted_arc
from SchoolIValidate import stats
FORMATS={'long-corridor':(20,8.5),'glass-corridor':(20,8.5),'returning-corridor':(10,16),'back-stairs':(10,16),'gym':(20,15.2),'assembly-hall':(20,15.2),'service-closet':(12,10),'supply-trunk':(12,10)}
SIZE=dimensions()

def build(room):
    w,d=FORMATS[room];m=a.StageMesh();mx,mz=w/2,d/2
    corridor='corridor' in room or room=='back-stairs';gym=room=='gym';stage=room=='assembly-hall'
    panel='blue' if gym else 'rustRed' if stage else 'mint' if corridor else 'metal'
    inner='varnish' if gym else 'wood' if stage or not corridor else 'enamel';frame='varnish' if stage else 'metal'
    X=7.79*w/16;Z=5.81*d/12;XE=7.814*w/16;ZE=5.804*d/12
    gx=max(1.95,1.85*w/16);gz=max(1.9,1.85*d/12)
    def band(side,start,end,axis):
        n=end-start;u=(start+end)/2
        def box(mat,y,offset,h,depth,width=n):
            if axis=='x':m.box(mat,u,y,side*(ZE-offset),width,h,depth)
            else:m.box(mat,side*(XE-offset),y,u,depth,h,width)
        box(panel,.61,.025,1.20,.043);box(frame,.065,.052,.11,.050);box(frame,1.24,.055,.09,.047)
        # Preserve the low camera-facing cutaway wall of the legacy School rooms.
        if axis=='x' and side<0:return
        box(frame,1.94,.008,1.28,.028);box(inner,1.99,.034,1.06,.013,n-.18);box(frame,2.54,.050,.10,.043);box(frame,1.36,.051,.09,.043)
    # Conservative opening gaps on every cardinal side; no art in real door lanes.
    for side in (-1,1):
        for start,end in ((-X,-gx),(gx,X)):band(side,start,end,'x')
        for start,end in ((-Z,-gz),(gz,Z)):band(side,start,end,'z')
    def prop(name,x,z,y=0,yaw=0,scale=1,solid=False):
        W,D,H=SIZE[name];c=abs(math.cos(math.radians(yaw)));s=abs(math.sin(math.radians(yaw)))
        assert abs(x)+(c*W+s*D)*scale/2<=mx-.11,(room,name,x)
        assert abs(z)+(s*W+c*D)*scale/2<=mz-.10,(room,name,z)
        assert y+H*scale<=3.08,(room,name,y)
        m.prop(name,x,z,y=y,yaw=yaw,scale=scale,solid=solid)
    def surface(mat,x,z,W,D,h=.029):m.box(mat,x,h,z,W,.012,D)
    def door(x,z,yaw=0):
        angle=math.radians(yaw);c,s=math.cos(angle),math.sin(angle)
        def part(mat,dx,y,dz,W,H,D):m.box(mat,x+c*dx+s*dz,y,z-s*dx+c*dz,W,H,D,yaw)
        part('wood',0,1.06,0,.91,2.12,.075)
        for p in (-.48,.48):part('metal',p,1.10,0,.071,2.20,.13)
        part('metal',0,2.20,0,1.02,.075,.13);part('enamel',0,2.31,-.06,.35,.15,.035);part('chrome',-.32,1.05,-.07,.105,.032,.066)
        m.fixture_solid('Fixed decorative door',x,1.10,z,abs(c)*1.02+abs(s)*.13,2.20,abs(s)*1.02+abs(c)*.13)
    def light(x,z,yaw):prop('wall-tube-light',x,z,2.19,yaw,1.20)
    if corridor:
        surface('lino',0,0,w-.48,d-.48)
        for side in (-1,1):
            if w>d:
                surface('stageWood',0,side*(mz-1),w-.52,1.58,.039);surface('metal',0,side*(mz-1.8),w-.52,.075,.048)
            else:
                surface('stageWood',side*(mx-1),0,1.58,d-.52,.039);surface('metal',side*(mx-1.8),0,.075,d-.52,.048)
    elif gym or stage:surface('gym' if gym else 'stageWood',0,0,w-.48,d-.48)
    else:
        surface('lino',0,0,w-.48,d-.48);surface('stageWood',0,mz-1.18,w-.50,1.87,.039)
    if room=='long-corridor':
        for side in (-1,1):
            for x in (-7.15,-3.18,3.18,7.15):door(x,side*(mz-.36),0 if side>0 else 180)
        prop('gym-balance-bench',-5.22,2.92,0,0,1,True);prop('gym-balance-bench',5.20,-2.92,0,180,1,True)
        prop('tall-cupboard',8.62,3.15,0,-15,1,True);prop('timetable',-8.67,3.93,1.45);prop('day-clock',4.90,3.94,1.82)
        light(-5.1,3.89,0);light(5.1,-3.89,180)
    elif room=='glass-corridor':
        for side in (-1,1):
            for x in (-7.75,-6.61,5.41):prop('glass-cupboard',x,side*(mz-.62),0,0 if side>0 else 180,1,True)
            for x in (-5.1,7.85):prop('portrait',x,side*(mz-.39),1.58,0 if side>0 else 180)
        for x in (-3.75,3):door(x,mz-.36)
        prop('gym-balance-bench',-5,-2.63,0,180,.93,True);prop('empty-class-frame',8.65,3.84,1.7)
        light(-6,3.88,0);light(6,-3.88,180)
    elif room=='returning-corridor':
        for side in (-1,1):
            for z in (-6.2,-3.1,3.1,6.2):door(side*(mx-.36),z,-90*side)
        prop('gym-balance-bench',-3.40,4.55,0,90,1,True);prop('gym-balance-bench',3.43,-4.55,0,-90,1,True)
        prop('extra-hand-clock',3.95,5.13,1.62,-90);prop('day-clock',-4.01,-5.11,1.72,90)
        light(-4.64,4.75,90);light(4.64,-4.75,-90)
    elif room=='back-stairs':
        for side in (-1,1):
            a.architecture(m,'steps',side*3.13,5.79);door(side*(mx-.36),-5.36,-90*side)
        prop('tall-cupboard',-3.87,-3.12,0,90,1,True);prop('gym-balance-bench',3.83,-3.25,0,-90,1,True)
        prop('utility-fusebox',-4.66,3.10,1.35,90);prop('utility-mop-bucket',3.52,4.32);prop('utility-radiator',-4.64,-6.93,0,90)
        light(-4.64,5.02,90);light(4.64,-4.75,-90)
    elif gym:
        for x in (-5.55,5.55):surface('courtPaint',x,0,.075,10.36,.045)
        for z in (-5.18,5.18):surface('courtPaint',0,z,11.1,.075,.045)
        painted_arc(m,'courtPaint',0,0,1.55,.085,0,math.tau,36)
        for side in (-1,1):
            surface('courtPaint',side*3.53,0,3.97,.075,.045)
            prop('gym-wall-bars',side*9.15,5.25,0,-90*side,1);prop('gym-basket-hoop',side*6.79,mz-.72,0,0,1)
            prop('gym-crash-mat',side*6.77,5.58,0,0,1);prop('gym-balance-bench',side*8.01,-4.80,0,90,1,True)
            prop('gym-scoreboard',side*3.95,mz-.35,1.75,0,1)
        prop('gym-vault-horse',-7.5,4.1,0,18,1,True);prop('gym-ball-rack',7.5,4,0,-16,1,True);prop('gym-rope-coil',7.13,-4.77)
        light(-8.25,mz-.35,0);light(8.25,-mz+.35,180)
    elif stage:
        for side in (-1,1):
            x=side*6.58;m.box('stageWood',x,.13,6.19,3.38,.26,1.92);m.box('rustRed',x,.13,5.21,3.38,.26,.055);m.solid('Raised assembly wing',x,.13,6.19,3.38,.26,1.92)
            prop('folded-curtain',x,mz-.38,0,0,1.24);prop('portrait',side*8.72,mz-.34,1.6,0,1.10)
            surface('stageRunner',side*4.98,0,1.65,10.2,.047)
            for x in (side*4.20,side*5.76):surface('stageTrim',x,0,.055,10.2,.056)
            for z in (-5.2,-3.58,3.40):
                for dx in (0,1.14):prop('pupil-chair',side*(7.10+dx),z,0,-90*side,1,True)
            light(side*9.10,mz-.32,0)
        prop('lectern',6.73,4.25,0,-16,1.13,True);prop('CassetteRecorder',-6.62,6.11,.26)
    elif room=='service-closet':
        prop('workshop-timber-rack',-4.61,3.38,0,90,1,True);prop('tall-cupboard',4.74,3.44,0,-90,1,True);prop('tall-cupboard',4.66,-3.32,0,-90,1,True)
        prop('utility-mop-bucket',-4.06,-3.52);prop('utility-fusebox',-5.62,3.43,1.38,90);prop('utility-radiator',5.62,-1.96,0,-90)
        light(-5.61,3.26,90);light(5.61,-3.26,-90)
    elif room=='supply-trunk':
        a.architecture(m,'crate',0,2.47*d/12)
        prop('library-shelf',-4.62,3.27,0,90,1,True);prop('library-shelf',-4.62,-3.29,0,90,1,True);prop('tall-cupboard',4.62,-3.32,0,-90,1,True)
        prop('library-cart',4.60,3.17,0,-90,.93,True);surface('stageWood',0,-2.84,3.4,1.85,.039)
        light(-5.61,3.26,90);light(5.61,-3.26,-90)
    return m

def export(room):
    w,d=FORMATS[room];m=build(room);n,t,_=stats(m,True);assert n<65536 and t<=45000 and len(m.by_material)<=36,(room,n,t)
    ident='school1-'+room+'-format';path='Art/'+ident+'.asset';m.save(path)
    old=a.documents(a.ROOT/'Rooms'/f'school1-{room}.prefab');m.colliders.extend(m.fixture_colliders)
    children=[18002,10004,31001,31004]+[20001+i*3 for i in range(len(m.colliders))]
    if 30002 in old:children.append(30002)
    if a.BOSS_ORIGIN in old:children.append(a.BOSS_ORIGIN)
    prefab=a.HEADER+a.node(ident,10001,10002,children=children)+old[18001]+old[18002]
    prefab+=a.node('School architecture and furniture',10003,10004,10002,components=(10005,10006),layer=9)+a.mesh_renderer(10003,10005,10006,path,m.by_material)
    def scaled_position(s):
        return re.sub(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',lambda q:'m_LocalPosition: '+a.vec((float(q[1])*w/16,float(q[2]),float(q[3])*d/12)),s)
    for k in (31000,31001,31002,31003,31004,31005):prefab+=scaled_position(old[k]) if k in (31001,31004) else old[k]
    for i,(name,pos,size) in enumerate(m.colliders):
        go=20000+i*3;prefab+=a.node(name,go,go+1,10002,components=(go+2,),pos=pos,layer=8)+a.collider(go,go+2,size)
    # Preserve boss origin and special resource anchor documents from actual prefab.
    for k,s in old.items():
        if k in (10001,10002,10003,10004,10005,10006,18001,18002,31000,31001,31002,31003,31004,31005) or 20000<=k<30000:continue
        prefab+=scaled_position(s) if k==30002 else s
    a.write('Rooms/'+ident+'.prefab',prefab,'PrefabImporter');print(room,(w,d),n,t,len(m.colliders),len(m.by_material))
if __name__=='__main__':
    for room in FORMATS:export(room)
