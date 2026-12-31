#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FamilyPortrait.Tests
{
    public sealed partial class CheckpointTransactionsPlayModeTests
    {
        [UnityTest]
        public IEnumerator PsycheCleanFightFreeGiftReturnsAndPersists() => PlayPsycheRoom(false, false);

        [UnityTest]
        public IEnumerator PsycheHitMaxHealthMutationPersistsThroughContinue() => PlayPsycheRoom(true, false);

        [UnityTest]
        public IEnumerator PsycheSecondFloorCoinOfferChecksFundsAndPersists() => PlayPsycheRoom(true, true);

        [UnityTest]
        public IEnumerator PsycheSecondFloorCleanFightProtectionPersists() => PlayPsycheRoom(false, true);

        [UnityTest]
        public IEnumerator PsycheLastCoinOfferKeepsItsPriceAndRespectsFalseHope() => PlayPsycheRoom(true, false, true);

        // The isolated floor-preview scene sets IsDemoCampaign, so there is no
        // Psyche reward policy by design. Use the existing real campaign flow,
        // with an isolated checkpoint store, to verify these two rare interiors.
        [UnityTest, Timeout(180000)]
        public IEnumerator ChildhoodIIConsolationUsesGroundedApprovedToysAndShadowPolicy() =>
            PlayPsycheRoom(false, true, verifyArtOnly: true);

        [UnityTest, Timeout(180000)]
        public IEnumerator ChildhoodIIBreakdownKeepsOriginalPhysicsAndShadowPolicy() =>
            PlayPsycheRoom(true, true, verifyArtOnly: true);

        private IEnumerator PlayPsycheRoom(bool hurt, bool second, bool checkCollection = false,
            bool verifyArtOnly = false, bool forceApprovedAnger = false)
        {
            int seed = 40;
            if (second)
            {
                var config = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
                seed = Enumerable.Range(1, 400).First(i =>
                {
                    var secondLayout = PreviewSecondFloor(config, i);
                    var plan = PsycheRoomPlan.Find(secondLayout);
                    return plan != null && PsycheRoomPlan.IsPsyche(plan.Resolve(hurt)) && plan.Site.Exits == RoomExits.South;
                });
            }
            yield return StartRun(RoomKind.Combat, fixedSeed: seed, modern: true);
            if (second) yield return AdvanceToSecondFloor();
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
            if (forceApprovedAnger)
                foreach(string competingId in new[]{"nervous_system","overdrive","screaming_inside"})
                    Assert.That(Call(player,"EquipItem",competingId),Is.True,competingId);
#endif
            yield return WaitUntil(() => Prop<bool>(player, "CanControl"));
            var layout = Prop<FloorLayout>(floor, "Layout");
            var branch = PsycheRoomPlan.Find(layout);
            Assert.That(branch, Is.Not.Null, $"Seed {seed} should have a suitable leaf");
            var expected = hurt ? ChildhoodIISpecialRoomKind.Breakdown : ChildhoodIISpecialRoomKind.Consolation;
            Assert.That(branch.Resolve(hurt), Is.EqualTo(expected));
            Assert.That(Prop<FloorRoom>(floor, "RevealedPsycheRoom"), Is.Null);
            var side = Enumerable.Range(0, 4).Select(FloorGrid.Direction)
                .First(s => layout.TryGetNeighbor(branch.Host, s, out var r) && r != branch.Site && r.Kind != RoomKind.Secret);
            Call(floor, "Enter", branch.Host, FloorGrid.Opposite(side));
            var host = Prop<Component>(run, "CurrentRoom");
            Assert.That(Prop<object>(host, "State").ToString(), Is.EqualTo("Active"));
            if (hurt)
                Assert.That(Call(Health, "ApplyDamage", 1f, Vector3.zero, null), Is.True);
            var enemy = Type.GetType("FamilyPortrait.Enemies.Stage02Enemy, Assembly-CSharp", true);
            yield return WaitUntil(() =>
            {
                if (Prop<object>(host, "State").ToString() == "Cleared")
                    return true;
                foreach (Component actor in host.GetComponentsInChildren(enemy))
                    if (Prop<Component>(actor, "EnemyHealth") is Component hp && !Prop<bool>(hp, "IsDead"))
                        Call(hp, "ApplyDamage", 1000f, Vector3.zero, player.gameObject);
                return false;
            }, 30f);
            Assert.That(Prop<FloorRoom>(floor, "RevealedPsycheRoom"), Is.SameAs(branch.Site));
            Assert.That(Call(floor, "SpecialKind", branch.Site), Is.EqualTo(expected));
            Assert.That(Call(floor, "IsVisible", branch.Site), Is.True);
            string label = ChildhoodIISpecialRoomPlan.Title(expected);
            var map = (Component)UnityEngine.Object.FindFirstObjectByType(
                Type.GetType("FamilyPortrait.Childhood.FloorMapGraphic, Assembly-CSharp", true));
            Call(map, "ToggleSize");
            var legend = (Text)map.GetType().GetField("psycheKey", Members).GetValue(map);
            Assert.That(legend.gameObject.activeSelf && legend.text.Contains(label), Is.True);
            yield return new WaitForSeconds(.85f);
            Assert.That(ReadSlot().psyche, Is.EqualTo(hurt ? 3 : 2));
            Call(map, "ToggleSize");

            // Move to the real opening. Its hinge and the ordinary traversal gate must still work.
            yield return CrossPsycheDoor(branch.Site);
            Assert.That(Prop<ChildhoodIISpecialRoomKind>(floor, "CurrentSpecialRoom"), Is.EqualTo(expected));
            Assert.That(Prop<string>(Prop<Component>(run, "CurrentRoom"), "Title"), Is.EqualTo(label));
            Assert.That(Call(floor, "HasUnclaimedReward", Current), Is.True);
            if (verifyArtOnly)
            {
                yield return VerifyPsycheCampaignInterior(branch, expected);
                yield break;
            }
            if (checkCollection)
            {
                yield return CheckPsycheCollection(branch);
                yield break;
            }
            var max = Prop<float>(Health, "Max");
            var coins = Prop<int>(player, "Coins");
            PutAtChoice(false);
            string first = Prop<string>(floor, "NearbySpecialRoomAction");
            Assert.That(first, Does.Contain(hurt ? "−1 макс. ОЗ" : "Взять «"));
            string firstId = Prop<string>(Prop<Component>(floor, "NearbyPsycheItem"), "ItemId");
            PutAtChoice(true);
            string other = Prop<string>(floor, "NearbySpecialRoomAction");
            Assert.That(other, Does.Contain(hurt ? "−4 мон." : "Взять «"));
            string secondId = Prop<string>(Prop<Component>(floor, "NearbyPsycheItem"), "ItemId");
#if !FAMILY_PORTRAIT_CHILDHOOD_DEMO
            if (forceApprovedAnger)
            {
                Assert.That(secondId,Is.EqualTo("uncontrolled_anger"));
                var art=Prop<Component>(run,"CurrentRoom").GetComponentsInChildren<MeshFilter>(true)
                    .Single(m=>m.sharedMesh==ApprovedExpansionMesh(secondId));
                Assert.That(art.transform.parent.name,Is.EqualTo(secondId));
                Assert.That(art.transform.localPosition,Is.EqualTo(Vector3.zero));
                CaptureApprovedExpansion("uncontrolled_anger-breakdown.png");
            }
#endif
            Assert.That(secondId, Is.Not.EqualTo(firstId));
            if (hurt && coins < 4)
            {
                yield return Tap();
                Assert.That(Prop<string>(floor, "NearbySpecialRoomAction"), Is.EqualTo(other));
                Assert.That(Prop<int>(player, "Coins"), Is.EqualTo(coins));
                Assert.That(Prop<float>(Health, "Max"), Is.EqualTo(max));
                Assert.That(Call(player, "OwnsItem", secondId), Is.False);
            }

            yield return CrossPsycheDoor(branch.Host);
            yield return CrossPsycheDoor(branch.Site);
            if (!second)
            {
                yield return ContinueThroughMainMenu();
                yield return WaitUntil(() => Prop<bool>(player, "CanControl"));
                Assert.That(Current.Id, Is.EqualTo(branch.Site.Id));
            }
            PutAtChoice(false);
            Assert.That(Prop<string>(floor, "NearbySpecialRoomAction"), Is.EqualTo(first));
            PutAtChoice(true);
            Assert.That(Prop<string>(floor, "NearbySpecialRoomAction"), Is.EqualTo(other));
            if (second && hurt && coins < 4)
                Call(player, "AddCoins", 4 - coins);
            coins = Prop<int>(player, "Coins");
            bool takeRight = second == hurt;
            PutAtChoice(takeRight);
            string picked = takeRight ? secondId : firstId;
            yield return Tap();
            var purchased = ReadSlot().player;
            Assert.That(purchased.itemIds, Does.Contain(picked));
            Assert.That(purchased.itemIds, Does.Not.Contain(takeRight ? firstId : secondId));
            Assert.That(purchased.coins, Is.EqualTo(coins - (hurt && second ? 4 : 0)));
            if (hurt)
                Assert.That(purchased.maxHealth, Is.EqualTo(max - (second ? 0f : 1f)));
            Assert.That(Call(floor, "HasUnclaimedReward", Current), Is.False);
            CallToggleAndCheckLegend();
            yield return ContinueThroughMainMenu();
            yield return WaitUntil(() => Prop<bool>(player, "CanControl"));
            Assert.That(Current.Id, Is.EqualTo(branch.Site.Id));
            Assert.That(Prop<ChildhoodIISpecialRoomKind>(floor, "CurrentSpecialRoom"), Is.EqualTo(expected));
            Assert.That(Prop<float>(Health, "Max"), Is.EqualTo(purchased.maxHealth));
            Assert.That(Prop<int>(player, "Coins"), Is.EqualTo(purchased.coins));
            Assert.That(Call(player, "OwnsItem", picked), Is.True);
            Assert.That(Call(floor, "HasUnclaimedReward", Current), Is.False);
            PutAtChoice(!takeRight);
            Assert.That(Prop<string>(floor, "NearbySpecialRoomAction"), Is.Null);
            yield return Tap();
            CollectionAssert.AreEqual(purchased.itemIds, ReadSlot().player.itemIds);
            if (hurt && !second)
            {
                yield return AdvanceToSecondFloor();
                Assert.That(ReadSlot().player.maxHealth, Is.EqualTo(purchased.maxHealth));
                Assert.That(Call(player, "OwnsItem", picked), Is.True);
                Assert.That(Prop<FloorRoom>(floor, "RevealedPsycheRoom"), Is.Null);
            }
            Debug.Log($"Psyche run seed={seed} II={second} {expected} {branch.Site.Exits} {firstId}/{secondId} -> {picked}");
        }

        private IEnumerator VerifyPsycheCampaignInterior(PsycheRoomPlan branch, ChildhoodIISpecialRoomKind kind)
        {
            // No trigger mutation, direct room construction or reward purchase.
            // We reached this branch through the real door after actual combat.
            Assert.That(Current, Is.SameAs(branch.Site));
            Assert.That(Prop<bool>(run, "IsSecondFloor"), Is.True);
            Assert.That(Prop<bool>(run, "IsDemoCampaign"), Is.False);
            var entry = CurrentInstance();
            var root = (GameObject)entry.GetType().GetField("Root",Members).GetValue(entry);
            var first = (Vector3?)entry.GetType().GetField("SpecialActionPoint",Members).GetValue(entry);
            var second = (Vector3)entry.GetType().GetField("SpecialOfferPoint",Members).GetValue(entry);
            Assert.That(first.HasValue, Is.True, "Both real offer approaches fit this branch.");
            Assert.That(first.Value, Is.Not.EqualTo(second));
            var art = root.transform.Find("Childhood recollection");
            Assert.That(art, Is.Not.Null);
            bool warm = kind == ChildhoodIISpecialRoomKind.Consolation;
            string stationName = warm ? "Blanket" : "Tape spindle";
            var stations = art.Cast<Transform>().Where(child => child.name == stationName).ToArray();
            Assert.That(stations.Length, Is.EqualTo(2), "Two actual scene stations.");
            yield return PreparePsycheShadowPresentation(art,Camera.main);
            string[] common = warm ? new[] { "QuiltRest", "QuiltCanopy" } : new[] {"TapeDeck", "TapeWheel", "Snarl"};
            foreach (var station in stations)
                foreach (string model in common)
                    AssertPsycheModel(station, model);
            AssertPsycheModel(stations[0], warm ? "Rabbit" : "Unwound");
            AssertPsycheModel(stations[1], warm ? "ToyTrain" : "Cassette");
            // This audit runs only on the real second floor; first-floor art,
            // decorative film/cables, door portals and item hover remain unchanged.
            foreach (var station in stations)
            {
                foreach(string model in warm?new[]{"QuiltRest","QuiltCanopy"}:new[]{"TapeDeck","TapeWheel"})
                    AssertPsycheShadow(station.Find(model),true,true);
                if(!warm)AssertPsycheShadow(station.Find("Snarl"),false,false);
            }
            if(warm)
            {
                AssertPsycheToyContact(art,stations[0],true);
                AssertPsycheToyContact(art,stations[1],false);
                if(art.Find("Braid"))AssertPsycheShadow(art.Find("Braid"),false,true);
            }
            else
            {
                AssertPsycheShadow(stations[0].Find("Unwound"),false,false);
                AssertPsycheShadow(stations[1].Find("Cassette"),true,true);
                if(art.Find("Exposure"))AssertPsycheShadow(art.Find("Exposure"),false,false);
            }
            foreach(var decorative in art.Cast<Transform>().Where(t=>t.name is "Garland" or "Darkroom"))
                AssertPsycheShadow(decorative,false,false);
            // The seeded actual representative must install the precise pair;
            // other narrower layouts may retain the prior pair only if required.
            var psyche=art.GetComponents<MonoBehaviour>().Single(c=>c.GetType().Name=="PsycheInterior");
            Assert.That(Prop<bool>(psyche,"UsesPreciseBodies"),Is.True,
                "This real source branch should permit both precise bodies.");
            var physical=art.GetComponentsInChildren<BoxCollider>(true);
            Assert.That(art.GetComponentsInChildren<Collider>(true).Length,Is.EqualTo(warm?6:2));
            Assert.That(physical.Length,Is.EqualTo(warm?6:2));
            foreach(var box in physical)
            {
                Assert.That(box.enabled&&!box.isTrigger,Is.True);
                Assert.That(box.gameObject.layer,Is.EqualTo(LayerMask.NameToLayer("EnvironmentSolid")));
                if(warm&&box.name=="Furniture")
                {
                    Assert.That(box.center,Is.EqualTo(new Vector3(0,.39f,.05f)));
                    Assert.That(box.size,Is.EqualTo(new Vector3(1.76f,.78f,1.6f)));
                }
                else if(warm)
                {
                    Assert.That(box.name,Is.EqualTo("Rigid chair support L").Or.EqualTo("Rigid chair support R"));
                    Assert.That(box.center,Is.EqualTo(new Vector3(box.name.EndsWith("L")?-.9716f:.9716f,.69f,.67f)));
                    Assert.That(box.size,Is.EqualTo(new Vector3(.385f,1.38f,.65f)));
                    Assert.That(box.transform.parent.name,Is.EqualTo("Blanket"));
                }
                else
                {
                    Assert.That(box.name,Is.EqualTo("Furniture"));
                    Assert.That(box.center,Is.EqualTo(new Vector3(0,.25f,.0005f)));
                    Assert.That(box.size,Is.EqualTo(new Vector3(2.18f,.49f,2.053f)));
                    Assert.That(box.transform.parent.name,Is.EqualTo("Tape spindle"));
                }
            }
            foreach(string decor in warm?new[]{"Braid","Garland"}:new[]{"Exposure","Darkroom"})
                foreach(Transform objectRoot in art.Cast<Transform>().Where(t=>t.name==decor))
                    Assert.That(objectRoot.GetComponentsInChildren<Collider>(true),Is.Empty,decor+" remains decorative");
            foreach(var station in stations)AssertPsycheRigidMeshCoverage(station,warm);
            // Prove the actual controller hits each newly physical rigid support
            // or deck before returning to the same usable interaction anchors.
            var oldPlayerPosition=player.transform.position;
            foreach(var box in physical.Where(b=>!warm||b.name.StartsWith("Rigid chair support",StringComparison.Ordinal)))
                yield return ProvePsycheRigidBodyController(Prop<Component>(run,"CurrentRoom"),box);
            Place(oldPlayerPosition);
            yield return new WaitForSecondsRealtime(.42f);
            foreach (Transform child in art)
                if (child.name is "Braid" or "Exposure" or "Garland" or "Darkroom")
                    AssertPsycheModel(art, child.name);
            var before = ReadSlot().player;
            var cam = Camera.main;
            Assert.That(cam, Is.Not.Null);
            yield return new WaitForSecondsRealtime(1.35f);
            Assert.That(cam.orthographic, Is.False);
            Assert.That(cam.transform.eulerAngles.x, Is.EqualTo(52f).Within(.1f));
            Assert.That(cam.fieldOfView, Is.EqualTo(30f).Within(.1f));
            // Both offers are approached using the real interaction points chosen
            // by the same reachability grid that preserves doorway traversal.
            for (int i=0;i<2;i++)
            {
                PutAtChoice(i==1);
                yield return new WaitForSecondsRealtime(.55f);
                Assert.That(Prop<string>(floor,"NearbySpecialRoomAction"),Is.Not.Null);
                var body=player.GetComponent<CharacterController>();
                Vector3 mid=body.transform.TransformPoint(body.center);
                float capsuleAxis=Mathf.Max(0,body.height*.5f-body.radius);
                float capsuleCore=body.radius-body.skinWidth-.012f;
                Assert.That(Physics.OverlapCapsule(mid+Vector3.up*capsuleAxis,mid-Vector3.up*capsuleAxis,capsuleCore,
                    LayerMask.GetMask("EnvironmentSolid"),QueryTriggerInteraction.Ignore).Any(c=>physical.Contains(c)),Is.False,
                    "Actual Adam capsule can stand at either real offer.");
                var center=cam.WorldToViewportPoint(stations[i].position+Vector3.up*.55f);
                Assert.That(center.z,Is.Positive,"Actual camera-facing station");
                Assert.That(center.x,Is.InRange(-.03f,1.03f),"Station fits gameplay camera width");
                Assert.That(center.y,Is.InRange(-.03f,1.03f),"Station fits gameplay camera height");
                Debug.Log($"FP_CH2_PSYCHE_ART {kind} {stationName} {i+1} viewport={center}");
            }
            // The visual and reachability audit neither purchases nor relocates stations/items.
            Assert.That(Current,Is.SameAs(branch.Site));
            Assert.That(Call(floor,"HasUnclaimedReward",Current),Is.True);
            Assert.That((Vector3?)entry.GetType().GetField("SpecialActionPoint",Members).GetValue(entry),Is.EqualTo(first));
            Assert.That((Vector3)entry.GetType().GetField("SpecialOfferPoint",Members).GetValue(entry),Is.EqualTo(second));
            Assert.That(Prop<float>(Health,"Current"),Is.EqualTo(before.health));
            Assert.That(Prop<int>(player,"Coins"),Is.EqualTo(before.coins));
            CollectionAssert.AreEqual(before.itemIds,ReadSlot().player.itemIds);
            Debug.Log($"FP_CH2_PSYCHE_ART {kind} template={branch.Site.Template.Identifier} campaignSeed={ReadSlot().campaignSeed} artModels={art.GetComponentsInChildren<MeshRenderer>().Length}");

            static void AssertPsycheModel(Transform parent,string name)
            {
                var model=parent.Find(name);
                Assert.That(model,Is.Not.Null,name);
                Assert.That(model.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled&&r.gameObject.activeInHierarchy),Is.True,name+" rendered");
            }
        }

        private static void AssertPsycheRigidMeshCoverage(Transform station,bool warm)
        {
            // Validate actual imported vertices, not an assumed FBX axis map.
            var art=station.Find(warm?"QuiltCanopy":"TapeDeck");
            var filter=art.GetComponentInChildren<MeshFilter>();
            using var buffers=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
            var mesh=buffers[0];
            using var vertices=new Unity.Collections.NativeArray<Vector3>(mesh.vertexCount,Unity.Collections.Allocator.Temp);
            mesh.GetVertices(vertices);
            using var colors=new Unity.Collections.NativeArray<Color32>(mesh.vertexCount,Unity.Collections.Allocator.Temp);
            mesh.GetColors(colors);
            int left=0,right=0,body=0;
            float deckMinZ=float.PositiveInfinity,deckMaxZ=float.NegativeInfinity;
            for(int i=0;i<vertices.Length;i++)
            {
                Vector3 world=filter.transform.TransformPoint(vertices[i]);
                Vector3 raw=art.InverseTransformPoint(world);
                BoxCollider collider=null;
                if(warm)
                {
                    float finish=colors[i].a/255f;
                    // Wooden chair backs use finish=.30; the nearby fabric,
                    // fairy lights and upper roof crossbar are not colliders.
                    if(finish<.28f||finish>.32f||Mathf.Abs(raw.x)<.78f||raw.y>1.38f)continue;
                    bool isLeft=raw.x<0;
                    collider=station.Find(isLeft?"Rigid chair support L":"Rigid chair support R").GetComponent<BoxCollider>();
                    if(isLeft)left++;else right++;
                }
                else
                {
                    // Main lacquer cabinet, not its little projecting handle
                    // or elevated switches. All standing-body geometry must fit.
                    if(Mathf.Abs(raw.z)>1.025f||raw.y>.49f)continue;
                    collider=station.Find("Furniture").GetComponent<BoxCollider>();body++;
                }
                var bounds=new Bounds(collider.center,collider.size);
                Vector3 p=collider.transform.InverseTransformPoint(world);
                Assert.That(p.x,Is.InRange(bounds.min.x-.012f,bounds.max.x+.012f),collider.name+" actual rigid mesh X");
                Assert.That(p.y,Is.InRange(bounds.min.y-.012f,bounds.max.y+.012f),collider.name+" actual rigid mesh Y");
                if(!warm)
                {
                    deckMinZ=Mathf.Min(deckMinZ,p.z);deckMaxZ=Mathf.Max(deckMaxZ,p.z);
                    Assert.That(p.z,Is.InRange(bounds.min.z-.0005f,bounds.max.z+.0005f),collider.name+" exact imported deck Z");
                }
                else Assert.That(p.z,Is.InRange(bounds.min.z-.012f,bounds.max.z+.012f),collider.name+" actual rigid mesh Z");
            }
            if(warm){Assert.That(left,Is.GreaterThan(100));Assert.That(right,Is.GreaterThan(100));}
            else
            {
                Assert.That(body,Is.GreaterThan(1000));
                var bounds=station.Find("Furniture").GetComponent<BoxCollider>();
                Debug.Log($"FP_CH2_PSYCHE_DECK_NATIVE {station.position} measured Z=[{deckMinZ:F6},{deckMaxZ:F6}] box Z=[{(bounds.center.z-bounds.size.z*.5f):F6},{(bounds.center.z+bounds.size.z*.5f):F6}]");
            }
            Debug.Log($"FP_CH2_PSYCHE_RIGID_MESH {station.name} verified wood={left}/{right} deck={body}");
        }

        private IEnumerator ProvePsycheRigidBodyController(Component room,BoxCollider box)
        {
            var body=player.GetComponent<CharacterController>();int solid=LayerMask.GetMask("EnvironmentSolid");
            var bs=body.transform.lossyScale;
            float rs=Mathf.Max(Mathf.Abs(bs.x),Mathf.Abs(bs.z));
            float radius=body.radius*rs,core=radius-body.skinWidth*rs-.012f;
            float axis=Mathf.Max(0,body.height*Mathf.Abs(bs.y)*.5f-radius);
            Vector3 center=box.transform.TransformPoint(box.center);
            var scale=box.transform.lossyScale;
            float hx=Mathf.Abs(box.size.x*scale.x)*.5f,hz=Mathf.Abs(box.size.z*scale.z)*.5f;
            Vector3 x=box.transform.right,z=box.transform.forward;
            Vector3 inward=Vector3.ProjectOnPlane(room.transform.position-center,Vector3.up).normalized;
            var faces=new[]{(normal:x,extent:hx,across:hz),(normal:-x,extent:hx,across:hz),
                (normal:z,extent:hz,across:hx),(normal:-z,extent:hz,across:hx)}
                .OrderByDescending(face=>Vector3.Dot(face.normal,inward));
            Vector2 dimensions=(Vector2)Call(floor,"RoomDimensions",Current);
            float y=player.transform.position.y;
            bool proved=false;
            foreach(var face in faces)
            {
                Vector3 normal=face.normal,tangent=Vector3.Cross(Vector3.up,normal).normalized;
                foreach(var approach in new[]{0f,.20f,-.20f,.45f,-.45f}.SelectMany(offset=>
                    new[]{.65f,.4f,.20f,.08f}.Select(margin=>(offset:offset*face.across,margin))))
                {
                    Vector3 offset=body.transform.TransformVector(body.center);
                    Vector3 start=center+normal*(face.extent+radius+approach.margin)+tangent*approach.offset-offset;
                    start.y=y;
                    Vector3 local=room.transform.InverseTransformPoint(start),mid=start+offset;
                    if(Mathf.Abs(local.x)>dimensions.x*.5f-radius-.04f||Mathf.Abs(local.z)>dimensions.y*.5f-radius-.04f||
                        Physics.CheckCapsule(mid+Vector3.up*axis,mid-Vector3.up*axis,radius*.98f,solid,QueryTriggerInteraction.Ignore))continue;
                    var hits=Physics.CapsuleCastAll(mid+Vector3.up*axis,mid-Vector3.up*axis,radius*.95f,
                        -normal,approach.margin+radius+2*face.extent+.55f,solid,QueryTriggerInteraction.Ignore)
                        .OrderBy(h=>h.distance).ToArray();
                    if(hits.Length==0||hits[0].collider!=box||Vector3.Dot(hits[0].normal,normal)<.90f)continue;
                    Place(start);Physics.SyncTransforms();
                    int contacts=0;bool centered=true;float minGap=float.PositiveInfinity,maxDrift=0f;
                    for(int step=0;step<40;step++)
                    {
                        var flags=body.Move(-normal*.055f);Physics.SyncTransforms();
                        Vector3 pos=body.transform.TransformPoint(body.center);
                        float gap=Vector3.Dot(pos-center,normal)-face.extent;
                        float drift=Mathf.Abs(Vector3.Dot(pos-center,tangent)-approach.offset);
                        minGap=Mathf.Min(minGap,gap);maxDrift=Mathf.Max(maxDrift,drift);
                        Assert.That(Physics.OverlapCapsule(pos+Vector3.up*axis,pos-Vector3.up*axis,core,solid,
                            QueryTriggerInteraction.Ignore).Any(hit=>hit==box),Is.False,box.name+" actual body penetration");
                        if(drift>Mathf.Min(.08f,(face.across-Mathf.Abs(approach.offset))*.45f)){centered=false;break;}
                        Assert.That(gap,Is.GreaterThanOrEqualTo(core-.012f),box.name+" centered face crossed");
                        if((flags&CollisionFlags.Sides)!=0&&gap<=radius+.09f)contacts++;
                        if(contacts>=9)break;
                    }
                    if(!centered||contacts<9)continue;
                    Debug.Log($"FP_CH2_PSYCHE_BODY {box.transform.parent.name}/{box.name} contacts={contacts} gap={minGap:F3} core={core:F3} drift={maxDrift:F3}");
                    proved=true;break;
                }
                if(proved)break;
            }
            Assert.That(proved,Is.True,"No actual centered collision approach for "+box.name);
            yield return null;
        }

        private static void AssertPsycheShadow(Transform model,bool caster,bool receiver)
        {
            Assert.That(model,Is.Not.Null);
            var active=model.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
            Assert.That(active,Is.Not.Empty,model.name);
            foreach(var renderer in active)
            {
                Assert.That(renderer.shadowCastingMode,Is.EqualTo(caster?
                    UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off),model.name);
                Assert.That(renderer.receiveShadows,Is.EqualTo(receiver),model.name);
                if(caster)
                {
                    var material=renderer.sharedMaterial;
                    string label=model.name+"/"+material.name+"/"+material.shader.name;
                    Assert.That(material.FindPass("ShadowCaster"),Is.GreaterThanOrEqualTo(0),label);
                    Assert.That(material.GetShaderPassEnabled("ShadowCaster"),Is.True,label);
                }
                if(renderer.sharedMaterial.HasProperty("_WorldShadow"))
                {
                    var block=new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(block);
                    Assert.That(block.GetFloat("_WorldShadow"),Is.EqualTo(receiver?.55f:0f).Within(.0001f),model.name);
                }
            }
        }

        private static void AssertPsycheToyContact(Transform art,Transform station,bool rabbit)
        {
            string key=rabbit?"Rabbit":"ToyTrain";
            string shared=rabbit?"SockRabbit":"WoodToyTrain";
            Transform original=station.Find(key), visual=original.Find("Approved Psyche toy visual");
            Assert.That(visual,Is.Not.Null,key+" approved visual installed");
            Assert.That(original.localPosition,Is.EqualTo(rabbit?new Vector3(-.91f,.05f,-.96f):new Vector3(.51f,.036f,-1.17f)));
            Assert.That(Quaternion.Angle(original.localRotation,Quaternion.Euler(0,rabbit?-17f:22f,0)),Is.LessThan(.05f));
            Assert.That(original.localScale,Is.EqualTo(Vector3.one*(rabbit?.83f:.78f)));
            Assert.That(visual.localScale.x,Is.EqualTo(visual.localScale.y).Within(.0002f));
            Assert.That(visual.localScale.x,Is.EqualTo(visual.localScale.z).Within(.0002f));
            Assert.That(visual.GetComponentsInChildren<Collider>(true),Is.Empty);
            Assert.That(visual.GetComponentsInChildren<MonoBehaviour>(true),Is.Empty);
            Assert.That(visual.GetComponentsInChildren<Light>(true),Is.Empty);
            var legacy=original.GetComponentsInChildren<MeshRenderer>(true).Where(r=>!r.transform.IsChildOf(visual)).ToArray();
            Assert.That(legacy.Length,Is.EqualTo(1));
            Assert.That(legacy[0].enabled,Is.False);
            var model=visual.GetComponentsInChildren<MeshFilter>(true).Single();
            Assert.That(UnityEditor.AssetDatabase.GetAssetPath(model.sharedMesh),Is.EqualTo(
                "Assets/_Game/Resources/ChildhoodIFurniture/"+shared+"/Model.fbx"));
            var renderer=model.GetComponent<MeshRenderer>();
            Assert.That(UnityEditor.AssetDatabase.GetAssetPath(renderer.sharedMaterial),Is.EqualTo(
                "Assets/_Game/Resources/ChildhoodIFurniture/"+shared+"/FPR_"+shared+".mat"),key+" approved shared material");
            Assert.That(renderer.sharedMaterial.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"),key+" approved URP shader");
            AssertPsycheShadow(visual,true,true);

            // Read the actual imported triangle mesh, including non-readable
            // FBXs. No Collider or synthetic plane is created for this audit.
            var lower=PsycheWorldMesh(model).vertices;
            float bottom=lower.Min(v=>v.y);
            var sole=lower.Where(v=>v.y<=bottom+.009f).ToArray();
            Assert.That(sole.Length,Is.GreaterThan(4));
            var surfaces=new System.Collections.Generic.List<(Vector3 a,Vector3 b,Vector3 c)>();
            var quilt=station.Find("QuiltRest");
            var braid=art.Find("Braid");
            AddSurface(quilt);
            if(braid)AddSurface(braid);
            float minGap=float.PositiveInfinity,maxGap=float.NegativeInfinity;
            foreach(var vertex in sole)
            {
                float support=art.position.y;
                foreach(var tri in surfaces)
                {
                    // Vertical ray through this actual calf/sole/wheel sample.
                    Vector3 a=tri.a,b=tri.b,c=tri.c;
                    float den=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);
                    if(Mathf.Abs(den)<1e-10f)continue;
                    float u=((b.z-c.z)*(vertex.x-c.x)+(c.x-b.x)*(vertex.z-c.z))/den;
                    float v=((c.z-a.z)*(vertex.x-c.x)+(a.x-c.x)*(vertex.z-c.z))/den;
                    float w=1-u-v;
                    if(u>=-.00001f&&v>=-.00001f&&w>=-.00001f)
                        support=Mathf.Max(support,u*a.y+v*b.y+w*c.y);
                }
                float gap=vertex.y-support;
                minGap=Mathf.Min(minGap,gap);maxGap=Mathf.Max(maxGap,gap);
            }
            Assert.That(minGap,Is.GreaterThanOrEqualTo(-.008f),key+" sole intersects actual support");
            Assert.That(minGap,Is.LessThan(.035f),key+" no ground contact under actual camera art");
            if(!rabbit)Assert.That(maxGap,Is.LessThan(.04f),"All locomotive wheel supports near carpet/floor.");
            Debug.Log($"FP_CH2_PSYCHE_CONTACT {key} minGap={minGap:F4} maxGap={maxGap:F4} samples={sole.Length}");

            void AddSurface(Transform root)
            {
                Assert.That(root,Is.Not.Null);
                foreach(var part in root.GetComponentsInChildren<MeshFilter>())
                {
                    var geometry=PsycheWorldMesh(part);
                    for(int i=0;i<geometry.indices.Length;i+=3)
                        surfaces.Add((geometry.vertices[geometry.indices[i]],geometry.vertices[geometry.indices[i+1]],geometry.vertices[geometry.indices[i+2]]));
                }
            }
        }

        // The PlayMode runner can finish an async scene load before the
        // material's active URP subshader is ready to answer FindPass. Render
        // the REAL gameplay camera (as the original review tests did), wait
        // only for a bounded shader readiness window, then keep the strict
        // active ShadowCaster assertion. No game material or quality is changed.
        private static IEnumerator PreparePsycheShadowPresentation(Transform art,Camera camera)
        {
            Assert.That(camera,Is.Not.Null);
            // Exactly the station volumes and grounded toys covered by the
            // permanent shadow checks; never demand a shadow from hovering
            // item rewards, film ribbons or unrelated material variants.
            var targets=new System.Collections.Generic.List<Transform>();
            foreach(var station in art.Cast<Transform>().Where(t=>t.name is "Blanket" or "Tape spindle"))
            {
                if(station.name=="Blanket")
                {
                    targets.Add(station.Find("QuiltRest"));
                    targets.Add(station.Find("QuiltCanopy"));
                    var toy=station.Find("Rabbit");if(!toy)toy=station.Find("ToyTrain");
                    Assert.That(toy,Is.Not.Null);
                    targets.Add(toy.Find("Approved Psyche toy visual"));
                }
                else
                {
                    targets.Add(station.Find("TapeDeck"));
                    targets.Add(station.Find("TapeWheel"));
                    var cassette=station.Find("Cassette");
                    if(cassette)targets.Add(cassette);
                }
            }
            Assert.That(targets.Count,Is.EqualTo(5).Or.EqualTo(6));
            Assert.That(targets.All(t=>t),Is.True);
            var active=targets.SelectMany(t=>t.GetComponentsInChildren<MeshRenderer>(true))
                .Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
            Assert.That(active.Length,Is.GreaterThanOrEqualTo(targets.Count));
            var materials=active.SelectMany(r=>r.sharedMaterials).Where(m=>m).Distinct().ToArray();
            Assert.That(materials,Is.Not.Empty);
            string start=string.Join(" | ",materials.Select(Describe));
            bool delayed=materials.Any(m=>m.FindPass("ShadowCaster")<0);
            if(delayed)Debug.Log("FP_PSYCHE_SHADOW_INITIAL "+start);

            yield return new WaitForSecondsRealtime(1.35f);
            float deadline=Time.realtimeSinceStartup+4f;
            do
            {
                bool wasAsync=UnityEditor.ShaderUtil.allowAsyncCompilation;
                try
                {
                    // Editor-only, restored even if render/compile/assert fails.
                    UnityEditor.ShaderUtil.allowAsyncCompilation=false;
                    SchoolRoomPresentationPlayModeTests.Capture(camera,null);
                    foreach(var material in materials)
                    {
                        int pass=material.FindPass("ShadowCaster");
                        if(pass>=0&&material.GetShaderPassEnabled("ShadowCaster")&&
                            !UnityEditor.ShaderUtil.IsPassCompiled(material,pass))
                            UnityEditor.ShaderUtil.CompilePass(material,pass,true);
                    }
                }
                finally{UnityEditor.ShaderUtil.allowAsyncCompilation=wasAsync;}
                yield return null;
                if(materials.All(m=>m.FindPass("ShadowCaster")>=0&&
                    m.GetShaderPassEnabled("ShadowCaster")&&
                    UnityEditor.ShaderUtil.IsPassCompiled(m,m.FindPass("ShadowCaster"))))
                    break;
                yield return new WaitForSecondsRealtime(.18f);
            }while(Time.realtimeSinceStartup<deadline);
            foreach(var material in materials)
            {
                string diagnostic=$"{Describe(material)}; previous={start}";
                Assert.That(material.shader.isSupported,Is.True,diagnostic);
                Assert.That(UnityEditor.ShaderUtil.ShaderHasError(material.shader),Is.False,diagnostic);
                int pass=material.FindPass("ShadowCaster");
                Assert.That(pass,Is.GreaterThanOrEqualTo(0),diagnostic);
                Assert.That(material.GetShaderPassEnabled("ShadowCaster"),Is.True,diagnostic);
                Assert.That(UnityEditor.ShaderUtil.IsPassCompiled(material,pass),Is.True,diagnostic);
            }
            if(delayed)Debug.Log("FP_PSYCHE_SHADOW_READY "+string.Join(" | ",materials.Select(Describe)));

            static string Describe(Material material)=>
                $"material={material.name} path={UnityEditor.AssetDatabase.GetAssetPath(material)} "+
                $"shader={material.shader.name} shaderPath={UnityEditor.AssetDatabase.GetAssetPath(material.shader)} "+
                $"supported={material.shader.isSupported} find={material.FindPass("ShadowCaster")} "+
                $"enabled={material.GetShaderPassEnabled("ShadowCaster")} passes=[{string.Join(",",Enumerable.Range(0,material.passCount).Select(material.GetPassName))}] "+
                $"quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} pipeline={UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.name} "+
                $"globalLOD={Shader.globalMaximumLOD} shaderLOD={material.shader.maximumLOD} async={UnityEditor.ShaderUtil.anythingCompiling}";
        }

        private static (Vector3[] vertices,int[] indices) PsycheWorldMesh(MeshFilter filter)
        {
            using var buffers=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
            var mesh=buffers[0];
            using var coords=new Unity.Collections.NativeArray<Vector3>(mesh.vertexCount,Unity.Collections.Allocator.Temp);
            mesh.GetVertices(coords);
            var world=new Vector3[coords.Length];
            for(int i=0;i<coords.Length;i++)world[i]=filter.transform.TransformPoint(coords[i]);
            var all=new System.Collections.Generic.List<int>();
            for(int sub=0;sub<mesh.subMeshCount;sub++)
            {
                var desc=mesh.GetSubMesh(sub);
                Assert.That(desc.topology,Is.EqualTo(MeshTopology.Triangles));
                using var indices=new Unity.Collections.NativeArray<int>(desc.indexCount,Unity.Collections.Allocator.Temp);
                mesh.GetIndices(indices,sub,true);
                foreach(int value in indices)all.Add(value);
            }
            return (world,all.ToArray());
        }

        private IEnumerator CheckPsycheCollection(PsycheRoomPlan branch)
        {
            string[] coins = { "nervous_system", "overdrive", "screaming_inside" };
            string last = coins.First(id => FloorModifierRules.IsMasked(branch.Site.ContentSeed, id));
            foreach (var id in new[] { "broken_jaw", "fuzz", "mute", "damaged_eardrum" }.Concat(coins))
                if (id != last)
                    Assert.That(Call(player, "TryClaimSpecialPassive", id, null, 0, 0), Is.True, id);
            yield return CrossPsycheDoor(branch.Host);
            yield return CrossPsycheDoor(branch.Site);
            PutAtChoice(false);
            Assert.That(Prop<string>(floor, "NearbySpecialRoomAction"), Is.Null);
            PutAtChoice(true);
            Assert.That(Prop<string>(Prop<Component>(floor, "NearbyPsycheItem"), "ItemId"), Is.EqualTo(last));
            var modifiers = floor.GetType().GetProperty("ActiveModifiers", Members);
            var active = Prop<FloorModifier>(floor, "ActiveModifiers");
            modifiers.SetValue(floor, active | FloorModifier.FalseHope);
            Assert.That(Prop<string>(floor, "NearbySpecialRoomAction"), Is.EqualTo("Неизвестный предмет · −4 мон."));
            Assert.That(Prop<Component>(floor, "NearbyPsycheItem"), Is.Null);
            modifiers.SetValue(floor, active);
            Assert.That(Prop<string>(Prop<Component>(floor, "NearbyPsycheItem"), "ItemId"), Is.EqualTo(last));
            Assert.That(Call(player, "TryClaimSpecialPassive", last, null, 0, 0), Is.True);
            yield return CrossPsycheDoor(branch.Host);
            yield return CrossPsycheDoor(branch.Site);
            Assert.That(Call(floor, "HasUnclaimedReward", Current), Is.False);
            Assert.That(Prop<bool>(floor, "PsycheChoiceMade"), Is.False);
        }

        private static void CallToggleAndCheckLegend()
        {
            var map = (Component)UnityEngine.Object.FindFirstObjectByType(
                Type.GetType("FamilyPortrait.Childhood.FloorMapGraphic, Assembly-CSharp", true));
            Call(map, "ToggleSize");
            var legend = (Text)map.GetType().GetField("psycheKey", Members).GetValue(map);
            Assert.That(legend.text, Does.Contain("выбор сделан"));
            Call(map, "ToggleSize");
        }

        private IEnumerator AdvanceToSecondFloor()
        {
            Enter(RoomKind.Boss);
            var boss = CurrentBoss();
            yield return WaitUntil(() => !Prop<bool>(boss, "IntroActive") && Prop<bool>(player, "CanControl"));
            Call(Prop<Component>(boss, "Health"), "ApplyDamage", 1000f, Vector3.zero, player.gameObject);
            yield return WaitUntil(() => Prop<bool>(boss, "Cleared"));
            Place(((GameObject)boss.GetType().GetField("exit", Members).GetValue(boss)).transform.position);
            yield return Tap();
            yield return WaitUntil(() => File.Exists(SlotPath) && ReadSlot().floorId == "childhood-ii", 25f);
            Bind();
        }

        private object CurrentInstance() =>
            ((Array)floor.GetType().GetField("instances", Members).GetValue(floor)).GetValue(Current.Id);

        private void PutAtChoice(bool other)
        {
            var room = CurrentInstance();
            var point = (Vector3?)room.GetType().GetField(other ? "SpecialOfferPoint" : "SpecialActionPoint", Members)
                .GetValue(room);
            Assert.That(point, Is.Not.Null);
            var root = (GameObject)room.GetType().GetField("Root", Members).GetValue(room);
            Place(root.transform.TransformPoint(point.Value));
        }

        private IEnumerator CrossPsycheDoor(FloorRoom destination)
        {
            yield return new WaitForSeconds(.84f);
            var instance = CurrentInstance();
            var root = (GameObject)instance.GetType().GetField("Root", Members).GetValue(instance);
            var visual = root.GetComponentsInChildren<MonoBehaviour>().Single(c => c.GetType().Name == "PsycheDoor");
            Assert.That(visual.GetComponentsInChildren<Collider>(), Is.Empty);
            var opening = visual.transform.parent;
            var layout = Prop<FloorLayout>(floor, "Layout");
            Assert.That(layout.TryGetNeighbor(Current, (RoomExits)Enum.Parse(typeof(RoomExits), opening.name),
                out var neighbor) && neighbor.Id == destination.Id, Is.True);
            Place(opening.TransformPoint(new Vector3(0, 0, -.38f)));
            yield return WaitUntil(() => Current.Id == destination.Id && !Prop<bool>(run, "CrossingDoor"));
            yield return WaitUntil(() => Prop<bool>(player, "CanControl"));
        }
    }
}
#endif
