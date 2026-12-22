#if UNITY_EDITOR
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class SecondWaveActingTests
    {
        private const BindingFlags Methods = BindingFlags.Instance | BindingFlags.NonPublic;

        // Sample actual prefab clips twice at one fixed phase: adding a second
        // pass must not move the controller, stretch forever, or creep off rest.
        [TestCase("Tick", "LegR0", .67f)]
        [TestCase("Spitter", "JawLower", .10f)]
        [TestCase("Popper", "Sack", .86f)]
        [TestCase("Splitter", "BudL", .49f)]
        [TestCase("SplitterWhelp", "BudL", .41f)]
        public void AppliedPoseIsVisibleAndRestoresWithoutDrift(string name, string joint, float at)
        {
            var prefab = Resources.Load<GameObject>("ChildhoodIMinor/Actors/"+name);
            Assert.That(prefab, Is.Not.Null);
            var actor = Object.Instantiate(prefab);
            try
            {
                var rig = actor.GetComponentInChildren<Animation>();
                var layer = rig.GetComponents<MonoBehaviour>().Single(c=>c.GetType().Name=="SecondWaveActingAccent");
                var write = layer.GetType().GetMethod("LateUpdate", Methods);
                var reset = layer.GetType().GetMethod("Update", Methods);
                var bone = rig.transform.Find("ActingRoot/Art/Puppet/Body/"+joint);
                Assert.That(bone, Is.Not.Null);
                rig.Stop();
                rig.Play("Attack");
                rig["Attack"].weight = 1f;
                rig["Attack"].speed = 0f;
                rig["Attack"].normalizedTime = at;
                rig.Sample();
                var root = actor.transform.position;
                var rest = bone.localRotation;
                var position = bone.localPosition;
                var size = bone.localScale;
                var first = Quaternion.identity;
                for (int i=0;i<30;i++)
                {
                    write.Invoke(layer, null);
                    if (i==0) first = bone.localRotation;
                    Assert.That(Quaternion.Angle(rest,bone.localRotation), Is.GreaterThan(2f), name);
                    Assert.That(Quaternion.Angle(first,bone.localRotation), Is.LessThan(.1f));
                    Assert.That(actor.transform.position, Is.EqualTo(root));
                    reset.Invoke(layer, null);
                    Assert.That(Quaternion.Angle(rest,bone.localRotation), Is.LessThan(.1f));
                    Assert.That(bone.localPosition, Is.EqualTo(position));
                    Assert.That(bone.localScale, Is.EqualTo(size));
                }
                // Stops and lethal-rupture HideBody both stop the legacy clock:
                // the visual helper must not infer progress and keep acting.
                rig.Stop();
                var stopped = bone.localRotation;
                write.Invoke(layer,null);
                Assert.That(Quaternion.Angle(stopped,bone.localRotation), Is.LessThan(.1f));
            }
            finally { Object.DestroyImmediate(actor); }
        }
    }
}
#endif
