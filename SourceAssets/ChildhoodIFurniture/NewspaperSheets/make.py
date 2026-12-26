"""Three thin old newspapers, original exact footprints, swept creases and overlapping sheets."""
import bpy,sys,math,bmesh
from mathutils import Vector
from pathlib import Path
out=Path(sys.argv[-1]);bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_NewspaperSheets');parts=[]
# Original three measured rectangles and layer order, in local Blender X/Y.
rects=[(-.0805,-.1065,.2025,.1645),(-.2585,-.1935,.0245,.0775),(.0405,-.2315,.3235,.0395)]
# physically thin printed newsprint, no raised fake letters
THICK=.00052
def base_height(u,v):
 # subtle compressed valley along fold, curled edges and fine creases
 z=.0040+.0026*(math.sin(math.pi*u)*math.sin(math.pi*v))
 z+=.0032*math.exp(-((u-.48)/.045)**2)*(.5+.5*math.sin(math.pi*v))
 z+=.0024*math.exp(-((v-.52)/.052)**2)*(.4+.6*math.sin(math.pi*u))
 z-=.0020*math.exp(-((u-.52)/.060)**2-((v-.52)/.090)**2)
 z+=.0105*(u**6)*(v**7)+.008*(1-u)**7*v**6+.009*(u**7)*(1-v)**8
 z+=.0022*math.sin(3.1*math.pi*u+.8)*math.sin(math.pi*v)
 return max(.0033689847,z)
def height(i,u,v,x,y):
 if i==0:return base_height(u,v)
 # free edges settle low; center fold rises slightly; overlapping region lifts above lower sheet
 z=.0042+.0032*math.sin(math.pi*u)*math.sin(math.pi*v)
 z+=.0045*math.exp(-((u-.47)/.047)**2)*(.35+.65*math.sin(math.pi*v))
 z+=.0027*math.exp(-((v-.50)/.050)**2)*(.35+.65*math.sin(math.pi*u))
 z+=.011*(1-u)**6*v**7+.008*u**7*(1-v)**7
 if i==1:
  z+=.010*u**7*v**7+.004*math.sin(2.4*math.pi*u+.8)*math.sin(math.pi*v)
 else:
  z+=.0375*u**7*(1-v)**7+.008*u**7*v**7
  z+=.0035*math.sin(2.3*math.pi*u+1)*math.sin(math.pi*v)
 z=max(.0040,z)
 x0,y0,x1,y1=rects[0]
 cu=max(0,min(1,(x-x0)/(x1-x0)));cv=max(0,min(1,(y-y0)/(y1-y0)))
 outside=max(x0-x,x-x1,y0-y,y-y1,0)
 # smooth lift across physical lower sheet edge; modest clearance over warped lower leaf.
 lift=max(0,base_height(cu,cv)+.0022-z)
 if outside<.017:
  t=1-outside/.017
  z+=lift*t*t*(3-2*t)
 return z
def mesh(name,v,f,zone,meta=None):
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(m);bm.free()
 o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o)
 for p in o.data.polygons:p.use_smooth=True
 o.data.materials.append(mat);parts.append((o,zone,meta));return o
# Close each sheet as real thin paper geometry; slight free edge irregularities, clipped corners.
# Adaptive samples capture the actual cross-fold crease without excessive geometry.
us=[0,.035,.075,.13,.20,.27,.34,.40,.44,.47,.49,.51,.54,.59,.65,.73,.81,.89,.95,.98,1]
vs=[0,.035,.08,.15,.23,.31,.39,.45,.48,.50,.52,.55,.61,.69,.77,.85,.92,.97,1]
nx=len(us)-1;ny=len(vs)-1;n=(nx+1)*(ny+1)
for i,(x0,y0,x1,y1) in enumerate(rects):
 v=[]
 for upper in (False,True):
  for j,vv in enumerate(vs):
   for k,u in enumerate(us):
    # Corner clipping retains full AABB on straight sections, as old rectangles.
    x=x0+(x1-x0)*u;y=y0+(y1-y0)*vv
    corner=.0015*((abs(2*u-1)*abs(2*vv-1))**12)
    dx=corner*(1 if u<.5 else -1);dy=corner*(1 if vv<.5 else -1)
    if 0<u<1: dx+=.00055*math.sin(4.4*math.pi*u+i*1.1)*(abs(2*vv-1)**14)
    if 0<vv<1:dy+=.00065*math.sin(5.1*math.pi*vv+i*.8)*(abs(2*u-1)**14)
    x+=dx;y+=dy
    z=height(i,u,vv,x,y)
    # top side at z, bottom lowered one actual thickness; no thick cube
    v.append((x,y,z if upper else z-THICK))
 f=[]
 for j in range(ny):
  for k in range(nx):
   a=j*(nx+1)+k;q=(a,a+1,a+nx+2,a+nx+1)
   f.append(tuple(reversed(q)));f.append(tuple(jj+n for jj in q))
 b=list(range(nx+1))+[j*(nx+1)+nx for j in range(1,ny+1)]+list(range(n-2,n-nx-2,-1))+[j*(nx+1) for j in range(ny-1,0,-1)]
 for j,k in enumerate(b):q=b[(j+1)%len(b)];f.append((k,q,q+n,k+n))
 mesh('creased printed newsprint sheet '+str(i+1),v,f,i,('grid',n,nx,ny))
# Match exact legacy full AABB/pivot. Peak formerly fake raised text becomes natural lifted corner.
targetlo=Vector((-.258500009775,-.231499999762,.002848984674))
targethi=Vector((.323500007391,.164499998093,.044500023127))
allvs=[o.matrix_world@v.co for o,_,_ in parts for v in o.data.vertices]
lo=Vector([min(v[i] for v in allvs) for i in range(3)]);hi=Vector([max(v[i] for v in allvs) for i in range(3)])
for o,zone,meta in parts:
 M=o.matrix_world.copy()
 for v in o.data.vertices:
  p=M@v.co;v.co=Vector([targetlo[j]+(p[j]-lo[j])*(targethi[j]-targetlo[j])/(hi[j]-lo[j]) for j in range(3)])
 o.matrix_world.identity();o.data.update()
 while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
 uv=o.data.uv_layers.new(name='Atlas')
 _,n,nx,ny=meta
 for p in o.data.polygons:
  # page underside printed more lightly, edge uses same faded backside.
  pzone=zone if p.normal.z>.15 else zone+3
  for li in p.loop_indices:
   idx=o.data.loops[li].vertex_index;j,k=divmod(idx%n,nx+1)
   u=1-us[k];t=1-vs[j]
   if pzone>=3:u=1-u
   uv.data[li].uv=((pzone%3+.025+.95*u)/3,(pzone//3+.025+.95*t)/2)
 o.select_set(True)
bpy.context.view_layer.objects.active=parts[0][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_NewspaperSheets_Authored';o.data.name='FPR_NewspaperSheetsMesh'
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',object_types={'MESH'},add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
