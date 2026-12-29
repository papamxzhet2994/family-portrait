"""Generate the detailed, grounded IronChildBed in the Stage04 coordinate system.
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
old_min=(-.41244897,-.43163273,0.0); old_max=(.41244897,.43163273,.94000006)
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
    return [((tile%2+(.02+.96*u))*.5,(tile//2+(.02+.96*v))*.5) for u,v in vals]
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


# Sink cabinet. +Y front, negative Y backs against wall. Low feet and plinth,
# solid oak doors with rounded inset panels, aged steel handles.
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
    rectshell([(w*.97,d*.97,r*.8,-h/2),(w,d,r,-h/2+min(.009,h/5)),(w,d,r,h/2-min(.009,h/5)),(w*.97,d*.97,r*.8,h/2)],tile,center,3,2)
# Recessed plinth, short square feet, sides, thick wood frame.
cube(.73,.73,.11,(0,0,.076),.029,3)
for xx in (-.319,.319):
 for yy in (-.311,.311):
    cube(.082,.083,.086,(xx,yy,.043),.016,0)
for xx in (-.369,.369): cube(.038,.755,.57,(xx,-.013,.355),.014,0)
cube(.704,.040,.57,(0,-.37,.355),.011,0)
cube(.709,.702,.055,(0,-.013,.093),.016,0)
for yy in (-.369,.369): cube(.775,.038,.040,(0,yy,.648),.013,3)
for xx in (-.369,.369): cube(.038,.710,.040,(xx,-.004,.648),.012,3)
# Front is two recessed panel doors, generous stiles and rails.
for x in (-.195,.195):
    cube(.357,.048,.500,(x,.374,.355),.019,3)
    cube(.344,.036,.486,(x,.396,.355),.020,0)
    # recessed central panel with bevelled chamfer at frame edge
    cube(.267,.020,.391,(x,.414,.355),.013,3)
    cube(.245,.023,.369,(x,.419,.355),.012,0)
    # vertical rod pull with curved ends, close to central seam
    hx=x+(.120 if x<0 else -.120);y=.434
    rail([(hx,y,.311),(hx,y+.015,.311),(hx,y+.025,.324),
          (hx,y+.026,.403),(hx,y+.017,.417),(hx,y,.417)],.011,2,12)
    for z in (.311,.417):
        rail([(hx,y-.005,z),(hx,y+.003,z)],.017,2,12)
# Enamel deep utility sink: rolled rim, broad rim deck, sloping round-rectangle
# cavity with genuine volume and drain at the bottom. No solid slab blocking cavity.
def basin():
    # z=0.67 cabinet top; rear deck has extra clearance for taps.
    # Ring-to-ring loft uses identical topology; center shifts toward front.
    rings=[(.070,.070,.031,.511,.066),
           (.210,.164,.043,.514,.066),
           (.400,.334,.085,.520,.066),
           (.495,.434,.09,.525,.066),
           (.570,.497,.09,.550,.066),
           (.645,.578,.085,.672,.066),
           (.795,.796,.038,.655,0.0),
           (.825,.832,.047,.678,0.0),
           (.825,.832,.047,.696,0.0),
           (.812,.817,.044,.714,0.0),
           (.793,.795,.041,.716,0.0),
           (.665,.596,.080,.716,.066),
           (.643,.574,.082,.707,.066),
           (.626,.553,.081,.692,.066),
           (.570,.497,.09,.568,.066),
           (.495,.434,.09,.543,.066),
           (.400,.334,.085,.538,.066),
           (.210,.164,.043,.532,.066),
           (.070,.070,.031,.529,.066)]
    vs=[];fs=[]
    for w,d,r,z,cy in rings:
        vs.extend([(x,y+cy,z) for x,y in rounded_loop(w,d,r,5,3)])
    n=len(vs)//len(rings)
    for k in range(len(rings)-1):
        for i in range(n):
            j=(i+1)%n;fs.append((k*n+i,k*n+j,(k+1)*n+j,(k+1)*n+i))
    fs.append(tuple(reversed(range(n))))
    fs.append(tuple((len(rings)-1)*n+i for i in range(n)))
    append_mesh(vs,fs,1,True)
basin()
# Drain flange and inset dark plug hole. Low, readable chrome fitting.
rail([(0,.066,.530),(0,.066,.534),(0,.066,.537)], [.037,.041,.034],2,24)
rail([(0,.066,.538),(0,.066,.541)],.025,3,22)
# Perforations suggested by six individual dark drain holes recessed inside flange.
for i in range(6):
    a=2*pi*i/6
    rail([(.016*cos(a),.066+.016*sin(a),.541),(.016*cos(a),.066+.016*sin(a),.542)],.0037,3,8)
# Subtle overflow opening on rear wall, aged trim and drain slot.
cube(.060,.014,.026,(0,-.215,.667),.008,2)
cube(.042,.015,.013,(0,-.207,.667),.004,3)
# Cast vintage faucet with hooked neck, turned base, compact crosshead knobs.
rail([(0,-.300,z) for z in (.716,.723,.735,.744,.76)],[.038,.041,.034,.027,.023],2,16)
# Flow tube rises and sweeps toward basin in smooth arc
points=[(0,-.300,.752),(0,-.300,.82),(0,-.300,.847)]
for i in range(1,17):
    a=pi*i/16
    points.append((0,-.210-.090*cos(a),.847+.074*sin(a)))
points.extend([(0,-.120,.829),(0,-.120,.811)])
rail(points,.017,2,16)
rail([(0,-.120,.808),(0,-.120,.825)],[.021,.020],2,14)
for xx in (-.15,.15):
    rail([(xx,-.3,z) for z in (.716,.727,.742,.755,.775)],[.037,.038,.026,.018,.019],2,14)
    rail([(xx-.046,-.300,.784),(xx,.300*-1,.784),(xx+.046,-.300,.784)],.012,2,12)
    rail([(xx,-.346,.784),(xx,-.300,.784),(xx,-.254,.784)],.012,2,12)
    rail([(xx,-.300,.775),(xx,-.300,.802)], [.020,.018],2,12)
    rail([(xx,-.300,.803),(xx,-.300,.806)],.013,1,12)
# Preserve exact original collision footprint and base plane. Entire authored geometry rescaled
# once in local coordinates, no object transforms left over.
mins=[min(p[i] for p in V) for i in range(3)];maxs=[max(p[i] for p in V) for i in range(3)]
V=[tuple(old_min[i]+(p[i]-mins[i])*(old_max[i]-old_min[i])/(maxs[i]-mins[i]) for i in range(3)) for p in V]
mesh=bpy.data.meshes.new('AuthoredKenneyKitchenSink_Geometry');mesh.from_pydata(V,[],F);mesh.update()
obj=bpy.data.objects.new('AuthoredKenneyKitchenSink',mesh);bpy.context.collection.objects.link(obj)
layer=mesh.uv_layers.new(name='UVMap')
for poly,coords,s in zip(mesh.polygons,uv,smooth):
    poly.use_smooth=s
    for loop_i,c in zip(poly.loop_indices,coords):
        layer.data[loop_i].uv=c
# Consistent outward normals across closed pieces.
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
mat=bpy.data.materials.new('FP_KenneyKitchenSink');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');p.inputs['Roughness'].default_value=.75
metaltex=mat.node_tree.nodes.new('ShaderNodeTexImage'); metaltex.image=bpy.data.images.load(str(out/'SinkMetallic.png'));metaltex.image.colorspace_settings.name='Non-Color'
mat.node_tree.links.new(metaltex.outputs['Color'],p.inputs['Metallic'])
rough=mat.node_tree.nodes.new('ShaderNodeMath');rough.operation='SUBTRACT';rough.inputs[0].default_value=1;mat.node_tree.links.new(metaltex.outputs['Alpha'],rough.inputs[1]);mat.node_tree.links.new(rough.outputs[0],p.inputs['Roughness'])
tex=mat.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(out/'SinkAlbedo.png'))
mat.node_tree.links.new(tex.outputs['Color'],p.inputs['Base Color'])
ntex=mat.node_tree.nodes.new('ShaderNodeTexImage');ntex.image=bpy.data.images.load(str(out/'SinkNormal.png'));ntex.image.colorspace_settings.name='Non-Color'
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
  ('KitchenSink_Studio',(2.2,3.8,2.6),(0,0,.45),1.52),
  ('KitchenSink_Gameplay',(1.2,3.0,.45+math.tan(math.radians(52))*math.hypot(1.2,3.0)),(0,0,.45),1.58)]:
    if "--gameplay-only" in sys.argv and name.endswith("Studio"): continue
    cam.location=pos;aim(cam,target);camdata.ortho_scale=scale
    scene.render.filepath=str(preview/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE')
