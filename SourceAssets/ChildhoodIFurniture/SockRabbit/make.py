"""Handmade sock rabbit: softly stuffed asymmetric shapes, sewn ears, worn knit and button eyes."""
import bpy,sys,math,bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from pathlib import Path
out=Path(sys.argv[-1]);bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_SockRabbit');parts=[]
def finish(o,zone,meta=None):
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 for p in o.data.polygons:p.use_smooth=True
 o.data.materials.append(mat);o.select_set(False);parts.append((o,zone,meta));return o
def mesh(name,v,f,zone,meta=None):
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(m);bm.free()
 o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);return finish(o,zone,meta)
# Sculpted shapes from hand-tuned cross-sections; asymmetric subtle stuffing deformation and no sphere primitives.
# z,cx,cy,rx,ry. Irregular ring radii are broad & subtle enough to feel sewn not lumpy.
def stuffed(name,rings,zone,n=28,seed=0):
 v=[]
 for j,(z,cx,cy,rx,ry) in enumerate(rings):
  for k in range(n):
   a=math.tau*k/n;factor=1+.025*math.sin(3*a+seed+j*.33)+.018*math.sin(5*a+seed*.8-j*.27)
   v.append((cx+rx*math.cos(a)*factor,cy+ry*math.sin(a)*factor,z))
 f=[tuple(range(n-1,-1,-1)),tuple(range(len(v)-n,len(v)))]
 for j in range(len(rings)-1):
  for k in range(n):f.append((j*n+k,j*n+(k+1)%n,(j+1)*n+(k+1)%n,(j+1)*n+k))
 return mesh(name,v,f,zone,('grid',n,len(rings)))
body=stuffed('soft worn brown sock torso',[(.0145,-.002,-.004,.052,.045),(.020,-.004,-.007,.072,.062),(.039,-.005,-.006,.086,.073),(.069,-.006,-.005,.098,.081),(.104,-.004,-.004,.099,.085),(.137,-.002,-.004,.094,.084),(.169,.001,-.003,.083,.073),(.198,.003,-.002,.073,.060),(.223,.004,.001,.056,.045),(.239,.004,.003,.038,.03),(.2455,.003,.003,.020,.014)],1,32,1.3)
head=stuffed('stuffed sage knit head and cheeks',[(.201,.001,.012,.039,.037),(.211,.001,.014,.061,.049),(.225,.001,.016,.079,.058),(.246,.002,.018,.090,.066),(.270,.002,.017,.094,.070),(.291,.003,.015,.092,.070),(.313,.003,.013,.087,.064),(.334,.002,.009,.075,.056),(.352,-.001,.005,.054,.041),(.365,-.002,.002,.032,.024),(.369,-.003,.002,.014,.012)],0,36,.77)
# Shorts-like two brown feet with compressed bottoms flat at z=.005.
feet=[]
for sx in (-1,1):
 x=.076*sx
 feet.append(stuffed('padded seated paw '+str(sx),[(.005,x,.045,.026,.046),(.010,x,.046,.039,.058),(.021,x,.048,.045,.070),(.041,x,.048,.047,.072),(.063,x-.004*sx,.044,.043,.063),(.079,x-.009*sx,.034,.034,.044),(.089,x-.013*sx,.025,.023,.027)],1,28,2.1+sx))
# drooping soft arms, uneven shoulder height/curvature and slight mitten shape.
for sx in (-1,1):
 x=.105*sx;shift=.006 if sx==1 else 0
 stuffed('hanging knitted mitten '+str(sx),[(.091+shift,x+.011*sx,.027,.014,.014),(.099+shift,x+.012*sx,.024,.027,.023),(.118+shift,x+.009*sx,.018,.034,.033),(.144+shift,x+.007*sx,.011,.036,.038),(.170+shift,x+.001*sx,.005,.034,.035),(.195+shift,x-.008*sx,.002,.029,.028),(.213+shift,x-.019*sx,.001,.022,.021),(.220+shift,x-.027*sx,.001,.012,.012)],0,24,1.9+sx)
