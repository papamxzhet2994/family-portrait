"""Generate an original vintage runner-cloth dining table.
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
old_min=(-.9657948,-.51346052,0.0); old_max=(.9657948,.51346052,.75000006)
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


# Long table axis X; full tabletop and legacy prop support plane .750 m.
# Beveled wooden table parts have softly shaped edges, non-boxy silhouette.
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
# Original table size 1.9316 x 1.0269 x .75. Slightly recessed side edges
# allow draping cloth without exceeding the exact legacy collider footprint.
rectshell([(1.865,.936,.034,.685),(1.916,.968,.041,.690),(1.93159,.978,.046,.701),
           (1.93159,.978,.046,.727),(1.915,.964,.041,.739),(1.898,.957,.037,.746)],0,detail=5,along=6)
# Main apron boards, with a subtle bead running along lower edge, not a closed box.
for side in (-1,1):
    cube(1.69,.062,.105,(0,side*.389,.619),.013,3)
    rail([(-.825,side*.421,.583),(.825,side*.421,.583)],.009,3,10)
    cube(.067,.755,.105,(side*.831,0,.619),.012,3)
    rail([(side*.864,-.367,.583),(side*.864,.367,.583)],.008,3,10)
# Four lathe-turned timber legs, with squared shoulders, heavy curves and
# hand-turned ankle details. Slender taper at foot creates depth/shadows.
for xx in (-.826,.826):
 for yy in (-.374,.374):
    cube(.117,.117,.127,(xx,yy,.612),.015,0)
    rail([(xx,yy,z) for z in (.004,.013,.028,.049,.077,.102,.127,.165,.211,.285,.368,.445,.495,.521,.550,.565)],
         [.026,.036,.034,.023,.023,.032,.039,.037,.032,.031,.034,.041,.048,.045,.045,.050],0,18)
    rail([(xx,yy,z) for z in (.515,.531,.545)],[.046,.055,.049],3,16)
    rail([(xx,yy,z) for z in (.124,.137,.148)],[.038,.042,.037],3,14)
    # mortise-and-tenon plug ends, visible at the apron shoulder
    rail([(xx,yy+(.058 if yy>0 else -.058),.617),(xx,yy+(.064 if yy>0 else -.064),.617)],.012,3,10)
# Runner cloth occupies the original central 1.25m band across the full
# table depth and falls over the front/back. Cloth top beneath props
# remains flat at .75, with wrinkles concentrated in the suspended edges.
nx=38
# Uniform sampling on vertical falls, high density near curved roll.
rows=[(-1,r) for r in [1,.93,.84,.73,.60,.48,.36,.25,.16,.09,.04,0]]
rows.extend([(0,r) for r in [-.45,-.36,-.28,-.20,-.10,0,.10,.20,.28,.36,.45]])
rows.extend([(1,r) for r in [0,.04,.09,.16,.25,.36,.48,.60,.73,.84,.93,1]])
ny=len(rows)-1;stride=nx+1
def cloth_xyz(i,j):
    u=-1+2*i/nx;sgn,r=rows[j]
    # Slightly unequal drape lengths at opposite sides.
    x=.641*u
    if sgn==0:
        edge=(abs(r)/.45)**8
        # The table is flat at the existing prop support height.
        return (x+.004*sin(r*7)*abs(u)**8,r,.75-.0016*edge*(.5+.5*sin(u*6)))
    # Contact area rolls over a solid rounded tabletop, free part undulates.
    x+=.010*sin(3.2*r+u*5.2)*abs(u)**8*r+.006*sgn*r*u
    wav=(.5+.5*sin(u*18+sgn*.6))*.018*r**.9 + .008*sin(u*29+r*5)*r
    y=sgn*(.469+.039*(1-math.exp(-r*60))+.003*r+wav*.26)
    # Cloth hem drops .19-.23m with larger soft irregular pleats.
    fold=.018*sin(u*15+.8*sgn)*r**1.4+.009*cos(u*27-r*6)*r**1.2
    z=.748-.208*(r**1.05)-.015*sgn*r+fold
    return (x,y,z)
vs=[cloth_xyz(i,j) for j in range(ny+1) for i in range(nx+1)]
offset=len(vs)
for j in range(ny+1):
 for i in range(nx+1):
    x,y,z=vs[j*stride+i];sgn,r=rows[j]
    # Thin actual fabric shell: thickness follows the cloth fall direction.
    vs.append((x,y-.0033*sgn*min(1,r*7) if sgn else y,z-.0035*(1-min(1,r*7))-.001))
fs=[];uvcoords=[]
def cloth_face(ids):
    fs.append(tuple(ids))
    uvcoords.append([((i%offset)%stride/nx,((i%offset)//stride)/ny) for i in ids])
for j in range(ny):
 for i in range(nx):
    a=j*stride+i;b=a+1;c=b+stride;d=a+stride
    cloth_face((a,b,c,d));cloth_face((d+offset,c+offset,b+offset,a+offset))
edge=list(range(stride))+[j*stride+nx for j in range(1,ny+1)]+[ny*stride+i for i in range(nx-1,-1,-1)]+[j*stride for j in range(ny-1,0,-1)]
for i,a in enumerate(edge):
    b=edge[(i+1)%len(edge)];cloth_face((b,a,a+offset,b+offset))
start=len(V);V.extend(vs)
for face,coords in zip(fs,uvcoords):
    F.append(tuple(start+i for i in face));smooth.append(True);uv.append(uvatlas(coords,1))
# Rolled, sewn hem along original cloth perimeter: gently varying length.
# The fringe is part of the hem, no extra floating props or collider changes.
hem=[(vs[k][0],vs[k][1],vs[k][2]-.0032) for k in edge]
tube(hem,.0027,2,6)
# Preserve exact original collision footprint and base plane. Entire authored geometry rescaled
# once in local coordinates, no object transforms left over.
mins=[min(p[i] for p in V) for i in range(3)];maxs=[max(p[i] for p in V) for i in range(3)]
V=[tuple(old_min[i]+(p[i]-mins[i])*(old_max[i]-old_min[i])/(maxs[i]-mins[i]) for i in range(3)) for p in V]
mesh=bpy.data.meshes.new('AuthoredKenneyTableclothTable_Geometry');mesh.from_pydata(V,[],F);mesh.update()
obj=bpy.data.objects.new('AuthoredKenneyTableclothTable',mesh);bpy.context.collection.objects.link(obj)
layer=mesh.uv_layers.new(name='UVMap')
for poly,coords,s in zip(mesh.polygons,uv,smooth):
    poly.use_smooth=s
    for loop_i,c in zip(poly.loop_indices,coords):
        layer.data[loop_i].uv=c
# Consistent outward normals across closed pieces.
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
mat=bpy.data.materials.new('FP_KenneyTableclothTable');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');p.inputs['Roughness'].default_value=.75
metaltex=mat.node_tree.nodes.new('ShaderNodeTexImage'); metaltex.image=bpy.data.images.load(str(out/'TableMetallic.png'));metaltex.image.colorspace_settings.name='Non-Color'
mat.node_tree.links.new(metaltex.outputs['Color'],p.inputs['Metallic'])
rough=mat.node_tree.nodes.new('ShaderNodeMath');rough.operation='SUBTRACT';rough.inputs[0].default_value=1;mat.node_tree.links.new(metaltex.outputs['Alpha'],rough.inputs[1]);mat.node_tree.links.new(rough.outputs[0],p.inputs['Roughness'])
tex=mat.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(out/'TableAlbedo.png'))
mat.node_tree.links.new(tex.outputs['Color'],p.inputs['Base Color'])
ntex=mat.node_tree.nodes.new('ShaderNodeTexImage');ntex.image=bpy.data.images.load(str(out/'TableNormal.png'));ntex.image.colorspace_settings.name='Non-Color'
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
  ('TableclothTable_Studio',(3.6,4.8,2.75),(0,0,.38),2.38),
  ('TableclothTable_Gameplay',(1.2,4.5,.38+math.tan(math.radians(52))*math.hypot(1.2,4.5)),(0,0,.38),2.35)]:
    cam.location=pos;aim(cam,target);camdata.ortho_scale=scale
    scene.render.filepath=str(preview/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE')
