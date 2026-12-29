"""Generate an original vintage dual tape editing console.
Blender 4.3: blender -b --python build.py -- <output dir>
All upholstery is a closed custom mesh with shaped padding and seam piping.
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector, Matrix
from math import sin,cos,pi
out=Path(sys.argv[sys.argv.index('--')+1])
bpy.ops.wm.read_factory_settings(use_empty=True)
V=[]; F=[]; uv=[]; smooth=[]
# Original divan bounds from reimport, XY floor with +Y as front.
old_min=(-.61,-.289999872,-.001480727); old_max=(.61,.290000111,.920000076)
def rounded_loop(w,d,r,detail=3,along=4):
    hx,hy=w/2,d/2;r=min(r,hx*.8,hy*.8)
    centers=[(hx-r,hy-r),(-hx+r,hy-r),(-hx+r,-hy+r),(hx-r,-hy+r)]
    out=[]
    for i,(cx,cy) in enumerate(centers):
        a0=i*pi/2
        for k in range(detail+1):
            a=a0+pi/2*k/detail
            out.append((cx+r*cos(a),cy+r*sin(a)))
        ncx,ncy=centers[(i+1)%4]
        ex,ey=out[-1]; nx,ny=ncx+r*cos(a0+pi/2),ncy+r*sin(a0+pi/2)
        for k in range(1,along):
            t=k/along;out.append((ex*(1-t)+nx*t,ey*(1-t)+ny*t))
    return out
def transform(p,center,lean):
    x,y,z=p; a=math.radians(lean)
    return (center[0]+x,center[1]+y*cos(a)-z*sin(a),center[2]+y*sin(a)+z*cos(a))
def uvatlas(vals, tile):
    # 7px gutter ensures mip filtering does not sample the neighbouring tile.
    return [((tile%4+(.025+.95*u))*.25,(tile//4+(.025+.95*v))*.5) for u,v in vals]
def append_mesh(vertices, faces, tile, do_smooth=True, texspace=None):
    """UV islands per dominant planar face on the component in local coordinates."""
    start=len(V);V.extend(vertices)
    coords=texspace if texspace is not None else vertices
    mn=[min(p[i] for p in coords) for i in range(3)];mx=[max(p[i] for p in coords) for i in range(3)]
    sz=[max(.001,mx[i]-mn[i]) for i in range(3)]
    for face in faces:
        F.append(tuple(start+i for i in face));smooth.append(do_smooth)
        pts=[Vector(coords[i]) for i in face]
        norm=(pts[1]-pts[0]).cross(pts[2]-pts[0])
        k=max(range(3),key=lambda j:abs(norm[j]))
        if k==2:a,b=0,1
        elif k==1:a,b=0,2
        else:a,b=1,2
        if tile in (2,3) and sz[b]>sz[a]*1.15: a,b=b,a
        uv.append(uvatlas([((coords[i][a]-mn[a])/sz[a],(coords[i][b]-mn[b])/sz[b]) for i in face],tile))
def tube(points,radius,tile=2,sides=6,center=(0,0,0),lean=0):
    """Continuous closed piping stitched along the cushion's perimeter."""
    p=[Vector(x) for x in points];n=len(p);verts=[]
    for i,pt in enumerate(p):
        tangent=(p[(i+1)%n]-p[(i-1)%n]).normalized()
        up=Vector((0,0,1));side=tangent.cross(up).normalized()
        for k in range(sides):
            a=2*pi*k/sides;v=pt+radius*(cos(a)*side+sin(a)*up)
            verts.append(tuple(v))
    faces=[]
    for i in range(n):
        for k in range(sides):
            a=i*sides+k;b=((i+1)%n)*sides+k;c=((i+1)%n)*sides+(k+1)%sides;d=i*sides+(k+1)%sides
            faces.append((a,b,c,d))
    append_mesh([transform(v,center,lean) for v in verts],faces,tile,True,verts)
