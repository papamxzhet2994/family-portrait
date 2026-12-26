"""Measured open cardboard jacket with real protruding vinyl and subtle creased corners."""
import bpy,bmesh,math,sys
from pathlib import Path
from math import sin,cos,pi
out=Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/RecordSleeve'
bpy.ops.wm.read_factory_settings(use_empty=True)
m=bpy.data.materials.new('FPR_RecordSleeve');m.diffuse_color=(.4,.42,.38,1);parts=[]
# Atlas top left art, top right back, lower left vinyl groove, lower right paper edge.
def uvmap(t,u,v):
 loc={0:(0,.5),1:(.5,.5),2:(0,0),3:(.5,0)}[t];return (loc[0]+.006+.488*u,loc[1]+.006+.488*v)
def mesh(name,verts,faces,tiles,style='paper',xy=False):
 d=bpy.data.meshes.new(name);d.from_pydata(verts,[],faces);d.update();o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);parts.append(o);d.materials.append(m)
 bm=bmesh.new();bm.from_mesh(d);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(d);bm.free()
 uv=d.uv_layers.new(name='Sleeve atlas');lo=[min(x[i]for x in verts)for i in range(3)];hi=[max(x[i]for x in verts)for i in range(3)]
 for p in d.polygons:
  t=tiles[p.index]if isinstance(tiles,list)else tiles
  p.use_smooth=style=='vinyl' and len(p.vertices)==4 and abs(p.normal.z)<.92
  dom=max(range(3),key=lambda j:abs(p.normal[j]));a,b=((1,2),(0,2),(0,1))[dom]
  # Original cover UV decreases in both world X and Y (old artwork orientation).
  for li in p.loop_indices:
   co=d.vertices[d.loops[li].vertex_index].co;u=(co[a]-lo[a])/max(1e-8,hi[a]-lo[a]);v=(co[b]-lo[b])/max(1e-8,hi[b]-lo[b])
   if t==0:u=1-u;v=1-v
   u=max(0,min(1,u));v=max(0,min(1,v));uv.data[li].uv=uvmap(t,u,v)
 return o
def clipped(x,y):
 # Slightly chamfered original corner footprint, exact max at side centers.
 extra=max(0,abs(x)+abs(y)-.3132)/2
 return (x-math.copysign(extra,x),y-math.copysign(extra,y))
def topz(x,y):
 # Broad surface stays at original .0195 m; only corner folds and the opening lip bend down.
 r=.1575;z=.0195
 edge=math.exp(-((x+r)/.025)**2);z-=.0023*edge*(.45+.55*math.exp(-((y-.01)/.10)**2))
 z-=.0014*math.exp(-((x-.150)**2+(y-.150)**2)/.00018)
 z-=.0010*math.exp(-((x-.154)**2+(y+.151)**2)/.00014)
 # localized paper fold line near worn lower-left corner, gentle not chunky.
 z-=.00065*math.exp(-(((x+.112)+(y+.130))/.008)**2)*math.exp(-((x+.131)**2+(y+.124)**2)/.0025)
 return z
def slab(name,top,thickness):
 n=21;r=.1575;v=[];f=[];ts=[]
 for upper in (False,True):
  for j in range(n):
   for i in range(n):
    x,y=clipped(-r+2*r*i/(n-1),-r+2*r*j/(n-1))
    z=topz(x,y) if top else .0030
    v.append((x,y,z if upper else z-thickness))
 M=n*n
 for j in range(n-1):
  for i in range(n-1):
   k=j*n+i;f.append((k,k+n,k+n+1,k+1));ts.append(3 if top else 1);f.append((M+k,M+k+1,M+k+n+1,M+k+n));ts.append(0 if top else 1)
 # perimeter closes each paper panel physically; mouth itself remains open between them.
 chain=list(range(n))+[j*n+n-1 for j in range(1,n)]+[n*(n-1)+i for i in reversed(range(n-1))]+[j*n for j in reversed(range(1,n-1))]
 for i,k in enumerate(chain):
  l=chain[(i+1)%len(chain)];f.append((k,l,M+l,M+k));ts.append(3)
 return mesh(name,v,f,ts)
slab('Bottom cardboard panel',False,.0025)
slab('Printed upper cardboard panel with curled mouth',True,.0021)
# Three closed folded paper seams; left x-negative side has no seam (true opening).
def seam(name,x0,x1,y0,y1):
 v=[];f=[];ts=[]
 for z in (.0026,.0175):
  for x,y in [(x0,y0),(x1,y0),(x1,y1),(x0,y1)]:v.append((x,y,z if z<.01 else min(z,topz(x,y)-.001)))
 f=[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
 return mesh(name,v,f,[3]*6)
seam('Closed right folded spine',.1538,.1565,-.1538,.1538)
seam('Closed upper folded seam',-.1565,.1538,.1535,.1565)
seam('Closed lower folded seam',-.1565,.1538,-.1565,-.1535)
# Vinyl center and radius are exactly the legacy disk. Dark grooved surface and edge.
def disk(name,cx,cy,prof,tile):
 N=96;v=[];f=[];ts=[]
 for r,z in prof:v.extend([(cx+r*cos(j*2*pi/N),cy+r*sin(j*2*pi/N),z)for j in range(N)])
 for i in range(len(prof)-1):
  for j in range(N):f.append((i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j));ts.append(tile)
 f.extend([tuple(reversed(range(N))),tuple((len(prof)-1)*N+j for j in range(N))]);ts.extend([tile,tile]);return mesh(name,v,f,ts,'vinyl')
disk('Protruding pressed vinyl record',-.080,.008,[(.1425,.006),(.144,.0068),(.144,.0092),(.1428,.010)],2)
# label original diameter and position, hidden in sleeve. Opaque warm paper, no invented brand.
disk('Record center paper label',-.080,.008,[(.0424,.010),(.043,.0105),(.043,.0115),(.0424,.012)],3)
# Fit the exact global old measured envelope; only sub-micrometre float adjustment.
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='RecordSleeve';o.data.name='FPR_RecordSleeve'
lo=(-.2240000069141388,-.1574999988079071,.0004999745870009065);hi=(.1574999988079071,.1574999988079071,.01950002647936344)
for i in range(3):
 mn=min(q.co[i]for q in o.data.vertices);mx=max(q.co[i]for q in o.data.vertices)
 for v in o.data.vertices:v.co[i]=lo[i]+(v.co[i]-mn)*(hi[i]-lo[i])/(mx-mn)
o.data.update();bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
print('BUILT',len(o.data.vertices),len(o.data.polygons))
