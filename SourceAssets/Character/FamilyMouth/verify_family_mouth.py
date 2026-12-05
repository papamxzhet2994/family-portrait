"""Compare the update with the previously imported FBX for neutral pose and bone parity."""
from pathlib import Path
import math
import sys
import bpy
import numpy as np
from mathutils import Quaternion

names=('Sonya','Elena','Viktor')
base,generated=map(Path,sys.argv[sys.argv.index('--')+1:])

def read(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path.resolve()),use_image_search=False)
    sc=bpy.context.scene
    arm=next(o for o in sc.objects if o.type=='ARMATURE')
    objects={}
    for o in sc.objects:
        if o.type!='MESH': continue
        def vs(): return np.array([list(v.co) for v in o.data.vertices])
        verts=vs()
        objects[o.name.split('.')[0]]={
            'verts':verts,'normals':np.array([list(v.normal) for v in o.data.vertices]),
            'matrix':np.asarray(o.matrix_world), 'faces':tuple(tuple(f.vertices) for f in o.data.polygons),
            'uvs':np.array([d.uv[:] for d in o.data.uv_layers.active.data]),
            'materials':tuple(m.name for m in o.data.materials),
            'skinned':any(r.type=='ARMATURE' and r.object==arm for r in o.modifiers),
            'groups':{v.index:{o.vertex_groups[gr.group].name:gr.weight for gr in v.groups} for v in o.data.vertices},
        }
    return objects,{b.name:np.array(b.matrix_local) for b in arm.data.bones}
for name in names:
    old,bones=read(base/(name+'.fbx'))
    new,bones2=read(generated/(name+'.fbx'))
    assert old.keys()==new.keys(),(old.keys(),new.keys())
    assert bones.keys()==bones2.keys()
    for b in bones: assert np.max(np.abs(bones[b]-bones2[b]))<1e-6,(name,b)
    for n,a in old.items():
        b=new[n]
        assert a['faces']==b['faces'] and a['materials']==b['materials'] and a['skinned']==b['skinned'],(name,n)
        for k in ('verts','matrix','uvs','normals'): assert np.max(np.abs(a[k]-b[k]))<1e-6,(name,n,k)
        if not n.startswith('Anatomical'):
            assert a['groups']==b['groups'],(name,n,'skin')
    body=next(o for o in bpy.context.scene.objects if o.type=='MESH' and o.name.startswith('Anatomical'))
    key=body.data.shape_keys.key_blocks['MouthOpen']
    assert key.value==0.
    diffs=np.array([list(v.co-k.co) for v,k in zip(key.data,body.data.shape_keys.key_blocks['Basis'].data)])
    norms=np.sqrt((diffs**2).sum(axis=1))
    assert 1050 < np.count_nonzero(norms>.0002) < 1500,(name,np.count_nonzero(norms>.0002))
    assert .010 < norms.max() < .045
    assert all(not any(body.vertex_groups[g.group].name=='Jaw' for g in v.groups) for v in body.data.vertices)
    for prefix,lower,upper in [('Teeth',.003,.009),('Tongue',.009,.020)]:
        inner=next(o for o in bpy.context.scene.objects if o.type=='MESH' and o.name.startswith(prefix))
        shape=inner.data.shape_keys.key_blocks['MouthOpen']
        assert shape.value==0.
        amount=max((v.co-k.co).length for v,k in zip(shape.data,inner.data.shape_keys.key_blocks['Basis'].data))
        assert lower<=amount<=upper,(name,prefix,amount)
    print('PASS',name,'neutral matches, rig preserved, opening peak %.2f mm'%(1000*norms.max()),flush=True)
