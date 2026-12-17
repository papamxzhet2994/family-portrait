"""Install the supplied Protagonist-Face-Rig.fbx onto FAMILY PORTRAIT's existing Adam skeleton.
Run by Blender with --disable-autoexec. See README.md for the two baseline FBX files.
"""
import argparse
from collections import Counter
import math
from pathlib import Path
import sys
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.interpolate import poly_3d_calc
sys.path.insert(0,str(Path(__file__).parent))
from merge_geometry import Asset, child, prop, name, enc, update_children, encode_bin, FBXElem
from build_adam import export, sm

SHAPES=("Blink","Fear","Anger","Scream","Hurt","Phone Smile","Mutation_ThroatTension",
        "Mutation_JawDistention","Mutation_SunkenCheeks","Photo Smile","Concern")

def import_fbx(p):
    old=set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(Path(p).resolve()),use_anim=False)
    return list(set(bpy.data.objects)-old)

def source_pose(v):
    x,y,z=v
    z+=.951
    a=abs(x)
    side=1 if x>=0 else -1
    # Match the existing ankle, knee, wrist, elbow, shoulder, mouth, eyes, and crown.
    height=np.interp(z,[0,.137,.540,.914,1.14,1.49,1.60,1.659,1.743,1.905],
                    [.008,.136,.515,.864,1.076,1.405,1.51,1.574,1.647,1.810])
    leg=1-sm(.66,.93,z)
    x=side*a*(1-.19*leg-.065*sm(.185,.347,a)*sm(.68,.76,z)*(1-sm(1.47,1.62,z)))
    # Lower legs on the source stand wider than the existing pelvis. Preserve the boot
    # silhouette but bring each leg towards its actual animated knee/ankle pivot.
    y+=.022*(1-sm(1.25,1.6,z))
    return Vector((x,y,height))

def topology(mesh):
    graph=[[] for _ in mesh.vertices]
    for e in mesh.edges:
        i,j=e.vertices
        graph[i].append(j);graph[j].append(i)
    return graph

def lower_arms(raw,graph):
    seen=set()
    for i,p in enumerate(raw):
        if i in seen or p.z+.951>=1.20 or abs(p.x)<.275 or not .72<p.z+.951<1.10:continue
        queue=[i];seen.add(i)
        for j in queue:
            for k in graph[j]:
                if k not in seen and raw[k].z+.951<1.20:
                    seen.add(k);queue.append(k)
        assert len(queue)<500,"Arm island touches torso below elbow"
    return seen

def atlas(obj,dest):
    old=list(obj.data.materials)
    color=next(i for i in bpy.data.images if i.name.startswith('Protagonist_BaseColor'))
    norm=next(i for i in bpy.data.images if i.name.startswith('Protagonist_Normal'))
    patch=(4,4+40,4+80)
    size=2048
    for im,kind in ((color,'Color'),(norm,'Normal')):
        selection=im.copy()
        selection.scale(size,size-64)
        pixels=np.empty(((size-64)*size*4),np.float32)
        selection.pixels.foreach_get(pixels)
        out=np.ones((size,size,4),np.float32)
        out[64:]=pixels.reshape(size-64,size,4)
        out[:,:,3]=1
        for i,col in enumerate((old[j].node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value[:3] for j in range(1,4))):
            out[:64,i*40:(i+1)*40,:3] = col if kind=='Color' else (.5,.5,1)
        if kind=='Normal':
            out[:64,:,:3]=(.5,.5,1)
        im_out=bpy.data.images.new('Adam_'+kind,size,size,alpha=False)
        im_out.colorspace_settings.name='sRGB' if kind=='Color' else 'Non-Color'
        im_out.pixels.foreach_set(out.ravel())
        im_out.filepath_raw=str(dest/f'Adam_{kind}.png')
        im_out.file_format='PNG'
        im_out.save(); im_out.pack()
        bpy.data.images.remove(selection)
    uv=obj.data.uv_layers.active
    for p in obj.data.polygons:
        material=p.material_index
        for loop in p.loop_indices:
            u,v=uv.data[loop].uv
            uv.data[loop].uv=(u, (64+v*(size-64))/size) if not material else ((patch[material-1]+16)/size,32/size)
        p.material_index=0
    obj.data.materials.clear()
    material=bpy.data.materials.new('Adam_Protagonist_Surface')
    material.use_nodes=True
    nd=material.node_tree.nodes
    links=material.node_tree.links
    bsdf=nd.get('Principled BSDF');bsdf.inputs['Roughness'].default_value=.73
    tx=nd.new('ShaderNodeTexImage');tx.image=bpy.data.images['Adam_Color']
    links.new(tx.outputs['Color'],bsdf.inputs['Base Color'])
    tx=nd.new('ShaderNodeTexImage');tx.image=bpy.data.images['Adam_Normal']
    n=nd.new('ShaderNodeNormalMap');n.inputs['Strength'].default_value=.7
    links.new(tx.outputs['Color'],n.inputs['Color']);links.new(n.outputs['Normal'],bsdf.inputs['Normal'])
    obj.data.materials.append(material)

