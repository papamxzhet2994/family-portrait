from pathlib import Path
import re, uuid, shutil, json, difflib, subprocess
root=Path(r'C:\Users\papamxzhet\FamilyPortrait')
baseproj=root/'Builds/FP_DotIntroLatestApproved_20261230'
src=root/'Builds/FP_DotBargainDeskPaymentTray_Optimized_20261230'
stage=src/'Integration'
artrel=Path('Assets/_Game/Art/Environment/ChildhoodII/BargainDeskPaymentTray')
resroot=Path('Assets/_Game/Floors/ChildhoodII/Resources/ChildhoodIISpecialArt')
resrel=resroot/'BargainDeskPaymentTray';a=stage/artrel;r=stage/resrel;a.mkdir(parents=True,exist_ok=True);r.mkdir(parents=True,exist_ok=True)
base=root/'Assets/_Game/Resources/ChildhoodPiggyBankArt'
def uid(s):return uuid.uuid5(uuid.NAMESPACE_URL,'FamilyPortrait/ChildhoodIISpecialArt/BargainDeskPaymentTray/'+s).hex
def write(p,s):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s,encoding='utf-8',newline='\n')
def repl_guid(s,g):return re.sub(r'(?m)^guid: [0-9a-f]{32}$','guid: '+g,s,count=1)
def foldermeta(g):return f'fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
audit=json.loads((src/'audit.json').read_text())
props={'FP_BargainDesk_OldWalnut':(0,.83),'FP_BargainDesk_DarkWood':(0,.87),'FP_BargainDesk_WornOxblood':(0,.80),'FP_BargainDesk_TarnishedBrass':(.72,.54),'FP_BargainDesk_CastIron':(.68,.67),'FP_BargainDesk_FadedPaper':(0,.92),'FP_BargainDesk_FadedInk':(0,.93),'FP_BargainDesk_WornFelt':(0,.94)}
t=(base/'PiggyAlbedo.png.meta').read_text();material=(base/'FP_PiggyCeramicAtlas.mat').read_text()
resourceprefix='ChildhoodIISpecialArt/BargainDeskPaymentTray/'
material_resources={};material_guids={}
for n,(me,ro) in props.items():
    shutil.copyfile(src/(n+'.png'),r/(n+'.png'));write(r/(n+'.png.meta'),repl_guid(t,uid(n+'.png')).replace('maxTextureSize: 2048','maxTextureSize: 512'))
    s=material.replace('FP_PiggyCeramicAtlas',n).replace('m_ValidKeywords:\n  - _METALLICSPECGLOSSMAP\n  - _NORMALMAP','m_ValidKeywords: []')
    s=s.replace('9fbe8de0292a564aa1928c6906e098d6',uid(n+'.png'))
    for g in ['99fc5d8ed7e95b25af79394f490c5628','daa85858d30d584b9354b85e8636e696']:s=s.replace('{fileID: 2800000, guid: '+g+', type: 3}','{fileID: 0}')
    s=s.replace('- _Metallic: 0','- _Metallic: '+str(me)).replace('- _Smoothness: 1','- _Smoothness: '+str(round(1-ro,3)))
    write(r/(n+'.mat'),s);write(r/(n+'.mat.meta'),repl_guid((base/'FP_PiggyCeramicAtlas.mat.meta').read_text(),uid(n+'.mat')))
    material_resources[n]=resourceprefix+n;material_guids[n]=uid(n+'.mat')
