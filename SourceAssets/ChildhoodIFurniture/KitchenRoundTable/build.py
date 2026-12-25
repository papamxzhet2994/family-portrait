"""Rebuild old one-pedestal kitchen table. Blender metres, Z-up, no colliders."""
import bpy, math, sys, bmesh
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1]).resolve()
target=root/'Assets/_Game/Resources/ChildhoodIFurniture/KitchenRoundTable'
old=root/'Assets/_Game/Art/Environment/Stage04/Furniture/KitchenRoundTable.fbx'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(old))
pts=[o.matrix_world@v.co for o in bpy.context.scene.objects if o.type=='MESH' for v in o.data.vertices]
lo=Vector([min(p[i] for p in pts) for i in range(3)]); hi=Vector([max(p[i] for p in pts) for i in range(3)])
print("legacy bounds",lo[:],hi[:])
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_KitchenRoundTable');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');p.inputs['Roughness'].default_value=.55
tex=mat.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(target/'TableVeneer.png'))
mat.node_tree.links.new(tex.outputs['Color'],p.inputs['Base Color'])
parts=[]
regions=[(0,.5),(.5,.5),(0,0),(.5,0)]
def uv(kind,u,v):
    x,y=regions[kind]
    return (x+.014+.472*u,y+.014+.472*v)
def lathe(name, profile, kind, cap_kind=None, flute=0,n=64):
    """Ring profile with planar caps, continuous unwrapped rim grain and authored smooth normals."""
    v=[]
    for r,z in profile:
        for i in range(n):
            t=2*math.pi*i/n
            rp=r*(1+flute*math.cos(12*t))
            v.append((rp*math.cos(t),rp*math.sin(t),z))
    faces=[tuple(reversed(range(n)))]; specs=[(-1,0)]
    for h in range(len(profile)-1):
        for i in range(n):
            j=(i+1)%n;faces.append((h*n+i,h*n+j,(h+1)*n+j,(h+1)*n+i));specs.append((h,i))
    faces.append(tuple((len(profile)-1)*n+i for i in range(n)));specs.append((-2,0))
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(v,[],faces);mesh.update()
    o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o);o.data.materials.append(mat);parts.append(o)
    layer=mesh.uv_layers.new(name='UVMap').data
    rmax=max(r for r,z in profile);z0=profile[0][1];dz=max(profile[-1][1]-z0,.001)
    for f,(h,i) in zip(mesh.polygons,specs):
        f.use_smooth=h>=0
        for li in f.loop_indices:
            p=mesh.vertices[mesh.loops[li].vertex_index].co
            if h<0: layer[li].uv=uv(kind if cap_kind is None else cap_kind,.5+.5*p.x/rmax,.5+.5*p.y/rmax)
            else:
                index=mesh.loops[li].vertex_index%n
                uu=(i+(index!=i))/n; vv=(p.z-z0)/dz
                # Rotate grain 90° for the upright shaft: vertical fibers rather than bands.
                layer[li].uv=uv(kind,vv,uu) if flute else uv(kind,uu,vv)
    return o
def bracket(name,theta):
    # Tapered radial hardwood gussets, with curving under-edge and flat shoulder bearing.
    contour=[(.075,.624),(.09,.705),(.115,.722),(.33,.722),(.286,.704),(.238,.677),(.179,.641),(.111,.613)]
    t=math.pi*theta/180;c,s=math.cos(t),math.sin(t);width=.048
    v=[(r*c-q*s,r*s+q*c,z) for q in (-width/2,width/2) for r,z in contour]
    n=len(contour);faces=[tuple(reversed(range(n))),tuple(range(n,2*n))]
    faces += [(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    m=bpy.data.meshes.new(name);m.from_pydata(v,[],faces);m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);bpy.context.view_layer.objects.active=o;o.select_set(True);o.data.materials.append(mat)
    bevel=o.modifiers.new('Worn joinery edges','BEVEL');bevel.width=.006;bevel.segments=2
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    layer=o.data.uv_layers.new(name='UVMap').data
    for f in o.data.polygons:
        f.use_smooth=True
        for li in f.loop_indices:
            p=o.data.vertices[o.data.loops[li].vertex_index].co
            radius=p.x*c+p.y*s;layer[li].uv=uv(2,(radius-.06)/.28,(p.z-.60)/.14)
    mod=o.modifiers.new('Weighted normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=mod.name);o.select_set(False);parts.append(o)
# Old tabletop: one undisturbed circular surface at 0.79 m, molded hardwood edge.
lathe('Solid laminated tabletop',[(.570,.723),(.589,.725),(.61,.732),(.620,.742),(.62,.756),(.616,.766),(.612,.772),(.612,.777)],1,2)
lathe('Faded flat veneer',[(.612,.776),(.616,.780),(.614,.786),(.610,.790)],1,0)
# Milled under-top apron and central mount flange.
lathe('Underside hardwood apron',[(.516,.700),(.535,.704),(.547,.713),(.551,.723)],2)
lathe('Pedestal mounting plate',[(.145,.677),(.165,.686),(.215,.704),(.22,.723)],2)
# Single flared pedestal, old dimensions and foot profile, with turned shoulders.
lathe('Broad turned floor plinth',[(.310,0),(.323,.007),(.338,.021),(.34,.041),(.336,.057),(.328,.067),(.304,.078),(.285,.092),(.239,.120),(.21,.132),(.205,.143)],2)
lathe('Inset stepped base collar',[(.194,.127),(.211,.139),(.217,.151),(.204,.167),(.174,.181),(.153,.197)],1)
lathe('Turned taper shaft',[(.153,.184),(.155,.205),(.142,.226),(.124,.245),(.109,.284),(.101,.333),(.092,.384),(.087,.442),(.083,.489),(.084,.531),(.092,.574),(.103,.602),(.112,.620),(.106,.639),(.092,.66)],2,flute=.028)
lathe('Upper shoulder tenon',[(.093,.622),(.118,.633),(.127,.644),(.127,.654),(.12,.665),(.104,.675),(.11,.692),(.14,.701)],1)
for a in [0,90,180,270]:bracket('Radial apron support '+str(a),a)
# One mesh, one material; preserve original imported evaluated scale.
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name='KitchenTableTurnedMesh';bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
mn=Vector([min(v.co[i] for v in o.data.vertices) for i in range(3)]);mx=Vector([max(v.co[i] for v in o.data.vertices) for i in range(3)])
for v in o.data.vertices:
    for i in range(3):v.co[i]=lo[i]+(v.co[i]-mn[i])/(mx[i]-mn[i])*(hi[i]-lo[i])
bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=1e-6);bmesh.ops.dissolve_degenerate(bm,dist=1e-6,edges=list(bm.edges));bmesh.ops.triangulate(bm,faces=list(bm.faces),quad_method='BEAUTY',ngon_method='BEAUTY');print("nonmanifold edges",sum(not e.is_manifold for e in bm.edges));bm.to_mesh(o.data);bm.free();o.data.update();o.data.calc_loop_triangles()
assert min(t.area for t in o.data.loop_triangles)>1e-12
print("triangles",len(o.data.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(target/'Model.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,bake_anim=False,path_mode='RELATIVE',embed_textures=False,add_leaf_bones=False)