def skin(obj,raw,rig,hands=()):
    graph=topology(obj.data)
    arms=lower_arms(raw,graph)
    arm_mix_seed=[1. if i in arms else 0. for i in range(len(raw))]
    # Flood only upper sleeves, then soften the armpit blend along the actual surface.
    for i,r in enumerate(raw):
        if r.z+.951>=1.20:
            arm_mix_seed[i]=sm(.148,.235,abs(r.x))*(1-sm(1.43,1.60,r.z+.951))
    arm_mix=arm_mix_seed.copy()
    for _ in range(3):
        arm_mix=[(w*.50+.5*sum(arm_mix[j] for j in graph[i])/len(graph[i]))
                 if graph[i] and 1.16<raw[i].z+.951<1.50 else w for i,w in enumerate(arm_mix)]
    hand_maps=[]
    for h in hands:
        verts=[h.matrix_world@v.co for v in h.data.vertices]
        faces=[list(f.vertices) for f in h.data.polygons]
        groups=[g.name for g in h.vertex_groups]
        hand_maps.append((BVHTree.FromPolygons(verts,faces),h,verts,faces,groups))
    groups={b.name:obj.vertex_groups.new(name=b.name) for b in rig.data.bones}
    headpose=[source_pose(v) for v in raw]
    no_weights=[]
    for i,p in enumerate(headpose):
        x,y,z=p
        suffix='_L' if x>=0 else '_R'
        z0=raw[i].z+.951
        result={}
        def add(key,w):
            if w>1e-6:result[key]=result.get(key,0)+w
        def blend(lo,hi,t,w):
            add(lo,(1-t)*w);add(hi,t*w)
        arm=arm_mix[i]
        if arm>0:
            hand=1-sm(.838,.887,z)
            elbow=1-sm(1.018,1.140,z)
            shoulder=sm(1.335,1.444,z)*(1-sm(.192,.260,abs(x)))
            hand_detail=False
            if hand>.01 and hand_maps:
                for tree,h,verts,faces,gn in hand_maps:
                    q=Vector((x,y-.018,z))
                    point,_,face,distance=tree.find_nearest(q)
                    if distance>.046:continue
                    for j,t in zip(faces[face],poly_3d_calc([verts[k] for k in faces[face]],point)):
                        for g in h.data.vertices[j].groups:
                            if gn[g.group] in groups:add(gn[g.group],max(0.,t)*g.weight*arm*hand)
                    hand_detail=True
            if not hand_detail:add('Hand'+suffix,arm*hand)
            add('Forearm'+suffix,arm*(1-hand)*elbow)
            add('Clavicle'+suffix,arm*(1-hand)*(1-elbow)*shoulder)
            add('UpperArm'+suffix,arm*(1-hand)*(1-elbow)*(1-shoulder))
        torso=1-arm
        leg=(1-sm(.758,.930,z))*torso
        foot=1-sm(.09,.184,z)
        knee=1-sm(.442,.575,z)
        blend('Shin'+suffix,'Foot'+suffix,foot,knee*leg)
        # Hold the bridge between the inner trouser seams on the pelvis. A sign(x)
        # split through the crotch would pull adjacent vertices in opposite directions.
        bridge=sm(.594,.695,z)*(1-sm(.010,.102,abs(x)))
        add('Pelvis',bridge*(1-knee)*leg)
        add('Thigh'+suffix,(1-bridge)*(1-knee)*leg)
        torso-=leg
        if z>1.405:
            head=sm(1.465,1.537,z)
            # Jaw and all interior-lip vertices follow the head, not the neck skin.
            if z>=1.538 or (z>1.515 and y<-.053):head=1.
            neck=sm(1.407,1.492,z)
            add('Head',head*torso)
            blend('Chest','Neck',neck,(1-head)*torso)
        elif z>1.039:
            blend('Spine','Chest',sm(1.062,1.244,z),torso)
        else:
            blend('Pelvis','Spine',sm(.915,1.041,z),torso)
        ranked=sorted(result.items(),key=lambda kv:(-kv[1],kv[0]))[:4]
        total=sum(v for _,v in ranked)
        if total<=0:no_weights.append(i);continue
        for key,w in ranked:groups[key].add([i],w/total,'REPLACE')
        if obj.data.shape_keys:
            for key in obj.data.shape_keys.key_blocks:key.data[i].co=source_pose(key.data[i].co)
        obj.data.vertices[i].co=p
    assert not no_weights
    obj.data.update()
    obj.parent=rig
    obj.matrix_parent_inverse.identity()
    m=obj.modifiers.new('Skin','ARMATURE');m.object=rig