def cushion(w,d,h,center,r,style=0,sag=0,lean=0,seam=False,pucker=0,topflat=False):
    """A sewn rectangular foam pad: rounded sidewall, nested top rings and weight depression.
    style: atlas tile index; wood uses the same continuous bevelled topology with sag=0.
    """
    loop=rounded_loop(w,d,r,detail=2 if style==2 else 3,along=1 if style==2 else 4); n=len(loop)
    # Ring profile is a tailored bulging silhouette, not a Unity primitive.
    profile=[(.79,-.49),(.93,-.46),(.985,-.34),(1.0,-.08),(1.,.11),(.985,.31),(.94,.43),(.82,.485),(.57,.50),(.28,.50),(.075,.50)]
    if style==2:
        profile=[(.87,-.5),(1.,-.24),(1.,.24),(.87,.5)]
    elif not seam:
        profile=[(.86,-.50),(.97,-.45),(1,-.28),(1,.28),(.97,.45),(.87,.5),(.55,.50),(.18,.50)]
    verts=[]; faces=[]; rings=[]
    for idx,(s,zf) in enumerate(profile):
        ring=[]
        for i,(x,y) in enumerate(loop):
            # Smooth deformable top: real cushion depression; asymmetry is small enough to preserve fit.
            z=h*zf
            if zf>.32 and sag:
                depression=sag*(1-s*s)
                wrinkles=pucker*(sin(i*2*pi/7)+.33*sin(i*.91))*max(0,(s-.25))*max(0,(1.-abs(zf-.4)*6))
                z-=depression+wrinkles
                if style==0 and sag>.02: z-=.010*sin(i*1.41)*s*.75
            xx=x*s;yy=y*s
            ring.append((xx,yy,z))
            verts.append((xx,yy,z))
        rings.append(ring)
    for k in range(len(rings)-1):
        for i in range(n):
            j=(i+1)%n;faces.append((k*n+i,k*n+j,(k+1)*n+j,(k+1)*n+i))
    lo=len(verts);verts.append((0,0,-h*.5))
    hi=len(verts);verts.append((0,0,h*.5-sag))
    for i in range(n):
        j=(i+1)%n;faces.append((lo,j,i));faces.append(((len(rings)-1)*n+i,(len(rings)-1)*n+j,hi))
    append_mesh([transform(v,center,lean) for v in verts],faces,style,True,verts)
    if seam:
        # Piping follows the actual bulged edge just above midpoint.
        ring=rings[5]
        pts=[(x*1.014,y*1.014,z-.001) for x,y,z in ring]
        tube(pts,.0048,0,6,center,lean)
# Tube along a free open centerline; capped, no non-manifold cross-sections.
def rail(points, radii, tile=2, sides=12):
    pts=[Vector(p) for p in points]; verts=[]; faces=[]; n=len(pts)
    if isinstance(radii,(float,int)): radii=[radii]*n
    for i,p in enumerate(pts):
        tangent=(pts[min(n-1,i+1)]-pts[max(0,i-1)]).normalized()
        axis=Vector((0,1,0))
        if abs(axis.dot(tangent))>.97: axis=Vector((0,0,1))
        side=tangent.cross(axis).normalized(); up=side.cross(tangent).normalized()
        for k in range(sides):
            a=2*pi*k/sides; verts.append(tuple(p+radii[i]*(cos(a)*side+sin(a)*up)))
    for i in range(n-1):
        for k in range(sides):
            j=(k+1)%sides;faces.append((i*sides+k,i*sides+j,(i+1)*sides+j,(i+1)*sides+k))
    faces.append(tuple(reversed(range(sides))));faces.append(tuple(range((n-1)*sides,n*sides)))
    append_mesh(verts,faces,tile,True)



