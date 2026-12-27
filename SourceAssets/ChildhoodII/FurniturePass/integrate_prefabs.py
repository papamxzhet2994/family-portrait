"""Install detailed native meshes without changing old prefab object IDs or room overrides."""
import pathlib,re,uuid,subprocess
P=pathlib.Path(__file__).resolve().parents[3]
K=P/'Assets/_Game/Floors/ChildhoodII/InteriorKitRooms'
D=K/'Detailed'
BATH={'Accordion radiator','Crooked basin','Glass medicine shelf','Scuffed marble shelf','Rounded CRT with mute dial','Long tuning receiver'}
STORY={'Splintered triple frame','Swollen photograph frame','Pinboard of erasures','Heavy rug with turned edge','Door frame that stretches','Chair without back'}
FRAGMENTS={"Clock with no numbers","Wall mirror splinter","Soft toy loop","Small toy chest lid","Hollow nightstand","Buckled curtain"}
RETAINED={'Splintered triple frame':{'Frame paper'},
          'Swollen photograph frame':{'Portrait mount','Print missing its centre'},
          'Pinboard of erasures':{'Folded drawing'}}
PAPERS={'Frame paper':('Blank_A','Blank_B','Blank_C'),'Portrait mount':('Mount',),'Print missing its centre':('Photo',),'Folded drawing':('Note_A','Note_B','Note_C')}
def uid(n):return uuid.uuid5(uuid.NAMESPACE_URL,'family-portrait/childhood-ii/furniture-pass/'+n).hex
def tidy(text):return '\n'.join(line.rstrip() for line in text.splitlines())+'\n'
def meta(path,contents):path.write_text(tidy('fileFormatVersion: 2\nguid: '+uid(path.name.removesuffix('.meta'))+'\n'+contents))
def native_material_meta(p):meta(p,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
meta(D.with_suffix('.meta'),'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
if (D/'StoryPaper').exists():
    meta(D/'StoryPaper.meta','folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
for name,srgb in [(kind+suffix+'.png',srgb) for kind in ('Furniture','BathMedia','Story','Fragments') for suffix,srgb in [('Atlas',1),('MetallicSmoothness',0)] if (D/(kind+suffix+'.png')).exists()]:
    path=D/(name+'.meta')
    meta(path,f"""TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: {srgb}
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 4
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  textureType: 0
  textureShape: 1
  maxTextureSize: 2048
  textureCompression: 1
  alphaSource: {0 if srgb else 1}
  alphaIsTransparency: 0
  isReadable: 0
""")
for kind,title in [('Furniture','Repaired household atlas'),('BathMedia','Old enamel and Bakelite atlas'),('Story','Walnut cork and woven stories atlas'),('Fragments','Ash fabric and tarnished fragments atlas')]:
    if not (D/(kind+'Atlas.png')).exists():continue
    m=(K.parent/'Materials/Swollen mahogany.mat').read_text()
    m=m.replace('m_Name: Swollen mahogany','m_Name: '+title)
    m=m.replace('m_ValidKeywords: []','m_ValidKeywords:\n  - _METALLICSPECGLOSSMAP')
    for slot,name in [('_BaseMap',kind+'Atlas.png'),('_MainTex',kind+'Atlas.png'),('_MetallicGlossMap',kind+'MetallicSmoothness.png')]:
        m=m.replace(f'- {slot}:\n        m_Texture: {{fileID: 0}}',f'- {slot}:\n        m_Texture: {{fileID: 2800000, guid: {uid(name)}, type: 3}}')
    m=re.sub(r'(- _BaseColor: |- _Color: )\{[^}]+\}',r'\g<1>{r: 1, g: 1, b: 1, a: 1}',m)
    m=m.replace('- _Smoothness: 0.12','- _Smoothness: 1').replace('- _Metallic: 0','- _Metallic: 1')
    (D/(kind+'.mat')).write_text(tidy(m))
    native_material_meta(D/(kind+'.mat.meta'))
if (D/'Glass medicine shelf - glass.asset').exists():
    template='Assets/_Game/Resources/ChildhoodIFurniture/GlassCoffeeTable/FPR_GlassCoffeeTable_Glass.mat'
    glass=(P/template).read_text() if (P/template).exists() else subprocess.check_output(['git','show','HEAD:'+template],cwd=P,text=True)
    glass=glass.replace('m_Name: FPR_GlassCoffeeTable_Glass','m_Name: Clear old cabinet glass')
    glass=re.sub(r'(- _BaseColor: |- _Color: )\{[^}]+\}',r'\g<1>{r: 0.40, g: 0.63, b: 0.56, a: 0.10}',glass)
    glass=glass.replace('- _Smoothness: 0.69','- _Smoothness: 0.78')
    (D/'CabinetGlass.mat').write_text(tidy(glass));native_material_meta(D/'CabinetGlass.mat.meta')
def id_for(name):return int(uid(name)[:15],16)+1
def component_id(b,k):return re.search(k+r': \{fileID: (-?\d+)\}',b)[1]
def chunks(t):return list(re.finditer(r'--- !u!(\d+) &(-?\d+)\n(.*?)(?=\n--- !u!|\Z)',t,re.S))
def append_child(block,id):
    if 'm_Children: []\n' in block:return block.replace('m_Children: []\n',f'm_Children:\n  - {{fileID: {id}}}\n')
    return block.replace('  m_Father: ',f'  - {{fileID: {id}}}\n  m_Father: ',1)
def source_parts(t,gid,mesh,material):
    cs=chunks(t)
    filt=next(a[3] for a in cs if a[1]=='33')
    rnd=next(a[3] for a in cs if a[1]=='23')
    filt=re.sub(r'm_GameObject: \{fileID: -?\d+\}',f'm_GameObject: {{fileID: {gid}}}',filt)
    filt=re.sub(r'm_Mesh: \{[^}]+\}',f'm_Mesh: {{fileID: 4300000, guid: {uid(mesh)}, type: 2}}',filt)
    rnd=re.sub(r'm_GameObject: \{fileID: -?\d+\}',f'm_GameObject: {{fileID: {gid}}}',rnd)
    rnd=re.sub(r'm_Enabled: \d+', 'm_Enabled: 1',rnd,count=1)
    rnd=re.sub(r'm_Materials:\n  - \{[^}]+\}',f'm_Materials:\n  - {{fileID: 2100000, guid: {uid(material)}, type: 2}}',rnd)
    if material=='CabinetGlass.mat':rnd=rnd.replace('m_CastShadows: 1','m_CastShadows: 0').replace('m_ReceiveShadows: 1','m_ReceiveShadows: 0')
    return filt,rnd
for path in sorted(D.glob('*.asset')):
    name=path.stem
    if ' - ' in name:continue
    f=K/(name+'.prefab')
    t=f.read_text()
    mat='BathMedia.mat' if name in BATH else 'Story.mat' if name in STORY else 'Fragments.mat' if name in FRAGMENTS else 'Furniture.mat'
    cs=chunks(t)
    form=next(a for a in cs if a[1]=='1' and 'm_Name: Authored mesh arrangement\n' in a[3])
    fid=form[2];filterid=id_for(name+' mesh filter');renderid=id_for(name+' renderer')
    if uid(path.name) not in t:
        assert all(int(x[2]) not in (filterid,renderid) for x in cs)
        filt,rnd=source_parts(t,fid,path.name,mat)
        # Keep historical child GameObjects, renderer IDs and every transform intact:
        # nested room prefab overrides reference them. Only disable old renderers.
        retained_ids={a[2] for a in cs if a[1]=='1' and re.search(r'm_Name: ([^\n]+)',a[3])[1] in RETAINED.get(name,set())}
        for a in reversed(cs):
            b=a[3]
            if a[1]=='23' and component_id(b,'m_GameObject') not in retained_ids:b=b.replace('m_Enabled: 1','m_Enabled: 0')
            elif a[1]=='1' and a[2]==fid:
                b=b.replace('  m_Layer: ',f'  - component: {{fileID: {filterid}}}\n  - component: {{fileID: {renderid}}}\n  m_Layer: ',1)
            if b!=a[3]:t=t[:a.start(3)]+b+t[a.end(3):]
        t=t.rstrip()+f'\n--- !u!33 &{filterid}\n{filt.rstrip()}\n--- !u!23 &{renderid}\n{rnd.rstrip()}\n'
    # Any detailed moving prop is a child of the *original* moving Transform.
    # Room cue components still resolve and animate exactly the historical target.
    # Separate transparent glass uses an ordinary child under the authored form.
    for aux in sorted(D.glob(name+' - *.asset')):
        if uid(aux.name) in t:continue
        suffix=aux.stem[len(name+' - '):]
        target=suffix.removeprefix('moving ') if suffix.startswith('moving ') else 'Authored mesh arrangement'
        material='CabinetGlass.mat' if suffix=='glass' else mat
        childname='Clear cabinet panes' if suffix=='glass' else 'Refined '+target
        cs=chunks(t);parent=next(a for a in cs if a[1]=='1' and 'm_Name: '+target+'\n' in a[3])
        parenttr=next(a for a in cs if a[1]=='4' and component_id(a[3],'m_GameObject')==parent[2])
        gid=id_for(aux.stem+' go');tid=id_for(aux.stem+' transform');fi=id_for(aux.stem+' filter');ri=id_for(aux.stem+' renderer')
        assert all(int(x[2]) not in (gid,tid,fi,ri) for x in cs)
        filt,rnd=source_parts(t,gid,aux.name,material)
        b=append_child(parenttr[3],tid)
        t=t[:parenttr.start(3)]+b+t[parenttr.end(3):]
        t=t.rstrip()+f"""
--- !u!1 &{gid}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {{fileID: {tid}}}
  - component: {{fileID: {fi}}}
  - component: {{fileID: {ri}}}
  m_Layer: 0
  m_Name: {childname}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &{tid}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {gid}}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {{fileID: {parenttr[2]}}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
--- !u!33 &{fi}
{filt.rstrip()}
--- !u!23 &{ri}
{rnd.rstrip()}
"""
    if (D/'StoryPaper').exists():
        cs=chunks(t)
        for label in RETAINED.get(name,set()):
            gids=[a[2] for a in cs if a[1]=='1' and 'm_Name: '+label+'\n' in a[3]]
            def x(gid):
                tr=next(a[3] for a in cs if a[1]=='4' and component_id(a[3],'m_GameObject')==gid)
                return float(re.search(r'm_LocalPosition: \{x: ([^,]+)',tr)[1])
            variants=PAPERS[label]
            for i,gid in enumerate(sorted(gids,key=x)):
                cs=chunks(t);a=next(a for a in cs if a[1]=='33' and component_id(a[3],'m_GameObject')==gid)
                asset='StoryPaper_'+variants[i%len(variants)]+'.asset'
                assert (D/'StoryPaper'/asset).exists()
                b=re.sub(r'm_Mesh: \{[^}]+\}',f'm_Mesh: {{fileID: 4300000, guid: {uid(asset)}, type: 2}}',a[3])
                t=t[:a.start(3)]+b+t[a.end(3):]
    f.write_text(t)
