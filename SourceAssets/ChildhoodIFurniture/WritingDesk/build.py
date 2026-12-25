"""Author the Stage04 writing desk, preserving the original FBX's footprint and top."""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
import bmesh
from mathutils import Matrix
root=Path(sys.argv[sys.argv.index('--')+1]).resolve()
target=root/'Assets/_Game/Resources/ChildhoodIFurniture/WritingDesk'
old=root/'Assets/_Game/Art/Environment/Stage04/Furniture/WritingDesk.fbx'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(old))
points=[o.matrix_world@v.co for o in bpy.context.scene.objects if o.type=='MESH' for v in o.data.vertices]
lo=Vector([min(p[i] for p in points) for i in range(3)]);hi=Vector([max(p[i] for p in points) for i in range(3)])
print("LEGACY BOUNDS",lo[:],hi[:])
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FPR_WritingDesk');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');p.inputs['Roughness'].default_value=.65
im=bpy.data.images.load(str(target/'DeskVeneer.png'));tex=mat.node_tree.nodes.new('ShaderNodeTexImage');tex.image=im
mat.node_tree.links.new(tex.outputs['Color'],p.inputs['Base Color'])
parts=[]
# UV islands within atlas quadrant with generous padding; grain follows selected axes.
regions=[(.0,.5),(.5,.5),(.0,0),(.5,0)]
def assign(o,kind,vertical=False):
    o.data.materials.clear();o.data.materials.append(mat)
    if not o.data.uv_layers: o.data.uv_layers.new(name='UVMap')
    layer=o.data.uv_layers.active.data
    coords=[v.co.copy() for v in o.data.vertices];low=[min(v[i] for v in coords) for i in range(3)];high=[max(v[i] for v in coords) for i in range(3)]
    def val(v,i):return (v[i]-low[i])/max(high[i]-low[i],.001)
    for face in o.data.polygons:
        n=face.normal;axis=max(range(3),key=lambda j:abs(n[j]))
        axes= [0,1] if axis==2 else ([0,2] if axis==1 else [1,2])
        if vertical and axis!=2: axes=axes[::-1]
        for j in face.loop_indices:
            v=o.data.vertices[o.data.loops[j].vertex_index].co;u=val(v,axes[0]);w=val(v,axes[1])
            layer[j].uv=(regions[kind][0]+.018+.464*u,regions[kind][1]+.018+.464*w)
    parts.append(o)