def rectshell(rings,tile,center=(0,0,0),detail=4,along=2):
    vs=[];fs=[]
    for w,d,r,z in rings:
        vs.extend([(x+center[0],y+center[1],z+center[2]) for x,y in rounded_loop(w,d,r,detail,along)])
    n=len(vs)//len(rings)
    for k in range(len(rings)-1):
        for i in range(n):
            j=(i+1)%n;fs.append((k*n+i,k*n+j,(k+1)*n+j,(k+1)*n+i))
    fs.append(tuple(reversed(range(n))))
    fs.append(tuple((len(rings)-1)*n+i for i in range(n)))
    append_mesh(vs,fs,tile,True)
def cube(w,d,h,center,r,tile):
    rectshell([(w*.97,d*.97,r*.8,-h/2),(w,d,r,-h/2+min(.007,h/5)),(w,d,r,h/2-min(.007,h/5)),(w*.97,d*.97,r*.8,h/2)],tile,center,3,2)

# Long X width, control face +Y, matching the authored room composition.
# Original table is a dark wooden deck on four inward leaning steel legs.
for sx in (-1,1):
 for sy in (-1,1):
    x=sx*.520;y=sy*.205
    rail([(x,y,.020),(x,y,.041),(x*.99,y*.99,.129),
          (x*.975,y*.96,.299),(x*.950,y*.92,.66),(x*.95,y*.92,.707)],
         [.026,.030,.026,.025,.025,.027],2,14)
    rail([(x,y,.001),(x,y,.011),(x,y,.029)],[.035,.035,.030],3,14)
    rail([(x*.978,y*.96,.26),(x*.964,y*.95,.30)],[.032,.030],4,12)
# Structural side rails and rear low stretcher. Sides left open as on original.
for x in (-.505,.505):
    cube(.067,.465,.058,(x,0,.273),.009,0)
    rail([(x,-.192,.265),(x,.192,.265)],.014,2,12)
rail([(-.505,-.197,.285),(.505,-.197,.285)],.017,2,12)
# Mitered dark oak deck with rounded fascia, not a Unity cube.
rectshell([(1.192,.551,.039,.625),(1.218,.578,.045,.635),
           (1.220,.580,.045,.660),(1.218,.578,.044,.714),
           (1.197,.555,.039,.733)],0,detail=5,along=6)
# Cabinet silhouette: vintage wood side case around both integrated units.
# Keep the rear and side body lower than final top panel; its front control
# surface subtly slopes toward the player so the front is legible at 52°.
rectshell([(1.105,.438,.032,.733),(1.143,.464,.039,.741),
           (1.150,.480,.041,.762),(1.150,.480,.041,.868),
           (1.140,.472,.038,.897),(1.113,.448,.033,.913)],0,(0,-.015,0),5,6)
# flat deck and recessed rear vent strip; existing RecordedFamilyTapes prop
# sits at y=.06 (in Blender), on .920 m top plane. Keep this entire area clear.
cube(1.116,.290,.0135,(0,.059,.91325),.018,0)
cube(1.116,.080,.0135,(0,-.214,.91325),.018,0)
cube(.687,.102,.011,(0,-.127,.910),.017,3)
for x in (-.438,.438):
    cube(.223,.111,.0135,(x,-.128,.91325),.015,0)
for i in range(10):
    xx=(i-4.5)*.064
    cube(.037,.095,.013,(xx,-.127,.913),.008,2)
# Far rear panel with recessed power socket and vents (no brand/text copy).
cube(1.040,.015,.145,(0,-.251,.810),.014,1)
for x in (-.47,.47):
    rail([(x,-.260,.78),(x,-.265,.78)],.009,4,12)
# front interface on +Y. Build geometry in local frontal coords and apply
# a small rotation around X after forming it: upper edge recedes 6mm;
# control faces from y=.235 to +.287 remain within original depth.
def frontwarp(start):
    for i in range(start,len(V)):
        x,y,z=V[i]
        V[i]=(x,y-.20*(z-.810),z)
