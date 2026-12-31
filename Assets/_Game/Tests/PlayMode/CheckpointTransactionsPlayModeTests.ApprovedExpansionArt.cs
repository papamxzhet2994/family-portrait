#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed partial class CheckpointTransactionsPlayModeTests
    {
        private static readonly string[] ApprovedExpansionPassives={"uncontrolled_anger","inner_demons","screaming_mirror","sound_collapse","broken_frequency","nervous_system","dead_channel","pressure_point","damaged_eardrum","aftershock"};
        private static Mesh ApprovedExpansionMesh(string id) =>
            Resources.Load<GameObject>("ExpansionItemModels/"+id).GetComponent<MeshFilter>().sharedMesh;

        // Campaign reference camera + actual reward template, CatalogPickup Awake,
        // render model, Take/Equip (not a standalone Blender scene).
        [UnityTest, Timeout(180000)]
        public IEnumerator ChildhoodIIApprovedExpansionItemsUseRealPickupModelsAndMirrorPose()
        {
            yield return StartRun(RoomKind.Combat,fixedSeed:40,modern:true);
            yield return AdvanceToSecondFloor();
            yield return WaitUntil(()=>Prop<bool>(player,"CanControl"));
            var room=Prop<Component>(run,"CurrentRoom");
            var catalogType=Type.GetType("FamilyPortrait.Childhood.ExpansionItemCatalog, Assembly-CSharp",true);
            var templates=((IEnumerable)catalogType.GetMethod("Entries",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null))
                .Cast<Component>().ToArray();
            // Wait for the normal room camera transition, not just for player input.
            yield return WaitUntil(()=>Camera.main!=null && Mathf.Abs(Camera.main.transform.eulerAngles.x-52f)<.1f);
            var camera=Camera.main;
            Assert.That(camera.fieldOfView,Is.EqualTo(30f).Within(.1f));
            Assert.That(Vector3.Angle(camera.transform.forward,Vector3.down),Is.EqualTo(38f).Within(1f));
            var original=player.transform.position;
            foreach(string id in ApprovedExpansionPassives)
            {
                var template=templates.Single(i=>Prop<string>(i,"ItemId")==id);
                var expectedIcon=Prop<Sprite>(template,"Icon");
                var offer=Object.Instantiate(template,room.transform,false);
                offer.transform.position=original+Vector3.right*.80f+Vector3.up*.015f;
                Assert.That(offer.gameObject.activeInHierarchy,Is.True);
                var model=offer.GetComponentsInChildren<MeshFilter>(true).Single();
                Assert.That(model.sharedMesh,Is.SameAs(ApprovedExpansionMesh(id)),id);
                Assert.That(model.transform.localPosition,Is.EqualTo(Vector3.up*.24f));
                Assert.That(model.transform.localScale,Is.EqualTo(Vector3.one));
                Assert.That(Quaternion.Angle(model.transform.localRotation, Quaternion.Euler(0f, (id is "inner_demons" or "screaming_mirror" or "sound_collapse" or "broken_frequency" or "dead_channel" or "damaged_eardrum" or "aftershock")?180f:0f, 0f)), Is.LessThan(.1f), id);
                Assert.That(model.GetComponentsInChildren<Collider>(true),Is.Empty);
                Assert.That(Prop<Sprite>(offer,"Icon"),Is.SameAs(expectedIcon));
                yield return null;
                CaptureApprovedExpansion(id+"-pickup.png");
                Assert.That(Call(offer,"InRange",player.transform),Is.True);
                Assert.That(Call(offer,"Take",player),Is.True);
                Assert.That(Call(player,"OwnsItem",id),Is.True);
                Assert.That(offer.gameObject.activeSelf,Is.False);
                Assert.That(Call(offer,"Take",player),Is.False);
                Object.Destroy(offer.gameObject);
                yield return new WaitForSeconds(.30f);
            }

            // Exercise the real mirror queue, which calls ShowExpansionMirror.
            // Try directions at the current open position; no attack/state edits.
            var origin=player.transform.position+Vector3.up*.86f;
            bool queued=false;
            foreach(var heading in new[]{Vector3.forward,Vector3.right,Vector3.back,Vector3.left})
            {
                if((bool)Call(player,"QueueExpansionMirror",origin,heading,Prop<object>(player,"Stats"),false))
                {queued=true;break;}
            }
            Assert.That(queued,Is.True,"Expected a safe original mirror placement from the room entry.");
            var view=(Transform)player.GetType().GetField("expansionMirrorView",Members).GetValue(player);
            Assert.That(view.gameObject.activeSelf,Is.True);
            var mirror=view.GetComponentsInChildren<MeshFilter>(true).Single(m=>m.sharedMesh==ApprovedExpansionMesh("screaming_mirror"));
            Assert.That(mirror.transform.localScale,Is.EqualTo(Vector3.one*.61f));
            Assert.That(mirror.transform.localPosition,Is.EqualTo(new Vector3(.28f,0f,-.19f)));
            Assert.That(mirror.GetComponentsInChildren<Collider>(true),Is.Empty);
            CaptureApprovedExpansion("screaming_mirror-combat.png");
            Call(player,"ClearExpansionShots");
            Assert.That(view.gameObject.activeSelf,Is.False);
        }

        // All ten approved passives are passive rewards, not ordinary shop active-slot stock.
        [Test]
        public void OrdinaryShopCannotOfferApprovedPassivesAsActives()
        {
            Type catalogType=Type.GetType("FamilyPortrait.Childhood.ItemRewardCatalog, Assembly-CSharp",true);
            var catalog=Resources.Load("ChildhoodRewards/ItemRewardCatalog",catalogType);
            foreach(string id in ApprovedExpansionPassives)
                Assert.That(Call(catalog,"FindActive",id),Is.Null,id);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator ChildhoodIIApprovedActiveModelsUseRealOfferAndPreserveCharges()
        {
            yield return StartRun(RoomKind.Combat,fixedSeed:40,modern:true);
            yield return AdvanceToSecondFloor();
            Enter(RoomKind.Treasure);
            yield return WaitUntil(()=>Prop<bool>(player,"CanControl") && Camera.main!=null &&
                Mathf.Abs(Camera.main.transform.eulerAngles.x-52f)<.1f,20f);
            var entry=CurrentInstance();
            var offer=(Component)entry.GetType().GetField("ActivePickup",Members).GetValue(entry);
            Assert.That(offer,Is.Not.Null,"Expected the real generated treasure active offer.");
            var catType=Type.GetType("FamilyPortrait.Childhood.ItemRewardCatalog, Assembly-CSharp",true);
            var catalog=Resources.Load("ChildhoodRewards/ItemRewardCatalog",catType);
            var ids=new[]{"dead_pixels","memory_loss"};
            Call(player,"AddCoins",12);
            int wallet=Prop<int>(player,"Coins");
            object previous=Prop<object>(player,"ActiveItem");
            int previousCharges=Prop<int>(player,"ActiveCharges");
            foreach(string id in ids)
            {
                object def=Call(catalog,"FindActive",id);
                Assert.That(def,Is.Not.Null,id);
                var template=Prop<GameObject>(def,"Model");
                Assert.That(template.GetComponent<MeshFilter>().sharedMesh,Is.SameAs(ApprovedExpansionMesh(id)));
                int charges=Prop<int>(def,"StartingCharges");
                int price=Prop<int>(def,"Price");
                Call(offer,"Place",def,charges,price,true);
                var mesh=offer.GetComponentsInChildren<MeshFilter>(false).Single();
                Assert.That(mesh.sharedMesh,Is.SameAs(ApprovedExpansionMesh(id)),id);
                Assert.That(mesh.transform.localPosition,Is.EqualTo(Vector3.up*.32f));
                Assert.That(mesh.transform.localScale,Is.EqualTo(Vector3.one*.72f));
                Assert.That(Quaternion.Angle(mesh.transform.localRotation,Quaternion.Euler(0,180,0)),Is.LessThan(.1f));
                Assert.That(mesh.GetComponentsInChildren<Collider>(true),Is.Empty);
                // Keep the real offer at its generated location and move Adam alongside
                // rather than covering the item. Wait for the gameplay camera to settle.
                Place(offer.transform.position+Vector3.right*.8f);
                yield return new WaitForSeconds(.65f);
                CaptureApprovedExpansion(id+"-pickup.png");
                Place(offer.transform.position);
                Assert.That(Call(offer,"InRange",player.transform),Is.True);
                object[] taken={null};
                Assert.That(Call(floor,"TryTakeActive",taken),Is.True,id);
                Assert.That(taken[0],Is.SameAs(def));
                Assert.That(Prop<object>(player,"ActiveItem"),Is.SameAs(def));
                Assert.That(Prop<int>(player,"ActiveCharges"),Is.EqualTo(charges));
                wallet-=price;
                Assert.That(Prop<int>(player,"Coins"),Is.EqualTo(wallet));
                if(previous!=null)
                {
                    Assert.That(Prop<object>(offer,"Definition"),Is.SameAs(previous));
                    Assert.That(Prop<int>(offer,"Charges"),Is.EqualTo(previousCharges));
                    Assert.That(Prop<int>(offer,"Price"),Is.Zero);
                    if(Prop<string>(previous,"Id")=="dead_pixels")
                        Assert.That(offer.GetComponentsInChildren<MeshFilter>(false).Single().sharedMesh,
                            Is.SameAs(ApprovedExpansionMesh("dead_pixels")));
                }
                else Assert.That(offer.gameObject.activeSelf,Is.False);
                previous=def;previousCharges=charges;
                yield return new WaitForSeconds(.3f);
            }
            Assert.That(Prop<string>(Prop<object>(offer,"Definition"),"Id"),Is.EqualTo("dead_pixels"));
            object[] swapped={null};
            Assert.That(Call(floor,"TryTakeActive",swapped),Is.True);
            Assert.That(Prop<string>(Prop<object>(player,"ActiveItem"),"Id"),Is.EqualTo("dead_pixels"));
            Assert.That(Prop<int>(player,"Coins"),Is.EqualTo(wallet));
            Assert.That(Prop<string>(Prop<object>(offer,"Definition"),"Id"),Is.EqualTo("memory_loss"));
            Assert.That(offer.GetComponentsInChildren<MeshFilter>(false).Single().sharedMesh,
                Is.SameAs(ApprovedExpansionMesh("memory_loss")));
        }


        private static void CaptureApprovedExpansion(string name)
        {
            string target=System.Environment.GetEnvironmentVariable("FP_APPROVED_EXPANSION_ITEM_CAPTURE_DIR");
            if(string.IsNullOrEmpty(target))return;
            Directory.CreateDirectory(target);
            SchoolRoomPresentationPlayModeTests.Capture(Camera.main,Path.Combine(target,name));
        }

        // The three approved models are tier-II passives; anger specifically
        // belongs to the paid Breakdown Outbursts pool. Exercise the real
        // coin purchase across Continue using the pre-existing campaign test.
        [UnityTest, Timeout(180000)]
        public IEnumerator ChildhoodIIBreakdownApprovedAngerTakesFourCoinsAndPersists() =>
            PlayPsycheRoom(true,true,forceApprovedAnger:true);
    }
}
#endif