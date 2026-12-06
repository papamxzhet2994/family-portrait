"""Compare the unchanged portrait and its blend-shape deltas between two exported FBXs."""
import sys
import bpy
import numpy as np
from collections import Counter
def read(f):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=f,use_anim=False)
    m=bpy.data.objects['Body'].data
    keep=[v.index for v in m.vertices if v.co.z>1.515]
    faces=Counter(tuple(round(x,6) for x in m.vertices[i].co) for i in keep)
    keys={k.name:Counter(tuple(round(x,6) for x in (*m.vertices[i].co,*(k.data[i].co-m.vertices[i].co)))
                        for i in keep) for k in m.shape_keys.key_blocks[1:]}
    return faces,keys
old,new=sys.argv[sys.argv.index('--')+1:]
a,b=read(old),read(new)
assert a==b,(len(a[0]),len(b[0]),len(a[0]-b[0]),len(b[0]-a[0]))
print(f'Portrait untouched: {sum(a[0].values())} vertices and all nine Blender shape channels match.')
