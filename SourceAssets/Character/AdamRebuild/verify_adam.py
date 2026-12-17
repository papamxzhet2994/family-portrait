"""Reimport the final FBX and sample its actual installed rig and geometry."""
import argparse
import bpy
import numpy as np
from pathlib import Path
import sys

def coords(mesh):
    arr=np.empty(len(mesh.vertices)*3,np.float32)
    mesh.vertices.foreach_get('co',arr)
    return arr.reshape((-1,3))

def run(fbx):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(fbx.resolve()), use_anim=True)
    body=bpy.data.objects['Body']
    rig=bpy.data.objects['Hero_Rig']
    collar=bpy.data.objects['Neck_Headphones']
    assert body.parent==collar.parent==rig and len(rig.data.bones)==30
    assert [m.name for m in body.data.materials]in (['Adam_Rebuild_Surface'],['Adam_Protagonist_Surface'])
    assert [m.name for m in collar.data.materials]==['Adam_Rebuild_Surface']
    parts=[body,collar]
    clipnames={'Idle','Walk','Run','Scream','Hurt','Death'}
    actions={a.name.split('|')[-1]:a for a in bpy.data.actions if a.name.startswith('Hero_Rig|') and a.name.split('|')[-1] in clipnames}
    assert set(actions)==clipnames,actions
    for ob in parts:
        assert all(1<=sum(g.weight>.0001 for g in v.groups)<=4 and
                   abs(sum(g.weight for g in v.groups)-1)<1e-5 for v in ob.data.vertices),ob
        ob.data.calc_loop_triangles()
        assert all(t.area>1e-12 for t in ob.data.loop_triangles)
        print(ob.name,len(ob.data.vertices),len(ob.data.loop_triangles))
    keys=body.data.shape_keys.key_blocks
    names=set(k.name for k in keys)
    assert {'Basis','Blink','Fear','Anger','Scream','Hurt','Phone Smile','Mutation_ThroatTension'}<=names
    mutations=[name for name in sorted(names) if name.startswith('Mutation_')]
    neutral=coords(body.data)
    def key_point(key):
        p=np.empty(len(key.data)*3,np.float32)
        key.data.foreach_get('co',p)
        return p.reshape((-1,3))
    distance=np.linalg.norm(key_point(keys['Scream'])-neutral,axis=1)
    assert .016<max(distance)<.070,max(distance)
    assert sum(distance>.012)>10
    assert all(max(np.linalg.norm(key_point(key)-neutral,axis=1))>.001 for key in list(keys)[1:])
    # All actual FBX takes, 31 samples per take. Stress the run with an open-mouthed
    # shape on top, rather than only testing the isolated face in bind pose.
    max_len=0.
    max_ratio=0.
    sc=bpy.context.scene
    rig.animation_data_clear()
    for b in rig.pose.bones: b.matrix_basis.identity()
    ref=[coords(ob.data) for ob in parts]
    edge=[np.array([tuple(e.vertices) for e in ob.data.edges]) for ob in parts]
    rest=[np.linalg.norm(v[e[:,0]]-v[e[:,1]],axis=1) for v,e in zip(ref,edge)]
    assert 1.65<np.ptp(ref[0],axis=0)[2]<1.92
    assert np.max(rest[0])<.31,np.max(rest[0])
    for name in sorted(actions):
        act=actions[name]
        rig.animation_data_create().action=act
        if body.data.shape_keys.animation_data:
            body.data.shape_keys.animation_data_clear()
        if name in ('Scream','Run'):
            keys['Scream'].value=1.
        else:
            keys['Scream'].value=0.
        for time in np.linspace(*act.frame_range,31):
            sc.frame_set(int(time),subframe=float(time%1))
            deps=bpy.context.evaluated_depsgraph_get()
            for ob,e,r in zip(parts,edge,rest):
                obj=ob.evaluated_get(deps)
                sampled=obj.to_mesh()
                try:
                    p=coords(sampled)
                    assert np.isfinite(p).all()
                    assert np.linalg.norm(np.ptp(p,axis=0)) < 2.9,(name,time,np.ptp(p,axis=0))
                    le=np.linalg.norm(p[e[:,0]]-p[e[:,1]],axis=1)
                    max_len=max(max_len,float(max(le)))
                    max_ratio=max(max_ratio,float(max(le[r>.025]/r[r>.025])))
                    lim=np.maximum(.065,r*2.25+.012)
                    assert np.all(le <= lim),(name,time,ob.name,np.max(le-lim),int(np.argmax(le-lim)))
                finally:
                    obj.to_mesh_clear()
        print(name,'passed (31 samples, including full facial Scream during Run)' if name=='Run' else 'passed (31 samples)')
    # Modifiers stack on the facial channels and must never deform the independent headset mesh.
    rig.animation_data_clear()
    for b in rig.pose.bones: b.matrix_basis.identity()
    keys['Scream'].value=1.
    bpy.context.view_layer.update()
    deps=bpy.context.evaluated_depsgraph_get()
    opened=coords(body.evaluated_get(deps).data)
    collar_rest=coords(collar.evaluated_get(deps).data)
    for name in mutations:
        keys[name].value=.65
    bpy.context.view_layer.update()
    deps=bpy.context.evaluated_depsgraph_get()
    altered=coords(body.evaluated_get(deps).data)
    assert np.max(np.linalg.norm(opened-altered,axis=1))>.005
    assert np.allclose(collar_rest,coords(collar.evaluated_get(deps).data),atol=1.e-6)
    assert np.isfinite(altered).all()
    for name in mutations:keys[name].value=0.
    bpy.context.view_layer.update()
    assert np.allclose(opened,coords(body.evaluated_get(bpy.context.evaluated_depsgraph_get()).data),atol=1.e-6)
    print(f'{len(mutations)} additive mutations composed with Scream, reset exactly, headset unaffected.')
    print(f'186 pose samples passed; longest animated edge {max_len:.4f} m; max ratio for edges >25 mm {max_ratio:.3f}.')
    print(f'Full Scream moved jaw/lip vertices by up to {max(distance)*1000:.1f} mm.')

if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('fbx',type=Path)
    p=parser.parse_args(sys.argv[sys.argv.index('--')+1:])
    run(p.fbx)
