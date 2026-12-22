using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class SecondFloorBodyAccentTests
    {
        private const string Actors = "Assets/_Game/Floors/ChildhoodII/EnemyActors/";

        [TestCase("Puppet", "Puppet/ArmL")]
        [TestCase("Hollow", "Hollow/Head")]
        [TestCase("Twins", "TwinLeft/ArmL")]
        [TestCase("Twins", "TwinRight/ArmR")]
        [TestCase("Grudge", "Grudge/Torso")]
        [TestCase("Reflection", "Reflection/Head")]
        [TestCase("BrokenDoll", "BrokenDoll/LegL")]
        public void AccentLoadsOnProductionRigAndReturnsToOriginalPose(string actor, string part)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Actors + actor + ".prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
                var rig = instance.GetComponentInChildren<Animation>(true);
                var idle = rig["Idle"];
                var accent = rig["Body accent"];
                Assert.That(accent, Is.Not.Null);
                var bindings = AnimationUtility.GetCurveBindings(accent.clip);
                Assert.That(bindings.Length, Is.GreaterThanOrEqualTo(12));
                Assert.That(bindings.All(b => b.type == typeof(Transform) &&
                    b.path.StartsWith("Acting root/") && rig.transform.Find(b.path) != null), Is.True);

                var performer = rig.transform.Find("Acting root/" + part.Split('/')[0]);
                performer.gameObject.SetActive(true); // the receiver is inactive until the room links its partner
                Transform joint = rig.transform.Find("Acting root/" + part);
                rig.Stop();
                idle.enabled = true;
                idle.weight = 1f;
                idle.speed = 0f;
                idle.normalizedTime = .37f;
                rig.Sample();
                Quaternion basePose = joint.localRotation;
                Vector3 root = instance.transform.position;
                accent.layer = 2;
                accent.blendMode = AnimationBlendMode.Additive;
                accent.wrapMode = WrapMode.ClampForever;
                accent.enabled = true;
                accent.weight = 1f;
                accent.speed = 0f;
                accent.normalizedTime = .5f;
                rig.Sample();
                Assert.That(Quaternion.Angle(basePose, joint.localRotation), Is.GreaterThan(7f), part);
                Assert.That(instance.transform.position, Is.EqualTo(root), "render-only layer moved the controller");
                accent.normalizedTime = 1f;
                rig.Sample();
                Assert.That(Quaternion.Angle(basePose, joint.localRotation), Is.LessThan(.25f), "delta must settle to neutral");
            }
            finally { Object.DestroyImmediate(instance); }
        }
    }
}