material_resources['FPR_WritingDesk']='ChildhoodIFurniture/WritingDesk/FPR_WritingDesk'
material_guids['FPR_WritingDesk']=re.search(r'(?m)^guid: ([0-9a-f]{32})$',(baseproj/'Assets/_Game/Resources/ChildhoodIFurniture/WritingDesk/FPR_WritingDesk.mat.meta').read_text())[1]
mapping={}
for n,mesh in audit['meshes'].items():
    mats=mesh['materials'];external=''
    for mat in mats:external+=f'  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: {mat}\n    second: {{fileID: 2100000, guid: {material_guids[mat]}, type: 2}}\n'
    shutil.copyfile(src/(n+'.fbx'),a/(n+'.fbx'))
    fbxmeta=repl_guid((base/'Intact.fbx.meta').read_text(),uid(n+'.fbx'))
    fbxmeta=re.sub(r'(?ms)  internalIDToNameTable: \[\]\n  externalObjects:\n.*?(?=  materials:)', '  internalIDToNameTable: []\n  externalObjects:\n'+external,fbxmeta).replace('preserveHierarchy: 1','preserveHierarchy: 0')
    write(a/(n+'.fbx.meta'),fbxmeta)
    mapping[n]=dict(fbx=(artrel/(n+'.fbx')).as_posix(),fbx_guid=uid(n+'.fbx'),native=(resrel/(n+'Native.asset')).as_posix(),resource=resourceprefix+n+'Native',materials=[material_resources[x] for x in mats],material_guids=[material_guids[x] for x in mats],triangles=mesh['triangles'],bounds=mesh['bounds'])
write(Path(str(a)+'.meta'),foldermeta(uid('artfolder')))
write(Path(str(r)+'.meta'),foldermeta(uid('resfolder')))
write(stage/Path(str(resroot)+'.meta'),foldermeta('d3eccdd07684551cba290a656410f775'))
write(src/'BargainDeskPaymentTray-mapping.json',json.dumps(mapping,indent=2))
author=Path('Assets/_Game/Scripts/Floors/FloorSession.ChildhoodIISpecialArt.cs')
oldcs=subprocess.check_output(['git','-C',str(baseproj),'show','d0cac410:'+author.as_posix()],text=True,encoding='utf-8');newcs=oldcs
for n,info in mapping.items():
    marker=f'            private void {n}(Vector3 p)\n            {{\n'
    assert newcs.count(marker)==1
    call='                if (TryNativeScenicProp(p, "'+n+'", "'+info['resource']+'",\n                    '+',\n                    '.join('"'+x+'"' for x in info['materials'])+'))\n                    return;\n'
    newcs=newcs.replace(marker,marker+call)
