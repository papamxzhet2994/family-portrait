"""Blender 4.3: build an old upholstered household armchair.
Run from the repository root with blender -b -P this script.
Blender is Z-up. The front matches original Stage04 DeepArmchair (+Y).
The final box is exactly the original evaluated asset envelope; the existing
gameplay blocker and room positions are not modified.
"""
import bpy, math, mathutils, pathlib, sys
from mathutils import Vector
from math import sin,cos,pi,sqrt
ROOT=pathlib.Path.cwd()
OUT=ROOT/'Assets/_Game/Resources/ChildhoodIFurniture/DeepArmchair'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
parts=[]
MATERIAL='FP_DeepArmchair_Fabric'
mat=bpy.data.materials.new(MATERIAL);mat.diffuse_color=(.38,.13,.09,1)
# Atlas regions, 0 red cloth, 1 tan seat, 2 wood, 3 red piping, 4 gold piping etc.
def orient_faces(obj):
    bpy.context.view_layer.objects.active=obj
    obj.select_set(True);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');obj.select_set(False)

def mesh_obj(name,verts,faces,cell):
    mesh=bpy.data.meshes.new(name+'Geometry');mesh.from_pydata(verts,[],faces);mesh.update()
    obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj)
    mesh.materials.append(mat)
    orient_faces(obj)
    uv=mesh.uv_layers.new(name='Armchair atlas')
    # Repeatable world-oriented projection onto one padded atlas tile.
    xmin=[min(v[i] for v in verts) for i in range(3)]; xmax=[max(v[i] for v in verts) for i in range(3)]
    cr=cell//2;cc=cell%2
    for p in mesh.polygons:
        p.use_smooth=True
        normal=p.normal;dominant=max(range(3),key=lambda a:abs(normal[a]))
        axes=([1,2],[0,2],[0,1])[dominant]
        for li in p.loop_indices:
            v=mesh.vertices[mesh.loops[li].vertex_index].co
            u=(v[axes[0]]-xmin[axes[0]])/max(.000001,xmax[axes[0]]-xmin[axes[0]])
            w=(v[axes[1]]-xmin[axes[1]])/max(.000001,xmax[axes[1]]-xmin[axes[1]])
            uv.data[li].uv=((cc+.03+u*.94)*.5,(cr+.03+w*.94)*.5)
    parts.append(obj);return obj

def round_box(name,center,size,r,steps,cell,deform=None):
    """Welded rounded six-face cushion grid, no coincident edge points."""
    half=Vector(size)*.5;c=Vector(center)
    core=Vector((max(0,h-r) for h in half))
    steps=tuple(max(3,round(n*.72)) for n in steps); vertices=[];faces=[];lookup={}
    def point(ix):
        key=tuple(ix)
        if key in lookup:return lookup[key]
        q=Vector(tuple((ix[k]/steps[k]*2-1)*half[k] for k in range(3)))
        p=Vector(tuple(max(-core[k],min(core[k],q[k])) for k in range(3)))
        diff=q-p
        if diff.length>0:p+=diff.normalized()*r
        if deform:p=Vector(deform(p,half))
        result=p+c; lookup[key]=len(vertices);vertices.append(tuple(result));return lookup[key]
    for axis in range(3):
        others=[i for i in range(3) if i!=axis]
        for side in (0,steps[axis]):
            for j in range(steps[others[0]]):
                for k in range(steps[others[1]]):
                    face=[]
                    for u,v in [(j,k),(j+1,k),(j+1,k+1),(j,k+1)]:
                        indices=[0,0,0];indices[axis]=side;indices[others[0]]=u;indices[others[1]]=v
                        face.append(point(indices))
                    faces.append(face)
    return mesh_obj(name,vertices,faces,cell)

def tube(name,points,r,cell,closed=True,sections=6):
    points=[Vector(p) for p in points];verts=[];faces=[]
    for i,p in enumerate(points):
        if closed:t=(points[(i+1)%len(points)]-points[(i-1)%len(points)]).normalized()
        else:t=(points[min(i+1,len(points)-1)]-points[max(0,i-1)]).normalized()
        b=t.cross(Vector((0,0,1)))
        if b.length<.05:b=t.cross(Vector((0,1,0)))
        b.normalize();n=t.cross(b).normalized()
        for j in range(sections):
            a=2*pi*j/sections;verts.append(tuple(p+r*(b*cos(a)+n*sin(a))))
    for i in range(len(points) if closed else len(points)-1):
        for j in range(sections):
            a=i*sections+j;b=i*sections+(j+1)%sections;c=((i+1)%len(points))*sections+(j+1)%sections;d=((i+1)%len(points))*sections+j
            faces.append((a,b,c,d))
    if not closed:faces.extend([tuple(reversed(range(sections))), tuple(range((len(points)-1)*sections,len(points)*sections))])
    return mesh_obj(name,verts,faces,cell)

