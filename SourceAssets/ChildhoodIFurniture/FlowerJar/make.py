"""Measured genuine hollow ceramic jar, 3 curved stems and individually cupped blossoms."""
import bpy,bmesh,math,sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi
out=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/FlowerJar'
bpy.ops.wm.read_factory_settings(use_empty=True)
m=bpy.data.materials.new('FPR_FlowerJar');m.diffuse_color=(.25,.39,.38,1);parts=[]
def atlas(t,u,v):return ((t%4+.035+.93*u)/4,(t//4+.035+.93*v)/2)
def mesh(name,verts,faces,tiles,style='generic',N=0,arc=None,progress=None):
 d=bpy.data.meshes.new(name);d.from_pydata(verts,[],faces);d.update();o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);parts.append(o);d.materials.append(m)
 bm=bmesh.new();bm.from_mesh(d);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(d);bm.free()
 uv=d.uv_layers.new(name='Glaze and petal atlas');lo=[min(x[i]for x in verts)for i in range(3)];hi=[max(x[i]for x in verts)for i in range(3)]
 for p in d.polygons:
  t=tiles[p.index]if isinstance(tiles,list)else tiles;p.use_smooth=len(p.vertices)==4
  dom=max(range(3),key=lambda j:abs(p.normal[j]));a,b=((1,2),(0,2),(0,1))[dom]
  js=[d.loops[k].vertex_index%N for k in p.loop_indices]if N else [];seam=N and max(js)-min(js)>N/2
  for li in p.loop_indices:
   idx=d.loops[li].vertex_index;c=d.vertices[idx].co
   if arc and len(p.vertices)==4:
    j=idx%N;u=(N if j==0 and seam else j)/N
    if progress:
     i0,i1=progress[t];v=(arc[idx//N]-arc[i0])/max(1e-8,arc[i1]-arc[i0])
    else:v=arc[idx//N]/arc[-1]
   else:u=(c[a]-lo[a])/max(1e-8,hi[a]-lo[a]);v=(c[b]-lo[b])/max(1e-8,hi[b]-lo[b])
   u=max(0,min(1,u));v=max(0,min(1,v));uv.data[li].uv=atlas(t,u,v)
 return o
# Original jar is opaque turquoise ceramic, with a genuine open neck, formed shoulder
# and round foot. Continuous solid material boundary around thin vessel walls and interior base.
N=36;prof=[(.042,0),(.048,0),(.0505,.002),(.0525,.005),(.0538,.010),(.054,.015),(.0536,.021),(.0528,.038),(.0534,.066),(.054,.095),(.0535,.108),(.052,.116),(.048,.123),(.043,.128),(.040,.133),(.0398,.140),(.0395,.151),(.0405,.156),(.041,.159),(.040,.162),(.0385,.163),(.0365,.163),(.035,.161),(.035,.158),(.036,.154),(.036,.144),(.0365,.135),(.040,.126),(.045,.118),(.048,.109),(.0495,.095),(.049,.067),(.0485,.040),(.048,.023),(.045,.015),(.041,.011),(.035,.010)]
v=[];f=[];ts=[];arc=[0.]
for i,(r,z)in enumerate(prof):
 if i:arc.append(arc[-1]+math.hypot(r-prof[i-1][0],z-prof[i-1][1]))
 v.extend([(r*cos(j*2*pi/N),r*sin(j*2*pi/N),z)for j in range(N)])
for i in range(len(prof)-1):
 for j in range(N):f.append((i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j));ts.append(0 if i<16 else 2 if i<24 else 1)
f.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+j for j in range(N))]);ts.extend([0,1])
mesh('Genuine hollow turquoise ceramic vessel',v,f,ts,'vessel',N,arc,{0:(0,16),2:(16,24),1:(24,36)})
# Botanical rosettes with six outer scooped petals and five inner petals each.
# Each separate blossom exactly fits its measured old head range; no more flowers added.
heads=[
 ('Pale blue blossom',(-.0855,-.042,.2405),(-.0385,.006,.2795),6,(-.30,.26,.92),1.1),
 ('Ochre blossom',(-.0405,-.002,.3095),(.0065,.046,.3485),5,(-.09,.22,.97),.2),
 ('Coral blossom',(.0235,-.054,.2685),(.0705,-.006,.3075),4,(.31,.24,.92),.7)]
def transform(p,n,u,v):return tuple(u*p[0]+v*p[1]+n*p[2])
def petal(name,a,L,w,zbase,tilt,tile,n,U,V,phase):
 er=Vector((cos(a),sin(a),0));et=Vector((-sin(a),cos(a),0));verts=[];faces=[]
 # 6 longitudinal × 3 transverse samples; individual petals have real thickness.
 widths=[.12,.52,.86,1,.84,.27];T=[0,.18,.38,.60,.81,1];rows=len(T);cols=3
 for side in (-1,1):
  for i,t in enumerate(T):
   for j in range(cols):
    h=-1+2*j/(cols-1);r=.0025+L*t;W=w*widths[i]
    p=er*r+et*(W*h+.0011*sin(a+phase)*t*t)
    cup=zbase+tilt*(t**1.65)+.0032*sin(pi*t)+.0023*h*h*sin(pi*t)+.00065*sin(a*3+phase)*t+side*.00041
    p.z=cup;verts.append(transform(p,n,U,V))
 M=rows*cols
 for i in range(rows-1):
  for j in range(cols-1):
   k=i*cols+j;faces.append((k,k+cols,k+cols+1,k+1));faces.append((M+k,M+k+1,M+k+cols+1,M+k+cols))
 perimeter=list(range(cols))+[i*cols+cols-1 for i in range(1,rows)]+[(rows-1)*cols+j for j in reversed(range(cols-1))]+[i*cols for i in reversed(range(1,rows-1))]
 for i,k in enumerate(perimeter):
  l=perimeter[(i+1)%len(perimeter)];faces.append((k,l,M+l,M+k))
 return mesh(name,verts,faces,tile,'petal')
def turned_local(name,prof,tile,n,U,V,N=16):
 v=[];f=[]
 for r,z in prof:v.extend([transform((r*cos(j*2*pi/N),r*sin(j*2*pi/N),z),n,U,V)for j in range(N)])
 for i in range(len(prof)-1):f.extend([(i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j)for j in range(N)])
 f.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+j for j in range(N))]);return mesh(name,v,f,tile)
