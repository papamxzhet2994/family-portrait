using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class CinematicSurfaceLightingTests
    {
        private static Type Rig => Type.GetType("FamilyPortrait.Environment.RoomLightRig, Assembly-CSharp",true);
        private const BindingFlags Methods = BindingFlags.Static | BindingFlags.NonPublic;

        [TestCase("ch2-missing-water",.90f)]
        [TestCase("school1-toilets",.90f)]
        [TestCase("school1-medical",.62f)]
        [TestCase("school1-chemistry",.44f)]
        [TestCase("school1-classroom",0f)]
        [TestCase("school1-gym",0f)]
        [TestCase("school1-assembly-hall",0f)]
        [TestCase("ch2-puppet-master",0f)]
        [TestCase("bedroom",0f)]
        public void DampFinishIsRoomSpecificAndDoesNotWetDryOrArenaFloors(string id,float expected)
        {
            var value = (float)Rig.GetMethod("DampFinishFor",Methods).Invoke(null,new object[]{ id });
            Assert.That(value,Is.EqualTo(expected).Within(.0001f));
            Assert.That(value,Is.InRange(0f,1f));
        }

        // North stations, from exact authored prop offsets and orientations; not
        // arbitrary floating light positions elsewhere in the room.
        [TestCase("school1-computer-lab",0,3.504f,1.097f,4.150f,0f)]
        [TestCase("school1-computer-lab",1,5.648f,1.097f,4.048f,0f)]
        [TestCase("school1-staff-room",0,-5.906f,1.125f,3.320f,1f)]
        public void LocalPracticalEmitterMatchesAuthoredSurfaceAndHasBoundedGain(
            string id,int index,float x,float y,float z,float warm)
        {
            object[] args = { id,index,null,null };
            Rig.GetMethod("PracticalFor",Methods).Invoke(null,args);
            var position = (Vector4)args[2];
            var axis = (Vector4)args[3];
            Assert.That(position.x,Is.EqualTo(x).Within(.005f));
            Assert.That(position.y,Is.EqualTo(y).Within(.005f));
            Assert.That(position.z,Is.EqualTo(z).Within(.005f));
            Assert.That(position.w,Is.InRange(.1f,1f));
            Assert.That(axis.w,Is.EqualTo(warm));
            Assert.That(new Vector3(axis.x,axis.y,axis.z).magnitude,Is.InRange(.9f,1.1f));
            Assert.That(axis.y,Is.LessThan(0f));
            Assert.That(axis.z,Is.LessThan(0f));
        }

        [TestCase("school1-staff-room",1)]
        [TestCase("school1-assembly-hall",0)]
        [TestCase("school1-reading-room",0)]
        [TestCase("televisions-single",0)]
        [TestCase("ch2-television-tide",0)]
        public void DoesNotInventAdditionalEmitterForOtherFixtures(string id,int index)
        {
            object[] args = { id,index,null,null };
            Rig.GetMethod("PracticalFor",Methods).Invoke(null,args);
            Assert.That((Vector4)args[2],Is.EqualTo(Vector4.zero));
            Assert.That((Vector4)args[3],Is.EqualTo(Vector4.zero));
        }
    }
}
