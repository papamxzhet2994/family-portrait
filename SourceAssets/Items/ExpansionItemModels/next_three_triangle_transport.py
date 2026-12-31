"""Explicit triangle-only transport of the exact approved Blender FBX tessellation.
Usage: blender -b --factory-startup --python triangulate_approved_fbx.py -- INPUT OUTPUT AUDIT
"""
import bpy
import sys
import os
import json
import hashlib
from collections import defaultdict, Counter
from mathutils import Vector
from mathutils.kdtree import KDTree

src,dst,audit=sys.argv[sys.argv.index('--')+1:]
def sha(path):
    with open(path,'rb') as f: return hashlib.sha256(f.read()).hexdigest().upper()
def open_fbx(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    obj,=[o for o in bpy.data.objects if o.type=='MESH']
    obj.data.calc_loop_triangles()
    return obj

def records(obj):
    m=obj.data
    world=obj.matrix_world
    nmat=world.to_3x3().inverted().transposed()
    m.calc_loop_triangles()
    uv=m.uv_layers.active
    assert uv is not None
    data=[]
    for t in m.loop_triangles:
        corners=[(world @ m.vertices[m.loops[l].vertex_index].co, uv.data[l].uv.copy(),
                  (nmat @ m.corner_normals[l].vector).normalized()) for l in t.loops]
        if (corners[1][0]-corners[0][0]).cross(corners[2][0]-corners[0][0]).length < 1e-10: continue
        center=sum((c[0] for c in corners),Vector())/3
        data.append((m.materials[t.material_index].name,center,corners))
    return data

old=open_fbx(src)
mesh=old.data
before=records(old)
poly_sizes=Counter(len(p.vertices) for p in mesh.polygons)
all_triangles=list(mesh.loop_triangles)
def area(t):
    a,b,c=[old.matrix_world @ mesh.vertices[i].co for i in t.vertices]
    return (b-a).cross(c-a).length
triangles=[t for t in all_triangles if area(t)>=1e-10]
# Faces are exactly the corner triplets used by the approved Blender view.
# No cleanup, remesh, smoothing, vertex movement, UV regeneration or re-sculpt.
new=bpy.data.meshes.new(old.name+'_Triangulated')
new.from_pydata([v.co.copy() for v in mesh.vertices],[],[tuple(t.vertices) for t in triangles])
for mat in mesh.materials: new.materials.append(mat)
for p,t in zip(new.polygons,triangles):
    p.material_index=t.material_index
    p.use_smooth=mesh.polygons[t.polygon_index].use_smooth
new.update()
for layer in mesh.uv_layers:
    target=new.uv_layers.new(name=layer.name)
    for p,t in zip(new.polygons,triangles):
        for l,ol in zip(p.loop_indices,t.loops):
            target.data[l].uv=layer.data[ol].uv
new.uv_layers.active_index=mesh.uv_layers.active_index
normals=[]
for p,t in zip(new.polygons,triangles):
    for l,ol in zip(p.loop_indices,t.loops):
        assert len(normals)==l
        normals.append(mesh.corner_normals[ol].vector.copy())
new.normals_split_custom_set(normals)
obj=bpy.data.objects.new(os.path.basename(dst).split('.')[0],new)
bpy.context.scene.collection.objects.link(obj)
obj.matrix_world=old.matrix_world.copy()
bpy.data.objects.remove(old,do_unlink=True)
bpy.ops.object.select_all(action='DESELECT')
obj.select_set(True);bpy.context.view_layer.objects.active=obj
bpy.ops.export_scene.fbx(filepath=dst,use_selection=True,apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',
    object_types={'MESH'},add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE',
    mesh_smooth_type='OFF')

actual=open_fbx(dst)
after=records(actual)
assert all(len(p.vertices)==3 for p in actual.data.polygons)
assert len(before)==len(after)==len(actual.data.polygons)==len(triangles)
# Prove each oriented material triangle corresponds to the same corner
# positions and UVs (only cyclic rotation is accepted, not reversed winding).
trees={}
groups=defaultdict(list)
for i,(mat,center,_) in enumerate(after):groups[mat].append((i,center))
for mat,vals in groups.items():
    tree=KDTree(len(vals))
    for k,(i,center) in enumerate(vals):tree.insert(center,i)
    tree.balance();trees[mat]=tree
used=set();maxpos=0;maxuv=0;maxnormal=0
for mat,center,corners in before:
    found=None
    for (_,i,dist) in trees[mat].find_range(center,0.00002):
        if i in used:continue
        other=after[i][2]
        for k in range(3):
            pairs=list(zip(corners,[other[(j+k)%3] for j in range(3)]))
            pd=max((a[0]-b[0]).length for a,b in pairs)
            ud=max((a[1]-b[1]).length for a,b in pairs)
            nd=max((a[2]-b[2]).length for a,b in pairs)
            if pd<0.000002 and ud<0.000002:
                found=(i,pd,ud,nd);break
        if found:break
    if not found: raise RuntimeError('No matching exact material/UV/polygon at '+mat+' '+str(center))
    i,pd,ud,nd=found
    used.add(i);maxpos=max(maxpos,pd);maxuv=max(maxuv,ud);maxnormal=max(maxnormal,nd)
assert len(used)==len(after)
# Blender stores custom split normals with finite precision. Bound the additional FBX
# quantization to <0.172 degrees, far below a visible geometry/material change.
assert maxnormal<0.003, maxnormal
area_min=min((b[0]-a[0]).cross(c[0]-a[0]).length for _,_,(a,b,c) in after)
assert area_min>1e-10
report=dict(original_sha256=sha(src),triangle_transport_sha256=sha(dst),original_polygons=dict(poly_sizes),
    exported_polygons=len(actual.data.polygons),triangle_count=len(after),
    exact_material_triangle_counts=dict(Counter(r[0] for r in after)),
    matched_oriented_triangles=len(used),max_corner_position_delta_m=maxpos,
    max_uv_delta=maxuv,max_normal_vector_delta=maxnormal,min_double_area=area_min,
    no_reversed_winding=True,zero_degeneration=True, removed_zero_area=len(all_triangles)-len(triangles))
with open(audit,'w',encoding='utf8') as f:json.dump(report,f,indent=2)
print(json.dumps(report,indent=2))