def frontbox(w,d,h,center,r,tile):
    b=len(V);cube(w,d,h,center,r,tile);frontwarp(b)
def frontrod(points,radii,tile,sides=16):
    b=len(V);rail(points,radii,tile,sides);frontwarp(b)
# Broad black fascia band; two visibly separate tape editing channels.
frontbox(1.066,.022,.174,(0,.238,.812),.015,1)
for sx in (-1,1):
    x=sx*.277
    # panel assembly housing, gently rolled aluminum surround
    frontbox(.466,.020,.117,(x,.254,.830),.016,4)
    frontbox(.445,.018,.104,(x,.265,.830),.013,3)
    # Cassette / tape window with two reel hubs. The dark glazed rectangle
    # and contrasting circles identify tape transport even at room scale.
    frontbox(.274,.006,.068,(x-.030,.276,.839),.013,6)
    for offset in (-.060,.060):
        reelx=x-.030+offset
        frontrod([(reelx,.277,.839),(reelx,.279,.839)],.0265,3,20)
        frontrod([(reelx,.280,.839),(reelx,.281,.839)],.019,4,20)
        frontrod([(reelx,.282,.839),(reelx,.283,.839)],.008,3,12)
        # three slots form a reel, not a decorative unrelated panel
        for j in range(3):
            a=2*pi*j/3
            fx=reelx+.012*cos(a);fz=.839+.012*sin(a)
            frontrod([(fx,.283,fz),(fx,.284,fz)],.0034,3,8)
    # Small VU meter / scale window to the right of tape window.
    frontbox(.080,.008,.056,(x+.153,.276,.838),.006,5)
    frontbox(.060,.006,.038,(x+.153,.280,.838),.004,6)
    # physically inset analog needle and scale marks
    frontrod([(x+.130,.283,.824),(x+.165,.283,.848)],.0024,5,8)
    for k in range(4):
        frontbox(.0035,.004,.008,(x+.134+k*.013,.284,.850),.001,5)
    # Chunky visible transport keys, one faded red record/eject key.
    for j in range(4):
        xx=x+(j-1.5)*.080
        frontbox(.062,.019,.025,(xx,.267,.760),.005,5 if j<3 else 7)
        # thin dark gap around key
        frontbox(.024,.002,.003,(xx,.277,.761),.001,1)
# Central monitoring control: rotary dial and a small recessed green lamp.
frontbox(.062,.018,.103,(0,.255,.828),.009,3)
frontrod([(0,.265,.817),(0,.281,.817)], [.022,.022],4,18)
frontrod([(0,.281,.817),(0,.285,.817)],.016,3,18)
frontbox(.021,.005,.015,(0,.268,.864),.004,6)
# Heavy cabinet corner screws, top plate service caps.
for x in (-.546,.546):
 for yy in (-.204,.181):
    rail([(x,yy,.914),(x,yy,.918)],.010,4,12)
# Preserve exact original collision footprint and base plane. Entire authored geometry rescaled
# once in local coordinates, no object transforms left over.
mins=[min(p[i] for p in V) for i in range(3)];maxs=[max(p[i] for p in V) for i in range(3)]
V=[tuple(old_min[i]+(p[i]-mins[i])*(old_max[i]-old_min[i])/(maxs[i]-mins[i]) for i in range(3)) for p in V]
mesh=bpy.data.meshes.new('AuthoredTapeEditingConsole_Geometry');mesh.from_pydata(V,[],F);mesh.update()
obj=bpy.data.objects.new('AuthoredTapeEditingConsole',mesh);bpy.context.collection.objects.link(obj)
layer=mesh.uv_layers.new(name='UVMap')
for poly,coords,s in zip(mesh.polygons,uv,smooth):
    poly.use_smooth=s
    for loop_i,c in zip(poly.loop_indices,coords):
        layer.data[loop_i].uv=c