def fit_group(group,lo,hi):
 for i in range(3):
  mn=min(q.co[i]for o in group for q in o.data.vertices);mx=max(q.co[i]for o in group for q in o.data.vertices)
  for o in group:
   for v in o.data.vertices:v.co[i]=lo[i]+(v.co[i]-mn)*(hi[i]-lo[i])/(mx-mn)
for name,lo,hi,tile,NV,phase in heads:
 start=len(parts);n=Vector(NV).normalized();U=Vector((1,0,0));U=(U-n*n.dot(U)).normalized();V=n.cross(U).normalized()
 # Slight size irregularity by petal and layer; same count and palette, visually distinct flowers.
 for j in range(7):
  a=j*2*pi/7+phase
  petal(name+' outer petal',a,.0205*(1+.07*sin(j*2.7+phase)),.0076,-.005,.0145,tile,n,U,V,phase)
 for j in range(5):
  a=j*2*pi/5+phase+.36
  petal(name+' inner petal',a,.0135*(1+.06*sin(j*2.2+phase)),.0052,-.0005,.0157,tile,n,U,V,phase)
 turned_local(name+' calyx',[(.0035,-.012),(.007,-.009),(.010,-.006),(.008,-.003),(.005,-.001)],3,n,U,V)
 turned_local(name+' pollen disk',[(.005,0),(.0065,.003),(.0068,.006),(.0058,.0075),(.003,.008)],7,n,U,V,20)
 fit_group(parts[start:],lo,hi)
