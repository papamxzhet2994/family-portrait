"""FAMILY PORTRAIT / Clockmaker. Coordinates: right, up, forward, in metres.
Execute in Blender with src = the folder containing this file.
Each solid shares a material atlas, with one movable object per mechanical joint.
"""
import bpy,math,random
from math import sin,cos,pi,tau
from mathutils import Vector as V,Quaternion
from pathlib import Path
src=Path(globals().get('src') or Path(__file__).parent).resolve()
out=src.parents[2]/'Assets/_Game/Art/Bosses/PuppetMaster'
exec((src/'finish.py').read_text(encoding='utf-8-sig'))
material=finish(out)
scene=bpy.data.scenes.new("Clockmaker | Marionette theatre")
collection=bpy.data.collections.new('Puppet Master')
scene.collection.children.link(collection)
rng=random.Random(67)
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
def world(p):return V((p[0],-p[2],p[1]))
parts={}
def part(key,position,parent=None):
    global current
    current=key
    parts[key]=[V(position),parent,[],[],[]]
def grid(rows,m,closed=True):
    pivot,_,verts,faces,uv=parts[current]
    start=len(verts)
    n=len(rows[0]); count=n if closed else n-1
    for ring in rows:verts.extend([world(V(p)) for p in ring])
    for j in range(len(rows)-1):
        for i in range(count):
            a=start+n*j+i;b=start+n*j+(i+1)%n
            faces.append((a,b,b+n,a+n))
            for u,v in [(i,j),(i+1,j),(i+1,j+1),(i,j+1)]:
                uv.append(((m%4+.035+.93*u/count)*.25,(m//4+.035+.93*v/(len(rows)-1))*.25))
def tube(path,r,m,n=10):
    pts=[V(p) for p in path];rows=[]
    for i,p in enumerate(pts):
        d=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
        if i==0: u=d.orthogonal().normalized()
        else:u=(u-d*u.dot(d)).normalized()
        w=u.cross(d)
        rad=r[i] if isinstance(r,(tuple,list)) else r
        rows.append([p+rad*(u*sin(tau*k/n)+w*cos(tau*k/n)) for k in range(n)])
    grid(rows,m)
def rod(a,b,r,m,n=12,r2=None):
    a=V(a);b=V(b);s=r if r2 is None else r2
    tube([a,a.lerp(b,.008),a.lerp(b,.06),a.lerp(b,.94),a.lerp(b,.992),b],
        [.0001,.87*r,r,s,s*.87,.0001],m,n)
def band(a,b,lo,hi,r,m=3,n=14):
    rod(V(a).lerp(V(b),lo),V(a).lerp(V(b),hi),r,m,n)
def oval(p,scale,m,n=16,l=10,rot=0):
    p=V(p); q=Quaternion(Z,rot)
    def ring(a):
        return [p+q@V((scale[0]*sin(tau*i/n)*cos(a),scale[1]*sin(a),scale[2]*cos(tau*i/n)*cos(a))) for i in range(n)]
    grid([ring(pi*(j/l-.5)*.9998) for j in range(l+1)],m)
def hoop(p,x,y,r,m,n=28,sides=7):
    tube([V(p)+x*cos(tau*i/n)+y*sin(tau*i/n) for i in range(n+1)],r,m,sides)
def shape(rows,m,n=32,fold=0):
    rings=[]
    for y,w,d,z in rows:
        rr=[]
        for i in range(n):
            a=tau*i/n
            k=1+fold*cos(10*a+.8*y)
            rr.append((w*sin(a)*k,y,z+d*cos(a)*k))
        rings.append(rr)
    grid(rings,m)
def bez(a,b,c,r,m,n=9,steps=9):
    a,b,c=V(a),V(b),V(c)
    tube([a.lerp(b,i/steps).lerp(b.lerp(c,i/steps),i/steps) for i in range(steps+1)],
         [r*(.21+.79*sin(pi*i/steps)**.61) for i in range(steps+1)],m,n)
def rivet(p,r=.024,m=3):
    oval(p,(r,r,r*.59),m,10,6)
    d=V((r*.55,r*.18,0));v=V(p)+Z*r*.56
    tube([v-d,v+d],r*.075,11,5)
part('Belt',(0,1.24,-.06))
shape([(-.18,.06,.09,0),(-.132,.27,.15,0),(-.05,.355,.193,0),(.072,.351,.2,0),(.14,.28,.18,0),(.15,.01,.01,0)],5,32,.045)
rod((0,.018,0),(0,.14,0),.318,9,32,.306)
hoop((0,.066,.307),X*.111,Y*.061,.015,3,18)
rod((-.1,.061,.32),(.022,.061,.32),.011,3,7)
for s in [-1,1]:
    for j in range(3):rivet((s*(.14+.047*j),.063,.284-.034*j),.014)
    # Long split coat tails with hand-turned gold braid.
    rows=[]
    for i in range(13):
        t=1-i/12
        rows.append([V((s*(.23+.14*t)+(j/8-.5)*(.32-.09*t),.1-t*(.76+.18*sin(pi*j/8)),
          -.158-.18*t*t+.044*sin(j*1.6+t))) for j in range(9)])
    grid(rows,4,False)
    grid([list(reversed([p-Z*.015 for p in row])) for row in rows],14,False)
    tube(rows[0],.014,3)
    for k in [0,-1]:tube([row[k] for row in rows],.009,3,7)
part('Chest',(0,.44,.036),'Belt')
shape([(-.39,.24,.14,0),(-.34,.31,.187,0),(-.22,.33,.222,0),(.046,.45,.254,0),
       (.218,.526,.247,0),(.31,.44,.225,0),(.388,.24,.178,0),(.394,.025,.02,0)],4,48,.036)
rod((0,.316,0),(0,.609,0),.152,0,20,.115)
for s in [-1,1]:
    path=[(s*.29,.35,.134),(s*.392,.249,.174),(s*.264,.063,.239),(s*.16,-.19,.233),(s*.036,-.338,.193)]
    tube(path,[.082,.071,.074,.051,.011],5,10)
    tube([V(p)+Z*.057 for p in path],.013,3,7)
    for j in range(5):
        rivet((s*(.242+.031*j),-.198+.088*j,.173+.013*sin(j)),.025)
    for j in range(3):bez((s*.106,.298-j*.062,.239),(s*.257,.22-j*.072,.30),(s*.39,.23-j*.042,.194),.011,3,6)
# Accordion-folded collar, with a second smaller frill.
for k in range(2):
    rows=[]
    for v in [0,.16,.66,.94,1]:
        row=[]
        for i in range(112):
            a=tau*i/112; frill=sin(21*a+k)*v
            r=.139+v*(.366-k*.092)+frill*.027
            row.append(V((r*sin(a),.432+.059*k-.084*v+.057*frill-.026*cos(a),.828*r*cos(a))))
        rows.append(row)
    grid(rows,8);grid([list(reversed([p-Y*.012 for p in row])) for row in rows],8)
    tube(rows[-1]+[rows[-1][0]],.011,3 if k==0 else 13,6)
part('Rosette',(-.36,.31,.216),'Chest')
for i in range(7):
    a=tau*i/7
    oval((.063*sin(a),.063*cos(a),.02),(.036,.073,.035),7,10,6,-a)
rivet((0,0,.065),.053)
part('Clock',(-.014,-.019,.199),'Chest')
rod((0,0,.014),(0,0,.078),.209,11,36)
hoop((0,0,.074),X*.213,Y*.213,.023,3,40)
hoop((0,0,.10),X*.17,Y*.17,.008,10)
for j in range(18):
    a=tau*j/18;d=X*sin(a)+Y*cos(a)
    rod(d*.129+Z*.102,d*.187+Z*.102,.019,3,6)
for i in range(6):
    d=X*sin(i*tau/6)+Y*cos(i*tau/6)
    rod(Z*.1,d*.145+Z*.10,.014,3,8)
hoop(Z*.10,X*.134,Y*.134,.019,3,32)
rod((0,0,.078),(0,0,.14),.061,3,18)
rivet((0,0,.145),.037,7)
part('Mask',(.01,.73,.045),'Chest')
# A swollen porcelain forehead, worn cheeks and a recessed lower face.
shape([(-.268,.065,.09,-.044),(-.222,.221,.214,-.036),(-.129,.32,.302,-.012),
       (-.046,.381,.323,.012),(.073,.398,.333,.016),(.173,.38,.32,.012),
       (.257,.33,.291,-.003),(.337,.259,.213,-.027),(.372,.13,.14,-.044),(.379,.009,.02,-.036)],2,48)
oval((0,.086,-.136),(.414,.337,.329),9,32,18)
oval((0,-.17,.251),(.239,.109,.098),14,28,12)
for s in [-1,1]:
    oval((s*.378,-.012,-.014),(.079,.114,.091),1)
    rod((s*.343,-.006,-.007),(s*.455,-.006,-.007),.078,3,14)
    oval((s*.16,.046,.319),(.129,.121,.043),9,24,14,s*.22)
    oval((s*.16,.042,.335),(.115,.108,.042),6,24,14)
    hoop((s*.16,.041,.356),X*.107,Y*.097,.012,11,24)
    oval((s*.149,.036,.375),(.079,.077,.039),6,20,12)
    oval((s*.141,.036,.409),(.023,.026,.008),15,12,8)
    oval((s*.139-.006,.048,.416),(.009,.011,.006),13,10,6)
    bez((s*.042,.19,.319),(s*.143,.244,.348),(s*.302,.104,.235),.029,9,10,15)
    bez((s*.065,.139,.344),(s*.164,.196,.358),(s*.273,.104,.285),.014,1)
    bez((s*.061,-.008,.353),(s*.193,-.127,.329),(s*.274,.006,.267),.015,1)
    oval((s*.244,-.073,.228),(.108,.102,.069),2,18,10)
    pivot=V((s*.26,-.079,.282))
    if s==1:
        part('Cheek',(.167,.025,.284),'Mask')
        pivot-=V((.167,.025,.284))
    oval(pivot,(.069,.064,.021),7,20,10)
    for k in range(3):rivet(pivot+V(((k-1)*.025,.008*sin(k*3),.019)),.006,9)
    current='Mask'
    # Layered carved waves of dark hair curl over the ear.
    for j in range(5):
        d=j*.087
        start=V((s*(.154+.038*j),.293-.027*j,.107-d))
        mid=V((s*(.446+.018*sin(j)),.328-.034*j,.172-d))
        end=V((s*(.376+.048*sin(j)),.064-.056*j,.111-d))
        bez(start,mid,end,.091,9,12,11)
        bez(start+Z*.044,mid+Z*.11,end+Z*.019,.009,1,6)
        hoop(end+Y*.018,X*.053,Y*.047,.018,9,14,6)
    # Bronze jaw pivot and a black seam.
    tube([(s*.297,-.072,.246),(s*.24,-.154,.267),(s*.207,-.203,.251)],.011,11)
    rivet((s*.293,-.115,.254),.031)
# Projecting carved nose.
tube([(0,.136,.325),(0,.055,.35),(.008,-.021,.39),(.002,-.071,.454),
      (0,-.104,.458),(0,-.12,.416)], [.029,.046,.056,.076,.054,.009],2,22)
for s in [-1,1]:oval((s*.041,-.098,.478),(.015,.008,.009),11,10,6)
bez((-.236,-.108,.283),(0,-.183,.439),(.236,-.111,.29),.021,7,9,18)
for j in range(-4,5):
    u=j/4
    oval((.044*j,-.163+.032*u*u,.343-.055*u*u),(.022,.032+.006*sin(j*8),.021),13,9,6,.12*u)
# A fracture runs down from the crown and forks at the eyebrow.
tube([(-.10,.344,.16),(-.095,.291,.233),(-.054,.256,.29),(-.07,.229,.307),
    (-.032,.199,.328),(-.064,.139,.343),(-.049,.087,.355)],.0052,11,5)
tube([(-.07,.229,.307),(-.14,.20,.303),(-.168,.171,.301)],.004,11,5)
hoop((-.052,.389,-.046),X*.067,Y*.082,.025,3)
rod((-.052,.298,-.046),(-.052,.381,-.046),.049,3)
part('Jaw',(.022,-.19,.247),'Mask')
oval((-.021,-.047,.015),(.214,.082,.107),2,26,10)
bez((-.217,.02,.025),(-.024,-.1,.175),(.189,.02,.025),.018,7,9,18)
for i in range(-3,4):oval((-.022+i*.045,-.009+.016*(i/3)**2,.102-.035*(i/3)**2),(.021,.021,.015),2,10,6)
# Suspended cruciform controller, staggered hooks on the split beam.
part('Yoke',(0,3.14,-.095))
rod((0,0,-.51),(0,0,.49),.066,0,10)
rod((-.24,0,0),(.24,0,0),.089,1,10)
rod((0,-.084,0),(0,.096,0),.116,3,16)
hoop((0,.198,0),X*.114,Y*.131,.028,3)
for s in [-1,1]:
    k='L' if s<0 else 'R'
    part('Wing'+k,(s*.19,0,0),'Yoke')
    end=V((s*1.03,0,0))
    rod((0,0,0),end,.078,0,10,.06)
    rod((0,.052,.044),end+Y*.051+Z*.029,.015,1,7)
    for i in [.02,.22,.46,.88,.97]:
        band((0,0,0),end,i,i+.052,.09,3)
        hoop(end*(i+.022)-Y*.095,X*.039,Y*.048,.011,3,12,5)
    oval(end,(.091,.089,.092),3,14,8)
    # The shoulders carry gathered silk, the lower arms are turned like lathe spindles.
    part('Arm'+k,(s*.579,.263,.002),'Chest')
    elbow=V((s*.094,-.613,-.037));wrist=V((s*.019,-.656,.094))
    for j in range(9):
        a=j*tau/9
        oval((.13*sin(a),-.036,.125*cos(a)),(.079,.207,.083),4 if j%3 else 5,12,8,s*.14)
    oval((0,.026,0),(.164,.176,.151),4)
    for y,r in [(.101,.151),(-.16,.144),(-.195,.132)]:
        hoop((0,y,0),X*r,Z*r,.015,3,18)
    rod((0,-.17,0),elbow,.103,1,16,.061)
    for a in [.36,.42,.71,.78,.85]:band((0,0,0),elbow,a,a+.045,.113 if a<.5 else .084,3)
    part('Elbow'+k,elbow,'Arm'+k)
    oval((0,0,0),(.11,.11,.11),11)
    rivet((0,0,.093),.058)
    tube([wrist*t for t in (0,.16,.25,.44,.76,.87,.94,1)],
         [.053,.076,.114,.091,.065,.106,.096,.072],0,18)
    for a,r in [(.13,.089),(.27,.118),(.55,.093),(.83,.109),(.9,.118)]:band((0,0,0),wrist,a,a+.043,r,3)
    for j in [-1,1]:rod((j*.049,-.085,.06),(j*.063,-.515,.14),.012,10,7)
    part('Palm'+k,wrist,'Elbow'+k)
    oval((0,-.098,.027),(.151 if s<0 else .19,.148,.109),1 if s<0 else 11)
    oval((0,-.093,.096),(.124,.109,.056),2,16,8)
    rivet((0,-.101,.154),.044)
    bez((-s*.093,-.055,.052),(-s*.266,-.12,.185),(-s*.154,-.231,.241),.042,2)
    for i in range(4 if s<0 else 3):
        spread=(i-1)*(.018 if s<0 else .053)
        reach=.31+i*.019 if s<0 else .47+(.091 if i==1 else .041)
        a=V((-.097+i*.062 if s<0 else -.139+i*.119,-.166,.047))
        b=V((a.x+spread,-reach+.13,.069+i%2*.041))
        c=V((b.x+s*.018,-reach,.15+i%2*.034))
        tip=V((b.x-s*.025,-reach+.05,.212 if s<0 else .34))
        if s>0:
            part('Knuckle'+str(i),a,'PalmR')
            oval((0,0,0),(.054,.055,.054),3,12,7)
            rod((0,0,0),b-a,.046,1,10,.037)
            part('Hook'+str(i),b-a,'Knuckle'+str(i))
            oval((0,0,0),(.051,.051,.05),3,12,6)
            tube([V((0,0,0)),(c-b)*.69,c-b,(c+tip)*.5-b,tip-b,tip-b+Y*.065],
                [.042,.051,.046,.032,.016,.001],10,10)
        else:
            oval(b,(.033,.036,.033),3,10,6)
            tube([a,b,c,tip],[.032,.032,.024,.004],2,9)
    part('Hip'+k,(s*.269,-.037,-.002),'Belt')
    knee=V((s*.084,-.535,.031));shoe=V((s*.022,-.554,.011))
    rod((0,0,0),knee,.111,0,14,.075)
    oval((s*.023,-.134,0),(.172,.225,.164),5)
    for j in range(9):
        a=tau*j/9
        bez((0,0,0),(.29*sin(a),-.17,.276*cos(a)),(s*.061,-.35,0),.027,4,7)
    band((0,0,0),knee,.53,.62,.126,3)
    part('Knee'+k,knee,'Hip'+k)
    oval((0,0,0),(.12,.115,.122),1)
    rivet((0,0,.109),.052)
    rod((0,0,0),shoe,.087,2,14,.059)
    for j in range(5):band((0,0,0),shoe,.19+j*.13,.243+j*.13,.089-j*.004,4,14)
    part('Boot'+k,shoe,'Knee'+k)
    oval((0,0,.058),(.136,.117,.208),9)
    oval((0,-.027,.239),(.151,.079,.186),6)
    oval((0,-.083,.13),(.152,.031,.294),11)
    for j in range(3):rod((-.083,.087-j*.023,.075+j*.047),(.083,.087-j*.023,.075+j*.047),.012,1,7)
    hoop((0,.078,.164),X*.071,Z*.055,.013,3,16)
objects={}
triangles=0
for name,(pivot,parent,verts,faces,uv) in parts.items():
    data=bpy.data.meshes.new('FP_Parts_'+name)
    data.from_pydata(verts,[],faces)
    data.uv_layers.new(name='Atlas').data.foreach_set('uv',[x for vec in uv for x in vec])
    data.polygons.foreach_set('use_smooth',[True]*len(faces))
    data.materials.append(material)
    data.update()
    o=bpy.data.objects.new('FP_CM_'+name,data)
    collection.objects.link(o)
    if parent:o.parent=objects[parent]
    o.location=world(pivot)
    triangles+=len(faces)*2
    objects[name]=o
# Keep the stage outside the exported collection.
stage=bpy.data.collections.new('Portrait lights')
scene.collection.children.link(stage)
def place(data,pos,focus):
    o=bpy.data.objects.new(data.name,data)
    stage.objects.link(o)
    o.location=pos;o.rotation_euler=(V(focus)-o.location).to_track_quat('-Z','Y').to_euler()
    return o
def light(pos,rgb,power,size,aim=(0,0,1.8)):
    l=bpy.data.lights.new('Softbox','AREA')
    l.energy=power;l.color=rgb;l.shape='DISK';l.size=size
    return place(l,pos,aim)
light((-2.7,-3.3,4.9),(1,.76,.53),350,2.7)
light((1.5,1.7,3.8),(.44,.8,1),480,2.4)
light((3,-3,1.3),(.64,.74,1),71,2.9)
light((-.5,.4,5.3),(1,.63,.36),94,1.7)
cam=bpy.data.cameras.new('Portrait')
cam.type='ORTHO';cam.ortho_scale=4.14
scene.camera=place(cam,(2.51,-8.7,3.57),(0,0,1.72))
scene.world=bpy.data.worlds.new('Theatre')
scene.world.color=(.023,.035,.041)
scene.render.engine='CYCLES'
scene.cycles.samples=10
scene.cycles.use_denoising=True
scene.render.resolution_x=960;scene.render.resolution_y=1120;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.render.filepath=str(src/'Portrait.png')
scene.view_layers[0].update()
bpy.data.libraries.write(str(src/'Clockmaker.blend'),{scene},fake_user=True,compress=True)
result={'scene':scene.name,'parts':len(objects),'tris':triangles,'material':material.name}
