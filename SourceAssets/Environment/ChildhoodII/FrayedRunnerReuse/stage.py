from pathlib import Path
import re, uuid, shutil, json, difflib, subprocess
root=Path(r'C:\Users\papamxzhet\FamilyPortrait')
baseproj=root/'Builds/FP_DotIntroLatestApproved_20261230'
src=root/'Builds/FP_DotFrayedRunnerReuse_V3_20261230'
stage=src/'Integration'
assetrel=Path('Assets/_Game/Art/Environment/ChildhoodII/FrayedRunnerReuse')
a=stage/assetrel; a.mkdir(parents=True,exist_ok=True)
base=root/'Assets/_Game/Resources/ChildhoodPiggyBankArt'
def uid(s):return uuid.uuid5(uuid.NAMESPACE_URL,'FamilyPortrait/ChildhoodII/FrayedRunnerReuse/'+s).hex
def write(p,s):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s,encoding='utf-8',newline='\n')
def repl_guid(s,g):return re.sub(r'(?m)^guid: [0-9a-f]{32}$','guid: '+g,s,count=1)
def color(v):return round(12.92*v if v<=.0031308 else 1.055*(v**(1/2.4))-.055,7)
audit=json.loads((src/'audit.json').read_text())
mp={'FrayedRunnerLong':'EntryRunner/FP_EntryRunner_Cloth.mat','FrayedRugHorizontal':'LivingRoomRug/FPR_LivingRoomRug.mat'}
for n,m in audit['meshes'].items():
    matpath=baseproj/'Assets/_Game/Resources/ChildhoodIFurniture'/mp[n]
    guid=re.search(r'(?m)^guid: ([0-9a-f]{32})$',Path(str(matpath)+'.meta').read_text())[1]
    external=f'  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: {m["material"]}\n    second: {{fileID: 2100000, guid: {guid}, type: 2}}\n'
    shutil.copyfile(src/(n+'.fbx'),a/(n+'.fbx'))
    fbxmeta=repl_guid((base/'Intact.fbx.meta').read_text(),uid(n+'.fbx'))
    fbxmeta=re.sub(r'(?ms)  internalIDToNameTable: \[\]\n  externalObjects:\n.*?(?=  materials:)', '  internalIDToNameTable: []\n  externalObjects:\n'+external,fbxmeta).replace('preserveHierarchy: 1','preserveHierarchy: 0')
    write(a/(n+'.fbx.meta'),fbxmeta)
    for k,tint in audit['tints'].items():
        if ('EntryRunner' if n=='FrayedRunnerLong' else 'LivingRoomRug') not in k:continue
        material=matpath.read_text().replace('m_Name: '+m['material'],'m_Name: '+k)
        col=[color(v) for v in tint]
        material,count=re.subn(r'(?m)(    - (?:_BaseColor|_Color):) \{r: 1, g: 1, b: 1, a: 1\}',lambda x:x[1]+f' {{r: {col[0]}, g: {col[1]}, b: {col[2]}, a: 1}}',material)
        assert count==2
        write(a/(k+'.mat'),material);write(a/(k+'.mat.meta'),repl_guid(Path(str(matpath)+'.meta').read_text(),uid(k+'.mat')))