# Slightly raised muzzle snout, still soft cloth and rounded cheeks; nose is a sewn red triangle, not cartoon orb.
muzzle=stuffed('small cloth muzzle',[(.241,.002,.067,.017,.020),(.249,.002,.071,.032,.022),(.264,.001,.073,.036,.025),(.279,.000,.072,.032,.018),(.290,.000,.071,.017,.011)],2,24,2.8)
# Ears oriented by a bent centerline, flattened elliptical fabric cross-section.
def ear(name,centers,seed):
 n=20;v=[];frames=[]
 for j,(x,y,z,w,d) in enumerate(centers):
  p=Vector((x,y,z));a=Vector(centers[max(0,j-1)][:3]);b=Vector(centers[min(j+1,len(centers)-1)][:3]);t=(b-a).normalized()
  width=Vector((t.z,0,-t.x)).normalized();front=width.cross(t).normalized()
  if front.y<0:front=-front
  frames.append((p,width,front,w,d))
  for k in range(n):
   q=math.tau*k/n;fac=1+.027*math.sin(3*q+j*.41+seed)
   pt=p+width*w*math.cos(q)*fac+front*d*math.sin(q)*fac
   v.append(tuple(pt))
 f=[tuple(range(n-1,-1,-1)),tuple(range(len(v)-n,len(v)))]
 for j in range(len(centers)-1):
  for k in range(n):f.append((j*n+k,j*n+(k+1)%n,(j+1)*n+(k+1)%n,(j+1)*n+k))
 obj=mesh(name,v,f,0,('grid',n,len(centers)))
 # softly overlapped sewn inner ear panel: curved petal fitted to front surface,
 # shaded contrast between faded knit and a warm, brushed heel fabric.
 pv=[];n2=7
 inner=[]
 for j in range(1,len(frames)-1):
  p,wvec,fvec,w,d=frames[j]
  amt=.61*math.sin(math.pi*j/(len(frames)-1))**.45
  for k in range(n2):
   s=amt*(-1+2*k/(n2-1));q=p+wvec*(s*w)+fvec*(d*math.sqrt(max(0,1-s*s))+.0009)
   pv.append(tuple(q))
 innerN=len(frames)-2
 # seal back side inside ear; smooth thin textile applique
 pv += [tuple(Vector(p)-frames[1+j//n2][2]*.0018) for j,p in enumerate(pv)]
 qn=innerN*n2;pf=[]
 for j in range(innerN-1):
  for k in range(n2-1):
   q=(j*n2+k,j*n2+k+1,(j+1)*n2+k+1,(j+1)*n2+k)
   pf.extend([q,tuple(i+qn for i in reversed(q))])
 bounds=list(range(n2))+[j*n2+n2-1 for j in range(1,innerN)]+list(range(qn-2,qn-n2-1,-1))+[j*n2 for j in range(innerN-2,0,-1)]
 for i,k in enumerate(bounds):q=bounds[(i+1)%len(bounds)];pf.append((k,q,q+qn,k+qn))
 mesh('hand-sewn inner ear lining',pv,pf,2)
 return frames,obj
left_frames,left=ear('mostly upright bent left ear',[(-.049,.005,.322,.031,.023),(-.058,.001,.344,.033,.026),(-.067,-.004,.367,.032,.025),(-.079,-.009,.393,.030,.023),(-.089,-.012,.419,.027,.021),(-.097,-.015,.444,.023,.018),(-.098,-.012,.466,.019,.016),(-.094,-.004,.484,.014,.012),(-.086,.006,.492,.007,.006),(-.081,.011,.493,.002,.002)],.7)
right_frames,right=ear('floppy creased right ear',[(.051,.004,.323,.032,.023),(.063,-.003,.346,.033,.025),(.073,-.007,.372,.031,.024),(.084,-.009,.397,.028,.022),(.095,-.006,.421,.025,.021),(.103,.002,.442,.020,.019),(.111,.014,.453,.019,.017),(.121,.028,.449,.015,.014),(.124,.041,.436,.010,.009),(.123,.045,.427,.003,.003)],2.3)
# Curves of sewn thread: each has watertight geometry.
def tube(name,points,r,zone,n=8):
 points=[Vector(p) for p in points];v=[]
 for j,p in enumerate(points):
  t=(points[min(j+1,len(points)-1)]-points[max(0,j-1)]).normalized()
  a=t.cross(Vector((0,1,0)))
  if a.length<.05:a=t.cross(Vector((0,0,1)))
  a.normalize();b=t.cross(a).normalized()
  for k in range(n):
   q=math.tau*k/n;v.append(tuple(p+r*(math.cos(q)*a+math.sin(q)*b)))
 f=[tuple(range(n-1,-1,-1)),tuple(range(len(v)-n,len(v)))]
 for j in range(len(points)-1):
  for k in range(n):f.append((j*n+k,j*n+(k+1)%n,(j+1)*n+(k+1)%n,(j+1)*n+k))
 return mesh(name,v,f,zone)
def bvh(o):
 m=o.data;m.calc_loop_triangles();return BVHTree.FromPolygons([v.co.copy() for v in m.vertices],[tuple(t.vertices) for t in m.loop_triangles],all_triangles=True)
def front_y(tree,x,z,offset=.0011):
 p,*_=tree.ray_cast(Vector((x,.2,z)),Vector((0,-1,0)),.4)
 assert p is not None,(x,z)
 return p.y+offset
# Hand-sewn body patch, a deliberately modest single repair.
tree=bvh(body);cx=.027;cz=.112;rx=.028;rz=.032;n=20;pv=[]
for factor in (.0,.56,1):
 if factor==0:pv.append((cx,front_y(tree,cx,cz,.0012),cz));continue
 for k in range(n):
  a=k*math.tau/n;r=1+.05*math.sin(3*a+.7)
  x=cx+rx*factor*math.cos(a)*r;z=cz+rz*factor*math.sin(a)*r
  pv.append((x,front_y(tree,x,z,.0014),z))
front=[(0,1+k,1+(k+1)%n) for k in range(n)]
front += [(1+k,1+(k+1)%n,1+n+(k+1)%n,1+n+k) for k in range(n)]
l=len(pv);pv += [(x,y-.002,z) for x,y,z in pv]
f=front+[tuple(k+l for k in reversed(q)) for q in front]
f += [(1+n+k,1+n+(k+1)%n,1+n+(k+1)%n+l,1+n+k+l) for k in range(n)]
mesh('single faded repair patch',pv,f,5)
# Blanket stitches cross the patch edge within millimetres, not floating decorations.
for k in range(13):
 a=k*math.tau/13
 pts=[]
 for q in (.86,1.04):
  rr=1+.05*math.sin(3*a+.7);x=cx+rx*q*math.cos(a)*rr;z=cz+rz*q*math.sin(a)*rr
  pts.append((x,front_y(tree,x,z,.0025),z))
 tube('repair blanket stitch',pts,.0010,3,n=6)
# vertical body seam: short diagonal thread bars, intentionally slightly irregular.
for k in range(8):
 z=.081+k*.013;x=-.050+.002*math.sin(k)
 pts=[(x-.0025,front_y(tree,x-.0025,z-.002,.0012),z-.002),(x+.0025,front_y(tree,x+.0025,z+.002,.0012),z+.002)]
 tube('hand sewn torso seam stitch',pts,.0009,5,n=6)
# Button eyes. Sculpted rounded rim, depressed face and true thread bridging dimples.
def button(name,x,z,r,zone):
 ty=front_y(bvh(head),x,z,.0015)
 profile=[(.0,ty+.0035),(r*.65,ty+.0035),(r*.82,ty+.006),(r,ty+.0045),(r,ty+.0008),(r*.82,ty-.0048)]
 n=24;v=[]
 # center cap at first radius has no coincident duplicated vertices.
 v.append((x,profile[0][1],z))
 for rr,y in profile[1:]:
  for k in range(n):a=math.tau*k/n;v.append((x+rr*math.cos(a),y,z+rr*math.sin(a)))
 f=[(0,1+k,1+(k+1)%n) for k in range(n)]
 for j in range(len(profile)-2):
  for k in range(n):i=1+j*n;f.append((i+k,i+(k+1)%n,i+n+(k+1)%n,i+n+k))
 f.append(tuple(range(len(v)-n,len(v))))
 mesh(name,v,f,zone)
 for d in (-1,1):
  xx=x+d*r*.23;zz=z+d*r*.13
  # tiny dark recessed dimple
  stuffed('button stitch dimple',[(zz-.0018,xx,ty+.0040,.0013,.0009),(zz,xx,ty+.0043,.0018,.0010),(zz+.0018,xx,ty+.0040,.0013,.0009)],3,8,2)
 tube('button cotton thread',[(x-r*.23,ty+.0050,z-r*.13),(x,ty+.0052,z),(x+r*.23,ty+.0050,z+r*.13)],.00085,5,n=6)
button('old left coat button',-.040,.307,.0120,3)
button('smaller mismatched right button',.040,.310,.0106,3)
# Rounded embroidered nose shape, slightly triangular with soft cap.
nose=stuffed('brick red embroidered nose',[(.258,.001,.094,.006,.004),(.263,.001,.096,.012,.006),(.269,.000,.097,.016,.006),(.277,.000,.096,.016,.006),(.281,-.001,.094,.009,.005)],4,20,.4)
# Subtle dark thread smile, fitted to actual muzzle surface, no cartoon open mouth.
mt=bvh(muzzle)
for side in (-1,1):
 pts=[]
 for x,z in [(0,.259),(.006*side,.250),(.013*side,.247)]:
  pts.append((x,front_y(mt,x,z,.0012),z))
 tube('embroidered little mouth',pts,.00115,3,n=7)
# tiny ear side seam strokes follow inner lining edge; only 5 per ear.
for frames in (left_frames,right_frames):
 for j in range(2,len(frames)-2):
  p,wv,fv,w,d=frames[j];ss=.60*math.sin(math.pi*j/(len(frames)-1))**.45
  q=p+wv*(w*ss)+fv*(d*math.sqrt(max(0,1-ss*ss))+.0015)
  a=q-wv*.0018;b=q+wv*.0016
  tube('ear lining hand stitch',[tuple(a),tuple(b)],.00065,5,n=6)
# Preserve exact legacy FBX envelope, with both padded feet on original .005m floor datum.
targetlo=Vector((-.144,-.086546123,.005));targethi=Vector((.144,.119755834,.495575279))
allvs=[o.matrix_world@v.co for o,_,_ in parts for v in o.data.vertices]
lo=Vector([min(v[i] for v in allvs) for i in range(3)]);hi=Vector([max(v[i] for v in allvs) for i in range(3)])
for o,zone,meta in parts:
 M=o.matrix_world.copy()
 for v in o.data.vertices:
  p=M@v.co;v.co=Vector([targetlo[j]+(p[j]-lo[j])*(targethi[j]-targetlo[j])/(hi[j]-lo[j]) for j in range(3)])
 o.matrix_world.identity();o.data.update()
 while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
 uv=o.data.uv_layers.new(name='Atlas')
 l=[min(v.co[j] for v in o.data.vertices) for j in range(3)];h=[max(v.co[j] for v in o.data.vertices) for j in range(3)]
 for p in o.data.polygons:
  ids=[o.data.loops[ll].vertex_index for ll in p.loop_indices]
  for li in p.loop_indices:
   idx=o.data.loops[li].vertex_index;v=o.data.vertices[idx].co
   if meta and meta[0]=='grid' and abs(p.normal.z)<.94:
    n,nr=meta[1:];j,k=divmod(idx,n);u=k/n;t=j/(nr-1)
    if k==0 and any(q%n==n-1 for q in ids):u=1
   else:
    ax=max(range(3),key=lambda j:abs(p.normal[j]))
    axes=([1,2] if ax==0 else [0,2] if ax==1 else [0,1])
    u,t=[(v[j]-l[j])/max(h[j]-l[j],.000001) for j in axes]
   uv.data[li].uv=((zone%3+.025+.95*u)/3,(zone//3+.025+.95*t)/2)
 o.select_set(True)
bpy.context.view_layer.objects.active=parts[0][0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_SockRabbit_Authored';o.data.name='FPR_SockRabbitMesh'
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',object_types={'MESH'},add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