def rounded_loop(w,d,r,segments=12):
    pts=[]
    for cx,cy,a0 in [(w/2-r,d/2-r,0),(-w/2+r,d/2-r,90),(-w/2+r,-d/2+r,180),(w/2-r,-d/2+r,270)]:
        for i in range(segments+1):
            a=math.radians(a0+i*90/segments);pts.append((cx+r*cos(a),cy+r*sin(a)))
    return pts

def arm_roll(sign):
    # A shaped roll upholstered over the side panel, with rounded cap rather
    # than a separate decorative cylinder. Front (+Y) is the biggest lobe.
    rings=[(-.325,.040,.045,.58),(-.302,.069,.061,.604),(-.25,.079,.075,.621),
           (-.17,.085,.081,.639),(-.07,.089,.083,.650),(.04,.093,.083,.654),
           (.16,.097,.083,.648),(.27,.101,.087,.631),(.331,.097,.085,.620),
           (.356,.084,.069,.616),(.371,.047,.044,.610),(.375,.012,.014,.609)]
    verts=[];faces=[];N=18
    for y,rx,rz,z in rings:
        for j in range(N):
            a=2*pi*j/N;xc=sign*(.309+.012*(y+.32)/.7)
            # Uneven stuffed roll rather than rotationally exact metal pipe.
            bulge=1+.022*sin(3*a+5*y)
            verts.append((xc+rx*cos(a)*bulge,y,z+rz*sin(a)*bulge))
    for k in range(len(rings)-1):
        for j in range(N):faces.append((k*N+j,k*N+(j+1)%N,(k+1)*N+(j+1)%N,(k+1)*N+j))
    faces.extend((tuple(reversed(range(N))),tuple(range((len(rings)-1)*N,len(rings)*N))))
    mesh_obj('Rolled arm upholstery '+str(sign),verts,faces,0)
    # Piping at the front of the roll seated on the real surface.
    y,rx,rz,z=rings[8];xc=sign*(.309+.012*(y+.32)/.7)
    tube('Armfront piping '+str(sign),[(xc+rx*cos(2*pi*j/36),y,z+rz*sin(2*pi*j/36)) for j in range(36)],.0045,3)

def leg(x,y,sign):
    # Turned hardwood foot with a tapered waist and rubbed top shoulder.
    rr=[(0,.026),(.018,.032),(.046,.029),(.076,.036),(.111,.039),(.137,.035),(.154,.041)]
    verts=[];faces=[];N=14
    for z,r in rr:
        for j in range(N):
            a=j*2*pi/N;verts.append((x+(z-.154)*sign*.10+r*cos(a),y+(z-.154)*(.12 if y<0 else -.10)+r*sin(a),z))
    for i in range(len(rr)-1):
        for j in range(N):faces.append((i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j))
    faces.extend((tuple(reversed(range(N))),tuple(range((len(rr)-1)*N,len(rr)*N))))
    mesh_obj('Turned hardwood foot',verts,faces,2)

for x in (-.31,.31):
    for y in (-.255,.27):leg(x,y,1 if x>0 else -1)
# Recessed hardwood apron under the upholstery, not a floating block.
round_box('Wood frame rail',(0,-.005,.174),(.765,.659,.087),.019,(10,10,3),2)
def apron(p,h):
    x,y,z=p; return (x*(1+.025*z/h.z), y+.012*sin(pi*x/h.x)*max(0,y/h.y), z+.008*cos(x*8)*max(0,-z/h.z))
