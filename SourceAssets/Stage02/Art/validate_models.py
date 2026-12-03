import bpy
from pathlib import Path


def curve_count(action):
    if hasattr(action, 'fcurves'):
        return len(action.fcurves)
    return sum(len(bag.fcurves)
               for layer in action.layers
               for strip in layer.strips
               for slot in action.slots
               if (bag := strip.channelbag(slot)) is not None)


w=Path('Assets/_Game/Art/Stage02')
for p in sorted(w.glob('*.fbx')):
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=str(p.resolve()))
 s=next(o for o in bpy.data.objects if o.type=='MESH')
 s.data.calc_loop_triangles()
 print('MESH',p.name,len(s.data.loop_triangles),len(s.data.materials),[round(i,3) for i in s.dimensions],flush=True)
 assert not any(t.area<1e-8 for t in s.data.loop_triangles),p.name
 if p.stem!='BrokenMicrophone':
  arm=next(o for o in bpy.data.objects if o.type=='ARMATURE')
  actions=sorted((a.name,tuple(a.frame_range),curve_count(a)) for a in bpy.data.actions)
  print('ACTIONS',actions,flush=True)
  assert len(actions)==7,p.name
  targets={'Idle':24,'Chase':18,'Telegraph':18,'Attack':12,'Recovery':18,'Hurt':9,'Death':24}
  for name,expected in targets.items():
   matching=[a for a in actions if name in a[0]]
   assert len(matching)==1 and round(matching[0][1][1]-matching[0][1][0])==expected,(name,matching)
   assert matching[0][2]>12
  assert all(len(v.groups)==1 and v.groups[0].weight==1 for v in s.data.vertices),p.name
  if p.stem=='Watcher':
   assert arm.data.bones['Iris'].parent.name=='Head'
