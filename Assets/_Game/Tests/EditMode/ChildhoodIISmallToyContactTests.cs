#if UNITY_EDITOR
using System.Linq;
using System.Reflection;
using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIISmallToyContactTests
    {
        [Test]
        public void ActualSplitBlocksUseCompactGroundedContactsAndNoSuspendedFloorSpot()
        {
            var room=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Floors/ChildhoodII/Rooms/ch2-nursery-after.prefab");
            Assert.That(room,Is.Not.Null);
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(room);
            try
            {
                var method=Type.GetType("FamilyPortrait.Environment.RoomLightRig, Assembly-CSharp", true).GetMethod("TrySmallToyGround",BindingFlags.NonPublic|BindingFlags.Static);
                Assert.That(method,Is.Not.Null);
                var blocks=instance.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name=="Split toy block").ToArray();
                Assert.That(blocks,Has.Length.EqualTo(8));
                foreach(var block in blocks)
                {
                    var args=new object[]{block,instance.transform,Vector3.zero,Vector2.zero};
                    Assert.That(method.Invoke(null,args),Is.EqualTo(true),block.name);
                    var midpoint=instance.transform.InverseTransformPoint((Vector3)args[2]);
                    var half=(Vector2)args[3];
                    Assert.That(midpoint.y,Is.EqualTo(.008f).Within(.0001f));
                    Assert.That(half.x,Is.InRange(.055f,.24f));
                    Assert.That(half.y,Is.InRange(.055f,.24f));
                    var filter=block.GetComponent<MeshFilter>();
                    var matrix=instance.transform.worldToLocalMatrix*block.transform.localToWorldMatrix;
                    Assert.That(filter.sharedMesh.vertices.Min(v=>matrix.MultiplyPoint3x4(v).y),Is.EqualTo(.001f).Within(.002f));
                    Assert.That(block.shadowCastingMode,Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.On));
                    Assert.That(block.receiveShadows,Is.True);
                    var pos=block.transform.position;
                    block.transform.position=pos+Vector3.up*.4f;
                    try{Assert.That(method.Invoke(null,new object[]{block,instance.transform,Vector3.zero,Vector2.zero}),Is.EqualTo(false),"Suspended toy must not paint a false floor pad");}
                    finally{block.transform.position=pos;}
                }
            }
            finally{Object.DestroyImmediate(instance);}
        }
    }
}
#endif
