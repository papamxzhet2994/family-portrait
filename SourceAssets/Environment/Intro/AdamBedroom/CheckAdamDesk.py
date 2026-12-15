"""Asset regression: Blender 4.3+, open AdamBedroomDesk.blend and run:
blender -b <source.blend> --python-exit-code 1 -P CheckAdamDesk.py -- <Bedroom resources>
Checks the assembled layout in room-space metres and round-trips the two FBXs.
"""
import math
import sys
from pathlib import Path
import bpy
from mathutils import Vector

resources=Path(sys.argv[sys.argv.index('--')+1])

def select(collection, label):
    return next(o for o in bpy.data.collections[collection].objects
                if o.name.split('__',1)[-1]==label)

def limits(obj,axis):
    points=[(obj.matrix_world@v.co)[axis] for v in obj.data.vertices]
    return min(points),max(points)

def center(obj,axis):
    return sum(limits(obj,axis))*.5

for image in bpy.data.images:
    if image.source=='FILE' and image.filepath:
        assert Path(bpy.path.abspath(image.filepath)).is_file(),image.filepath

keyboard='KeyboardAndMouse'
def key(label):
    return select(keyboard,'key '+label)

# +Y is the chair, so closer to the sitter means higher Y, and sitter-right is -X.
assert center(key('F1'),1)<center(key('1'),1)<center(key('Q'),1)<center(key('A'),1)<center(key('Z'),1)<center(key('SPACE'),1)
assert center(key('Q'),0)>center(key('P'),0)>center(key('LEFT'),0)>center(key('RIGHT'),0)
assert center(key('UP'),1)<center(key('DOWN'),1)
for label in ('ESC','F1','F12','Q','P','A','Z','ENTER'):
    legend=select(keyboard,'legend '+label)
    direction=legend.matrix_world.to_quaternion()@Vector((1,0,0))
    assert direction.x<-.999 and abs(direction.y)<.001,label
    assert limits(legend,2)[0]>limits(key(label),2)[1],label
    assert limits(legend,2)[1]-limits(key(label),2)[1]<.0015,label

mouse=select(keyboard,'sculpted mouse sidewall')
assert center(mouse,0)<center(key('RIGHT'),0)
button=select(keyboard,'split mouse button')
assert center(button,1)<center(mouse,1)

pc='Workstation'
assert center(select(pc,'flat anti-glare display'),1)>center(select(pc,'thin display chassis'),1)
assert center(select(pc,'inset audio face'),1)>center(select(pc,'wine anodized recording interface'),1)
assert center(select(pc,'front intake backing'),1)>center(select(pc,'powder-coated tower shell'),1)
assert limits(select(pc,'sleeved common harness'),1)[1]<0
print('Desk orientation: F-row rear, Space front; sitter-right arrows and mouse; readable labels, forward-facing hardware.')

for name,budget in (('KeyboardAndMouse',16000),('Workstation',12000)):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)
    bpy.ops.import_scene.fbx(filepath=str(resources/(name+'.fbx')))
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
    assert meshes and all('__' in o.name and o.data.uv_layers for o in meshes)
    faces=[f for o in meshes for f in o.data.polygons]
    assert all(f.area>0 and math.isfinite(f.area) for f in faces)
    triangles=sum(len(f.vertices)-2 for f in faces)
    assert triangles<budget,(name,triangles,budget)
    print(f'{name}: FBX round-trip, {len(meshes)} material groups, {triangles} triangles')
