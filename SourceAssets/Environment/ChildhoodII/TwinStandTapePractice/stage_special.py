from pathlib import Path
import re, uuid, shutil, json, difflib, subprocess
root=Path(r'C:\Users\papamxzhet\FamilyPortrait');baseproj=root/'Builds/FP_DotIntroLatestApproved_20261230'
base=root/'Assets/_Game/Resources/ChildhoodPiggyBankArt'
t=(base/'PiggyAlbedo.png.meta').read_text();material=(base/'FP_PiggyCeramicAtlas.mat').read_text()
resroot=Path('Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIISpecialArt')
def write(p,s):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s,encoding='utf-8',newline='\n')
def repl_guid(s,g):return re.sub(r'(?m)^guid: [0-9a-f]{32}$','guid: '+g,s,count=1)
def foldermeta(g):return f'fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
configs=[
('TwinStandTapePractice','DoubleTrouble',{'FP_TwinStand_WornSlateCloth':(0,.94),'FP_TwinStand_AgedIron':(.57,.70),'FP_TwinStand_OldCord':(0,.93),'FP_TwinStand_FadedPracticeCream':(0,.91),'FP_TwinStand_FadedTapeRust':(0,.92),'FP_TwinStand_FadedTapeBlue':(0,.92)},{'FPR_PuppetBooth':'PuppetBooth/FPR_PuppetBooth'})
]
author=Path('Assets/_Game/Scripts/Floors/FloorSession.ChildhoodIISpecialArt.cs')
oldcs=subprocess.check_output(['git','-C',str(baseproj),'show','d0cac410:'+author.as_posix()],text=True,encoding='utf-8')
for package,kind,props,existing in configs:
    src=root/'Builds'/('FP_Dot'+package+'_20261230');stage=src/'Integration'
    artrel=Path('Assets/_Game/Art/Environment/ChildhoodII')/package;resrel=resroot/package
    a=stage/artrel;r=stage/resrel;a.mkdir(parents=True,exist_ok=True);r.mkdir(parents=True,exist_ok=True)
    def uid(s):return uuid.uuid5(uuid.NAMESPACE_URL,'FamilyPortrait/ChildhoodIISpecialArt/'+package+'/'+s).hex
    audit=json.loads((src/'audit.json').read_text());resourceprefix='ChildhoodIISpecialArt/'+package+'/'
    material_resources={};material_guids={}
    used=set(x for v in audit['meshes'].values() for x in v['materials'])
    assert used==set(props)|set(existing),(package,used,set(props)|set(existing))
    for n,(me,ro) in props.items():
        shutil.copyfile(src/(n+'.png'),r/(n+'.png'));write(r/(n+'.png.meta'),repl_guid(t,uid(n+'.png')).replace('maxTextureSize: 2048','maxTextureSize: 512'))
        s=material.replace('FP_PiggyCeramicAtlas',n).replace('m_ValidKeywords:\n  - _METALLICSPECGLOSSMAP\n  - _NORMALMAP','m_ValidKeywords: []')
        s=s.replace('9fbe8de0292a564aa1928c6906e098d6',uid(n+'.png'))
        for g in ['99fc5d8ed7e95b25af79394f490c5628','daa85858d30d584b9354b85e8636e696']:s=s.replace('{fileID: 2800000, guid: '+g+', type: 3}','{fileID: 0}')
        s=s.replace('- _Metallic: 0','- _Metallic: '+str(me)).replace('- _Smoothness: 1','- _Smoothness: '+str(round(1-ro,3)))
        write(r/(n+'.mat'),s);write(r/(n+'.mat.meta'),repl_guid((base/'FP_PiggyCeramicAtlas.mat.meta').read_text(),uid(n+'.mat')))
        material_resources[n]=resourceprefix+n;material_guids[n]=uid(n+'.mat')
    for n,p in existing.items():
        material_resources[n]='ChildhoodIFurniture/'+p
        material_guids[n]=re.search(r'(?m)^guid: ([0-9a-f]{32})$',(baseproj/'Assets/_Game/Resources/ChildhoodIFurniture'/Path(p+'.mat.meta')).read_text())[1]
    mapping={};newcs=oldcs
    for n,mesh in audit['meshes'].items():
        mats=mesh['materials'];external=''
        for mat in mats:external+=f'  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: {mat}\n    second: {{fileID: 2100000, guid: {material_guids[mat]}, type: 2}}\n'
        shutil.copyfile(src/(n+'.fbx'),a/(n+'.fbx'))
        fbxmeta=repl_guid((base/'Intact.fbx.meta').read_text(),uid(n+'.fbx'))
        fbxmeta=re.sub(r'(?ms)  internalIDToNameTable: \[\]\n  externalObjects:\n.*?(?=  materials:)', '  internalIDToNameTable: []\n  externalObjects:\n'+external,fbxmeta).replace('preserveHierarchy: 1','preserveHierarchy: 0')
        write(a/(n+'.fbx.meta'),fbxmeta)
        info=dict(fbx=(artrel/(n+'.fbx')).as_posix(),fbx_guid=uid(n+'.fbx'),native=(resrel/(n+'Native.asset')).as_posix(),resource=resourceprefix+n+'Native',materials=[material_resources[x] for x in mats],material_guids=[material_guids[x] for x in mats],triangles=mesh['triangles'],bounds=mesh['bounds']);mapping[n]=info
        if n=='TapePractice':
            marker='            private void TapePractice(Vector3 p)\n            {\n'
            assert newcs.count(marker)==1
            call='                if (TryNativeScenicProp(p, "'+n+'", "'+info['resource']+'",\n                    '+',\n                    '.join('"'+x+'"' for x in info['materials'])+'))\n                    return;\n'
            newcs=newcs.replace(marker,marker+call)
    marker='            private void TwinStand(Vector3 p, int twin)\n            {\n'
    assert newcs.count(marker)==1
    def expression(n):
        info=mapping[n]
        return 'TryNativeScenicProp(p, "'+n+'", "'+info['resource']+'",\n                        '+',\n                        '.join('"'+x+'"' for x in info['materials'])+')'
    call='                if (twin < 0\n                    ? '+expression('TwinStandLeft')+'\n                    : '+expression('TwinStandRight')+')\n                    return;\n'
    newcs=newcs.replace(marker,marker+call)
    write(Path(str(a)+'.meta'),foldermeta(uid('artfolder')))
    write(Path(str(r)+'.meta'),foldermeta(uid('resfolder')))
    write(stage/Path(str(resroot)+'.meta'),foldermeta('d3eccdd07684551cba290a656410f775'))
    write(src/(package+'-mapping.json'),json.dumps(mapping,indent=2))
    write(src/(package+'-runtime.patch'),''.join(difflib.unified_diff(oldcs.splitlines(True),newcs.splitlines(True),fromfile='a/'+author.as_posix(),tofile='b/'+author.as_posix())))
    # Test native dimensions/material order after the actual source helper method; reflection avoids inaccessible Assembly-CSharp.
    testrel=Path('Assets/_Game/Tests/EditMode')/(kind+'NativeScenicTests.cs')
    checks=[]
    for i,(n,info) in enumerate(mapping.items()):
        bounds=info['bounds'];w=bounds[0][1]-bounds[0][0];h=bounds[2][1]-bounds[2][0];d=bounds[1][1]-bounds[1][0]
        names=', '.join('"'+x.split('/')[-1]+'"' for x in info['materials'])
        checks.append(f'            Check("{n}", {("p" if i==0 else "q" if i==1 else "r")}, {w:.4f}f, {h:.4f}f, {d:.4f}f, {bounds[2][0]:.4f}f, new[] {{ {names} }});')
    n0,n1,n2=mapping.keys()
    test='''using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Tests
{
    public sealed class KINDNativeScenicTests
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private GameObject host, authored;
        private object art;
        private Type scenic;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("Native scenery test");
            authored = new GameObject("Existing authored room");
            var floor = Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp", true);
            scenic = floor.GetNestedType("SpecialInterior", BindingFlags.NonPublic);
            var ctor = scenic.GetConstructors(Flags)[0];
            var kind = Enum.Parse(ctor.GetParameters()[7].ParameterType, "KIND");
            art = ctor.Invoke(new object[] { host.transform, authored.transform, new Vector2(6f, 4f),
                42, Array.Empty<Vector3>(), Vector3.zero, null, kind });
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(host);
            UnityEngine.Object.DestroyImmediate(authored);
        }

        [Test]
        public void ApprovedNativeSceneryReplacesOnlyTheThreeOriginalStaticVisuals()
        {
            Vector3 p = new(3f, 0f, 2f);
            Vector3 q = new(-3f, 0f, -2f);
            Vector3 r = new(0f, 0f, -3f);
            scenic.GetMethod("TwinStand", Flags).Invoke(art, new object[] { p, -1 });
            scenic.GetMethod("TwinStand", Flags).Invoke(art, new object[] { q, 1 });
            scenic.GetMethod("TapePractice", Flags).Invoke(art, new object[] { r });
            Assert.That(host.transform.childCount, Is.EqualTo(3), "Native visual must replace, not duplicate, procedural artwork.");
CHECKS
        }

        private void Check(string name, Vector3 position, float width, float height, float depth, float bottom, string[] materials)
        {
            Transform child = host.transform.Find(name);
            Assert.That(child, Is.Not.Null);
            Assert.That(child.localPosition, Is.EqualTo(position));
            Assert.That(child.localRotation, Is.EqualTo(Quaternion.identity));
            Assert.That(child.localScale, Is.EqualTo(Vector3.one));
            Assert.That(child.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(child.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
            var filter = child.GetComponent<MeshFilter>();
            var render = child.GetComponent<MeshRenderer>();
            Assert.That(filter.sharedMesh, Is.SameAs(Resources.Load<Mesh>("ChildhoodIISpecialArt/PACKAGE/" + name + "Native")));
            Assert.That(filter.sharedMesh.subMeshCount, Is.EqualTo(materials.Length));
            Assert.That(render.sharedMaterials, Has.Length.EqualTo(materials.Length));
            for (int i = 0; i < materials.Length; i++)
            {
                Assert.That(render.sharedMaterials[i], Is.Not.Null);
                Assert.That(render.sharedMaterials[i].name, Is.EqualTo(materials[i]));
            }
            Assert.That(render.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
            Assert.That(render.receiveShadows, Is.False);
            Assert.That(filter.sharedMesh.bounds.size.x, Is.EqualTo(width).Within(.01f));
            Assert.That(filter.sharedMesh.bounds.size.y, Is.EqualTo(height).Within(.01f));
            Assert.That(filter.sharedMesh.bounds.size.z, Is.EqualTo(depth).Within(.01f));
            Assert.That(filter.sharedMesh.bounds.min.y, Is.EqualTo(bottom).Within(.003f));
        }
    }
}
'''.replace('KIND',kind).replace('PACKAGE',package).replace('FIRST',n0).replace('SECOND',n1).replace('CHECKS','\n'.join(checks))
    write(stage/testrel,test)
    write(stage/Path(str(testrel)+'.meta'),f'fileFormatVersion: 2\nguid: {uid("test.cs")}\nMonoImporter:\n  externalObjects: {{}}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {{instanceID: 0}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
    source=stage/'SourceAssets/Environment/ChildhoodII'/package;source.mkdir(parents=True,exist_ok=True)
    for f in ('build.py','helpers.py','preview52.py',package+'.blend','audit.json',package+'-mapping.json'):shutil.copyfile(src/f,source/f)
    if (src/'import_audit.json').exists():shutil.copyfile(src/'import_audit.json',source/'import_audit.json')
    shutil.copyfile(Path(__file__),source/'stage_special.py')
    write(source/'README.md','Approved special room visual replacement: native FBX source outside Resources, actual baked meshes and ordered material assets in Resources. Existing approved asset material refs reused, no atlas copies. Depends on shared TryNativeScenicProp helper from BargainDeskPaymentTray patch; original procedural fallback remains untouched when a resource is absent. Existing Place/far/near/corner, interaction, mechanics, colliders and no-shadow-map policy preserved. Native target Blender x,z,-y. Verify actual room and fallback in Unity.\n')
    print(package,json.dumps(mapping,indent=2))