import bpy,json,os
from pathlib import Path
from mathutils import Vector
p=Path(__file__).parent;base=Path(os.environ.get('FP_PROJECT_ROOT',str(p.parents[3])))
files={'old':'Assets/_Game/Art/Environment/Stage04/Electronics/PortableTelevision.fbx','crt':'Assets/_Game/Art/Environment/VintageCRT/FamilyCRT.fbx','support':'Assets/_Game/Resources/ChildhoodIFurniture/Sideboard/Model.fbx'}
result={}
for k,f in files.items():
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
 bpy.ops.import_scene.fbx(filepath=str(base/f));rows=[];vertices=[]
 for o in bpy.context.scene.objects:
  if o.type!='MESH':continue
  vs=[o.matrix_world@v.co for v in o.data.vertices];vertices+=vs; o.data.calc_loop_triangles()
  rows.append({'name':o.name,'vertices':len(vs),'triangles':len(o.data.loop_triangles),'bounds':[[min(v[i] for v in vs),max(v[i] for v in vs)] for i in range(3)],'mats':[m.name if m else None for m in o.data.materials]})
 result[k]={'objects':rows,'bounds':[[min(v[i] for v in vertices),max(v[i] for v in vertices)] for i in range(3)]}
(p/'audit.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))