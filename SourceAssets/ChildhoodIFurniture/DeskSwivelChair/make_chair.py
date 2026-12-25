"""Generate worn adjustable desk chair in Blender 4.3.
Front is original +Y, floor Z=0. All parts are authored and static.
The final Blender bounds equal legacy Stage04 DeskSwivelChair.
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi,sqrt
ROOT=Path.cwd()
OUT=ROOT/'Assets/_Game/Resources/ChildhoodIFurniture/DeskSwivelChair'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
parts=[]
MATERIALS=[]
for name,rough,metal in [('FP_DeskSwivelChair_Cloth',.77,0.),('FP_DeskSwivelChair_Hardware',.61,.14)]:
 m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(.25,.31,.23,1.) if metal==0 else (.13,.14,.12,1.)
 nodes=m.node_tree.nodes;bs=nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
 col=nodes.new('ShaderNodeTexImage');col.image=bpy.data.images.load(str(OUT/'SwivelChairCloth.png'),check_existing=True)
 norm=nodes.new('ShaderNodeTexImage');norm.image=bpy.data.images.load(str(OUT/'SwivelChairNormal.png'),check_existing=True);norm.image.colorspace_settings.name='Non-Color'
 nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.48
 m.node_tree.links.new(col.outputs['Color'],bs.inputs['Base Color']);m.node_tree.links.new(norm.outputs['Color'],nm.inputs['Color']);m.node_tree.links.new(nm.outputs['Normal'],bs.inputs['Normal'])
 MATERIALS.append(m)
def mesh(name,verts,faces,cell=0,metal=0,smooth=True,uvaxes=None):
 data=bpy.data.meshes.new('FP_'+name);data.from_pydata(verts,[],faces);data.update()
 o=bpy.data.objects.new('FP_'+name,data);bpy.context.collection.objects.link(o);data.materials.append(MATERIALS[metal]);parts.append(o)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
 uv=data.uv_layers.new(name='SwivelChair Atlas')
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
      uv.data[li].uv=((cell%2+.03+.94*f)/2,(cell//2+.03+.94*g)/2)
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
# Seat has a sculpted, shallow saddle and front waterfall edge. Coordinates
# follow the original footprint (0.52 x .48 m; seat height near .52m).
N=48
def seatpoint(t,rx,ry,z):
 x=rx*spow(cos(t),.67);y=ry*spow(sin(t),.66)
 # Wider beneath the thighs, narrower at rear; small authentic asymmetry.
 x*=1+.065*y/.24
 y+=.005*x/.26
 return x,y,z
def seat_z(x,y):
 # Slightly sunken centre, lifted lateral support, soft front drop.
 return .511 + .016*(abs(x)/.255)**1.8 + .007*(max(0.,-y)/.24)**1.5 - .018*(max(0.,y)/.24)**4 - .006*math.exp(-((x+.07)/.09)**2-((y+.05)/.10)**2)
def closed_rings(name,rings,cell,metal=0):
 v=[p for ring in rings for p in ring];n=len(rings[0]);f=[]
 for i in range(len(rings)-1):
    for j in range(n):f.append((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j))
 # A centroid fan keeps concave pad caps robust.
 for i in (0,len(rings)-1):
    center=tuple(sum(rings[i][j][k] for j in range(n))/n for k in range(3));q=len(v);v.append(center)
    for j in range(n):f.append((q,i*n+j,i*n+(j+1)%n))
 return mesh(name,v,f,cell,metal)
def seat_shell():
 rings=[]
 for rx,ry,z in [( .203,.180,.398),(.230,.205,.405),(.250,.225,.420),(.250,.226,.438),(.225,.205,.445)]:
    ring=[]
    for j in range(N):
      x,y,w=seatpoint(2*pi*j/N,rx,ry,z)
      ring.append((x,y,w-.007*max(0.,y/.24)**3))
    rings.append(ring)
 closed_rings('Molded underside tray',rings,1,1)
seat_shell()
rings=[]
for rx,ry,fraction in [(.229,.207,-.071),(.253,.230,-.050),(.260,.238,-.027),(.251,.229,-.009),(.225,.206,0),(.170,.155,.001),(.113,.103,.002),(.056,.051,.003),(.016,.014,.003)]:
 ring=[]
 for j in range(N):
    t=2*pi*j/N;x,y,_=seatpoint(t,rx,ry,0)
    # final upper edge crease is subtle, not a ridged mechanical edge
    z=seat_z(x,y)+fraction+.002*sin(3*t)*max(0.,abs(x)/.26)
    ring.append((x,y,z))
 rings.append(ring)
closed_rings('Soft saddle cushion',rings,0)
tube('Saddle piping',[(x,y,seat_z(x,y)-.028) for x,y,_ in [seatpoint(2*pi*j/72,.260,.238,0) for j in range(72)]],.0026,3,0)
# Back rest tapered round shoulder, visibly curved in plan and elevation.
N=48
def backpoint(t,rx,rz,yoffset):
 z=.79+rz*spow(sin(t),.75)
 x=rx*spow(cos(t),.75)*(1-.11*max(0,.79-z)/.15)
 # Lean rearward at the top; wings subtly hug the shoulders.
 y=-.231-.043*(z-.79)/.15 + .024*(x/.23)**2 + .004*x/.23
 z+=.003*sin(4*t)*abs(x)/.23
 return x,y+yoffset,z
# Two curved surfaces joined by rolled edge. Outer molded shell clearly
# visible at rear and edges. Keep front away from original bracket.
def back_rings(name,sizes,cell,metal):
 rings=[[backpoint(2*pi*j/N,rx,rz,offset) for j in range(N)] for rx,rz,offset in sizes]
 closed_rings(name,rings,cell,metal)
back_rings('Curved molded back shell',[(.016,.01,-.049),(.125,.075,-.050),(.187,.113,-.043),(.225,.143,-.029),(.230,.148,-.016),(.223,.144,-.005),(.197,.127,.005),(.018,.012,.007)],1,1)
# Front is upholstered and thickest lower down, with a pronounced lumbar bow.
rings=[]
for rx,rz,o in [(.198,.128,.004),(.218,.139,.014),(.219,.139,.028),(.204,.126,.040),(.158,.096,.043),(.105,.064,.043),(.050,.030,.044),(.014,.010,.044)]:
 ring=[]
 for j in range(N):
    t=2*pi*j/N;x,y,z=backpoint(t,rx,rz,o)
    # A gentle horizontal concavity plus extra lumbar cushion at bottom.
    y+=.011*math.exp(-((z-.725)/.049)**2)-.009*math.exp(-((x+.018)/.12)**2-((z-.84)/.06)**2)
    ring.append((x,y,z))
 rings.append(ring)
closed_rings('Lumbar padded back',rings,0,0)
tube('Backrest welt',[(x,y+.010,z) for x,y,z in [backpoint(2*pi*j/72,.218,.139,.018) for j in range(72)]],.0022,3,0,axis=(0,1,0))
# Height adjustment mechanism, real support, socket and worn gas spring.
disk_profile('Central foot hub',(0,0,0),(0,0,1),[(.045,.055),(.052,.073),(.076,.070),(.104,.062),(.132,.043),(.141,.032)],1,1,24)
disk_profile('Lower gas cylinder',(0,0,0),(0,0,1),[(.106,.037),(.122,.040),(.159,.033),(.255,.031),(.263,.028)],1,1,24)
disk_profile('Middle telescoping shroud',(0,0,0),(0,0,1),[(.185,.033),(.197,.032),(.212,.030),(.296,.030),(.309,.025)],1,1,20)
disk_profile('Exposed metal piston',(0,0,0),(0,0,1),[(.285,.019),(.299,.021),(.370,.021),(.384,.028),(.398,.032)],2,1,24)
# Seat tilt plate: solid tapered rectangular plan with clipped corners.
def plate(name,x,y,z,width,depth,thick,cell=1):
 n=8;v=[];f=[]
 for zz,scale in [(z-thick/2,.84),(z-thick/2+.006,1),(z+thick/2-.004,1),(z+thick/2,.87)]:
    for j in range(n):
       t=2*pi*j/n+pi/8
       v.append((x+scale*width*.5*spow(cos(t),.46),y+scale*depth*.5*spow(sin(t),.46),zz))
 for i in range(3):
    for j in range(n):f.append((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j))
 f.extend((tuple(reversed(range(n))),tuple(range(3*n,4*n))))
 mesh(name,v,f,cell,1)
plate('Tilt plate',0,-.027,.400,.192,.197,.052)
# Bent spine bracket is behind the seat, attaches along back shell.
# Profile is a rounded rectangle, narrower near shell; axis is X.
def backbracket():
 rings=[];n=12
 for y,z,w,h in [(-.095,.399,.083,.030),(-.149,.399,.077,.029),(-.198,.408,.073,.028),(-.230,.439,.065,.028),(-.252,.497,.056,.026),(-.275,.562,.052,.025),(-.290,.636,.051,.027),(-.300,.704,.060,.029),(-.308,.770,.064,.026),(-.311,.789,.065,.022)]:
    ring=[]
    for j in range(n):
      t=2*pi*j/n;ring.append((w*.5*spow(cos(t),.48),y+h*.5*spow(sin(t),.48),z))
    rings.append(ring)
 closed_rings('Bent steel back support',rings,2,1)
backbracket()
# Clamp and screws seen from rear, they fit inside shell footprint.
for z in (.724,.766):
 pill('Spine fastener',(0,-.310,z),(0,1,0),.010,2,1)
# Height adjustment lever and flat, sculpted handle on one side below seat.
tube('Bent height lever',[(.064,.022,.39),(.129,.031,.377),(.184,.072,.363),(.217,.084,.359)],.006,2,1,False,10)
plate('Lever grip',.221,.084,.358,.078,.028,.022,1)
# Five cast spokes radiate in original angles. Ribs taper toward caster sockets
# with the shaped, slightly arched upper profile of a used household chair.
for i in range(5):
 a=pi+2*pi*i/5;dr=Vector((cos(a),sin(a),0));t=Vector((-sin(a),cos(a),0))
 n=12;rings=[]
 for radius,w,z,h,bend in [(.033,.072,.091,.072,0),(.056,.068,.094,.064,0),(.093,.059,.093,.052,.001),(.145,.052,.080,.045,.003),(.205,.047,.067,.039,.004),(.247,.043,.063,.041,.002),(.267,.041,.062,.047,0)]:
    ctr=dr*radius+t*bend+Vector((0,0,z));ring=[]
    for j in range(n):
       ang=2*pi*j/n;ring.append(tuple(ctr+t*(w*.5*spow(cos(ang),.54))+Vector((0,0,h*.5*spow(sin(ang),.55)))))
    rings.append(ring)
 closed_rings('Tapered spoke '+str(i),rings,2,1)
 c=dr*.277
 disk_profile('Caster socket '+str(i),tuple(c),(0,0,1),[(.044,.021),(.050,.027),(.073,.027),(.084,.020)],1,1,16)
 # Dual caster rolling direction parallel to spoke; dark tyre with soft rim.
 # Wheels revolve around tangential horizontal axis and have a visible axle seam.
 for side in (-1,1):
    p=c+t*(side*.013)+Vector((0,0,.033))
    disk_profile('Caster tyre '+str(i)+str(side),tuple(p),tuple(t),
                 [(-.010,.025),(-.008,.031),(-.004,.033),(.006,.033),(.010,.030),(.012,.024)],3,1,20)
    p2=p+t*(side*.012)
    disk_profile('Caster hub '+str(i)+str(side),tuple(p2),tuple(t),
                 [(-.002,.015),(.001,.019),(.004,.016)],1,1,16)
# Combine static model as one mesh with two explicitly named material slots.
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='FP_DeskSwivelChair_Authored';o.data.name='FP_DeskSwivelChair_Geometry'
# Fit the exact legacy envelope, preserving floor and seat-facing direction.
mins=[-.3160000145435333,-.30999988317489624,0.]
maxs=[.2625247538089752,.30053386092185974,.940000057220459]
vmin=[min(v.co[k] for v in o.data.vertices) for k in range(3)];vmax=[max(v.co[k] for v in o.data.vertices) for k in range(3)]
print('AUTHORED prefit',vmin,vmax)
for vert in o.data.vertices:
 for k in range(3):vert.co[k]=mins[k]+(vert.co[k]-vmin[k])*(maxs[k]-mins[k])/(vmax[k]-vmin[k])
o.data.update()
bpy.ops.object.modifier_add(type='TRIANGULATE');bpy.ops.object.modifier_apply(modifier=o.modifiers[-1].name)
o.data.calc_loop_triangles()
print('AUTHORED triangles',len(o.data.loop_triangles),'bounds',tuple(min(v.co[i] for v in o.data.vertices) for i in range(3)),tuple(max(v.co[i] for v in o.data.vertices) for i in range(3)),'MATS',[m.name for m in o.data.materials])
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',bake_anim=False,path_mode='RELATIVE',embed_textures=False,add_leaf_bones=False,mesh_smooth_type='FACE')