def box(name,p,sz,kind=0,b=.008,segments=2,vertical=False):
    bpy.ops.mesh.primitive_cube_add(size=1, location=p);o=bpy.context.object;o.name=name;o.dimensions=sz
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if b:
        bev=o.modifiers.new('Softened old edge','BEVEL');bev.width=b;bev.segments=segments;bev.limit_method='ANGLE';bpy.ops.object.modifier_apply(modifier=bev.name)
    # Smooth only small bevels with weighted normals, not planar veneer.
    for f in o.data.polygons:f.use_smooth=True
    mod=o.modifiers.new('Planar weighted normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name)
    assign(o,kind,vertical)
    return o
def tube(name,coords,r,kind=3):
    cu=bpy.data.curves.new(name,'CURVE');cu.dimensions='3D';cu.resolution_u=8;cu.bevel_depth=r;cu.bevel_resolution=2;cu.use_fill_caps=True
    s=cu.splines.new('BEZIER');s.bezier_points.add(len(coords)-1)
    for pt,co in zip(s.bezier_points,coords):
        pt.co=co;pt.handle_left_type='AUTO';pt.handle_right_type='AUTO'
    o=bpy.data.objects.new(name,cu);bpy.context.collection.objects.link(o);bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.convert(target='MESH');o=bpy.context.object
    for f in o.data.polygons:f.use_smooth=True
    assign(o,kind);return o
def screw(name,p,r=.006):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=8,radius=r,location=p);o=bpy.context.object;o.name=name;o.scale=(1,.46,1);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);assign(o,3)
# Separate, thick tabletop with underlip. Exact top .795; broad flat top.
box('Veneered writing surface',(0,0,.758),(1.42,.65,.074),0,.014,4)
box('Dark hardwood lower edge',(0,0,.714),(1.385,.615,.023),2,.008,3)
# Left upright sheet with reinforced solid front/back rails and foot pads.
box('Left upright panel',(-.615,-.003,.36),(.055,.54,.696),2,.006,3,True)
box('Left front solid stile',(-.615,.263,.36),(.073,.035,.700),1,.009,3,True)
box('Left rear solid stile',(-.615,-.266,.36),(.073,.035,.700),1,.009,3,True)
box('Left plinth foot',(-.615,-.002,.024),(.087,.57,.048),2,.009)
# Pedestal cabinet, assembled joinery frame and actual recessed drawer gaps.
box('Right pedestal outer side',(.650,-.002,.369),(.044,.562,.676),1,.008,3,True)
box('Right pedestal inner side',(.273,-.002,.369),(.044,.562,.676),1,.008,3,True)
box('Right pedestal back',(.461,-.267,.373),(.342,.036,.665),2,.008)
box('Right pedestal plinth',(.462,-.002,.030),(.40,.57,.060),2,.01)
box('Right pedestal upper rail',(.462,.265,.693),(.365,.035,.038),2,.006)
# Slightly inset fronts: three clear gaps and perimeter edge beads.
for i,z in enumerate([.183,.397,.611]):
    box(f'Drawer {i+1} recessed dark seam',(.462,.254,z),(.34,.026,.194),2,.005)
    box(f'Drawer {i+1} face',(.462,.278,z),(.337,.033,.183),1,.009,4)
    box(f'Drawer {i+1} raised veneer panel',(.462,.294,z),(.303,.008,.150),0,.003,2)
    for dx in [-.071,.071]:
        box('Brass pull mounting escutcheon',(.462+dx,.303,z),(.031,.01,.024),3,.005,3)
        screw('Oxidised mounting pin',(.462+dx,.311,z),.004)
    tube(f'Cast curved pull {i+1}',[(.391,.308,z),(.402,.323,z),(.462,.331,z-.005),(.522,.323,z),(.533,.308,z)],.008,3)
# Rear modesty panel set back from the knee gap; edges, screws/dowels and rail.
box('Rear modesty panel',(-.155,-.257,.542),(.886,.045,.268),2,.005,2,True)
box('Rear panel top support',(-.155,-.257,.686),(.91,.065,.032),1,.007,3)
box('Rear lower stretcher',(-.155,-.257,.393),(.91,.065,.035),1,.006,3)
for dx in [-.565,.25]:screw('Modesty panel fastener',(dx,-.231,.625),.005)
# Join all actual components into a single efficient renderable mesh.
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object
o.name='DeskCraftedMesh';bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
# Imported legacy FBX has the drawer pedestal at negative X when viewed from +Y.
# Mirror the authoring coordinate convention before matching the true old footprint.
for v in o.data.vertices: v.co.x=-v.co.x
# Match true evaluated old bounds precisely; no new visible volume can exceed the old collider.
mn=Vector([min(v.co[i] for v in o.data.vertices) for i in range(3)]);mx=Vector([max(v.co[i] for v in o.data.vertices) for i in range(3)])
for v in o.data.vertices:
    for i in range(3):v.co[i]=lo[i]+(v.co[i]-mn[i])/(mx[i]-mn[i])*(hi[i]-lo[i])
# Triangulate via BEAUTY before FBX, ensure no near-zero face.
bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=1e-6);bmesh.ops.dissolve_degenerate(bm,dist=1e-6,edges=list(bm.edges));bmesh.ops.triangulate(bm,faces=list(bm.faces),quad_method='BEAUTY',ngon_method='BEAUTY');bm.to_mesh(o.data);bm.free();o.data.update()
o.data.calc_loop_triangles()
print('MIN AREA',min(t.area for t in o.data.loop_triangles),'BAD',sum(t.area<1e-12 for t in o.data.loop_triangles)); assert min(t.area for t in o.data.loop_triangles)>1e-12
print('TRIS',len(o.data.loop_triangles))
bpy.ops.export_scene.fbx(filepath=str(target/'Model.fbx'),use_selection=True,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,bake_anim=False,path_mode='RELATIVE',embed_textures=False,add_leaf_bones=False)
