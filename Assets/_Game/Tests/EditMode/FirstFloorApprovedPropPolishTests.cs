#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class FirstFloorApprovedPropPolishTests
    {
        private const BindingFlags Internal = BindingFlags.Static | BindingFlags.NonPublic;
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        private static Type Art => Type.GetType("FamilyPortrait.Environment.ChildhoodIFurnitureArt, Assembly-CSharp", true);

        [TestCase("televisions-single", "PortableTelevision", "Authored electronics visual")]
        [TestCase("wardrobes", "OpenSeamRabbit", "Authored toy visual")]
        [TestCase("lost-corner", "OpenSeamRabbit", "Authored toy visual")]
        [TestCase("curse-faded-mirror", "OpenSeamRabbit", "Authored toy visual")]
        [TestCase("dinner-arena", "OpenSeamRabbit", "Authored toy visual")]
        [TestCase("mr-cuddles-arena", "OpenSeamRabbit", "Authored toy visual")]
        [TestCase("no-signal-arena", "OpenSeamRabbit", "Authored toy visual")]
        [TestCase("hall-clock", "BulkheadLight", "Authored lighting and wall visual")]
        [TestCase("hall-clock-shape", "BulkheadLight", "Authored lighting and wall visual")]
        [TestCase("sonya-window", "BulkheadLight", "Authored lighting and wall visual")]
        [TestCase("storage-paper", "BulkheadLight", "Authored lighting and wall visual")]
        [TestCase("storage-stacks", "BulkheadLight", "Authored lighting and wall visual")]
        public void ActualFirstFloorSlotsInstallApprovedVisualWithoutChangingColliderOrLight(string room,string name,string expectedVisual)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Floors/ChildhoodI/Rooms/"+room+".prefab");
            Assert.That(prefab,Is.Not.Null);
            var holder=new GameObject("Inactive first-floor approved prop fixture");holder.SetActive(false);
            try
            {
                var layout=Object.Instantiate(prefab,holder.transform);
                Type dressingType=Art.Assembly.GetType("FamilyPortrait.Environment.RoomDressing",true);
                var dressing=layout.GetComponentInChildren(dressingType,true);Assert.That(dressing,Is.Not.Null);
                dressingType.GetMethod("Apply").Invoke(dressing,new object[]{42,null});
                var prop=layout.GetComponentsInChildren<Transform>(true).Single(t=>t.name==name);
                Assert.That(prop.gameObject.activeSelf,Is.True,room+" authored selected slot");
                // The old intro CRT fitter moves its existing picture/spill light to the
                // fitted glass. Establish that unchanged baseline before auditing the
                // separate portable CRT/rabbit/bulkhead visual and idempotent install.
                foreach(var existingCrt in layout.GetComponentsInChildren<Transform>(true)
                    .Where(t=>t.gameObject.activeSelf && (t.name is "WoodTelevision" or "SaggingTelevision")))
                    Assert.That(Art.GetMethod("TryInstall",Internal).Invoke(null,new object[]{existingCrt.gameObject}),Is.EqualTo(true));
                var originalRenderers=prop.GetComponentsInChildren<MeshRenderer>(true);
                Assert.That(originalRenderers,Is.Not.Empty);
                var before=Measure(prop);var pos=prop.localPosition;var rot=prop.localRotation;var scale=prop.localScale;
                var colliders=layout.GetComponentsInChildren<Collider>(true);
                var boxes=colliders.OfType<BoxCollider>().ToDictionary(c=>c,c=>(c.center,c.size,c.enabled,c.isTrigger,c.transform.localPosition,c.transform.localRotation,c.transform.localScale));
                var lights=layout.GetComponentsInChildren<Light>(true).ToDictionary(l=>l,l=>(l.color,l.intensity,l.range,l.type,l.shadows,l.enabled,l.transform.localPosition,l.transform.localRotation));
                int children=prop.childCount;
                var install=dressingType.GetMethod("InstallChildhoodITelevisions",Instance);
                install.Invoke(dressing,null); // Same first-floor path invoked in actual legacy boss arenas.
                if(!room.EndsWith("-arena",StringComparison.Ordinal))dressingType.GetMethod("InstallChildhoodIFurniture",Instance).Invoke(dressing,null);
                var visual=prop.Find(expectedVisual);Assert.That(visual,Is.Not.Null,room+"/"+name);
                Assert.That(prop.childCount,Is.EqualTo(children+1));
                install.Invoke(dressing,null);
                Assert.That(prop.childCount,Is.EqualTo(children+1),"Prewarm/revisit is idempotent.");
                Assert.That(prop.localPosition,Is.EqualTo(pos));Assert.That(prop.localRotation,Is.EqualTo(rot));Assert.That(prop.localScale,Is.EqualTo(scale));
                Assert.That(originalRenderers.All(r=>!r.enabled),Is.True);
                Assert.That(visual.GetComponentsInChildren<Collider>(true),Is.Empty);
                Assert.That(visual.GetComponentsInChildren<Light>(true),Is.Empty);
                CollectionAssert.AreEquivalent(colliders,layout.GetComponentsInChildren<Collider>(true));
                foreach(var pair in boxes)
                {
                    var c=pair.Key;var b=pair.Value;Assert.That((c.center,c.size,c.enabled,c.isTrigger,c.transform.localPosition,c.transform.localRotation,c.transform.localScale),Is.EqualTo(b));
                }
                CollectionAssert.AreEquivalent(lights.Keys,layout.GetComponentsInChildren<Light>(true));
                foreach(var pair in lights)
                {
                    var l=pair.Key;Assert.That((l.color,l.intensity,l.range,l.type,l.shadows,l.enabled,l.transform.localPosition,l.transform.localRotation),Is.EqualTo(pair.Value));
                }
                var after=Measure(prop);var mats=visual.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r=>r.sharedMaterials).Distinct().ToArray();
                Assert.That(mats.All(m=>m&&m.shader&&!ShaderUtil.ShaderHasError(m.shader)),Is.True);
                if(name=="PortableTelevision")
                {
                    Assert.That(after.min.z,Is.EqualTo(.022f).Within(.001f));
                    Assert.That(after.max.z,Is.EqualTo(.546874f).Within(.001f));
                    Assert.That(after.size.x,Is.EqualTo(before.size.x).Within(.001f));
                    Assert.That(after.size.y,Is.EqualTo(before.size.y).Within(.001f));
                    Assert.That(mats.Select(m=>m.name),Is.EquivalentTo(new[]{"FamilyCRT_CabinetPlastic","FamilyCRT_Details","FamilyCRT_ScreenGlass"}));
                    var crtBounds=VisibleWorldBounds(prop);
                    var supports=layout.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Sideboard"&&t.Find("Authored furniture visual")!=null)
                        .Select(t=>(root:t,bounds:VisibleWorldBounds(t))).ToArray();
                    var matching=supports.Where(x=>crtBounds.center.x>=x.bounds.min.x && crtBounds.center.x<=x.bounds.max.x &&
                        crtBounds.center.z>=x.bounds.min.z && crtBounds.center.z<=x.bounds.max.z).ToArray();
                    Assert.That(matching,Has.Length.EqualTo(1),"Unique spatially overlapping authored support: "+string.Join("; ",supports.Select(x=>x.bounds.ToString()))+"; CRT="+crtBounds);
                    var side=matching[0].root;
                    float gap=WorldY(prop,false)-WorldY(side,true);
                    Assert.That(gap,Is.InRange(-.002f,.004f),"Portable CRT feet rest on the actual fitted Sideboard: measured native gap, no sinking or floating.");
                }
                else
                {
                    Assert.That(Vector3.Distance(after.center,before.center),Is.LessThan(.001f));
                    Assert.That(Vector3.Distance(after.size,before.size),Is.LessThan(.001f));
                    if(name=="OpenSeamRabbit") Assert.That(mats.Single().name,Is.EqualTo("FPR_SockRabbit"));
                    else
                    {
                        Assert.That(mats.Select(m=>m.name),Is.EquivalentTo(new[]{"FPR_WallRadiator","FP_Bulkhead_OpalGlass"}));
                        var lens=mats.Single(m=>m.name=="FP_Bulkhead_OpalGlass");
                        Assert.That(lens.IsKeywordEnabled("_EMISSION"),Is.True);
                        Assert.That(lens.GetColor("_EmissionColor").maxColorComponent,Is.InRange(.05f,.25f),"Subtle practical glow, not new room lighting.");
                        var fixture=lights.Keys.Single(l=>l.name.StartsWith("BulkheadLight ",StringComparison.Ordinal)&&l.enabled);
                        bool west=room is "sonya-window" or "storage-stacks";
                        var mount=prop.parent;
                        Assert.That(fixture.transform.parent,Is.SameAs(mount.parent));
                        Vector3 expected=room switch
                        {
                            "hall-clock" or "hall-clock-shape" => new Vector3(-3.94f,1.63f,5.87f),
                            "storage-paper" => new Vector3(-4.22f,1.62f,5.86f),
                            "sonya-window" => new Vector3(-7.87f,1.66f,3f),
                            _ => new Vector3(-7.87f,1.66f,4.5f)
                        };
                        Vector3 offset=room switch
                        {
                            "hall-clock" or "hall-clock-shape" => new Vector3(0,-.15f,-.36f),
                            "storage-paper" => new Vector3(0,-.04f,-.36f),
                            "sonya-window" => new Vector3(.36f,-.06f,0),
                            _=>new Vector3(.36f,.06f,0)
                        };
                        Assert.That(Vector3.Distance(mount.localPosition,expected),Is.LessThan(.001f));
                        Assert.That(Vector3.Distance(fixture.transform.localPosition-mount.localPosition,offset),Is.LessThan(.001f));
                        Assert.That(Quaternion.Angle(mount.localRotation,Quaternion.Euler(0,west?-90:0,0)),Is.LessThan(.1f));
                        Assert.That(after.min.y,Is.EqualTo(before.min.y).Within(.001f),"Mount remains against wall.");
                    }
                }
            }
            finally { Object.DestroyImmediate(holder); }
        }
        private static Bounds Measure(Transform root)
        {
            var args=new object[]{root,default(Bounds)};
            Assert.That(Art.GetMethod("TryBounds",Internal).Invoke(null,args),Is.EqualTo(true));return (Bounds)args[1];
        }
        private static Bounds VisibleWorldBounds(Transform root)
        {
            var result=new Bounds();bool found=false;
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(!r.enabled||r.forceRenderingOff||!r.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh)continue;
                var b=f.sharedMesh.bounds;
                for(int i=0;i<8;i++)
                {
                    Vector3 p=f.transform.TransformPoint(new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z));
                    if(!found){result=new Bounds(p,Vector3.zero);found=true;}else result.Encapsulate(p);
                }
            }
            Assert.That(found,Is.True,root.name);return result;
        }
        private static float WorldY(Transform root,bool top)
        {
            float y=top?float.NegativeInfinity:float.PositiveInfinity;
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(!r.enabled||r.forceRenderingOff||!r.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh)continue;
                var b=f.sharedMesh.bounds;
                for(int i=0;i<8;i++)
                {
                    float v=r.transform.TransformPoint(new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z)).y;
                    y=top?Mathf.Max(y,v):Mathf.Min(y,v);
                }
            }
            Assert.That(float.IsNaN(y)||float.IsInfinity(y),Is.False);return y;
        }
    }
}
#endif