"""Authored School I notched interiors for shared v3 room-shape shell clipping.
Base rectangular prefabs and v2 formats remain unchanged. All coordinates in
metres, every reusable model retains its original unscaled geometry.
"""
import math,re
import SchoolIAuthor as a
from SchoolILibrary import dimensions
from SchoolIValidate import stats
NW=(-8,2.75,-4,6);NE=(4,2.75,8,6);SW=(-8,-6,-4,-2.75);SE=(4,-6,8,-2.75)
CUTOUTS={'classroom':(NW,), 'workshop':(NW,NE), 'reading-room':(NW,SE)}
SIZE=dimensions();XS=(-8,-4,4,8);ZS=(-6,-2.75,2.75,6)

def occupied(room,x,z):
    return -8<=x<=8 and -6<=z<=6 and not any(l<x<r and b<z<t for l,b,r,t in CUTOUTS[room])

def overlaps(room,x,z,w,d,pad=0):
    return any(x+w/2+pad>l and x-w/2-pad<r and z+d/2+pad>b and z-d/2-pad<t for l,b,r,t in CUTOUTS[room])

def shape_field(room):
    ident='school1-'+room+'-shape'
    return '\n  shapeEnvironment: '+a.fref(10001,a.guid('Rooms/'+ident+'.prefab'))+'\n  shapeCutouts:\n'+''.join('  - '+a.vec(c)+'\n' for c in CUTOUTS[room]).rstrip('\n')

def build(room):
    mesh=a.StageMesh();cells={(i,j) for i in range(3) for j in range(3) if occupied(room,(XS[i]+XS[i+1])/2,(ZS[j]+ZS[j+1])/2)}
    # Full edge-to-edge surface over occupied cells ONLY. UVs align across the
    # seams of parquet/linoleum. Existing physical shell is clipped at runtime.
    material='stageWood' if room!='workshop' else 'lino';panel='mint' if room=='classroom' else 'metal' if room=='workshop' else 'varnish'
    upper='enamel' if room=='classroom' else 'wood';trim='metal' if room=='workshop' else 'varnish'
    for i,j in sorted(cells):
        x0,x1=XS[i:i+2];z0,z1=ZS[j:j+2]
        start=len(mesh.by_material.get(material,[]));mesh.box(material,(x0+x1)/2,.023,(z0+z1)/2,x1-x0,.014,z1-z0)
        for f in mesh.by_material[material][start:]:
            if f[0][4]>.9:
                for k,v in enumerate(f):f[k]=(*v[:6],(v[0]+8)/16,(v[2]+6)/12)
    # The runtime clones actual solid return-wall modules. This thin interior
    # finishing layer follows each exposed side and leaves all four real doors.
    # North/west full height; south/east camera-facing cutaway only .43m.
    def band(axis,bound,start,end,n):
        intervals=[(start,end)]
        if abs(bound)==(8 if axis=='z' else 6) and start<1.20 and end> -1.20:
            intervals=[(start,min(end,-1.20)),(max(start,1.20),end)]
        full=(axis=='x' and n<0) or (axis=='z' and n>0)
        for A,B in intervals:
            if B-A<.05:continue
            length=B-A-.025;u=(A+B)/2
            def strip(mat,y,height,inset,thick,width=length):
                c=bound+n*inset
                if axis=='x':mesh.box(mat,u,y,c,width,height,thick)
                else:mesh.box(mat,c,y,u,thick,height,width)
            if full:
                strip(panel,.61,1.20,.04,.045);strip(trim,.065,.11,.07,.045)
                strip(trim,1.24,.09,.07,.04);strip(trim,1.94,1.28,.026,.032)
                strip(upper,1.99,1.06,.049,.015,max(.02,length-.13));strip(trim,2.54,.1,.058,.035)
            else:
                strip(panel,.205,.405,.04,.04);strip(trim,.425,.045,.065,.035)
    for i,j in sorted(cells):
        if (i-1,j) not in cells:band('z',XS[i],ZS[j],ZS[j+1],+1)
        if (i+1,j) not in cells:band('z',XS[i+1],ZS[j],ZS[j+1],-1)
        if (i,j-1) not in cells:band('x',ZS[j],XS[i],XS[i+1],+1)
        if (i,j+1) not in cells:band('x',ZS[j+1],XS[i],XS[i+1],-1)
    def put(name,x,z,y=0,yaw=0,scale=1,solid=False):
        w,d,h=SIZE[name];c=abs(math.cos(math.radians(yaw)));s=abs(math.sin(math.radians(yaw)));W=(c*w+s*d)*scale;D=(s*w+c*d)*scale
        assert abs(x)+W/2<7.99 and abs(z)+D/2<5.99 and y+h*scale<=3.08,(room,name,x,z)
        assert not overlaps(room,x,z,W,D,.045),(room,name,x,z)
        mesh.prop(name,x,z,y=y,yaw=yaw,scale=scale,solid=solid)
    if room=='classroom':
        # The lost north-west section becomes an intimate teacher alcove on
        # its return wall. Desks remain in two surviving classroom wings.
        put('green-board',-6.0,2.53,1.13,0,1.0);put('teacher-desk',-6.0,1.80,0,-8,1,True)
        put('CassetteRecorder',-5.86,1.80,.80,-8,.86)
        put('day-clock',3.42,5.57,1.69);put('portrait',5.16,5.58,1.44)
        for x,z in [(-5.65,-3.95),(-5.65,-2.10),(5.45,-3.85),(5.45,-2.10),(5.33,3.54),(5.33,4.87)]:
            put('double-desk',x,z,0,180,1,True)
            put('pupil-chair',x,z-.70,0,180,.87,True)
        put('stacked-books',-5.47,-3.86,.77,180,.72)
        put('notebook',5.25,3.55,.77,180,.93);put('pencil-case',5.32,-3.8,.77,180,1)
        put('glass-cupboard',3.02,5.38,0,0,.98,True)
        put('tall-cupboard',-3.18,-5.30,0,180,1.05,True)
        put('wall-tube-light',-6.03,2.56,2.26,0,1.13)
        put('wall-tube-light',5.94,5.65,2.25,0,1.15)
    elif room=='workshop':
        # T: two facing workstations in the northern arm, timber and service
        # storage on the lower wings. All saw/plane fixtures are original props.
        for side in (-1,1):
            x=side*2.85;z=4.23;yaw=-90*side
            put('workshop-vice-bench',x,z,0,yaw,1,True)
            put('workshop-toolboard',side*3.79,4.35,1.32,yaw,1)
            put('workshop-plane' if side<0 else 'workshop-hand-drill',x,z+.14,.862,yaw,.94)
        put('workshop-vice-bench',-5.25,-2.70,0,14,1,True)
        put('workshop-vice-bench',5.82,-3.69,0,169,1,True)
        put('workshop-plane',-5.25,-2.70,.862,14,.91);put('workshop-hand-drill',5.79,-3.73,.862,169,.91)
        put('workshop-timber-rack',-6.36,-4.78,0,90,1,True)
        put('tall-cupboard',3.20,-5.32,0,180,1.02,True)
        put('utility-fusebox',-7.64,-3.33,1.38,90)
        put('utility-mop-bucket',6.59,1.65)
        put('utility-radiator',7.55,-4.24,0,-90)
        put('wall-tube-light',-3.78,4.55,2.44,90,1.05);put('wall-tube-light',3.78,4.55,2.44,-90,1.05)
    elif room=='reading-room':
        # Z: opposite reading wings linked by the open central library aisle.
        put('library-shelf',-6.27,-3.72,0,90,1,True)
        put('library-shelf',6.27,3.72,0,-90,1,True)
        put('library-shelf',-6.12,2.42,0,0,1,True)
        put('library-shelf',6.12,-2.42,0,180,1,True)
        put('double-desk',-4.68,-3.81,0,-21,1,True)
        put('double-desk',4.83,4.18,0,180,1,True)
        put('stacked-books',-4.64,-3.74,.77,-21,.95);put('stacked-books',4.67,4.21,.77,180,.86)
        put('pupil-chair',4.36,3.11,0,157,1,True)
        put('library-cart',-6.79,-5.0,0,90,1,True)
        put('glass-cupboard',5.80,5.40,0,0,1,True)
        put('portrait',-6.23,2.54,1.93,0);put('wall-tube-light',-6.03,2.56,2.44,0,1.03)
        put('wall-tube-light',5.94,5.65,2.34,0,1.08)
    return mesh

