"""Offline geometry, serialized prefab integrity and placement audit (Python + numpy).
Optional argument selects the original commit before the first furniture pass.
"""
import json,re,sys,subprocess,pathlib,numpy as np
P=pathlib.Path(__file__).resolve().parents[3]
K=P/'Assets/_Game/Floors/ChildhoodII/InteriorKitRooms'
D=K/'Detailed'
base=sys.argv[1] if len(sys.argv)>1 else 'bbddb01ee176436c90df98925efc2a6cdb9adb76'
def original(f):
    return subprocess.check_output(['git','show',base+':'+str(f.relative_to(P))],cwd=P,text=True)
def docs(t):return {int(a):(int(k),b) for k,a,b in re.findall(r'--- !u!(\d+) &(-?\d+)(?: stripped)?\n(.*?)(?=\n--- !u!|\Z)',t,re.S)}
def guid(f):return re.search(r'^guid: (\w+)',f.with_suffix(f.suffix+'.meta').read_text(),re.M)[1]
def id_(b,k):return int(re.search(k+r': \{fileID: (-?\d+)',b)[1])
def vf(b,k):return [float(x) for x in re.findall(r'\w: ([^,}]+)',re.search(k+r': \{([^}]+)\}',b)[1])]
def vb(p):
    t=p.read_text()
    v=np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]+)',t)[1]),'<f4').reshape(-1,8)
    idx=np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]+)',t)[1]),'<u2').reshape(-1,3)
    assert int(re.search(r'm_VertexCount: (\d+)',t)[1])==len(v)
    assert int(re.search(r'm_DataSize: (\d+)',t)[1])==v.nbytes
    assert int(re.search(r'indexCount: (\d+)',t)[1])==idx.size
    return v,idx