write(Path(str(a)+'.meta'),f'fileFormatVersion: 2\nguid: {uid("folder")}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
mapping=[]
for t in audit['placements']:
    old=subprocess.check_output(['git','-C',str(baseproj),'show','d0cac410:Assets/_Game/Floors/ChildhoodII/Rooms/'+t['room']+'.prefab'],text=True,encoding='utf-8')
    blocks=re.split(r'(?=^--- !u!)',old,flags=re.M);record={}
    for b in blocks:
        if not b.startswith(('--- !u!4 ','--- !u!33 ','--- !u!23 ','--- !u!65 ')):continue
        if 'm_GameObject: {fileID: '+t['id']+'}' not in b:continue
        typ,id=re.match(r'--- !u!(\d+) &(\d+)',b).groups();record[typ]=(id,b)
    assert set(record)=={'4','33','23'}
    for key,field in [('pos','Position'),('rot','Rotation'),('scale','Scale')]:
        actual=[float(v) for v in re.search(r'm_Local'+field+r': \{x: ([^,]+), y: ([^,]+), z: ([^,}]+)'+(r', w: ([^}]+)' if key=='rot' else '')+r'\}',record['4'][1]).groups()]
        assert actual==t[key],(t,key,actual)
    assert t['old_material_guid'] in record['23'][1]
    material='FP_CH2_'+('EntryRunner' if t['new_mesh']=='FrayedRunnerLong' else 'LivingRoomRug')+'_'+('BlueGray' if t['old_material_guid']=='72183f2b28b75a39d3afc677734b2b0c' else 'SageGreen')
    mapping.append(dict(t,mesh_filter_id=record['33'][0],mesh_renderer_id=record['23'][0],transform_id=record['4'][0],material=material,material_guid=uid(material+'.mat'),native_asset_path=(assetrel/(t['new_mesh']+'Native.asset')).as_posix(),collider=False))
assert len(mapping)==7
write(src/'FrayedRunnerReuse-mapping.json',json.dumps(mapping,indent=2))
author=Path('Assets/_Game/Scripts/Editor/ChildhoodIITableauxAuthor.cs')
oldcs=subprocess.check_output(['git','-C',str(baseproj),'show','d0cac410:'+author.as_posix()],text=True,encoding='utf-8')
marker='                PrefabUtility.SaveAsPrefabAsset(room,path);'
assert oldcs.count(marker)==1
newcs=oldcs.replace(marker,'''                ApplyFrayedRunnerReuse(room, path);
'''+marker)
marker2='        // Use the approved sculpt rather than letting a later Bake regenerate the old rack.'
cases='\n'.join('                "Rooms/'+t['room']+'.prefab" => ("'+t['new_mesh']+'", "'+t['material']+'"),' for t in mapping)
method='''        // Preserve the seven original walkable floor-cloth transforms and collision policy.
        // Each mesh reuses the approved first-floor hem, fabric UV and existing texture maps.
        internal static void ApplyFrayedRunnerReuse(GameObject room, string path)
        {
            const string modelRoot = "Assets/_Game/Art/Environment/ChildhoodII/FrayedRunnerReuse/";
            if (!path.StartsWith(Root, StringComparison.Ordinal)) return;
            (string mesh, string material) = path.Substring(Root.Length) switch
            {
'''+cases+'''
                _ => (null, null)
            };
            if (mesh == null) return;
            var parts = room.GetComponentsInChildren<MeshFilter>(true)
                .Where(x => x.gameObject.name == "Frayed runner").ToArray();
            var model = AssetDatabase.LoadAssetAtPath<Mesh>(modelRoot + mesh + "Native.asset");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(modelRoot + material + ".mat");
            if (parts.Length != 1 || model == null || model.subMeshCount != 1 || mat == null ||
                parts[0].GetComponent<MeshRenderer>() == null || parts[0].GetComponent<Collider>() != null)
                throw new InvalidOperationException("Bake approved runner mesh and material first: " + path);
            parts[0].sharedMesh = model;
            parts[0].GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

'''
assert marker2 in newcs;newcs=newcs.replace(marker2,method+marker2)
write(src/'FrayedRunnerReuse-author.patch',''.join(difflib.unified_diff(oldcs.splitlines(True),newcs.splitlines(True),fromfile='a/'+author.as_posix(),tofile='b/'+author.as_posix())))
source=stage/'SourceAssets/Environment/ChildhoodII/FrayedRunnerReuse';source.mkdir(parents=True,exist_ok=True)
for f in ('build.py','FrayedRunnerReuse.blend','audit.json','FrayedRunnerReuse-mapping.json','stage.py'):shutil.copyfile(src/f,source/f)
write(source/'README.md','Existing approved Childhood I EntryRunner and LivingRoomRug geometry/UV reused, sized by exactly original seven floor transforms. Original material texture/normal/metallic atlas GUIDs are shared; four new lightweight material clones tint the base-color property only. Linear Blender tint mapped to Unity serialized sRGB. No duplicated artwork or texture assets; no collision changes. Rebuild Blender 5.2.1: blender -b -t 2 --python build.py -- <folder>. Bake two native assets and ApplyFrayedRunnerReuse(room,path). Unity target x,z,-y; verify actual native import.\n')
print(json.dumps({'placements':len(mapping),'no_colliders':True,'native_meshes':len(audit['meshes']),'new_mat_count':4,'duplicated_textures':0}))