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
old_min=(-.551,-1.0565,0.0); old_max=(.551,1.0565,1.64)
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

# Old children's double-decker bed. Negative Y is pillow/head. The right side
# has a rounded ladder and shortened upper guard to allow access.
for y in (-.99,.99):
    for x in (-.46,.46):
        rail([(x,y,z) for z in (.018,.033,.063,.095,.35,.365,.39,.42,1.08,1.10,1.13,1.16,1.52,1.55)],
             [.030,.035,.034,.025,.025,.034,.034,.025,.025,.034,.034,.025,.025,.029],2,12)
        rail([(x,y,z) for z in (1.55,1.565,1.58,1.60,1.614,1.62,1.625)],
             [.026,.034,.037,.036,.027,.016,.004],3,12)
    # Deep curved rails on either end, with gently tapering endboard spindles.
    for z in (.73,1.48):
        points=[(-.46+.92*i/16,y,z+.065*sin(pi*i/16)) for i in range(17)]
        rail(points,.024,2,12)
        zbase=.37 if z<1 else 1.12
        rail([(-.46,y,zbase),(.46,y,zbase)],.028,2,12)
        for i in range(1,8):
            x=-.46+.92*i/8; top=z+.065*sin(pi*i/8)
            rail([(x,y,zbase+.006),(x,y,zbase+.035),(x,y,zbase+.06),
                  (x,y,(zbase+top)/2-.024),(x,y,(zbase+top)/2),
                  (x,y,(zbase+top)/2+.024),(x,y,top)],
                 [.012,.017,.011,.011,.016,.011,.014],2,10)

for z in (.36,1.105):
    for x in (-.46,.46):
        rail([(x,-.99,z),(x,.99,z)],.035,2,12)
        rail([(x,-.98,z+.056),(x,.98,z+.056)],.016,2,12)
        for y in (-.97,.97):
            rail([(x,y,z-.025),(x,y,z+.035)],.041,2,12)
    for i in range(8):
        cushion(.90,.057,.032,(0,-.856+i*.245,z+.012),.013,style=2)
    # mattress cases compressed at the centre, with worn ticking and piping.
    cushion(.90,1.91,.145,(0,0,z+.100),.072,style=0,sag=.014,pucker=.003)
    for zz in (z+.043,z+.165):
        loop=rounded_loop(.887,1.897,.067,detail=4,along=4)
        tube([(x,y,zz) for x,y in loop],.0035,0,6)

# upper bunk's back guard runs full length; front leaves opening beside ladder
for x,y1,y2 in [(-.46,-.99,.99),(.46,-.99,.26)]:
    rail([(x,y1,1.46),(x,y2,1.46)],.024,2,12)
    rail([(x,y1,1.32),(x,y2,1.32)],.018,2,12)
    count=9 if x<0 else 6
    for i in range(count):
        y=y1+(y2-y1)*i/(count-1)
        rail([(x,y,1.13),(x,y,1.46)],.012,2,10)

# curved ladder side tubes on right, easy to read from top-down camera
for y in (.39,.83):
    rail([(.515,y,.03),(.523,y,.12),(.523,y,.95),(.512,y,1.10),(.495,y,1.28),(.46,y,1.43)],
         [.026,.027,.024,.024,.026,.026],2,12)
    rail([(.515,y,.04),(.522,y,.083)],.031,3,12)
for i in range(5):
    zz=.21+i*.23
    xx=.523 if i<4 else .508
    rail([(xx,.39,zz),(xx,.83,zz)],.023,2,12)
    for y in (.4,.82):
        rail([(xx,y-.012,zz),(xx,y+.012,zz)],.032,2,12)