marker='            private void BargainDesk(Vector3 p)'
helper='''            // Static scenic replacement only. Resolve every asset before creating a view so
            // a missing native mesh or any material leaves the original procedural fallback intact.
            // These meshes are shared Resources assets, not owned procedural meshes; never lease/destroy them.
            private bool TryNativeScenicProp(Vector3 p, string name, string resource, params string[] materials)
            {
                Mesh model = Resources.Load<Mesh>(resource);
                if (model == null || materials == null || model.subMeshCount != materials.Length)
                    return false;
                var surfaces = new Material[materials.Length];
                for (int i = 0; i < surfaces.Length; i++)
                {
                    surfaces[i] = Resources.Load<Material>(materials[i]);
                    if (surfaces[i] == null) return false;
                }
                var visual = new GameObject(name);
                visual.transform.SetParent(host, false);
                visual.transform.localPosition = p;
                visual.AddComponent<MeshFilter>().sharedMesh = model;
                var renderer = visual.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = surfaces;
                // Preserve the procedural scenery's established no-shadow-map policy.
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                return true;
            }

'''
assert newcs.count(marker)==1;newcs=newcs.replace(marker,helper+marker)
write(src/'BargainDeskPaymentTray-runtime.patch',''.join(difflib.unified_diff(oldcs.splitlines(True),newcs.splitlines(True),fromfile='a/'+author.as_posix(),tofile='b/'+author.as_posix())))
testrel=Path('Assets/_Game/Tests/EditMode/BargainDeskNativeScenicTests.cs')
test='''using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Tests
{
    public sealed class BargainDeskNativeScenicTests
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private GameObject host, authored;
        private object art;
        private Type scenic;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("Bargain native scenery test");
            authored = new GameObject("Existing authored room");
            var floor = Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp", true);
            scenic = floor.GetNestedType("SpecialInterior", BindingFlags.NonPublic);
            var ctor = scenic.GetConstructors(Flags)[0];
            var kind = Enum.Parse(ctor.GetParameters()[7].ParameterType, "TheBargain");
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
        public void ApprovedNativeBargainSceneryIsStaticAndResourcesRemainShared()
        {
            Vector3 p = new(3f, 0f, 2f);
            Vector3 q = new(-3f, 0f, -2f);
            scenic.GetMethod("BargainDesk", Flags).Invoke(art, new object[] { p });
            scenic.GetMethod("PaymentTray", Flags).Invoke(art, new object[] { q });
            Assert.That(host.transform.childCount, Is.EqualTo(2), "Native visual must replace, not duplicate, procedural artwork.");
            Check("BargainDesk", p, 2.01f, 1.342f, .903f, 8);
            Check("PaymentTray", q, .94f, .223f, .702f, 8);
        }

        [Test]
        public void MissingOrMismatchedScenicAssetsLeaveHostUntouchedForFallback()
        {
            var method = scenic.GetMethod("TryNativeScenicProp", Flags);
            Assert.That(method.Invoke(art, new object[] { Vector3.zero, "missing", "ChildhoodIISpecialArt/no-such-mesh", new[] { "missing" } }), Is.False);
            Assert.That(method.Invoke(art, new object[] { Vector3.zero, "wrong", "ChildhoodIISpecialArt/BargainDeskPaymentTray/BargainDeskNative", new[] { "missing" } }), Is.False);
            Assert.That(method.Invoke(art, new object[] { Vector3.zero, "missingMaterial", "ChildhoodIISpecialArt/BargainDeskPaymentTray/BargainDeskNative", new[] { "missing", "missing", "missing", "missing", "missing", "missing", "missing", "missing" } }), Is.False);
            Assert.That(host.transform.childCount, Is.Zero);
        }

        private void Check(string name, Vector3 position, float width, float height, float depth, int slots)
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
            Assert.That(filter.sharedMesh, Is.SameAs(Resources.Load<Mesh>("ChildhoodIISpecialArt/BargainDeskPaymentTray/" + name + "Native")));
            Assert.That(filter.sharedMesh.subMeshCount, Is.EqualTo(slots));
            Assert.That(render.sharedMaterials, Has.Length.EqualTo(slots));
            foreach (Material material in render.sharedMaterials) Assert.That(material, Is.Not.Null);
            Assert.That(render.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
            Assert.That(render.receiveShadows, Is.False);
            Assert.That(filter.sharedMesh.bounds.size.x, Is.EqualTo(width).Within(.01f));
            Assert.That(filter.sharedMesh.bounds.size.y, Is.EqualTo(height).Within(.01f));
            Assert.That(filter.sharedMesh.bounds.size.z, Is.EqualTo(depth).Within(.01f));
            Assert.That(filter.sharedMesh.bounds.min.y, Is.EqualTo(0f).Within(.002f));
        }
    }
}
'''
write(stage/testrel,test)
write(stage/Path(str(testrel)+'.meta'),f'fileFormatVersion: 2\nguid: {uid("test.cs")}\nMonoImporter:\n  externalObjects: {{}}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {{instanceID: 0}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
source=stage/'SourceAssets/Environment/ChildhoodII/BargainDeskPaymentTray';source.mkdir(parents=True,exist_ok=True)
for f in ('build.py','helpers.py','BargainDeskPaymentTray.blend','audit.json','BargainDeskPaymentTray-mapping.json','stage.py'):shutil.copyfile(src/f,source/f)
if (src/'import_audit.json').exists():shutil.copyfile(src/'import_audit.json',source/'import_audit.json')
write(source/'README.md','Approved special room visual replacement: native FBX source outside Resources, actual baked meshes and ordered material assets in Resources. Existing WritingDesk tabletop geometry and UV/material reused. TryNativeScenicProp loads shared native mesh/materials without owning/destroying them; original procedural fallback remains untouched when a resource is absent. Existing Place/far/near, interaction, payment state, colliders and no-shadow-map policy preserved. Native target Blender x,z,-y. Verify actual room and fallback in Unity.\n')
print(json.dumps(mapping,indent=2))