def export(room):
    m=build(room);n,t,_=stats(m,True);assert n<65536 and t<=45000 and len(m.by_material)<=36,(room,n,t)
    ident='school1-'+room+'-shape';path='Art/'+ident+'.asset';m.save(path)
    old=a.documents(a.ROOT/'Rooms'/f'school1-{room}.prefab');m.colliders.extend(m.fixture_colliders)
    children=[18002,10004,31001,31004]+[20001+i*3 for i in range(len(m.colliders))]
    # Preserve the inherited School shell: reusable RoomShapeShell.Apply
    # clips shell tile meshes/colliders and returns, maintaining RoomOpening.
    prefab=a.HEADER+a.node(ident,10001,10002,children=children)+old[18001]+old[18002]
    prefab+=a.node('School architecture and furniture',10003,10004,10002,components=(10005,10006),layer=9)+a.mesh_renderer(10003,10005,10006,path,m.by_material)
    for k in (31000,31001,31002,31003,31004,31005):
        s=old[k]
        if k in (31001,31004):
            q=re.search(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',s);x,y,z=map(float,q.groups())
            if overlaps(room,x,z,.30,.30):s=s.replace(q[0],'m_LocalPosition: '+a.vec((math.copysign(3.2,x),y,z)))
        prefab+=s
    for i,(name,pos,size) in enumerate(m.colliders):
        go=20000+i*3;prefab+=a.node(name,go,go+1,10002,components=(go+2,),pos=pos,layer=8)+a.collider(go,go+2,size)
    a.write('Rooms/'+ident+'.prefab',prefab,'PrefabImporter');print(room,CUTOUTS[room],n,t,len(m.colliders),len(m.by_material))

def register(room):
    p=a.ROOT/'Layout'/f'school1-{room}.asset';s=p.read_text()
    if '  shapeEnvironment:' not in s:
        s=re.sub(r'(?m)^  environment: .+$',lambda q:q[0]+shape_field(room),s);p.write_text(s)
if __name__=='__main__':
    for room in CUTOUTS:export(room);register(room)