def expressions(obj):
    keys=obj.data.shape_keys.key_blocks
    def d(k,i):return keys[k].data[i].co-keys[0].data[i].co
    for shape in SHAPES:
        key=obj.shape_key_add(name=shape)
        for i,v in enumerate(keys[0].data):
            x,y,z=v.co
            side=1 if x>=.012 else -1
            X=abs(x-.012)
            def g(x,t,w): return math.exp(-((x-t)/w)**2)
            front=1-sm(-.087,-.044,y)
            eyelid=g(X,.035,.027)*g(z,1.648,.012)*front
            brow=g(X,.034,.033)*g(z,1.675,.019)*front
            cheek=g(X,.054,.035)*g(z,1.601,.032)*front
            neck=g(z,1.495,.044)*g(X,.035,.038)*(1-sm(-.056,.012,y))
            jaw=g(z,1.542,.043)*g(X,.031,.047)*(1-sm(-.069,-.010,y))
            if shape=='Scream':dp=d('Viseme_AH',i)*1.62+d('Viseme_EE',i)*.16
            elif shape in ('Phone Smile','Photo Smile'):dp=d('Mouth_Smile',i)*(1. if shape=='Phone Smile' else 1.22)
            elif shape=='Blink':dp=Vector((0,.001*eyelid,-.009*eyelid))
            elif shape=='Fear':dp=d('Viseme_OH',i)*.30+Vector((0,0,.006*brow+.002*eyelid))
            elif shape=='Anger':dp=d('Viseme_MBP',i)*.8+Vector((side*.0025*brow,-.001*brow,-.006*brow))
            elif shape=='Hurt':dp=d('Viseme_EE',i)*.55+Vector((0,0,-.006*eyelid))
            elif shape=='Concern':dp=Vector((-side*.0015*brow,0,.005*brow))
            elif shape=='Mutation_ThroatTension':dp=Vector((side*.004*neck,-.012*neck,0))
            elif shape=='Mutation_JawDistention':dp=Vector((side*.007*jaw,-.003*jaw,-.009*jaw)) + d('Viseme_AH',i)*.20
            else:dp=Vector((-side*.007*cheek,.009*cheek,-.003*cheek))
            key.data[i].co=v.co+dp

