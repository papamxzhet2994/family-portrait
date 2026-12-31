import bpy, json, os, sys
from mathutils import Vector
root=sys.argv[sys.argv.index('--')+1]
output=sys.argv[sys.argv.index('--')+2]
rows=[]
for id in ('uncontrolled_anger','inner_demons','screaming_mirror'):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(root,id,id+'_Static.fbx'))
    obj,=[o for o in bpy.data.objects if o.type=='MESH']
    mesh=obj.data; mesh.calc_loop_triangles()
    u=lambda v: Vector((v.x,v.z,-v.y))
    pts=[u(obj.matrix_world @ v.co) for v in mesh.vertices]
    def bounds(vertices):
        return [[min(p[k] for p in vertices) for k in range(3)],[max(p[k] for p in vertices) for k in range(3)]]
    rowslots=[]
    for i, mat in enumerate(mesh.materials):
        tris=[t for t in mesh.loop_triangles if t.material_index==i]
        vtx=[pts[j] for t in tris for j in t.vertices]
        area2=[(pts[t.vertices[1]]-pts[t.vertices[0]]).cross(pts[t.vertices[2]]-pts[t.vertices[0]]).length for t in tris]
        rowslots.append(dict(name=mat.name,triangles=len(tris),bounds=bounds(vtx),degenerate=sum(a<1e-10 for a in area2)))
    data=dict(id=id,triangles=len(mesh.loop_triangles),bounds=bounds(pts),materialSlots=rowslots,uv=bool(mesh.uv_layers.active))
    rows.append(data); print(data)
with open(output,'w',encoding='utf8') as f:json.dump(rows,f,indent=2)