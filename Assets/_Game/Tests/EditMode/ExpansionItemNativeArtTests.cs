#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ExpansionItemNativeArtTests
    {
        private const BindingFlags Members=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
        private static Type Art=>Type.GetType("FamilyPortrait.Childhood.ExpansionItemArt, Assembly-CSharp",true);
        private static object Call(string method,params object[] args)=>Art.GetMethod(method,Members).Invoke(null,args);

        [TestCase("uncontrolled_anger",3076,560,6,-.204017f,.000500f,-.186286f,.213127f,.569f,.227f)]
        [TestCase("inner_demons",9806,742,7,-.329957f,.0095f,-.214588f,.314240f,.533f,.243412f)]
        [TestCase("screaming_mirror",4228,392,7,-.306f,0f,-.194f,.306f,.734729f,.149183f)]
        [TestCase("sound_collapse",6556,452,6,-0.347000003f,-0.000000080f,-0.310241431f,0.347000003f,0.787092626f,0.392098784f)]
        [TestCase("broken_frequency",5704,368,8,-0.344999999f,0.004999976f,-0.152769148f,0.344999999f,0.732482016f,0.204999924f)]
        [TestCase("nervous_system",8612,968,9,-0.310000002f,0.000999943f,-0.255000025f,0.310000002f,0.360098541f,0.254999995f)]
        [TestCase("dead_channel",7320,392,8,-0.329999983f,0.001999993f,-0.247500107f,0.329999983f,0.709401608f,0.288999885f)]
        [TestCase("pressure_point",6008,376,8,-0.284999967f,-0.000000050f,-0.239999995f,0.284999967f,0.623090863f,0.279999971f)]
        [TestCase("damaged_eardrum",7632,348,7,-0.245515049f,-0.000000040f,-0.168499991f,0.250999987f,0.633762956f,0.167027205f)]
        [TestCase("aftershock",4308,452,7,-0.330000013f,-0.000000042f,-0.235000029f,0.330000013f,0.570516586f,0.234999985f)]
        [TestCase("dead_pixels",7048,268,8,-0.310000002f,-0.000000039f,-0.221500024f,0.310000002f,0.400405616f,0.193499982f)]
        [TestCase("memory_loss",2546,264,6,-0.255325019f,-0.000000041f,-0.185650036f,0.255325019f,0.564273059f,0.167071670f)]
        public void ExactApprovedNativeMeshUsesOriginalPivotAndLegacyIcon(string id,int tris,int oldTris,int slots,
            float minX,float minY,float minZ,float maxX,float maxY,float maxZ)
        {
            var parent=new GameObject("Approved expansion art anchor");
            try
            {
                var prefab=Resources.Load<GameObject>("ExpansionItemModels/"+id);
                Assert.That(prefab,Is.Not.Null);
                var resource=prefab.GetComponent<MeshFilter>().sharedMesh;
                var icon=(Sprite)Call("Icon",id);
                var oldMesh=(Mesh)Call("ItemMesh",(int)Call("Index",id));
                Assert.That(oldMesh.triangles.Length/3,Is.EqualTo(oldTris));
                Assert.That(icon.texture.width,Is.EqualTo(72));
                var model=(Transform)Call("Model",id,parent.transform);
                Assert.That(model.GetComponent<MeshFilter>().sharedMesh,Is.SameAs(resource));
                Assert.That(model.localPosition,Is.EqualTo(Vector3.zero));
                Assert.That(model.localRotation,Is.EqualTo(Quaternion.identity));
                Assert.That(model.localScale,Is.EqualTo(Vector3.one));
                Assert.That(model.childCount,Is.Zero);
                Assert.That(resource.triangles.Length/3,Is.EqualTo(tris));
                Assert.That(resource.uv.Length,Is.EqualTo(resource.vertexCount));
                Assert.That(resource.normals.Length,Is.EqualTo(resource.vertexCount));
                // Localized Blender UV names once split assigned corners across two
                // FBX channels. URP must have all authored primary UVs in UV0.
                var primary=resource.uv;
                var secondary=resource.uv2;
                if(secondary.Length==primary.Length)
                    for(int i=0;i<primary.Length;i++)
                        if(secondary[i].sqrMagnitude>=1e-14f)
                            Assert.That((primary[i]-secondary[i]).sqrMagnitude,Is.LessThanOrEqualTo(1e-12f),id+" vertex "+i);
                int collapsed=0;
                for(int s=0;s<resource.subMeshCount;s++)
                {
                    var indices=resource.GetTriangles(s,true);
                    for(int i=0;i<indices.Length;i+=3)
                    {
                        Vector2 a=primary[indices[i]],b=primary[indices[i+1]],c=primary[indices[i+2]];
                        if((a-b).sqrMagnitude<1e-14f && (a-c).sqrMagnitude<1e-14f)
                            collapsed++;
                    }
                }
                // Two micro-facets in the mirror's original crack geometry had
                // no authored UV span in either channel; all recoverable faces are now mapped.
                Assert.That(collapsed,Is.EqualTo(id=="screaming_mirror"?2:0),id+" collapsed primary triangles");

                Assert.That(Vector3.Distance(resource.bounds.min,new(minX,minY,minZ)),Is.LessThan(.0015f));
                Assert.That(Vector3.Distance(resource.bounds.max,new(maxX,maxY,maxZ)),Is.LessThan(.0015f));
                Assert.That(resource.subMeshCount,Is.EqualTo(slots));
                var renderer=model.GetComponent<MeshRenderer>();
                Assert.That(renderer.sharedMaterials.Length,Is.EqualTo(slots));
                Assert.That(renderer.shadowCastingMode,Is.EqualTo(ShadowCastingMode.Off));
                Assert.That(renderer.receiveShadows,Is.False);
                Assert.That(model.GetComponentsInChildren<Collider>(true),Is.Empty);
                Assert.That(model.GetComponentsInChildren<Light>(true),Is.Empty);
                Assert.That(model.GetComponentsInChildren<MonoBehaviour>(true),Is.Empty);
                foreach(var mat in renderer.sharedMaterials)
                {
                    Assert.That(mat.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"));
                    Assert.That(mat.GetTexture("_BaseMap"),Is.Not.Null);
                    Assert.That(mat.GetTexture("_BaseMap").name,Is.EqualTo(mat.name+"_BaseColor"));
                    Assert.That(AssetDatabase.GetAssetPath(mat.GetTexture("_BaseMap")),Does.Contain("/"+id+"/"));
                    Assert.That(mat.GetFloat("_AlphaClip"),Is.Zero);
                    if (mat.name=="Channel_CurvedPhosphor")
                    {
                        Assert.That(mat.IsKeywordEnabled("_EMISSION"),Is.True);
                        Assert.That(mat.GetTexture("_EmissionMap"),Is.SameAs(mat.GetTexture("_BaseMap")));
                        Assert.That(mat.GetColor("_EmissionColor").r,Is.EqualTo(.72f).Within(.0001f));
                        Assert.That(mat.globalIlluminationFlags,Is.EqualTo(MaterialGlobalIlluminationFlags.BakedEmissive));
                        Assert.That(GameObjectUtility.GetStaticEditorFlags(model.gameObject),Is.EqualTo((StaticEditorFlags)0));
                    }
                }
                // Validate material-facing asymmetry independently from aggregate bounds.
                if (id=="inner_demons")
                {
                    var v=resource.vertices;
                    int wine=Array.FindIndex(renderer.sharedMaterials,m=>m.name=="Mask_DriedWine");
                    int pale=Array.FindIndex(renderer.sharedMaterials,m=>m.name=="Mask_AshViolet");
                    Assert.That(wine,Is.GreaterThanOrEqualTo(0)); Assert.That(pale,Is.GreaterThanOrEqualTo(0));
                    Assert.That(resource.GetTriangles(wine).Max(i=>v[i].x),Is.LessThan(-.15f));
                    Assert.That(resource.GetTriangles(pale).Min(i=>v[i].x),Is.GreaterThan(.13f));
                }
                if (id=="screaming_mirror")
                {
                    var v=resource.vertices;
                    int cracks=Array.FindIndex(renderer.sharedMaterials,m=>m.name=="Mirror_DarkFractures");
                    Assert.That(cracks,Is.GreaterThanOrEqualTo(0));
                    Assert.That(resource.GetTriangles(cracks).Max(i=>v[i].z),Is.GreaterThan(.12f));
                }
                if(id=="memory_loss")
                {
                    // The single UV0 has to contain the entire photo, not a localized
                    // second UV channel leaving the visible face at a single texel.
                    int photo=Array.FindIndex(renderer.sharedMaterials,m=>m.name=="Memory_FadedFamilyPhoto");
                    Assert.That(photo,Is.GreaterThanOrEqualTo(0));
                    var uv=resource.GetTriangles(photo).Select(i=>resource.uv[i]).ToArray();
                    Assert.That(uv.Length,Is.EqualTo(6));
                    Assert.That(uv.Max(x=>x.x)-uv.Min(x=>x.x),Is.GreaterThan(.99f));
                    Assert.That(uv.Max(x=>x.y)-uv.Min(x=>x.y),Is.GreaterThan(.99f));
                    Assert.That(uv.Distinct().Count(),Is.EqualTo(4));
                }
                Assert.That(Call("Icon",id),Is.SameAs(icon));
                Assert.That(Call("ItemMesh",(int)Call("Index",id)),Is.SameAs(oldMesh));
                Assert.That(oldMesh,Is.Not.SameAs(resource));
            }
            finally{Object.DestroyImmediate(parent);}
        }

        [Test]
        public void ExistingBellowsAndUnknownModelsRemainUnchanged()
        {
            var root=new GameObject("Unchanged art guard");
            try
            {
                var bellows = Resources.Load<GameObject>("PsycheRooms/DeepBreath");
                Assert.That(((Transform)Call("Model","deep_breath",root.transform)).GetComponentInChildren<MeshFilter>().sharedMesh,
                    Is.SameAs(bellows.GetComponentInChildren<MeshFilter>().sharedMesh));
                Assert.That(Resources.Load<GameObject>("PsycheRooms/DeepBreath"),Is.Not.Null);
                Assert.That(Call("Model","not_an_expansion",root.transform),Is.Null);
            }
            finally{Object.DestroyImmediate(root);}
        }
    }
}
#endif