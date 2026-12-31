"""Generate an original vintage slide projector on a rolling utility cart.
Blender 4.3: blender -b --python build.py -- <output dir>
All upholstery is a closed custom mesh with shaped padding and seam piping.
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector, Matrix
from math import sin,cos,pi
import json, os
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
base=Path(os.environ['FP_PROJECT_ROOT']);assets=base/'Assets/_Game'; source=assets/'Resources/ChildhoodIFurniture/SlideProjectorCart'
bpy.ops.wm.read_factory_settings(use_empty=True)
V=[]; F=[]; uv=[]; smooth=[]
# Original divan bounds from reimport, XY floor with +Y as front.
old_min=(-.345,-.27799988,.00065323); old_max=(.345,.25500011,1.00600004)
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


# Original prop has rear controls facing +Y (player), projector lens on
# -Y at X=-.12, pointing toward the FamilySlideScreen.
# Cart width .69m, depth .533m, height 1.005m, all bounds preserved.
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
# Stamped steel caster forks, correct axles and dark worn rubber treads.
for x in (-.286,.286):
 for y in (-.205,.205):
    zz=.046
    rail([(x-.029,y,zz),(x-.027,y,zz),(x-.020,y,zz),(x+.020,y,zz),(x+.027,y,zz),(x+.029,y,zz)],
         [.032,.040,.043,.043,.040,.032],3,18)
    # Axle hub, reflectors and stamped fork cheeks distinct from rubber.
    rail([(x-.034,y,zz),(x+.034,y,zz)],.017,4,14)
    for s in (-1,1):
        xx=x+s*.028
        rail([(xx,y,zz),(xx,y+.019,.072),(xx,y+.010,.101),(x,y,.113)],.008,2,10)
        rail([(x+s*.033,y,zz),(x+s*.037,y,zz)],.012,4,12)
    rail([(x,y,.103),(x,y,.119),(x,y,.133)], [.021,.025,.021],4,14)
    # Tubular uprights, slightly flared around shelf connections.
    rail([(x,y,z) for z in (.12,.15,.197,.229,.254,.320,.645,.680,.718,.746)],
         [.024,.023,.024,.030,.023,.021,.022,.028,.026,.023],2,14)
    # Rivets/bolt caps retain the shelf on each post.
    for z in (.222,.714):
        rail([(x,y-.025,z),(x,y-.031,z)],.013,4,12)
# Lower shelf: shallow lip and one aged book/cardboard case as original.
for z in (.220,.716):
    cube(.648,.474,.045,(0,0,z),.023,0)
    # Rounded metal roll-edged perimeter gives the utility cart structure.
    ring=rounded_loop(.675,.491,.032,detail=4,along=4)
    tube([(x,y,z-.015) for x,y in ring],.012,2,8)
# Painted tubular stretcher bars (behind the visible open sides).
for y in (-.205,.205):
    rail([(-.286,y,.302),(.286,y,.302)],.014,2,12)
for x in (-.286,.286):
    rail([(x,-.205,.274),(x,.205,.274)],.014,2,12)
# Existing lower shelf carries a worn slide case / manual, not a new interactable.
cube(.382,.280,.042,(.086,.008,.263),.011,7)
cube(.391,.292,.012,(.086,.008,.288),.010,1)
cube(.388,.290,.009,(.086,.008,.242),.009,1)
cube(.028,.280,.041,(.269,.008,.264),.008,1)
head_cut=len(V)
# Two rails across the top platform; projector rubber pads above wooden top.
for xx in (-.199,.199):
 for yy in (-.132,.132):
    rail([(xx,yy,.742),(xx,yy,.754),(xx,yy,.767)],[.030,.028,.023],3,12)
# Rounded Bakelite main projector case. Dark lower molded shell,
# thin removable cover seam and raised upper ventilation housing.
rectshell([(.463,.336,.036,.761),(.490,.360,.045,.770),
           (.501,.369,.052,.795),(.501,.369,.052,.870),
           (.494,.361,.048,.899),(.467,.337,.036,.912)],1,detail=5,along=4)
loop=rounded_loop(.497,.365,.050,detail=5,along=5)
tube([(x,y,.808) for x,y in loop],.0038,3,6)
# Two bolted narrow metal case trims suggest this housing can be serviced.
for x in (-.219,.219):
    rail([(x,-.127,.884),(x,.127,.884)],.008,4,10)
# Top black slide feed/magazine block with interleaved ventilation slots.
cube(.349,.262,.064,(.022,-.024,.943),.021,3)
# Open vent appearance: a dark inset surrounded by raised ribs rather than
# a texture-only grille, legible from elevated camera.
cube(.211,.182,.010,(.068,-.031,.970),.018,3)
for i in range(7):
    x=-.020+i*.032
    cube(.010,.168,.026,(x,-.031,.983),.004,2)
# Long manual feed head on left, complete with visible slide gate and the
# horizontal stamped guide tracks. Generic paper slide (no copied image).
for yy in (-.105,.075):
    cube(.144,.017,.024,(-.106,yy,.949),.006,4)
cube(.104,.149,.018,(-.119,-.015,.973),.008,7)
# Slightly raised slide frame as integral feed mechanism (not decoration).
for xx in (-.152,-.086):
    cube(.013,.109,.013,(xx,-.015,.986),.003,7)
for yy in (-.062,.032):
    cube(.074,.015,.013,(-.119,yy,.986),.003,7)
cube(.051,.066,.007,(-.119,-.015,.991),.004,6)
# Side ventilation slats: recessed backing and punched stamped ridges.
for side in (-1,1):
    x=side*.249
    for i in range(6):
        yy=-.103+i*.039
        cube(.007,.027,.063,(x,yy,.850),.006,3)
        cube(.011,.005,.056,(x+side*.002,yy-.013,.853),.003,4)
lens_begin=len(V)
# Front lens axis: -Y, old glass is inset inside a knurled focusing rim.
lx=-.12;lz=.848
def barrel(rings,tile):
    rail([(lx,y,lz) for y,r in rings],[r for y,r in rings],tile,24)
barrel([(-.161,.066),(-.172,.081),(-.194,.080)],4)
barrel([(-.190,.078),(-.196,.084),(-.239,.084),(-.247,.080)],3)
# knurled rim ring, 24 shallow grooves, enough detail at 52 degrees
for j in range(24):
    a=2*pi*j/24
    x=lx+.082*cos(a);z=lz+.082*sin(a)
    rail([(x,-.203,z),(x,-.236,z)],.0035,3,8)
barrel([(-.241,.077),(-.248,.092),(-.261,.092),(-.263,.085)],4)
# Hollow rim geometry with genuine recessed circular glass behind lip.
def lens_ring(rings,tile):
    vs=[];fs=[];n=40
    for yy,r in rings:
        vs.extend([(lx+r*cos(2*pi*i/n),yy,lz+r*sin(2*pi*i/n)) for i in range(n)])
    for k in range(len(rings)):
        for i in range(n):
            j=(i+1)%n;kk=(k+1)%len(rings)
            fs.append((k*n+i,k*n+j,kk*n+j,kk*n+i))
    append_mesh(vs,fs,tile,True)
lens_ring([(-.263,.084),(-.269,.081),(-.278,.077),(-.278,.063),(-.268,.061),(-.263,.063)],5)
# dark glass lens, convex shallow centre catches a blue-green reflection
barrel([(-.263,.060),(-.266,.057),(-.269,.047),(-.272,.031),(-.273,.004)],6)
lens_end=len(V)
# Tiny screw heads and nameplate on the front, no real brand marks.
for x in (.12,.196):
    rail([(x,-.186,.800),(x,-.191,.800)],.008,4,10)
cube(.078,.008,.024,(.140,-.188,.879),.005,5)
# Rear controls exactly at positive Y, visible to player: rotary knob,
# toggle and generic metal control plate. Preserve original rear identity.
cube(.174,.012,.073,(.123,.186,.840),.012,3)
rail([(.158,.191,.846),(.158,.209,.846),(.158,.230,.846)], [.026,.029,.026],4,20)
rail([(.158,.229,.846),(.158,.238,.846)],.021,3,18)
cube(.025,.018,.028,(.064,.199,.831),.005,7)
# Cast vents and embossed switch label slot on rear panel.
for k in range(5):
    cube(.015,.006,.034,(-.204+k*.026,.187,.846),.004,3)
# Preserve exact original collision footprint and base plane. Entire authored geometry rescaled
# once in local coordinates, no object transforms left over.
mins=[min(p[i] for p in V) for i in range(3)];maxs=[max(p[i] for p in V) for i in range(3)]
V=[tuple(old_min[i]+(p[i]-mins[i])*(old_max[i]-old_min[i])/(maxs[i]-mins[i]) for i in range(3)) for p in V]
# Explicit Unity-local upright convention: Blender (x,y,z) -> Unity (x,z,-y).
# Actual authored transforms from ch2-faded-projection: cart yaw 168, root 2.25,0,2.35; patch 3.9,1.25,5.04.
# We turn ONLY the projector head, not the cart or the placement. Compact head sits entirely on original top shelf.
world_delta=Vector((3.9-2.25,1.25,5.04-2.35)); a=math.radians(168)
local_target=Vector((cos(a)*world_delta.x-sin(a)*world_delta.z, -(sin(a)*world_delta.x+cos(a)*world_delta.z),world_delta.y))
def fit(p): return Vector(tuple(old_min[i]+(p[i]-mins[i])*(old_max[i]-old_min[i])/(maxs[i]-mins[i]) for i in range(3)))
# Head XY reduced uniformly by 24%; not cart dimensions or height. Angle retains clearance for the rotated case.
head_scale=.76
pivot=fit((-.12,-.162,.848));pivot.x*=head_scale;pivot.y*=head_scale
T=local_target
# Projector optical axis is -Y, the focal tube is offset from the case center.
# Solve exact yaw from lens base to screen, accounting for offset from optical center.
def rz(angle):return Matrix.Rotation(angle,3,'Z')
def err(angle):
    p=rz(angle)@pivot; d=rz(angle)@Vector((0,-1,0)); q=T-p
    return d.x*q.y-d.y*q.x
angle=math.atan2(T.x,-T.y)
for i in range(20):
    derivative=(err(angle+1e-5)-err(angle-1e-5))/2e-5
    angle-=err(angle)/derivative
rot=rz(angle); lensbase=rot@pivot
assert (T-lensbase).dot(rot@Vector((0,-1,0)))>0
pitch=math.atan2(T.z-lensbase.z,math.hypot(T.x-lensbase.x,T.y-lensbase.y))
# Optical lens tube on its original flange adjusts upward without tilting the housing off its rubber pads.
# Rotation around local X sends front -Y to +Z for negative pitch.
raise_lens=Matrix.Rotation(-pitch,3,'X')
for i in range(head_cut,len(V)):
    p=Vector(V[i]);p.x*=head_scale;p.y*=head_scale
    if lens_begin <= i <lens_end:p=pivot+raise_lens@(p-pivot)
    V[i]=tuple(rot@p)
world_lens_direction=rot@raise_lens@Vector((0,-1,0))
# Lens exact physical glass center from original front vertex, vs nominal lip slightly in front for the air mesh.
raw_glass=fit((-.12,-.273,.848));raw_glass.x*=head_scale;raw_glass.y*=head_scale
lens_center=rot@(pivot+raise_lens@(raw_glass-pivot))
raw_lip=fit((-.12,-.278,.848));raw_lip.x*=head_scale;raw_lip.y*=head_scale
lens_lip=rot@(pivot+raise_lens@(raw_lip-pivot))
# Nonuniform old fit causes a few tenths of a mm center difference from analytic ray; verify exact angular direction.
assert math.degrees(world_lens_direction.angle(T-lens_lip))<.2
head_bounds=([min(v[i] for v in V[head_cut:]) for i in range(3)],[max(v[i] for v in V[head_cut:]) for i in range(3)])
print('HEAD BOUNDS',head_bounds,'old box',old_min,old_max,'target',T,'yaw',math.degrees(angle),'pitch',math.degrees(pitch))
assert head_bounds[0][0]>=old_min[0]-.004 and head_bounds[1][0]<=old_max[0]+.004
assert head_bounds[0][1]>=old_min[1]-.015 and head_bounds[1][1]<=old_max[1]+.015
mesh=bpy.data.meshes.new('AuthoredSlideProjectorCart_Geometry');mesh.from_pydata(V,[],F);mesh.update()
obj=bpy.data.objects.new('AuthoredSlideProjectorCart',mesh);bpy.context.collection.objects.link(obj)
layer=mesh.uv_layers.new(name='UVMap')
for poly,coords,s in zip(mesh.polygons,uv,smooth):
    poly.use_smooth=s
    for loop_i,c in zip(poly.loop_indices,coords):
        layer.data[loop_i].uv=c
# Consistent outward normals across closed pieces.
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
mat=bpy.data.materials.new('FP_SlideProjectorCart');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');p.inputs['Roughness'].default_value=.75
metaltex=mat.node_tree.nodes.new('ShaderNodeTexImage'); metaltex.image=bpy.data.images.load(str(source/'ProjectorMetallic.png'));metaltex.image.colorspace_settings.name='Non-Color'
mat.node_tree.links.new(metaltex.outputs['Color'],p.inputs['Metallic'])
rough=mat.node_tree.nodes.new('ShaderNodeMath');rough.operation='SUBTRACT';rough.inputs[0].default_value=1;mat.node_tree.links.new(metaltex.outputs['Alpha'],rough.inputs[1]);mat.node_tree.links.new(rough.outputs[0],p.inputs['Roughness'])
tex=mat.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(source/'ProjectorAlbedo.png'))
mat.node_tree.links.new(tex.outputs['Color'],p.inputs['Base Color'])
ntex=mat.node_tree.nodes.new('ShaderNodeTexImage');ntex.image=bpy.data.images.load(str(source/'ProjectorNormal.png'));ntex.image.colorspace_settings.name='Non-Color'
n=mat.node_tree.nodes.new('ShaderNodeNormalMap');n.inputs['Strength'].default_value=.65;mat.node_tree.links.new(ntex.outputs['Color'],n.inputs['Color']);mat.node_tree.links.new(n.outputs['Normal'],p.inputs['Normal'])
mesh.materials.append(mat)
mesh.calc_loop_triangles()
print("combined degenerate",[(t.polygon_index,t.area) for t in mesh.loop_triangles if t.area<1e-12][:20])
print('mesh',len(mesh.vertices),len(mesh.loop_triangles),'min area',min(t.area for t in mesh.loop_triangles))
# Separate assembled geometry: independent mesh objects retain world-space local basis, zero local offset.
# Do not retain the old combined FBX in the game. Both meshes preserve original texture UVs.
obj.select_set(False)
parts=[]
for name,begin,end in [('Cart',0,head_cut),('OpticalHead',head_cut,len(V))]:
    fs=[];cs=[];sm=[]; local_vertices=list(V[begin:end])
    for i,face in enumerate(F):
        if begin<=face[0]<end:
            assert all(begin<=v<end for v in face)
            if len(face)>4:
                # Convex flat cap, explicit center fan avoids floating-point collinear tessellation artifacts after optical pose.
                center=tuple(sum(V[j][a] for j in face)/len(face) for a in range(3));center_idx=len(local_vertices);local_vertices.append(center)
                center_uv=tuple(sum(x[a] for x in uv[i])/len(face) for a in range(2))
                for k,v in enumerate(face):
                    n=(k+1)%len(face);fs.append((center_idx,v-begin,face[n]-begin));cs.append((center_uv,uv[i][k],uv[i][n]));sm.append(smooth[i])
            else:fs.append(tuple(v-begin for v in face));cs.append(uv[i]);sm.append(smooth[i])
    mp=bpy.data.meshes.new(name+'_Geometry');mp.from_pydata(local_vertices,[],fs);mp.update();mp.materials.append(mat)
    uv_layer=mp.uv_layers.new(name='UVMap')
    for poly,coords,smooth_flag in zip(mp.polygons,cs,sm):
        poly.use_smooth=smooth_flag
        for k,c in zip(poly.loop_indices,coords):uv_layer.data[k].uv=c
    part=bpy.data.objects.new(name,mp);bpy.context.collection.objects.link(part)
    bpy.context.view_layer.objects.active=part;part.select_set(True);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');part.select_set(False)
    parts.append(part)
bpy.data.objects.remove(obj,do_unlink=True)
for part in parts:part.select_set(True)
bpy.context.view_layer.objects.active=parts[0]
bpy.ops.export_scene.fbx(filepath=str(out/'FadedProjector.fbx'),use_selection=True, axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,bake_anim=False,add_leaf_bones=False,object_types={'MESH'},use_mesh_modifiers=True,path_mode='RELATIVE',embed_textures=False)
report={'unit':'meter','coordinate':'Blender XYZ -> intended Unity (x,z,-y), native baker verifies handedness','cart_root_unity':[2.25,0,2.35],'cart_yaw':168,'screen_world_unity':[3.9,1.25,5.04],'target_local_blender':list(T),'optic_yaw_blender_deg':math.degrees(angle),'optic_pitch_deg':math.degrees(pitch),'lens_center_blender':list(lens_center),'lens_lip_blender':list(lens_lip),'lens_direction_blender':list(world_lens_direction),'alignment_deg':math.degrees(world_lens_direction.angle(T-lens_lip)),'parts':{},'old_collider_unity_size':[.69,.533,1.0053467],'old_collider_unity_center':[0,-.0115,.50332665],'proposed_upright_collider_size':[.69,1.0053467,.533],'proposed_upright_collider_center':[0,.50332665,.0115]}
for part in parts:
    data=part.data;data.calc_loop_triangles();co=[v.co for v in data.vertices];report['parts'][part.name]={'verts':len(co),'tris':len(data.loop_triangles),'min':[min(v[i] for v in co) for i in range(3)],'max':[max(v[i] for v in co) for i in range(3)],'material':mat.name}
(out/'model_audit.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
if '--export-only' in sys.argv:
    bpy.ops.file.pack_all();bpy.ops.wm.save_as_mainfile(filepath=str(out/'FadedProjector_Asset.blend'));sys.exit(0)
# Actual preview: old imported mesh in its authored lying orientation vs corrected asset.
bpy.ops.object.select_all(action='DESELECT'); existing=set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=str(assets/'Art/Environment/Stage04/Electronics/SlideProjectorCart.fbx'))
old_meshes=[]
oldmat=bpy.data.materials.new('Legacy household');oldmat.use_nodes=True
oldb=oldmat.node_tree.nodes.get('Principled BSDF');oldb.inputs['Roughness'].default_value=.65
oldtex=oldmat.node_tree.nodes.new('ShaderNodeTexImage');oldtex.image=bpy.data.images.load(str(assets/'Art/Environment/Childhood/Textures/Household.png'));oldmat.node_tree.links.new(oldtex.outputs['Color'],oldb.inputs['Base Color'])
for orig in [o for o in bpy.data.objects if o not in existing and o.type=='MESH']:
    m=orig.data.copy();mx=orig.matrix_world.copy();m.transform(mx);m.transform(Matrix(((1,0,0,0),(0,0,-1,0),(0,1,0,0),(0,0,0,1))))
    q=bpy.data.objects.new('Old lying direct mesh',m);bpy.context.collection.objects.link(q);m.materials.clear();m.materials.append(oldmat);old_meshes.append(q)
for o in [o for o in bpy.data.objects if o not in existing and o not in old_meshes]:bpy.data.objects.remove(o,do_unlink=True)
# Old direct mesh partly sunk or lying in game; avoid studio plane clipping it solely for clear comparison.
oldmin=min(v.co.z for o in old_meshes for v in o.data.vertices)
for o in old_meshes:o.location=(.8,.15,-oldmin)
for part in parts:part.location=(-.8,.1,0)
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=12;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2
scene.render.resolution_x=1100;scene.render.resolution_y=800;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Studio');scene.world.color=(.10,.10,.10)
def aim(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def area(name,pos,energy,color,size):
    d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=pos;aim(o,(0,0,.5))
area('Warm window',(-3,4,5),700,(1,.82,.62),5);area('Cool fill',(3,3,4),570,(.63,.8,1),3);area('Rear edge',(1,-4,4),540,(.90,.94,1),3)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002));floor=bpy.context.object;floor.name='Studio support';fm=bpy.data.materials.new('Studio slate');fm.diffuse_color=(.073,.089,.092,1);floor.data.materials.append(fm)
camdata=bpy.data.cameras.new('Preview camera');cam=bpy.data.objects.new('Preview camera',camdata);scene.collection.objects.link(cam);scene.camera=cam;camdata.type='ORTHO';camdata.ortho_scale=2.95
for name,pos,target,scale in [('Old_New_ThreeQuarter',(-2.2,5.0,2.7),(0,0,.46),2.95),('Old_New_Game52',(0,4,.46+4*math.tan(math.radians(52))),(0,0,.46),2.94)]:
    cam.location=pos;aim(cam,target);camdata.ortho_scale=scale;scene.render.filepath=str(out/(name+'.png'));
    if '--context-only' not in sys.argv:bpy.ops.render.render(write_still=True)
# Actual miniature optical context in CART LOCAL coordinates, before any Unity claim.
for o in old_meshes:o.hide_render=True
for part in parts:part.location=(0,0,0)
# Wall patch lies in the authored world XY plane; transformed into cart-local Blender coordinates.
worldright=Vector((1,0,0));across=Vector((cos(a)*worldright.x,-sin(a)*worldright.x,0))*1.425
up=Vector((0,0,.81));corners=[T-across-up,T+across-up,T+across+up,T-across+up]
ms=bpy.data.meshes.new('Blank patch mesh');ms.from_pydata(corners,[],[(0,1,2,3)]);sc=bpy.data.objects.new('Actual blank wall patch',ms);scene.collection.objects.link(sc)
white=bpy.data.materials.new('Unprinted old cloth');white.diffuse_color=(.37,.32,.24,1);white.use_nodes=True;white.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.37,.32,.24,1);ms.materials.append(white);ms.update()
# Preview only: subtle homogeneous atmospheric frustum, exact four screen corners and physical lens lip.
# Its source is an actual point over the glass; never export this preview mesh as decorative beam geometry.
near=lens_lip+world_lens_direction*.008
near_corners=[near+(c-T)*.035 for c in corners]
ms=bpy.data.meshes.new('Optical preview frustum mesh');ms.from_pydata(near_corners+corners,[],[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)])
beam=bpy.data.objects.new('PREVIEW ONLY: aligned optical air',ms);scene.collection.objects.link(beam)
bm=bpy.data.materials.new('Warm optical dust');bm.use_nodes=True;nt=bm.node_tree;nt.nodes.clear();outnode=nt.nodes.new('ShaderNodeOutputMaterial');vol=nt.nodes.new('ShaderNodeVolumePrincipled');vol.inputs['Density'].default_value=.022;vol.inputs['Color'].default_value=(.94,.76,.44,1);vol.inputs['Emission Color'].default_value=(1,.72,.38,1);vol.inputs['Emission Strength'].default_value=.18;nt.links.new(vol.outputs['Volume'],outnode.inputs['Volume']);ms.materials.append(bm)
# Actual lens halo author preview: tiny warm area emitter under glass does not export.
light=bpy.data.lights.new('PREVIEW ONLY: lens glow','POINT');light.energy=.4;light.color=(1,.69,.34);light.shadow_soft_size=.055;lo=bpy.data.objects.new('PREVIEW ONLY: lamp',light);scene.collection.objects.link(lo);lo.location=near
fm.use_nodes=True;fm.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.055,.065,.066,1)
for o in scene.objects:
    if o.type=='LIGHT' and o.name!='PREVIEW ONLY: lamp':o.data.energy*=.36
target=Vector((T.x*.47,T.y*.47,.78)); offset=Vector((4,-4,math.hypot(4,4)*math.tan(math.radians(52))));cam.location=target+offset;aim(cam,target);camdata.ortho_scale=5.65
scene.render.filepath=str(out/'ActualAlignment_Game52.png');bpy.ops.render.render(write_still=True)
for im in bpy.data.images:
    if im.source=='FILE' and not Path(bpy.path.abspath(im.filepath)).exists() and not im.packed_file:bpy.data.images.remove(im)
bpy.ops.file.pack_all();bpy.ops.wm.save_as_mainfile(filepath=str(out/'FadedProjector.blend'))
print('COMPLETE')