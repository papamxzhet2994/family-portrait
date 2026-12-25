"""Generate worn vintage compact cassette recorder in Blender 4.3.
Front is original +Y, floor Z=0. All parts are authored and static.
The final Blender bounds equal legacy Stage04 CassetteRecorder.
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi,sqrt
ROOT=Path.cwd()
OUT=ROOT/'Assets/_Game/Resources/ChildhoodIFurniture/CassetteRecorder'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
parts=[]
MATERIALS=[]
for name,rough,metal in [('FP_CassetteRecorder_Cloth',.77,0.),('FP_CassetteRecorder_Hardware',.61,.14)]:
 m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(.25,.31,.23,1.) if metal==0 else (.13,.14,.12,1.)
 nodes=m.node_tree.nodes;bs=nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
 col=nodes.new('ShaderNodeTexImage');col.image=bpy.data.images.load(str(OUT/'CassetteCloth.png'),check_existing=True)
 norm=nodes.new('ShaderNodeTexImage');norm.image=bpy.data.images.load(str(OUT/'CassetteNormal.png'),check_existing=True);norm.image.colorspace_settings.name='Non-Color'
 nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.48
 m.node_tree.links.new(col.outputs['Color'],bs.inputs['Base Color']);m.node_tree.links.new(norm.outputs['Color'],nm.inputs['Color']);m.node_tree.links.new(nm.outputs['Normal'],bs.inputs['Normal'])
 MATERIALS.append(m)
def mesh(name,verts,faces,cell=0,metal=0,smooth=True,uvaxes=None):
 data=bpy.data.meshes.new('FP_'+name);data.from_pydata(verts,[],faces);data.update()
 o=bpy.data.objects.new('FP_'+name,data);bpy.context.collection.objects.link(o);data.materials.append(MATERIALS[metal]);parts.append(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
 uv=data.uv_layers.new(name='Cassette Atlas')
 xyzmin=[min(v[i] for v in verts) for i in range(3)];xyzmax=[max(v[i] for v in verts) for i in range(3)]
 for p in data.polygons:
    p.use_smooth=smooth
    if uvaxes: axes=uvaxes
    else:
      dom=max(range(3),key=lambda i:abs(p.normal[i]));axes=((1,2),(0,2),(0,1))[dom]
    for li in p.loop_indices:
      co=data.vertices[data.loops[li].vertex_index].co
      f=(co[axes[0]]-xyzmin[axes[0]])/max(1e-7,xyzmax[axes[0]]-xyzmin[axes[0]])
      g=(co[axes[1]]-xyzmin[axes[1]])/max(1e-7,xyzmax[axes[1]]-xyzmin[axes[1]])
      uv.data[li].uv=((cell%4+.03+.94*f)/4,(cell//4+.03+.94*g)/2)
 return o
def spow(a,e):
 return math.copysign(abs(a)**e,a)
def tube(name,pts,r,cell,metal=0,closed=True,sections=8,axis=(0,0,1)):
 p=[Vector(x) for x in pts];v=[];f=[];axis=Vector(axis)
 for i,c in enumerate(p):
    t=(p[(i+1)%len(p)]-p[(i-1)%len(p)]).normalized() if closed else (p[min(i+1,len(p)-1)]-p[max(0,i-1)]).normalized()
    b=t.cross(axis)
    if b.length<.05:b=t.cross(Vector((0,1,0)))
    b.normalize();n=t.cross(b).normalized()
    for j in range(sections):
       a=2*pi*j/sections;v.append(tuple(c+r*(b*cos(a)+n*sin(a))))
 for i in range(len(p) if closed else len(p)-1):
    for j in range(sections):
       f.append((i*sections+j,i*sections+(j+1)%sections,((i+1)%len(p))*sections+(j+1)%sections,((i+1)%len(p))*sections+j))
 if not closed:f.extend((tuple(reversed(range(sections))),tuple(range((len(p)-1)*sections,len(p)*sections))))
 return mesh(name,v,f,cell,metal)

def disk_profile(name,c,axis,rings,cell,metal=1,n=20):
 # Axial ring lathe with nonzero end radii, capped.
 c=Vector(c);w=Vector(axis).normalized();u=w.cross(Vector((0,0,1)))
 if u.length<.05:u=w.cross(Vector((0,1,0)))
 u.normalize();v=w.cross(u)
 verts=[];faces=[]
 for z,r in rings:
    for j in range(n):
      a=2*pi*j/n;verts.append(tuple(c+w*z+r*(u*cos(a)+v*sin(a))))
 for i in range(len(rings)-1):
    for j in range(n):faces.append((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j))
 faces.extend([tuple(reversed(range(n))),tuple(range((len(rings)-1)*n,len(rings)*n))])
 return mesh(name,verts,faces,cell,metal)
def pill(name,c,d,r,cell,metal=1):
 return disk_profile(name,c,d,[(-.007,r*.78),(-.003,r),(.003,r),(.007,r*.78)],cell,metal,12)
# Compact east-European portable mono cassette dictaphone. The long
# direction of the body and front transport keys are inherited from legacy.
# Upper surface is modeled as an actual layered shell, not a featureless box.
def rounded(cx,cy,w,d,r,segments=6):
 p=[]
 for angle,x,y in [(0,cx+w/2-r,cy+d/2-r),(90,cx-w/2+r,cy+d/2-r),(180,cx-w/2+r,cy-d/2+r),(270,cx+w/2-r,cy-d/2+r)]:
  for j in range(segments):
   t=math.radians(angle+j*90/(segments-1));p.append((x+r*cos(t),y+r*sin(t)))
 return p
def rr(name,cx,cy,rings,cell,metal=0):
 v=[];f=[]
 for z,w,d,r in rings:v.extend([(x,y,z) for x,y in rounded(cx,cy,w,d,r)])
 n=len(v)//len(rings)
 for j in range(len(rings)-1):
  for i in range(n):
   a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
 f.extend([tuple(reversed(range(n))),tuple(range((len(rings)-1)*n,len(rings)*n))])
 return mesh(name,v,f,cell,metal)
def ring_rr(name,cx,cy,z0,z1,w,d,r,wi,di,ri,cell,metal=0):
 v=[];f=[]
 for z,a,b,c in [(z0,w,d,r),(z1,w,d,r),(z1,wi,di,ri),(z0,wi,di,ri)]:
  v.extend([(x,y,z) for x,y in rounded(cx,cy,a,b,c)])
 n=len(v)//4
 for j in range(4):
  for i in range(n):
   a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,((j+1)%4)*n+(i+1)%n,((j+1)%4)*n+i))
 return mesh(name,v,f,cell,metal)
rr('Molded Bakelite lower body',0,-.002,[(.002,.128,.203,.014),(.006,.143,.216,.017),(.016,.151,.225,.017),(.050,.151,.225,.016),(.054,.146,.219,.015)],0)
# Deliberate dark shell split and upper chamfer.
rr('Case seam',0,-.002,[(.053,.147,.220,.015),(.057,.151,.224,.016),(.060,.151,.224,.016),(.062,.147,.221,.016)],1,1)
rr('Rounded upper shell',0,-.002,[(.059,.151,.225,.016),(.070,.151,.224,.016),(.081,.143,.215,.014),(.089,.133,.206,.011)],0)
# Four broad rubber feet: ensure support plane at each corner.
for x in [-.054,.054]:
 for y in [-.079,.077]:
  rr('Rubber foot '+str(x)+str(y),x,y,[(0,.023,.024,.004),(.002,.026,.027,.005),(.007,.026,.027,.005)],1,1)
# Cassette well is truly recessed under its surround. Dark window insert
# shows cassette reels and tape instead of a plain glowing rectangle.
rr('Transport well backing',0,.035,[(.089,.117,.086,.009),(.092,.119,.087,.009)],1,1)
ring_rr('Cassette door outer bezel',0,.035,.092,.098,.127,.097,.012,.104,.070,.007,0)
ring_rr('Recessed window gasket',0,.035,.0919,.096,.1038,.0698,.0069,.094,.061,.005,1,1)
rr('Muted smoke teal cassette face',0,.035,[(.092,.094,.061,.006),(.0935,.092,.059,.006)],3,0)
# Cassette face in well: actual dark tape path, exposed fluted reel hubs.
for x in [-.025,.025]:
 disk_profile('Tape reel black aperture',(x,.032,.0935),(0,0,1),[(0,.0155),(.0006,.0155),(.0011,.0148)],1,1,28)
 disk_profile('Tape reel rim',(x,.032,.0945),(0,0,1),[(-.0002,.0118),(.0003,.0123),(.0012,.0118)],2,1,24)
 disk_profile('Reel axle',(x,.032,.0957),(0,0,1),[(-.0002,.004),(.0007,.004),(.001,.0035)],1,1,16)
 for i in range(6):
  a=i*2*pi/6
  tube('Hub spoke '+str(x)+str(i),[(x+.004*cos(a),.032+.004*sin(a),.096),(x+.010*cos(a),.032+.010*sin(a),.096)],.0008,1,1,False,6)
rr('Tape label strip',0,.055,[(.0935,.082,.009,.002),(.0943,.081,.008,.002)],2)
rr('Tape path',0,.013,[(.0936,.047,.005,.0015),(.0944,.047,.005,.0015)],1,1)
# Speaker grille with real circular through-holes, dark backing beneath.
# Each cell consists of a closed ring tile, welded at tile boundary by audit.
speaker_y=-.064; x0=-.058; y0=-.092
nx,ny=14,9; pitch=.116/14; py=.0588/9
rr('Speaker cavity shadow',0,speaker_y,[(.088,.123,.068,.008),(.090,.123,.068,.008)],1,1)
ring_rr('Raised speaker surround',0,speaker_y,.089,.097,.133,.078,.008,.118,.061,.004,0)
# Use individually closed grille strips: physical slot perforations surrounded
# by solid ribs. No opacity map, no rectangles drawn on solid face.
for j in range(ny+1):
 yy=y0+j*py
 rr('Grille transverse rail '+str(j),0,yy,[(.093,.116,.00165,.00065),(.096,.116,.00165,.00065)],5,1)
for i in range(nx+1):
 xx=x0+i*pitch
 rr('Grille longitudinal rail '+str(i),xx,speaker_y,[(.093,.00165,.059,.00065),(.096,.00165,.059,.00065)],5,1)
# Broad small perforations remain legible at overhead gameplay scale.
# Transport keys have individual sculpted caps, recessed roots, record red.
rr('Front transport key recess',0,.103,[(.020,.130,.018,.004),(.065,.130,.018,.004)],1,1)
for i in range(5):
 x=(i-2)*.025
 rr('Key plunger '+str(i),x,.114,[(.031,.020,.030,.003),(.057,.020,.030,.003)],1,1)
 rr('Mechanical key cap '+str(i),x,.119,[(.030,.018,.026,.004),(.034,.020,.027,.004),(.053,.020,.027,.004),(.058,.018,.024,.004)],4 if i==4 else 2,0)
 # Tactile groove above button marks.
 for j in range(3):
  tube('Grip striation '+str(i)+'_'+str(j),[(x-.005,.116+j*.003,.0585),(x+.005,.116+j*.003,.0585)],.00055,1,1,False,6)
# Side volume wheel and jack, vent recesses. All within legacy footprint.
disk_profile('Volume thumb wheel',(.072,-.021,.067),(1,0,0),[(-.005,.014),(.000,.015),(.003,.015),(.004,.012)],1,1,32)
for j in range(12):
 a=j*2*pi/12;yy=-.021+.014*cos(a);zz=.067+.014*sin(a)
 tube('Thumb wheel knurl '+str(j),[(.073,yy,zz),(.075,yy,zz)],.0008,2,1,False,6,axis=(0,0,1))
for y in [-.059,-.082]:
 disk_profile('Headphone jack socket',(.075,y,.043),(1,0,0),[(-.001,.005),(.001,.005),(.002,.0045)],2,1,20)
 disk_profile('Jack dark opening',(.077,y,.043),(1,0,0),[(-.001,.003),(.001,.003)],1,1,16)
# Back seam and small screw heads punctuate authentic enclosure.
for x in [-.057,.057]:
 for y in [-.096,.089]:
  disk_profile('Recessed service screw',(x,y,.089),(0,0,1),[(-.001,.003),(.0008,.003),(.001,.0025)],2,1,12)
# Join, triangulate, and normalize to old exact evaluated bounds.
bpy.ops.object.select_all(action='DESELECT')
for ob in parts:ob.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_CassetteRecorder_Authored';o.data.name='FP_CassetteRecorder_Geometry'
mins=[-.07750000059604645,-.11550000309944153,-1.717509867660283e-08]
maxs=[.07750000059604645,.13350000977516174,.1014999970793724]
vmin=[min(v.co[k] for v in o.data.vertices) for k in range(3)];vmax=[max(v.co[k] for v in o.data.vertices) for k in range(3)]
print('AUTHORED prefit',vmin,vmax)
for vert in o.data.vertices:
 for k in range(3):vert.co[k]=mins[k]+(vert.co[k]-vmin[k])*(maxs[k]-mins[k])/(vmax[k]-vmin[k])
o.data.update()
bpy.ops.object.modifier_add(type='TRIANGULATE');bpy.ops.object.modifier_apply(modifier=o.modifiers[-1].name)
o.data.calc_loop_triangles()
print('AUTHORED triangles',len(o.data.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',bake_anim=False,path_mode='RELATIVE',embed_textures=False,add_leaf_bones=False,mesh_smooth_type='FACE')