def splice(source,donor,output):
    a,b=Asset(source),Asset(donor)
    for field in (b'UnitScaleFactor',b'OriginalUnitScaleFactor',b'UpAxis',b'FrontAxis',b'CoordAxis'):
        def basis(x):return next(p.props[-1] for p in child(child(x.r,b'GlobalSettings'),b'Properties70').elems if p.props[0]==field)
        assert basis(a)==basis(b),(field,basis(a),basis(b))
    (am,bm)=(x.one(b'Model',b'Body',b'Mesh') for x in (a,b))
    ag,bg=(x.incoming(m,b'Geometry',b'Mesh')[0] for x,m in ((a,am),(b,bm)))
    ag.elems[:]=bg.elems
    az,bz=(x.incoming(g,b'Deformer',b'Skin')[0] for x,g in ((a,ag),(b,bg)))
    aa,bb=({name(p):p for p in x.incoming(v,b'Deformer',b'Cluster')} for x,v in ((a,az),(b,bz)))
    assert not set(bb)-set(aa),(set(bb)-set(aa))
    weights=[[] for _ in range(len(prop(ag,b'Vertices'))//3)]
    for k,dst in aa.items():
        src=bb.get(k)
        if not src:
            dst.elems[:]=[e for e in dst.elems if e.id not in {b'Indexes',b'Weights'}]
            continue
        for field in (b'Transform',b'TransformLink'):
            av,bv=prop(dst,field),prop(src,field)
            assert max(abs(p-q) for p,q in zip(av,bv))<.006,(k,field,av,bv)
        for i,w in zip(prop(src,b'Indexes'),prop(src,b'Weights')) if any(p.id==b'Indexes' for p in src.elems) else ():
            assert math.isfinite(w) and w>0
            weights[i].append(w)
        update_children(dst,src,{b'Indexes',b'Weights'})
    assert all(1<=len(w)<=4 and abs(sum(w)-1)<1e-5 for w in weights)
    az,bz=(x.incoming(g,b'Deformer',b'BlendShape')[0] for x,g in ((a,ag),(b,bg)))
    prior={name(c):c for c in a.incoming(az,b'Deformer',b'BlendShapeChannel')}
    for ch in b.incoming(bz,b'Deformer',b'BlendShapeChannel'):
        [shape]=b.incoming(ch,b'Geometry',b'Shape')
        if name(ch) in prior:
            [old]=a.incoming(prior[name(ch)],b'Geometry',b'Shape')
            old.elems[:]=shape.elems
        else:
            fresh=a.add(ch); a.connect(a.add(shape),fresh);a.connect(fresh,az)
    old_mat=a.incoming(am,b'Material')[0]
    a.conns[:]=[c for c in a.conns if c.props!=[b'OO',old_mat.props[0],am.props[0]]]
    material=a.add(b.incoming(bm,b'Material')[0]);a.connect(material,am)
    defs=child(a.r,b'Definitions')
    counts=Counter(c.id for c in a.objects)
    child(defs,b'Count').props[0]=len(a.objects)+1
    for d in defs.elems:
        if d.id==b'ObjectType' and d.props[0] in counts:child(d,b'Count').props[0]=counts[d.props[0]]
    encode_bin.write(str(output),enc(a.r),a.v)
    check=Asset(output);original=Asset(source)
    for e in original.objects:
        if e.id in {b'Model',b'NodeAttribute',b'Pose',b'AnimationCurve',b'AnimationCurveNode',b'AnimationStack',b'AnimationLayer'}:
            assert check.index[e.props[0]]==e,e.props[:2]
    assert child(check.r,b'Takes')==child(original.r,b'Takes')

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    for x in ('source','game','portrait','work','atlas'):parser.add_argument('--'+x,type=Path,required=True)
    arg=parser.parse_args(sys.argv[sys.argv.index('--')+1:])
    arg.work.mkdir(parents=True,exist_ok=True)
    arg.atlas.mkdir(parents=True,exist_ok=True)
    for cinematic in (False,True):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.unit_settings.system='METRIC'
        bpy.context.preferences.filepaths.save_version=0
        parts=import_fbx(arg.portrait if cinematic else arg.game)
        rig=next(o for o in parts if o.type=='ARMATURE')
        old_body=next(o for o in parts if o.name=='Body')
        body=next(o for o in import_fbx(arg.source) if o.type=='MESH')
        raw=[v.co.copy() for v in body.data.vertices]
        assert len(raw)==5924 and body.data.shape_keys and 'Viseme_AH' in body.data.shape_keys.key_blocks
        hands=[p for p in parts if p.name=='Adam articulated palms'] if cinematic else []
        skin(body,raw,rig,hands)
        atlas(body,arg.atlas.resolve())
        expressions(body)
        for o in parts:
            if o.type=='MESH' and (o==old_body or cinematic):
                bpy.data.objects.remove(o,do_unlink=True)
        body.name=body.data.name='Body'
        body.data.calc_loop_triangles()
        print('Body',len(body.data.vertices),len(body.data.loop_triangles),'triangles',len(body.data.shape_keys.key_blocks),'shapes')
        donor=arg.work/('AdamCinematic.fbx' if cinematic else 'AdamDonor.fbx')
        export(donor.resolve(),[rig,body])
        if cinematic:
            # Editor-facing looks from the same donor mesh; unchanged Timeline target rig
            # receives its extra finger bones and new skin through AlbumPortrait.Fit.
            bpy.ops.wm.save_as_mainfile(filepath=str((arg.work/'AdamRigged.blend').resolve()),compress=True)
        else:
            splice(arg.game,donor,arg.work/'YoungMan.fbx')

if __name__=='__main__':main()