def blanket(base,upper):
    nx=21;ny=28; vs=[];fs=[]
    def xyz(i,j,bottom=False):
        u=i/nx*2-1; v=j/ny*2-1
        # Lower bunk: sheet thrown a little toward the open side; upper: folded head edge.
        skew=.022 if upper else -.023
        x=(.455+.018*v)*u+skew*sin(v*1.7)
        y=.18+.775*v+.019*sin(u*4.5)*(abs(v)**9)
        x+=.012*sin(v*10+u)*abs(u)**8
        edge=max(abs(u),abs(v));q=max(0,(edge-.72)/.28)
        folds=(.018*sin(u*11+v*5)+.011*sin(u*23-v*7)+.0045*sin(u*44+v*11))
        folds*=.25+.75*abs(u)**2
        ridge=.017*math.exp(-((u-.22-.30*v)/.14)**2)
        sag=.012*math.exp(-((u+.17)**2/.25+(v-.12)**2/.6))
        z=base+.072+folds+ridge-sag-.073*q*q
        z+=.032*math.exp(-((v+.82-.05*u)/.09)**2)*(1-.18*u)
        # One loose corner hanging over the open side, clear of rung geometry.
        if not upper: z-=.075*(max(0,u))**7*math.exp(-((v-.12)/.65)**2)
        if bottom: z-=.018
        return (x,y,z)
    stride=nx+1
    for j in range(ny+1):
        for i in range(nx+1):vs.append(xyz(i,j))
    offset=len(vs)
    # fully closed thin cloth shell follows drape rather than bridging folds
    for j in range(ny+1):
        for i in range(nx+1):vs.append(xyz(i,j,True))
    for j in range(ny):
      for i in range(nx):
        a=j*stride+i;b=a+1;c=b+stride;d=a+stride
        fs.append((a,b,c,d));fs.append((d+offset,c+offset,b+offset,a+offset))
    edge=list(range(stride))+[j*stride+nx for j in range(1,ny+1)]+[ny*stride+i for i in range(nx-1,-1,-1)]+[j*stride for j in range(ny-1,0,-1)]
    for i,a in enumerate(edge):
        b=edge[(i+1)%len(edge)];fs.append((b,a,a+offset,b+offset))
    append_mesh(vs,fs,1)
    tube([(vs[k][0],vs[k][1],vs[k][2]-.008) for k in edge],.0025,1,6)
for z,upper in [(.36,False),(1.105,True)]:
    blanket(z+.164,upper)
    cushion(.66,.34,.126,((.012 if upper else -.035),-.73,z+.216),.079,style=0,sag=.032,seam=True,pucker=.004,lean=(-3 if upper else 2))
# Preserve exact original collision footprint and base plane. Entire authored geometry rescaled
# once in local coordinates, no object transforms left over.
mins=[min(p[i] for p in V) for i in range(3)];maxs=[max(p[i] for p in V) for i in range(3)]
V=[tuple(old_min[i]+(p[i]-mins[i])*(old_max[i]-old_min[i])/(maxs[i]-mins[i]) for i in range(3)) for p in V]
mesh=bpy.data.meshes.new('AuthoredKenneyBunkBed_Geometry');mesh.from_pydata(V,[],F);mesh.update()
obj=bpy.data.objects.new('AuthoredKenneyBunkBed',mesh);bpy.context.collection.objects.link(obj)
layer=mesh.uv_layers.new(name='UVMap')
for poly,coords,s in zip(mesh.polygons,uv,smooth):
    poly.use_smooth=s
    for loop_i,c in zip(poly.loop_indices,coords):
        layer.data[loop_i].uv=c
# Consistent outward normals across closed pieces.
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
mat=bpy.data.materials.new('FP_KenneyBunkBed');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');p.inputs['Roughness'].default_value=.75
metaltex=mat.node_tree.nodes.new('ShaderNodeTexImage'); metaltex.image=bpy.data.images.load(str(out/'BedMetallic.png'));metaltex.image.colorspace_settings.name='Non-Color'
mat.node_tree.links.new(metaltex.outputs['Color'],p.inputs['Metallic'])
rough=mat.node_tree.nodes.new('ShaderNodeMath');rough.operation='SUBTRACT';rough.inputs[0].default_value=1;mat.node_tree.links.new(metaltex.outputs['Alpha'],rough.inputs[1]);mat.node_tree.links.new(rough.outputs[0],p.inputs['Roughness'])
tex=mat.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(out/'BedAlbedo.png'))
mat.node_tree.links.new(tex.outputs['Color'],p.inputs['Base Color'])
ntex=mat.node_tree.nodes.new('ShaderNodeTexImage');ntex.image=bpy.data.images.load(str(out/'BedNormal.png'));ntex.image.colorspace_settings.name='Non-Color'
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
  ('BunkBed_Studio',(3.7,4.7,2.7),(0,0,.80),2.95),
  ('BunkBed_Gameplay',(2.4,4.5,6.6),(0,0,.72),3.12)]:
    cam.location=pos;aim(cam,target);camdata.ortho_scale=scale
    scene.render.filepath=str(preview/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE')
