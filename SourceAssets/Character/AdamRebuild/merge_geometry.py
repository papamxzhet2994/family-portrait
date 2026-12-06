"""Install new meshes while retaining the actual production FBX rig and its animation data.

This is a Blender script because it uses Blender's binary FBX reader/writer. The
donor mesh does not enter Unity. Existing Geometry/Model/Morph/Cluster IDs are
preserved, as are all original transforms, skin bind matrices and clip objects.
"""
import argparse
from collections import Counter
import math
from pathlib import Path
import sys
from io_scene_fbx import encode_bin
from io_scene_fbx.parse_fbx import FBXElem, parse

T = {ord(key): 'add_'+value for key,value in
     zip('BCZYILFDRSilfdbc', 'bool char int8 int16 int32 int64 float32 float64 bytes string int32_array int64_array float32_array float64_array bool_array byte_array'.split())}

def enc(el):
    out=encode_bin.FBXElem(el.id)
    for t,p in zip(el.props_type,el.props): getattr(out,T[t])(p)
    out.elems.extend(map(enc,el.elems))
    return out

def child(el,name):
    return next(e for e in el.elems if e.id==name)

def prop(el,name):
    return child(el,name).props[0]

def update_children(a,b,fields):
    a.elems[:]=[e for e in a.elems if e.id not in fields]+[e for e in b.elems if e.id in fields]

def name(e):
    return e.props[1].split(b'\x00\x01')[0]

class Asset:
    def __init__(self,file):
        self.r,self.v=parse(str(file))
        self.objects=child(self.r,b'Objects').elems
        self.conns=child(self.r,b'Connections').elems
        self.index={i.props[0]:i for i in self.objects}
        self.by_id_set=set(self.index)
    def one(self,type,name_value=None,subtype=None):
        hits=[e for e in self.objects if e.id==type and (name_value is None or name(e)==name_value)
              and (subtype is None or e.props[2]==subtype)]
        assert len(hits)==1,(type,name_value,subtype,len(hits))
        return hits[0]
    def incoming(self,tgt,type,sub=None):
        idx=tgt.props[0]
        return [self.index[c.props[1]] for c in self.conns if c.props[0]==b'OO' and c.props[2]==idx
                and c.props[1] in self.index and self.index[c.props[1]].id==type
                and (sub is None or self.index[c.props[1]].props[2]==sub)]
    def connect(self,a,b):
        self.conns.append(FBXElem(b'C',[b'OO',a.props[0],b.props[0]],bytearray(b'SLL'),[]))
    def add(self,e):
        new=1550000000+len(self.objects)
        assert new not in self.by_id_set
        self.by_id_set.add(new)
        out=FBXElem(e.id,[new,*e.props[1:]],e.props_type,e.elems.copy())
        self.objects.append(out)
        return out

def install(source, donor, output):
    a,b=Asset(source),Asset(donor)
    for factor in (b'UnitScaleFactor',b'OriginalUnitScaleFactor',b'UpAxis',b'FrontAxis',b'CoordAxis'):
        def basis(x): return next(c.props[-1] for c in child(child(x.r,b'GlobalSettings'),b'Properties70').elems if c.props[0]==factor)
        assert basis(a)==basis(b),factor
    for part in (b'Body',b'Neck_Headphones'):
        ax,bx=(x.one(b'Model',part,b'Mesh') for x in (a,b))
        ag,bg=(x.incoming(m,b'Geometry',b'Mesh')[0] for x,m in ((a,ax),(b,bx)))
        ag.elems[:]=bg.elems
        ac,bc=(x.incoming(g,b'Deformer',b'Skin')[0] for x,g in ((a,ag),(b,bg)))
        aa,bb=({name(p):p for p in x.incoming(v,b'Deformer',b'Cluster')} for x,v in ((a,ac),(b,bc)))
        assert aa.keys()==bb.keys()
        weights=[[] for _ in range(len(prop(ag,b'Vertices'))//3)]
        for k in aa:
            src,dst=bb[k],aa[k]
            # With an identical bind reference, FBX transforms are within float reimport precision.
            for field in (b'Transform',b'TransformLink'):
                orig,reexp=[prop(q,field) for q in (dst,src)]
                assert len(orig)==len(reexp)==16
                assert max(abs(p-q) for p,q in zip(orig,reexp))<.006,(part,k,field,orig,reexp)
            for ii,ww in zip(prop(src,b'Indexes'),prop(src,b'Weights')) if any(p.id==b'Indexes' for p in src.elems) else ():
                assert math.isfinite(ww) and ww>0
                weights[ii].append(ww)
            update_children(dst,src,{b'Indexes',b'Weights'})
        assert all(1<=len(w)<=4 and abs(sum(w)-1)<1e-5 for w in weights),part
        print(part.decode(),len(weights),'vertices, normalized, at most four bones per vertex')
        if part==b'Body':
            aps,bps=(x.incoming(g,b'Deformer',b'BlendShape')[0] for x,g in ((a,ag),(b,bg)))
            aps_by_name={name(c):c for c in a.incoming(aps,b'Deformer',b'BlendShapeChannel')}
            for ch in b.incoming(bps,b'Deformer',b'BlendShapeChannel'):
                [shape]=b.incoming(ch,b'Geometry',b'Shape')
                old=aps_by_name.get(name(ch))
                if old:
                    [old_shape]=a.incoming(old,b'Geometry',b'Shape')
                    old_shape.elems[:]=shape.elems
                else:
                    new_channel=a.add(ch)
                    a.connect(a.add(shape),new_channel)
                    a.connect(new_channel,aps)
    for cls in (b'Material',b'Texture',b'Video'):
        orig,replacement=a.one(cls),b.one(cls)
        orig.props[1]=replacement.props[1]
        orig.elems[:]=replacement.elems
        def fix_file(elem):
            if elem.id.lower() in (b'filename',b'relativefilename') and elem.props:
                elem.props[0]=b'../AdamPlayable/Adam_Rebuild_Atlas.png'
            for item in elem.elems: fix_file(item)
        fix_file(orig)
    defs=child(a.r,b'Definitions')
    counts=Counter(c.id for c in a.objects)
    # Document is the one definition kept in addition to the Objects section.
    child(defs,b'Count').props[0]=len(a.objects)+1
    for d in defs.elems:
        if d.id==b'ObjectType' and d.props[0] in counts:
            child(d,b'Count').props[0]=counts[d.props[0]]
    encode_bin.write(str(output),enc(a.r),a.v)
    check=Asset(output)
    # Everything connected to an original animation, plus the rest transform/pose hierarchy,
    # must compare byte-for-byte as parsed. No orphan FBX pointers.
    prior=Asset(source)
    for e in prior.objects:
        if e.id in {b'Model',b'NodeAttribute',b'Pose',b'AnimationCurve',b'AnimationCurveNode',
                    b'AnimationStack',b'AnimationLayer'}:
            assert check.index[e.props[0]]==e,e.props[:2]
    assert child(check.r,b'Takes')==child(prior.r,b'Takes')
    assert all(c in check.conns for c in prior.conns)
    assert all(all(i==0 or i in check.index for i in c.props[1:3]) for c in check.conns)
    print('Preserved all model nodes, bind poses and animation clips exactly.')

if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source',type=Path)
    parser.add_argument('donor',type=Path)
    parser.add_argument('output',type=Path)
    x=parser.parse_args(sys.argv[sys.argv.index('--')+1:])
    install(x.source,x.donor,x.output)