def rot(q):
    x,y,z,w=q
    return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],
                     [2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],
                     [2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
def trs(t):
    m=np.eye(4);m[:3,:3]=rot(vf(t,'m_LocalRotation'))@np.diag(vf(t,'m_LocalScale'));m[:3,3]=vf(t,'m_LocalPosition');return m
def apply(p,m):return p@m[:3,:3].T+m[:3,3]
def tr_chain(tr_by_id,tid,formtid):
    m=np.eye(4)
    while tid!=formtid:
      t=tr_by_id[tid];m=trs(t)@m;tid=id_(t,'m_Father')
    return m
def remove_children(b,ids):
    for i in ids:b=b.replace(f'  - {{fileID: {i}}}\n','')
    return b.replace('  m_Children:\n  m_Father:','  m_Children: []\n  m_Father:')
def ray_y(v,idx,x,z):
    tri=v[idx];a,b,c=tri.transpose(1,0,2);u=b-a;w=c-a
    det=u[:,0]*w[:,2]-u[:,2]*w[:,0]
    good=abs(det)>1e-10
    k=np.divide((x-a[:,0])*w[:,2]-(z-a[:,2])*w[:,0],det,out=np.zeros_like(det),where=good)
    l=np.divide(u[:,0]*(z-a[:,2])-u[:,2]*(x-a[:,0]),det,out=np.zeros_like(det),where=good)
    sel=good&(k>=-1e-6)&(l>=-1e-6)&(k+l<=1.000001)
    return float((a[:,1]+u[:,1]*k+w[:,1]*l)[sel].max()) if sel.any() else None
old_data={guid(f):vb(f) for f in K.glob('Inexact profile *.asset')}
olds={g:v for g,(v,i) in old_data.items()}
detailed={guid(f):(*vb(f),f.stem) for f in list(D.glob('*.asset'))+list((D/'StoryPaper').glob('*.asset'))}
BATH={'Accordion radiator','Crooked basin','Glass medicine shelf','Scuffed marble shelf','Rounded CRT with mute dial','Long tuning receiver'}
STORY={'Splintered triple frame','Swollen photograph frame','Pinboard of erasures','Heavy rug with turned edge','Door frame that stretches','Chair without back'}
FRAGMENTS={"Clock with no numbers","Wall mirror splinter","Soft toy loop","Small toy chest lid","Hollow nightstand","Buckled curtain"}
RETAINED={'Splintered triple frame':{'Frame paper'},
          'Swollen photograph frame':{'Portrait mount','Print missing its centre'},
          'Pinboard of erasures':{'Folded drawing'}}
# Native mesh buffer audit: all pieces, including moving parts and glass.
for _,(v,i,n) in detailed.items():
    assert np.isfinite(v).all() and i.max()<len(v)
    q=v[i];cross=np.cross(q[:,1,:3]-q[:,0,:3],q[:,2,:3]-q[:,0,:3])
    assert (np.linalg.norm(cross,axis=1)>1e-10).all(),n
    assert ((cross*q[:,:,3:6].mean(axis=1)).sum(axis=1)>0).all(),n
    assert np.max(np.abs(np.linalg.norm(v[:,3:6],axis=1)-1))<.00005,n
    if n.startswith('StoryPaper_'):
      uv=v[:,6:];assert uv.min()>=0 and uv.max()<=1
      front=q[:,:,6:];a=front[:,1]-front[:,0];b=front[:,2]-front[:,0];area=np.abs(a[:,0]*b[:,1]-a[:,1]*b[:,0])*.5
      assert abs(area.sum()-1)<.00001,(n,area.sum())
    else:
      tile=np.floor(q[:,:,6:]*np.array([4,2])).astype(int)
      assert ((tile==tile[:,0:1,:]).all()),n
report=[];rooms=set();tri_total=0;placements=0;animated=[];retained_art=[];fragment_tiles={}
for f in sorted(D.glob('*.asset')):
    if ' - ' in f.stem:continue
    name=f.stem
    old=docs(original(K/(name+'.prefab')))
    new=docs((K/(name+'.prefab')).read_text())
    formid=next(k for k,(cls,b) in old.items() if cls==1 and 'm_Name: Authored mesh arrangement\n' in b)
    tr_old={id_(b,'m_GameObject'):(k,b) for k,(cls,b) in old.items() if cls==4}
    tr_new={id_(b,'m_GameObject'):(k,b) for k,(cls,b) in new.items() if cls==4}
    tr_by_id={k:b for k,(cls,b) in new.items() if cls==4}
    formtid=tr_old[formid][0]
    added=[(k,cls,b) for k,(cls,b) in new.items() if k not in old]
    extra_tr=[k for k,cls,_ in added if cls==4]
    assert len(added)==2+4*len(extra_tr),(name,len(added))
    # Exact original GameObjects, all transforms, old meshes and collider
    # components remain; only old renderers disabled, new children appended.
    paper_filters=[]
    for k,(cls,b) in old.items():
        newcls,nb=new[k];assert cls==newcls
        if cls==23:
            go=old[id_(b,'m_GameObject')][1]
            label=re.search(r'm_Name: ([^\n]+)',go)[1]
            preserved=label in RETAINED.get(name,set())
            assert (b if preserved else b.replace('m_Enabled: 1','m_Enabled: 0')).rstrip()==nb.rstrip()
            if preserved:
              # Preserve Material and renderer IDs exactly; their new paper mesh
              # is audited separately, including one complete front UV image.
              retained_art.append(dict(model=name,label=label,id=k))
              assert 'm_Enabled: 1' in nb
        elif cls==33 and re.search(r'm_Name: ([^\n]+)',old[id_(b,'m_GameObject')][1])[1] in RETAINED.get(name,set()):
            g0=re.search(r'm_Mesh: .*guid: (\w+)',nb)[1]
            assert detailed[g0][2].startswith('StoryPaper_')
            assert re.sub(r'm_Mesh: \{[^}]+\}', '', b).rstrip()==re.sub(r'm_Mesh: \{[^}]+\}', '', nb).rstrip()
            paper_filters.append((id_(b,'m_GameObject'),g0))
        elif k==formid:
            assert re.sub(r'  - component: \{fileID: \d+\}\n','',b)==re.sub(r'  - component: \{fileID: \d+\}\n','',nb)
        elif cls==4:assert b.rstrip()==remove_children(nb,extra_tr).rstrip(),(name,k)
        else:assert b.rstrip()==nb.rstrip(),(name,k)
    p=[]
    for cls,b in old.values():
        if cls!=33:continue
        g=id_(b,'m_GameObject');t=tr_old[g][1];g0=re.search(r'm_Mesh: .*guid: (\w+)',b)[1]
        local=olds[g0][:,:3];p.append(apply(local,trs(t)))
    p=np.concatenate(p)
    verts=[];indices=[];part_count=0;model_tris=0
    for k,cls,b in added:
        if cls!=33:continue
        gid=id_(b,'m_GameObject');g0=re.search(r'm_Mesh: .*guid: (\w+)',b)[1]
        vv,ii,modelname=detailed[g0]
        assert modelname==name or modelname.startswith(name+' - ')
        tid=tr_new[gid][0];matrix=tr_chain(tr_by_id,tid,formtid)
        draw=next(rb for rc,rb in new.values() if rc==23 and id_(rb,'m_GameObject')==gid)
        assert 'm_Enabled: 1' in draw
        mat='CabinetGlass.mat' if modelname.endswith(' - glass') else ('BathMedia.mat' if name in BATH else 'Story.mat' if name in STORY else 'Fragments.mat' if name in FRAGMENTS else 'Furniture.mat')
        assert guid(D/mat) in draw
        if mat=='CabinetGlass.mat':
            assert 'm_CastShadows: 0' in draw
            mt=(D/mat).read_text();assert 'RenderType: Transparent' in mt and '- _ZWrite: 0' in mt
            assert float(re.search(r'_BaseColor: .*a: ([^}]+)',mt)[1])<=.1
        if ' - moving ' in modelname:
            target=modelname.split(' - moving ')[1]
            parentid=id_(tr_new[gid][1],'m_Father');parent=tr_by_id[parentid]
            parentgo=new[id_(parent,'m_GameObject')][1]
            assert 'm_Name: '+target+'\n' in parentgo and parentid in old
            # Verify actual room motion still points to this historical transform.
            room=K.parent/'Rooms'/('ch2-crooked-clockwall.prefab' if target=='Pendulum' else 'ch2-television-tide.prefab')
            rd=docs(room.read_text())
            targets=[k for k,(c,block) in rd.items() if c==4 and f'm_CorrespondingSourceObject: {{fileID: {parentid}, guid: {guid(K/(name+".prefab"))}, type: 3}}' in block]
            assert targets,(target,parentid)
            assert any(f'movingDetail: {{fileID: {id}}}' in room.read_text() for id in targets)
            # Original swing is about the named Transform, while static model
            # vertices remain attached only to form. Check both extrema.
            center=vv[:,:3].mean(0);local=trs(parent)
            angle=np.deg2rad(6 if target=='Pendulum' else 8)
            signs=[]
            for a in (-angle,angle):
                q=np.eye(4);q[:3,:3]=np.array([[np.cos(a),-np.sin(a),0],[np.sin(a),np.cos(a),0],[0,0,1]])
                # rotation before the existing non-uniform authored scale
                rr=np.eye(4);rr[:3,:3]=rot(vf(parent,'m_LocalRotation'));rr[:3,3]=vf(parent,'m_LocalPosition')
                sc=np.diag([*vf(parent,'m_LocalScale'),1.0]);pos=apply(center[None,:],rr@q@sc)[0]
                signs.append(pos)
            travel=float(np.linalg.norm(signs[1]-signs[0]));assert travel>0.0001
            animated.append(dict(target=target,room=room.stem,extreme_travel_m=travel))
        indices.append(ii+sum(len(v) for v in verts));verts.append(apply(vv[:,:3],matrix));part_count+=1;model_tris+=len(ii)
    for gid,g0 in paper_filters:
        vv,ii,papername=detailed[g0]
        matrix=tr_chain(tr_by_id,tr_new[gid][0],formtid)
        indices.append(ii+sum(len(v) for v in verts));verts.append(apply(vv[:,:3],matrix));model_tris+=len(ii)
    v=np.concatenate(verts);i=np.concatenate(indices)
    err=max(abs(p.min(0)-v.min(0)).max(),abs(p.max(0)-v.max(0)).max())
    assert err<.000003,(f,err,p.min(0),v.min(0),p.max(0),v.max(0))
    pf_guid=guid(K/(name+'.prefab'));count=0
    for r in (K.parent/'Rooms').glob('*.prefab'):
        t=r.read_text()
        c=len(re.findall(r'm_SourcePrefab: \{fileID: 100100000, guid: '+pf_guid,t))
        if c:rooms.add(r.name);count+=c
    placements+=count;tri_total+=model_tris
    if name=='Crooked basin':
        interior=[ray_y(v,i,x,z) for x,z in [(0.13,0),(.02,0),(.25,0),(.13,-.09),(.02,.08)]]
        rim=[ray_y(v,i,x,z) for x,z in [(-.385,0),(.65,0),(.13,-.39),(.13,.38)]]
        # True recessed bowl, not a shallow cube surface.
        assert all(x is not None for x in interior+rim),(interior,rim)
        assert max(interior)<min(rim)-.04,(interior,rim)
    if name=='Scuffed marble shelf':
        oldtris=[];offset=0
        for cls,b in old.values():
            if cls!=33:continue
            g0=re.search(r'm_Mesh: .*guid: (\w+)',b)[1]
            ov,oi=old_data[g0];oldtris.append(oi+offset);offset+=len(ov)
        ix=np.concatenate(oldtris)
        contact_delta=[]
        for x,z in [(0,0),(.2,0),(-.2,0),(0,.12),(0,-.12)]:
            old_y=ray_y(p,ix,x,z);new_y=ray_y(v,i,x,z)
            assert old_y is not None and new_y is not None
            contact_delta.append(abs(old_y-new_y))
        # The old uneven, jagged upper surface is now flat; its broad usable
        # top remains within 4cm at the same five existing central contact positions.
        assert max(contact_delta)<.04,contact_delta
    if name=='Heavy rug with turned edge':
        # Central lower-facing pile remains in physical contact with the floor.
        # The curved top/bottom edges can rise, but must not lift the entire rug.
        rv,ri,_=detailed[guid(f)]
        bottom=rv[(abs(rv[:,0])<.55)&(abs(rv[:,2])<.30)&(rv[:,4]<-.5)]
        assert len(bottom)>500 and bottom[:,1].min()<.001 and bottom[:,1].max()<.006
        rug_contact=dict(samples=len(bottom),min_m=float(bottom[:,1].min()),max_m=float(bottom[:,1].max()))
    if name in FRAGMENTS:
        vv,ii,_=detailed[guid(f)]
        tiles=np.floor(vv[:,6:]*np.array([4,2])).astype(int)
        counts=np.bincount(tiles[:,0]+4*tiles[:,1],minlength=8)
        expected={'Clock with no numbers':(0,4,5,6),'Wall mirror splinter':(0,1,7),
                  'Soft toy loop':(2,3,5,6),'Small toy chest lid':(0,1,4,5),
                  'Hollow nightstand':(0,1,2,4),'Buckled curtain':(2,4,5)}[name]
        assert all(counts[t]>0 for t in expected),(name,counts)
        if name=='Buckled curtain':
            assert counts[2]>5000 and counts[6]==0,counts # the fabric, not ivory dial
        fragment_tiles[name]=[int(x) for x in counts]
    if name=='Door frame that stretches':
        assert not any(c in {64,65,136,135} for c,_ in new.values()),"Decorative doorway must not gain a collider"
    report.append(dict(name=name,triangles=model_tris,vertices=len(v),placements=count,renderers=part_count,
        retained_renderers=sum(1 for x in retained_art if x['model']==name),bounds_error_m=float(err)))
assert len(report)==31,(placements,rooms)
assert placements>=65,(placements,rooms)
assert all(x["placements"]>0 for x in report),report
assert len(animated)==2,animated
assert len(retained_art)==12,retained_art
# Verify actual existing room material override references for both portraits
# and written papers. Room YAML is unchanged; original renderer IDs are active.
photo_guid=guid(K/'Swollen photograph frame.prefab')
photo_id=next(x['id'] for x in retained_art if x['label']=='Print missing its centre')
photo_room=(K.parent/'Rooms/ch2-overgrown-frames.prefab').read_text()
photo_materials={guid(P/'Assets/_Game/Art/Materials/Family Photograph A.mat'),
                 guid(P/'Assets/_Game/Art/Materials/Family Photograph B.mat')}
photo_refs=set(re.findall(r'target: \{fileID: '+str(photo_id)+r', guid: '+photo_guid+r', type: 3\}\n      propertyPath: [^\n]+\n      value: [^\n]*\n      objectReference: \{fileID: 2100000, guid: (\w+)',photo_room))
assert photo_refs==photo_materials,photo_refs
pin_guid=guid(K/'Pinboard of erasures.prefab')
paper_guid=guid(K.parent/'RoomSurfaces/School paper and chalk.mat')
pin_room=(K.parent/'Rooms/ch2-drawing-wall.prefab').read_text()
paper_refs=0
for x in retained_art:
    if x['model']!='Pinboard of erasures':continue
    refs=re.findall(r'target: \{fileID: '+str(x['id'])+r', guid: '+pin_guid+r', type: 3\}\n      propertyPath: [^\n]+\n      value: [^\n]*\n      objectReference: \{fileID: 2100000, guid: '+paper_guid,pin_room)
    paper_refs+=len(refs)
assert paper_refs>=8,paper_refs
meta_guids=[re.search(r'^guid: (\w+)',f.read_text(),re.M)[1] for f in D.rglob('*.meta')]
assert len(meta_guids)==len(set(meta_guids))
print(json.dumps(dict(models=report,meshes=len(detailed),triangles_total=tri_total,placements=placements,rooms=sorted(rooms),animated=animated,basin_interior=interior,basin_rim=rim,marble_contact_delta=contact_delta,rug_contact=rug_contact,retained_art=retained_art,photo_overrides=len(photo_refs),paper_overrides=paper_refs,fragment_tiles=fragment_tiles),indent=2))
