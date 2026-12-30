import bpy,json,collections,os
from pathlib import Path
from mathutils import Vector
p=Path(__file__).parent
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.fbx(filepath=str(Path(os.environ.get('FP_PROJECT_ROOT',str(p.parents[3])))/'Assets/_Game/Art/Models/YoungMan/YoungMan.fbx'))
o=bpy.data.objects['Body'];v=[o.matrix_world@x.co for x in o.data.vertices]
print('MAT',[(m.name if m else None) for m in o.data.materials]); a={i:set() for i in range(len(v))}
for e in o.data.edges:
 i,j=e.vertices;a[i].add(j);a[j].add(i)
seen=set(); comps=[]
for i in a:
 if i in seen:continue
 st=[i];seen.add(i);vs=[]
 while st:
  j=st.pop();vs.append(j)
  for k in a[j]:
   if k not in seen:seen.add(k);st.append(k)
 co=[v[j] for j in vs];w=collections.Counter(o.vertex_groups[g.group].name for j in vs for g in o.data.vertices[j].groups if g.weight>.5)
 comps.append({'n':len(vs),'bounds':[[min(x[i] for x in co),max(x[i] for x in co)] for i in range(3)],'w':dict(w),'examples':vs[:5]})
print('COMPONENTS',json.dumps(sorted(comps,key=lambda x:-x['n']),indent=2));(p/'donor-components.json').write_text(json.dumps(sorted(comps,key=lambda x:-x['n']),indent=2))