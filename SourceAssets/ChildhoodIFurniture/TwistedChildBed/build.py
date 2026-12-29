"""Generate an original nightmare bent child bed preserving legacy deformation.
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
old_min=(-.52697140,-.96962893,.00754737); old_max=(.52693784,1.01800120,.93230373)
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


# SourceAssets/Environment/Stage04/belongings.py defines this composition:
# dark oak base, mattress, distorted bedspread and four twisted rusty rail posts.
# Blender negative Y = head; head +X has the high crest, -X is lower.
# Foot -X is tall, +X low. The bed has no unrelated pillow or attached rabbit.
def smoothpath(points,steps=6):
    p=[Vector(x) for x in points];out=[]
    for i in range(len(p)-1):
        a,b,c,d=p[max(0,i-1)],p[i],p[i+1],p[min(len(p)-1,i+2)]
        for j in range(steps):
            t=j/steps;t2=t*t;t3=t*t2
            q=.5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t2+(-a+3*b-3*c+d)*t3)
            out.append(tuple(q))
    out.append(tuple(p[-1]));return out
# Slight lateral twist to the underlying dark wooden frame,
# pronounced asymmetry concentrated in the ends and metalwork.
def bend(p):
    x,y,z=p
    return (x*(1-.09*math.exp(-((y+.22)/.46)**2))+.058*sin(y*2.9)+.035*y*(x/.45),
            y+.035*sin(x*5.2)*(y/.95),z+.055*sin(y*2.7)*x/.45-.025*cos(y*3)-.015*math.exp(-((y-.28)/.38)**2))
def panel(w,d,h,center,r):
    vs=[];fs=[]
    profile=[(.94,-.5),(.99,-.42),(1.,-.28),(1.,.28),(.99,.42),(.94,.5)]
    loop=rounded_loop(w,d,r,detail=4,along=7);n=len(loop)
    for s,z in profile:
        vs.extend([bend((center[0]+s*x,center[1]+s*y,center[2]+h*z)) for x,y in loop])
    for k in range(len(profile)-1):
        for i in range(n):
            j=(i+1)%n;fs.append((k*n+i,k*n+j,(k+1)*n+j,(k+1)*n+i))
    fs.append(tuple(reversed(range(n))));fs.append(tuple((len(profile)-1)*n+i for i in range(n)))
    append_mesh(vs,fs,3,True)
panel(.899,1.849,.176,(0,.02,.303),.085)
# Recessed carved trim along wooden frame follows its warped axis.
for side in (-1,1):
    for z in (.243,.350):
        p=[bend((side*.445,-.82+1.68*i/16,z)) for i in range(17)]
        rail(p,.009,3,8)
# Bent weathered metal posts with separate foot caps and heavy socket collars.
# Coordinates deliberately follow measured legacy corner direction.
for sx,sy,top in [(-1,-1,.662),(1,-1,.872),(-1,1,.764),(1,1,.600)]:
    xx=sx*.425; yy=sy*(.948 if sy>0 else .897)
    tipy=sy*(.984 if sy>0 else .895)
    raw=[(xx,yy,.028),(xx+sx*.025,yy+sy*.020,.105),
         (xx+sx*.097,yy+sy*.038,.279),(xx+sx*.075,yy+sy*.035,.410),
         (xx-sx*.021,yy-sy*.040,(top+.410)*.5),
         (sx*.363,tipy,top-.035)]
    path=smoothpath(raw,7)
    rail(path,[.025+.006*sin(pi*i/(len(path)-1)) for i in range(len(path))],2,14)
    rail([(xx,yy,.009),(xx,yy,.021),(xx,yy,.045)],[.035,.037,.031],2,14)
    # Pitted, rounded iron endcaps; no pristine finials.
    rail([(sx*.363,tipy,z) for z in (top-.047,top-.034,top-.021,top-.009,top)],
       [.030,.037,.038,.027,.008],2,14)
    # Curved post collar at warped side frame
    rail([path[14],path[15],path[16]],.039,2,12)
# Irregular head rail rises sharply to the right of center, then slopes
# down the left. Foot rail follows the opposite diagonal.
head=[(-.363,-.895,.634),(-.265,-.951,.674),(-.180,-.951,.651),(-.043,-.817,.813),
      (.090,-.812,.910),(.227,-.884,.892),(.363,-.895,.848)]
foot=[(-.363,.984,.743),(-.234,.993,.731),(-.098,.986,.672),(.038,.978,.602),
      (.207,.965,.585),(.363,.984,.575)]
for pts in (head,foot):
    path=smoothpath(pts,8)
    rail(path,.024,2,14)
    # two bent spindles echo the crooked frame without hiding the silhouette.
    for t,bx in [(.29,-.16),(.72,.18)]:
        end=path[min(len(path)-1,round(t*(len(path)-1)))]
        sy=1 if end[1]>0 else -1
        stem=[(bx,sy*.883,.363),(bx+.025*sy,sy*.912,.464),
              (bx-.030*sy,(end[1]+sy*.9)/2,end[2]-.10),end]
        if end[2]>.5:rail(smoothpath(stem,5),.014,2,12)
# Mattress as individually modelled padded ticking; apply slight warping
# to its outer silhouette. The central rabbit support lies on the quilt.
before=len(V)
cushion(.863,1.778,.168,(0,.02,.423),.103,style=0,sag=.040,pucker=.014)
for i in range(before,len(V)):V[i]=bend(V[i])
for z in (.351,.486):
    loop=rounded_loop(.847,1.758,.071,detail=4,along=6)
    tube([bend((x,y+.02,z)) for x,y in loop],.0042,0,6)
# Tattered bedspread shell, directed soft longitudinal bunches and an
# uneven turned-back hem. Fine seam follows actual fabric outline.
nx=31;ny=34;stride=nx+1
def cloth_xyz(i,j,bottom=False):
    u=-1+2*i/nx;v=-1+2*j/ny
    # Stronger crooked blanket: diagonal pulled-back head hem and
    # one real gravity-driven overhang on the camera-facing +X side.
    drape=max(0,(abs(u)-.72)/.28)
    x=.433*u*(1-.035*v**8)+.016*sin(v*5.7+.3)*abs(u)**5
    x+=math.copysign(.040*drape,u)
    if abs(u)>.82: x=math.copysign(.400+.098*((abs(u)-.82)/.18),u)+.005*sin(v*9)
    y=.115+.735*v+.070*u*(max(0,-v)**4)+.034*sin(3.2*u+.7)*abs(v)**8
    fold=.034*sin(v*8.9+u*7.0)+.017*sin(v*18.4-u*11.1)
    fold*=.35+.65*abs(u)**1.5
    q=max(0,(max(abs(u),abs(v))-.71)/.29)
    z=.559+fold+.021*sin(v*pi)-.050*q*q
    # A palpable soft diagonal fold where the blanket has slipped.
    ridge=.038*math.exp(-((v+.64-.29*u)/.104)**2)*(1-.28*u)
    z+=ridge
    bx,by,uz=bend((x,y,.507))
    # Head/foot hems remain above mattress, side roll carries the fabric
    # visibly beyond its edge before lowering into irregular hanging folds.
    drop=max(0,min(1,(abs(x)-.447)/.052))
    dropheight=.140 if u>0 else .058
    z=max(z,uz+.012-dropheight*drop)
    if drop>0:
        # Keep the cloth outside the real compressed mattress and frame
        # across the full drape, then let its hem hang visibly down.
        z=(1-drop)*z+drop*(uz+.012-dropheight+.017*sin(v*14.8+u*7.0)+.009*cos(v*27.3))
    x,y=bx,by
    # The existing rabbit is positioned 0.17 m from bed centre. Both Z
    # signs are maintained flat under its actual footprint.
    sup=max(0,min(1,(.29-abs(x))/.12))*max(0,min(1,(.37-abs(y))/.12))
    sup=sup*sup*(3-2*sup)
    # Compensate later full-bed bounds normalization after all meshes.
    z=z*(1-sup)+.570*sup
    if bottom:z-=.016
    return (x,y,z)
vs=[cloth_xyz(i,j) for j in range(ny+1) for i in range(nx+1)]
offset=len(vs)
vs.extend([cloth_xyz(i,j,True) for j in range(ny+1) for i in range(nx+1)])
fs=[]
for j in range(ny):
 for i in range(nx):
    a=j*stride+i;b=a+1;c=b+stride;d=a+stride
    fs.append((a,b,c,d));fs.append((d+offset,c+offset,b+offset,a+offset))
edge=list(range(stride))+[j*stride+nx for j in range(1,ny+1)]+[ny*stride+i for i in range(nx-1,-1,-1)]+[j*stride for j in range(ny-1,0,-1)]
for i,a in enumerate(edge):
    b=edge[(i+1)%len(edge)];fs.append((b,a,a+offset,b+offset))
clothStart=len(V)
start=len(V);V.extend(vs)
for face in fs:
    F.append(tuple(start+i for i in face))
    smooth.append(True)
    uv.append(uvatlas([(((i%offset)%stride)/nx,((i%offset)//stride)/ny) for i in face],1))
tube([(vs[k][0],vs[k][1],vs[k][2]-.007) for k in edge],.004,0,6)
# Preserve exact original collision footprint and base plane. Entire authored geometry rescaled
# once in local coordinates, no object transforms left over.
mins=[min(p[i] for p in V) for i in range(3)];maxs=[max(p[i] for p in V) for i in range(3)]
V=[tuple(old_min[i]+(p[i]-mins[i])*(old_max[i]-old_min[i])/(maxs[i]-mins[i]) for i in range(3)) for p in V]
# Post-normalization correction of flat rabbit support, blend into the folds.
for i in range(clothStart,clothStart+len(vs)):
    xx,yy,zz=V[i]
    su=max(0,min(1,(.30-abs(xx))/.12))*max(0,min(1,(.38-abs(yy))/.12))
    su=su*su*(3-2*su)
    if i>=clothStart+offset:
        desired=.571-.016
    else:
        desired=.571
    V[i]=(xx,yy,zz+(desired-zz)*su)
mesh=bpy.data.meshes.new('AuthoredTwistedChildBed_Geometry');mesh.from_pydata(V,[],F);mesh.update()
obj=bpy.data.objects.new('AuthoredTwistedChildBed',mesh);bpy.context.collection.objects.link(obj)
layer=mesh.uv_layers.new(name='UVMap')
for poly,coords,s in zip(mesh.polygons,uv,smooth):
    poly.use_smooth=s
    for loop_i,c in zip(poly.loop_indices,coords):
        layer.data[loop_i].uv=c
# Consistent outward normals across closed pieces.
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
mat=bpy.data.materials.new('FP_TwistedChildBed');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');p.inputs['Roughness'].default_value=.75
metaltex=mat.node_tree.nodes.new('ShaderNodeTexImage'); metaltex.image=bpy.data.images.load(str(out/'TwistedBedMetallic.png'));metaltex.image.colorspace_settings.name='Non-Color'
mat.node_tree.links.new(metaltex.outputs['Color'],p.inputs['Metallic'])
rough=mat.node_tree.nodes.new('ShaderNodeMath');rough.operation='SUBTRACT';rough.inputs[0].default_value=1;mat.node_tree.links.new(metaltex.outputs['Alpha'],rough.inputs[1]);mat.node_tree.links.new(rough.outputs[0],p.inputs['Roughness'])
tex=mat.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(out/'TwistedBedAlbedo.png'))
mat.node_tree.links.new(tex.outputs['Color'],p.inputs['Base Color'])
ntex=mat.node_tree.nodes.new('ShaderNodeTexImage');ntex.image=bpy.data.images.load(str(out/'TwistedBedNormal.png'));ntex.image.colorspace_settings.name='Non-Color'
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
  ('TwistedChildBed_V2_Studio',(3.5,4.3,2.65),(0,0,.47),2.48),
  ('TwistedChildBed_V2_Gameplay',(1.2,4.0,.47+math.tan(math.radians(52))*math.hypot(1.2,4.0)),(0,0,.47),2.52)]:
    cam.location=pos;aim(cam,target);camdata.ortho_scale=scale
    scene.render.filepath=str(preview/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE')