round_box('Soft upholstered base',(0,-.004,.303),(.82,.755,.292),.072,(15,13,9),0,apron)
# Front edge piping partially embedded in the base.
tube('Lower hem cord',[(x,y-.004,.240+.006*cos(7*x)*max(0,y/.355)) for x,y in rounded_loop(.81,.73,.067,9)],.0043,3)
# Tall rear support with softened shoulder and slight tilt.
def back(p,h):
    x,y,z=p;return (x*(1-.085*max(0,z/h.z)),y-.067*z/h.z+.016*(1-(x/h.x)**2),z+.025*(1-(x/h.x)**2)*max(0,z/h.z))
round_box('Tall upholstered shell',(0,-.251,.668),(.803,.255,.548),.099,(16,9,16),0,back)
# Inner back cushion proud of the shell. Its small pressure dents follow two
# fabric-covered tuft buttons, and the crowned edges sag asymmetrically.
def back_pad(p,h):
    x,y,z=p;f=max(0,y/h.y)
    tuft=sum(.027*math.exp(-((x-c)/.063)**2-((z-.025)/.065)**2) for c in (-.146,.146))
    return (x*(1-.09*max(0,z/h.z)),y-.057*z/h.z+.024*(1-(x/h.x)**2)*f-tuft*f,
            z+.023*(1-(x/h.x)**2)*max(0,z/h.z)+.004*sin(12*x))
round_box('Tufted inner back cushion',(0,-.091,.687),(.652,.215,.454),.083,(17,10,15),0,back_pad)
# The inner cushion and outer shell meet at a soft open seam. Keep the
# back panel clean; the only contrast piping is on the arm and seat edges.
for cx in (-.146,.146):
    # Small cloth-covered buttons sit in the depression, same red material.
    round_box('Covered back button',(cx,.002,.711),(.028,.016,.028),.007,(5,3,5),3)
# shaped side panels; their high backs support arm rolls.
for s in (-1,1):
    def panel(p,h,s=s):
        x,y,z=p;return (x+s*(.008*y/h.y+.009*max(0,z/h.z)),y,z-.052*y/h.y+.009*sin(11*y)*max(0,z/h.z))
    round_box('Upholstered side '+str(s),(s*.307,-.004,.458),(.213,.711,.319),.061,(9,16,10),0,panel)
    arm_roll(s)
# Worn removable seat cushion (olive/tan contrasting original fabric). Subtle
# saddle sag and slightly asymmetric creases on its upper surface.
def seat(p,h):
    x,y,z=p;top=max(0,z/h.z)
    sag=.026*math.exp(-((x+.015)/.19)**2-((y+.015)/.23)**2)
    wrinkle=.004*sin(26*x+9*y)*math.exp(-((y-.18)/.06)**2)
    return x,y+.008*sin(x*12)*max(0,y/h.y),z-top*sag+top*wrinkle
round_box('Loose worn seat cushion',(0,.047,.459),(.516,.576,.165),.065,(17,17,9),1,seat)
tube('Seat cushion cord',[(x,y+.047+.008*sin(12*x)*max(0,y/.288),.455) for x,y in rounded_loop(.513,.574,.064,10)],.0043,1)
# A single render mesh/material, no colliders, exact original envelope.
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join()
obj=bpy.context.object;obj.name='FP_DeepArmchair_Authored';obj.data.name='FP_DeepArmchair_Mesh'
v=obj.data.vertices
lo=Vector([min(x.co[i] for x in v) for i in range(3)])
hi=Vector([max(x.co[i] for x in v) for i in range(3)])
target_lo=Vector((-.420,-.395,0));target_hi=Vector((.420,.380,.950))
for vertex in v:
    vertex.co=Vector(tuple(target_lo[i]+(vertex.co[i]-lo[i])*(target_hi[i]-target_lo[i])/(hi[i]-lo[i]) for i in range(3)))
obj.data.update()
# Freeze triangulation explicitly; Unity does not have to choose its own.
mod=obj.modifiers.new('Triangulation','TRIANGULATE');mod.quad_method='BEAUTY';mod.ngon_method='BEAUTY'
bpy.context.view_layer.objects.active=obj;bpy.ops.object.modifier_apply(modifier=mod.name)
obj.data.calc_loop_triangles()
assert all(t.area>=1e-12 for t in obj.data.loop_triangles)
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},
    axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_space_transform=False,add_leaf_bones=False,
    bake_anim=False,path_mode='AUTO',mesh_smooth_type='FACE')
print('Authored',len(obj.data.vertices),'vertices,',len(obj.data.loop_triangles),'triangles')
