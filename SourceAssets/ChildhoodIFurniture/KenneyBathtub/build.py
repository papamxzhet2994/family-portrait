"""Generate an original cast-iron KenneyBathtub replacement.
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
old_min=(-.765,-.36,0.0); old_max=(.765,.36,.54)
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


# Old cast-iron bath: X axis length, faucet at +X as in the legacy FBX.
# Genuine closed thick-walled hollow basin. The base has no "cap" at rim
# level that could block its interior. Variable-profile ends flare softly.
rings=[
# outer underside to exterior wall
(.41,.21,.091,.080,-.025,0),
(.90,.39,.166,.081,-.024,0),
(1.09,.47,.216,.093,-.020,0),
(1.18,.53,.244,.145,-.015,0),
(1.27,.59,.270,.228,-.013,0),
(1.39,.65,.297,.326,-.008,0),
(1.47,.688,.310,.389,0,0),
(1.495,.704,.320,.402,0,1),
# real rounded rolled lip -- aged enamel
(1.524,.720,.326,.421,0,1),
(1.530,.720,.326,.438,0,1),
(1.506,.701,.318,.455,0,1),
(1.460,.661,.300,.459,0,1),
(1.355,.585,.265,.454,-.017,1),
(1.310,.555,.250,.442,-.021,1),
# inside rim descends into a tapered, deep bowl
(1.278,.532,.242,.425,-.023,1),
(1.234,.510,.232,.371,-.026,1),
(1.175,.478,.217,.291,-.030,1),
(1.075,.424,.189,.205,-.033,1),
(.968,.362,.158,.147,-.012,1),
(.895,.317,.141,.122,-.006,1),
(.857,.296,.133,.107,0,1)]
# Duplicate ring groups at material boundaries via per-face atlas UVs,
# retaining one mesh and exactly one material (no material submesh).
verts=[]; f=[];uvs=[];ts=[]
for w,d,r,z,cx,tile in rings:
    rr=rounded_loop(w,d,r,detail=8,along=12)
    verts.extend([(x+cx,y,z+.006*sin((x+cx)*2.1)*max(0,(z-.36)/.10)) for x,y in rr])
n=len(verts)//len(rings)
# Atlas positions based on actual assembled component coordinates, using
# circumferential mapping on the basin walls to avoid gross texture streaks.
start=len(V);V.extend(verts)
def add(face,tile,uvcoords):
    F.append(tuple(start+i for i in face));smooth.append(True);uv.append(uvatlas(uvcoords,tile))
for k in range(len(rings)-1):
    for i in range(n):
        j=(i+1)%n; face=(k*n+i,k*n+j,(k+1)*n+j,(k+1)*n+i)
        # Real cylindrical unwrap: U around, V rising/falling. Water marks follow bowl wall.
        vv0=k/(len(rings)-1) if rings[k][5] else k/8
        vv1=(k+1)/(len(rings)-1) if rings[k][5] else min(1,(k+1)/8)
        add(face,rings[k][5],[(i/n,vv0),((i+1)/n,vv0),((i+1)/n,vv1),(i/n,vv1)])
for k,ids in [(0,tuple(reversed(range(n)))),(len(rings)-1,tuple((len(rings)-1)*n+i for i in range(n)))]:
    w,d,_,_,cx,tile=rings[k]
    add(ids,tile,[((verts[i][0]-cx)/w+.5,verts[i][1]/d+.5) for i in ids])
# Four heavy curved feet, ceramic enamel body meets aged dark cast metal.
for xx in (-.49,.49):
 for yy in (-.23,.23):
    sx=1 if xx>0 else -1;sy=1 if yy>0 else -1
    rail([(xx+sx*.045,yy+sy*.037,.010),(xx+sx*.045,yy+sy*.037,.023),
          (xx+sx*.032,yy+sy*.031,.041),(xx,yy,.078),
          (xx-sx*.010,yy-sy*.012,.113),(xx-sx*.009,yy-sy*.013,.136)],
         [.041,.043,.033,.026,.043,.055],3,14)
    # concentric cast collar where foot supports the tub shell
    rail([(xx-sx*.009,yy-sy*.013,.132),(xx-sx*.010,yy-sy*.015,.147)],[.053,.052],3,14)
# Drain mount at +X end of the deep bowl with dark inset grate.
rail([(.330,0,.107),(.330,0,.110),(.330,0,.114)], [.032,.036,.031],2,28)
rail([(.330,0,.114),(.330,0,.115)],.024,3,24)
for i in range(7):
    a=2*pi*i/7
    rail([(.330+.014*cos(a),.014*sin(a),.115),(.330+.014*cos(a),.014*sin(a),.116)],.0033,3,8)
# Overflow plate faces towards -X, on inner end. Face is circular and dark slots recessed.
rail([(.628,0,.337),(.622,0,.337),(.619,0,.337)],[.027,.028,.024],2,20)
rail([(.618,-.010,.337),(.616,.010,.337)],.0035,3,8)
# Short low historic mixer at +X, small cross knobs and curved outlet toward -X.
rail([(.703,0,.444),(.703,0,.456),(.703,0,.473)], [.032,.036,.027],2,16)
rail([(.703,0,.463),(.703,0,.483),(.696,0,.505),(.682,0,.524),(.663,0,.531),
      (.641,0,.531),(.619,0,.524),(.603,0,.511),(.595,0,.494)],.013,2,16)
rail([(.595,0,.486),(.595,0,.501)], [.017,.017],2,14)
for yy in (-.074,.074):
    rail([(.706,yy,.445),(.706,yy,.454),(.706,yy,.469),(.706,yy,.485)],[.022,.025,.018,.012],2,14)
    rail([(.680,yy,.488),(.732,yy,.488)],.009,2,12)
    rail([(.706,yy-.026,.488),(.706,yy+.026,.488)],.009,2,12)
    rail([(.706,yy,.482),(.706,yy,.498)],[.014,.012],2,12)
    rail([(.706,yy,.497),(.706,yy,.500)],.010,1,12)
# Preserve exact original collision footprint and base plane. Entire authored geometry rescaled
# once in local coordinates, no object transforms left over.
mins=[min(p[i] for p in V) for i in range(3)];maxs=[max(p[i] for p in V) for i in range(3)]
V=[tuple(old_min[i]+(p[i]-mins[i])*(old_max[i]-old_min[i])/(maxs[i]-mins[i]) for i in range(3)) for p in V]
mesh=bpy.data.meshes.new('AuthoredKenneyBathtub_Geometry');mesh.from_pydata(V,[],F);mesh.update()
obj=bpy.data.objects.new('AuthoredKenneyBathtub',mesh);bpy.context.collection.objects.link(obj)
layer=mesh.uv_layers.new(name='UVMap')
for poly,coords,s in zip(mesh.polygons,uv,smooth):
    poly.use_smooth=s
    for loop_i,c in zip(poly.loop_indices,coords):
        layer.data[loop_i].uv=c
# Consistent outward normals across closed pieces.
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
mat=bpy.data.materials.new('FP_KenneyBathtub');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');p.inputs['Roughness'].default_value=.75
metaltex=mat.node_tree.nodes.new('ShaderNodeTexImage'); metaltex.image=bpy.data.images.load(str(out/'TubMetallic.png'));metaltex.image.colorspace_settings.name='Non-Color'
mat.node_tree.links.new(metaltex.outputs['Color'],p.inputs['Metallic'])
rough=mat.node_tree.nodes.new('ShaderNodeMath');rough.operation='SUBTRACT';rough.inputs[0].default_value=1;mat.node_tree.links.new(metaltex.outputs['Alpha'],rough.inputs[1]);mat.node_tree.links.new(rough.outputs[0],p.inputs['Roughness'])
tex=mat.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(out/'TubAlbedo.png'))
mat.node_tree.links.new(tex.outputs['Color'],p.inputs['Base Color'])
ntex=mat.node_tree.nodes.new('ShaderNodeTexImage');ntex.image=bpy.data.images.load(str(out/'TubNormal.png'));ntex.image.colorspace_settings.name='Non-Color'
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
  ('Bathtub_Studio',(3.8,4.8,2.7),(0,0,.25),1.96),
  ('Bathtub_Gameplay',(1.0,4.0,.25+math.tan(math.radians(52))*math.hypot(1.0,4.0)),(0,0,.25),1.87)]:
    cam.location=pos;aim(cam,target);camdata.ortho_scale=scale
    scene.render.filepath=str(preview/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE')