# Consistent outward normals across closed pieces.
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
mat=bpy.data.materials.new('FP_TapeEditingConsole');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');p.inputs['Roughness'].default_value=.75
metaltex=mat.node_tree.nodes.new('ShaderNodeTexImage'); metaltex.image=bpy.data.images.load(str(out/'ConsoleMetallic.png'));metaltex.image.colorspace_settings.name='Non-Color'
mat.node_tree.links.new(metaltex.outputs['Color'],p.inputs['Metallic'])
rough=mat.node_tree.nodes.new('ShaderNodeMath');rough.operation='SUBTRACT';rough.inputs[0].default_value=1;mat.node_tree.links.new(metaltex.outputs['Alpha'],rough.inputs[1]);mat.node_tree.links.new(rough.outputs[0],p.inputs['Roughness'])
tex=mat.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(out/'ConsoleAlbedo.png'))
mat.node_tree.links.new(tex.outputs['Color'],p.inputs['Base Color'])
ntex=mat.node_tree.nodes.new('ShaderNodeTexImage');ntex.image=bpy.data.images.load(str(out/'ConsoleNormal.png'));ntex.image.colorspace_settings.name='Non-Color'
n=mat.node_tree.nodes.new('ShaderNodeNormalMap');n.inputs['Strength'].default_value=.65;mat.node_tree.links.new(ntex.outputs['Color'],n.inputs['Color']);mat.node_tree.links.new(n.outputs['Normal'],p.inputs['Normal'])
mesh.materials.append(mat)
mesh.calc_loop_triangles()
assert all(t.area>=1e-12 for t in mesh.loop_triangles)
print('mesh',len(mesh.vertices),len(mesh.loop_triangles),'min area',min(t.area for t in mesh.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True, axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,bake_anim=False, add_leaf_bones=False,object_types={'MESH'},use_mesh_modifiers=True,path_mode='RELATIVE',embed_textures=False)

# Studio previews, deliberately separate from asset export. No game/Unity claim.
import math
from mathutils import Vector
scene=bpy.context.scene
scene.render.engine='CYCLES'; scene.cycles.device='CPU';scene.cycles.samples=24
scene.cycles.use_denoising=True
scene.render.threads_mode='FIXED';scene.render.threads=2
scene.render.resolution_x=600;scene.render.resolution_y=600;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new("Preview World");scene.world.color=(.10,.10,.10)
def aim(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def area(n,pos,power,color,size):
    data=bpy.data.lights.new(n,'AREA');data.energy=power;data.color=color;data.shape='DISK';data.size=size
    o=bpy.data.objects.new(n,data);scene.collection.objects.link(o);o.location=pos;aim(o,(0,0,.7))
area('Warm window', (3,-4,5),500,(1,.82,.62),3)
area('Cool fill',(-3,1,4),380,(.58,.80,1),3)
area('Rear edge',(1,4,3),400,(.90,.94,1),2)
bpy.ops.mesh.primitive_plane_add(size=200, location=(0,0,-.002))
floor=bpy.context.object;floor.name='Studio floor'
fmat=bpy.data.materials.new('Studio slate');fmat.diffuse_color=(.073,.089,.092,1);floor.data.materials.append(fmat)
camdata=bpy.data.cameras.new('Preview camera');cam=bpy.data.objects.new('Preview camera',camdata);scene.collection.objects.link(cam);scene.camera=cam
camdata.type='ORTHO';camdata.ortho_scale=3.0
preview=out.parent.parent/'Previews'
for name,pos,target,scale in [
  ('TapeEditingConsole_Studio',(3.4,4.4,2.3),(0,0,.46),1.60),
  ('TapeEditingConsole_Gameplay',(1.1,4.2,.46+math.tan(math.radians(52))*math.hypot(1.1,4.2)),(0,0,.46),1.60)]:
    cam.location=pos;aim(cam,target);camdata.ortho_scale=scale
    scene.render.filepath=str(preview/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE')