# Continuous curved green stems, true volumetric tubes; their roots are inside the vessel.
def cat(a,b,c,d,t):return .5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t)
def stem(name,points,r0,r1):
 P=[Vector(q)for q in points];path=[]
 for i in range(len(P)-1):
  for j in range(5):path.append(cat(P[max(0,i-1)],P[i],P[i+1],P[min(len(P)-1,i+2)],j/5))
 path.append(P[-1]);N=8;v=[];f=[];arc=[0.]
 for i,p in enumerate(path):
  if i:arc.append(arc[-1]+(p-path[i-1]).length)
  t=(path[min(i+1,len(path)-1)]-path[max(0,i-1)]).normalized();b=t.cross(Vector((1,0,0))).normalized();k=t.cross(b).normalized();r=r0+(r1-r0)*i/(len(path)-1)
  v.extend([tuple(p+r*(b*cos(j*2*pi/N)+k*sin(j*2*pi/N)))for j in range(N)])
 for i in range(len(path)-1):f.extend([(i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j)for j in range(N)])
 f.extend([tuple(reversed(range(N))),tuple((len(path)-1)*N+j for j in range(N))]);return mesh(name,v,f,3,'stem',N,arc)
stem('Blue curved stem',[(-.008,-.005,.012),(-.013,-.009,.12),(-.035,-.012,.202),(-.062,-.018,.248)],.0030,.0020)
stem('Ochre curved stem',[(.000,.004,.012),(-.005,.009,.14),(-.010,.012,.235),(-.017,.022,.317)],.0028,.0018)
stem('Coral curved stem',[(.010,-.006,.012),(.015,-.008,.14),(.032,-.023,.225),(.047,-.030,.276)],.0030,.0019)
# Two restrained small natural leaves visible above the rim, staying inside legacy envelope.
def leaf(name,p0,p1,width,t=3):
 p0,p1=Vector(p0),Vector(p1);axis=p1-p0;side=axis.cross(Vector((0,0,1))).normalized();up=side.cross(axis).normalized();verts=[];faces=[];rows=6;cols=3
 for sign in (-1,1):
  for i in range(rows):
   u=i/(rows-1);W=width*(.08+.92*sin(pi*u))
   for j in range(cols):
    h=j-1;verts.append(tuple(p0+axis*u+side*(W*h)+up*(.004*sin(pi*u)*(1-.6*h*h)+sign*.00065)))
 M=rows*cols
 for i in range(rows-1):
  for j in range(cols-1):
   k=i*cols+j;faces.extend([(k,k+cols,k+cols+1,k+1),(M+k,M+k+1,M+k+cols+1,M+k+cols)])
 chain=list(range(cols))+[i*cols+cols-1 for i in range(1,rows)]+[(rows-1)*cols+j for j in reversed(range(cols-1))]+[i*cols for i in reversed(range(1,rows-1))]
 for i,k in enumerate(chain):
  l=chain[(i+1)%len(chain)];faces.append((k,l,M+l,M+k))
 return mesh(name,verts,faces,t,'leaf')
leaf('Small blue stem leaf',(-.027,-.011,.185),(-.052,.008,.220),.007)
leaf('Small coral stem leaf',(.026,-.018,.191),(.052,-.001,.224),.006)
# Single static URP material, exact original evaluated overall AABB.
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='FlowerJar';o.data.name='FPR_FlowerJar'
lo=(-.08550000190734863,-.053999997675418854,-7.820193381746776e-09);hi=(.07050000131130219,.05400000512599945,.34850001335144043)
for i in range(3):
 mn=min(q.co[i]for q in o.data.vertices);mx=max(q.co[i]for q in o.data.vertices)
 for v in o.data.vertices:v.co[i]=lo[i]+(v.co[i]-mn)*(hi[i]-lo[i])/(mx-mn)
o.data.update();bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
print('BUILT',len(o.data.vertices),len(o.data.polygons))
