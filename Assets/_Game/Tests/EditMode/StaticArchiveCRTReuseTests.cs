using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class StaticArchiveCRTReuseTests
    {
        [Test]
        public void LegacySnapshotKeepsAllFourAnchorsAndUsesGroundedActualCurvedScreens()
        {
            const string root = "Assets/_Game/Floors/ChildhoodII/";
            var room = PrefabUtility.LoadPrefabContents(root + "Rooms/ch2-static-archive.prefab");
            try
            {
                var set = room.transform.Find("Authored set");
                var old = set.Cast<Transform>().Where(t => t.name == "Monitor casing")
                    .OrderBy(t => t.localPosition.x).ToArray();
                var fitted = set.Cast<Transform>().Where(t => t.name.StartsWith("Fitted archive CRT "))
                    .OrderBy(t => t.localPosition.x).ToArray();
                Assert.That(old, Has.Length.EqualTo(4));
                Assert.That(fitted, Has.Length.EqualTo(4));
                var xs = new[] { -4.96f, -3.48f, 3.48f, 4.96f };
                for (int i = 0; i < 4; ++i)
                {
                    Transform group = fitted[i], anchor = old[i];
                    Assert.That(anchor.localPosition.x, Is.EqualTo(xs[i]).Within(.001f));
                    Assert.That(anchor.localPosition.z, Is.EqualTo(4.9f).Within(.001f));
                    Assert.That(group.localPosition, Is.EqualTo(new Vector3(xs[i], 0f, 4.9f)));
                    Assert.That(group.GetComponentsInChildren<Collider>(true), Is.Empty);
                    Assert.That(group.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
                    Assert.That(group.GetComponentsInChildren<Light>(true), Is.Empty);
                    var table = group.Find("TelevisionStand");
                    var crt = group.Find("FamilyCRT");
                    Assert.That(table, Is.Not.Null);
                    Assert.That(crt, Is.Not.Null);
                    CheckBounds(table, group, new Vector3(1.4f, .80f, .86f), 0f);
                    CheckBounds(crt, group, new Vector3(1.2f, .96f, .75f), .80f);
                    var screen = crt.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.name=="ScreenGlass");
                    var cabinet = crt.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.name=="Cabinet");
                    Assert.That(AssetDatabase.GetAssetPath(screen.GetComponent<MeshFilter>().sharedMesh),
                        Is.EqualTo("Assets/_Game/Art/Environment/VintageCRT/FamilyCRT.fbx"));
                    Assert.That(AssetDatabase.GetAssetPath(table.GetComponentInChildren<MeshFilter>().sharedMesh),
                        Is.EqualTo("Assets/_Game/Resources/ChildhoodIFurniture/TelevisionStand/Model.fbx"));
                    Assert.That(AssetDatabase.GetAssetPath(screen.sharedMaterial.GetTexture("_BaseMap")),
                        Is.EqualTo(root+"SetDressing/Clouded CRT test bars.png"));
                    Assert.That(Vector3.Dot((screen.bounds.center-cabinet.bounds.center).normalized,
                        anchor.forward), Is.GreaterThan(.85f), "Screen faces the original direction.");
                    Assert.That(group.GetComponentsInChildren<MeshRenderer>(true).All(r => r.enabled), Is.True);
                }
                var replaced = set.Cast<Transform>().Where(t => t.name=="Monitor casing" ||
                    t.name=="Bent TV trolley" || t.name=="Clouded CRT glass" || t.name=="Dead scan line").ToArray();
                Assert.That(replaced, Has.Length.EqualTo(24));
                Assert.That(replaced.SelectMany(t=>t.GetComponentsInChildren<Renderer>(true)).All(r=>!r.enabled), Is.True);
                var papers=room.transform.Find("Cold wall of CRT ghosts").Cast<Transform>()
                    .Where(t=>t.name.StartsWith("Calibrated phosphor ")).ToArray();
                Assert.That(papers, Has.Length.EqualTo(4));
                Assert.That(papers.SelectMany(t=>t.GetComponentsInChildren<Renderer>(true)).All(r=>!r.enabled), Is.True);
                var template=AssetDatabase.LoadMainAssetAtPath(root+"Layout/ch2-static-archive.asset");
                var environment=new SerializedObject(template).FindProperty("environment").objectReferenceValue as GameObject;
                Assert.That(AssetDatabase.GetAssetPath(environment), Is.EqualTo(root+"Rooms/ch2-static-archive.prefab"));
            }
            finally { PrefabUtility.UnloadPrefabContents(room); }
        }

        private static void CheckBounds(Transform model, Transform group, Vector3 size, float bottom)
        {
            bool first=true;
            Bounds b=default;
            foreach(var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                var local=filter.sharedMesh.bounds;
                for(int i=0;i<8;i++)
                {
                    Vector3 p=local.center+Vector3.Scale(local.extents,new Vector3(
                        (i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                    Vector3 q=group.InverseTransformPoint(filter.transform.TransformPoint(p));
                    if(first){b=new Bounds(q,Vector3.zero);first=false;} else b.Encapsulate(q);
                }
            }
            Assert.That(first, Is.False);
            Assert.That(b.size.x, Is.EqualTo(size.x).Within(.003f));
            Assert.That(b.size.y, Is.EqualTo(size.y).Within(.003f));
            Assert.That(b.size.z, Is.EqualTo(size.z).Within(.003f));
            Assert.That(b.min.y, Is.EqualTo(bottom).Within(.003f));
        }
    }
}
