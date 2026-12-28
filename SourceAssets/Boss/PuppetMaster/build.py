"""FAMILY PORTRAIT. Clockmaker sculpt v2. Run with Blender 5.2 in background.
Coordinates of all controls are in the game's local right, up, forward basis.
The yoke and hip piece are independent roots. Do not apply transforms to joints.
"""
import bpy,math,random,sys,tempfile
from math import sin,cos,pi,tau,exp,sqrt
from mathutils import Vector as V,Quaternion
from pathlib import Path
src=Path(globals().get('src') or Path(__file__).parent).resolve()
cache=Path(tempfile.gettempdir())/'FP_Marionette_Sculpt_v2'
cache.mkdir(exist_ok=True)
dst=src.parents[2]/'Assets/_Game/Art/Bosses/PuppetMaster'
publish='--deliver' in sys.argv and bpy.app.background
def include(script):
    exec(compile((src/script).read_text(encoding='utf-8-sig'),str(src/script),'exec'),globals())
if bpy.app.background:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
include('finish.py')
material=finish(cache)
scene=bpy.context.scene if bpy.app.background else bpy.data.scenes.new('Clockmaker II')
scene.name='Clockmaker II | The last encore'
collection=bpy.data.collections.new('The Marionette | 28 joints')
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
def tube(path,r,m,n=8):
    # Features thinner than a stitch need only a few radial samples.
    radius=max(r) if isinstance(r,(tuple,list)) else r
    n=min(n,3 if radius<.0055 else 4 if radius<.011 else 6 if radius<.028 else 24)
    pts=[V(p) for p in path];rows=[]
    for i,p in enumerate(pts):
        d=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
        if i==0: u=d.orthogonal().normalized()
        else:u=(u-d*u.dot(d)).normalized()
        w=u.cross(d)
        rad=r[i] if isinstance(r,(tuple,list)) else r
        rows.append([p+rad*(u*sin(tau*k/n)+w*cos(tau*k/n)) for k in range(n)])
    grid(rows,m)
def rod(a,b,r,m,n=10,r2=None):
    a=V(a);b=V(b);s=r if r2 is None else r2
    tube([a,a.lerp(b,.008),a.lerp(b,.06),a.lerp(b,.94),a.lerp(b,.992),b],
        [.0001,.87*r,r,s,s*.87,.0001],m,n)
def band(a,b,lo,hi,r,m=3,n=12):
    rod(V(a).lerp(V(b),lo),V(a).lerp(V(b),hi),r,m,n)
def oval(p,scale,m,n=14,l=8,rot=0):
    if max(scale)<.04:
        n,l=min(n,8),min(l,5)
    p=V(p); q=Quaternion(Z,rot)
    def ring(a):
        return [p+q@V((scale[0]*sin(tau*i/n)*cos(a),scale[1]*sin(a),scale[2]*cos(tau*i/n)*cos(a))) for i in range(n)]
    grid([ring(pi*(j/l-.5)*.9998) for j in range(l+1)],m)
def hoop(p,x,y,r,m,n=24,sides=6):
    if max(x.length,y.length)<.04:n=min(n,8)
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
         [r*(.21+.79*max(0,sin(pi*i/steps))**.61) for i in range(steps+1)],m,n)
def rivet(p,r=.024,m=3):
    oval(p,(r,r,r*.59),m,10,6)
    d=V((r*.55,r*.18,0));v=V(p)+Z*r*.56
    tube([v-d,v+d],r*.075,11,5)

def path4(a,b,c,d,steps=10):
    a,b,c,d=map(V,(a,b,c,d))
    return [(1-t)**3*a+3*(1-t)**2*t*b+3*(1-t)*t*t*c+t**3*d for t in (j/steps for j in range(steps+1))]
def sculpt(a,b,c,d,r,m,n=9,steps=12,ends=.12):
    path=path4(a,b,c,d,steps)
    tube(path,[r*(ends+(1-ends)*max(0,sin(pi*j/steps))**.61) for j in range(steps+1)],m,n)
    return path
def lathe(a,b,profile,m,n=14):
    tube([V(a).lerp(V(b),t) for t,r in profile],[r for t,r in profile],m,n)
def pad(p,rx,ry,rz,m,n=16):
    oval(p,(rx,ry,rz),m,n,8)
def contour(p,x,y,z,levels,m,n=16,power=.72):
    def corner(f):return math.copysign(abs(f)**power,f)
    grid([[V(p)+x*(w*corner(sin(tau*i/n)))+y*h+z*(d*corner(cos(tau*i/n))+o)
           for i in range(n)] for h,w,d,o in levels],m)
def banded(p,x,y,z,m):
    contour(p,x,y,z,[(-.95,.01,.01,0),(-.74,.81,.76,0),(-.19,1,1,0),
                     (.66,.91,.93,0),(.97,.54,.63,0),(1,.01,.01,0)],m,10,.5)
include('tailor.py')
include('head.py')
include('mechanism.py')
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

scene.view_layers[0].update()
result=dict(scene=scene.name,parts=len(parts),triangles=triangles)
print('SCULPT',result,flush=True)
if bpy.app.background:
    include('export.py')
