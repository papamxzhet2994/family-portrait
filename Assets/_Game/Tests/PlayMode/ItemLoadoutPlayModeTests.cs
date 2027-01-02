using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace FamilyPortrait.Tests
{
    public sealed class ItemLoadoutPlayModeTests
    {
        private Gamepad pad;

        private static Type GameType(string name) => Type.GetType(name + ", Assembly-CSharp", true);
        private static Component Find(string name) =>
            (Component)UnityEngine.Object.FindFirstObjectByType(GameType(name));
        private static object Call(Component obj, string method, params object[] args) =>
            obj.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public).Invoke(obj, args);
        private static object Read(Component obj, string property) =>
            obj.GetType().GetProperty(property).GetValue(obj);
        private static float Damage(Component obj)
        {
            object stats = Read(obj, "Stats");
            return (float)stats.GetType().GetField("Damage").GetValue(stats);
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (pad != null)
                InputSystem.RemoveDevice(pad);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        [UnityTest]
        public IEnumerator ExistingPickupsComposeAndResetWithTheRun()
        {
            yield return SceneManager.LoadSceneAsync("Childhood");
            var player = Find("FamilyPortrait.Combat.PlayerCombat");
            float basis = Damage(player);
            Assert.That(Call(player, "EquipBrokenMicrophone"), Is.EqualTo(true));
            Assert.That(Call(player, "EquipItem", "broken_microphone"), Is.EqualTo(false));
            Assert.That(Call(player, "EquipItem", "not-an-item"), Is.EqualTo(false));
            Assert.That(Call(player, "EquipSilenced"), Is.EqualTo(true));
            Assert.That(Damage(player), Is.EqualTo(basis * 1.5f).Within(.0001f));
            var statsType = GameType("FamilyPortrait.Combat.StatModifiers");
            var temporary = Activator.CreateInstance(statsType);
            statsType.GetField("DamageRatio").SetValue(temporary, .20f);
            Call(player, "SetTemporaryModifiers", temporary);
            Assert.That(Damage(player), Is.EqualTo(basis * 1.8f).Within(.0001f));

            yield return SceneManager.LoadSceneAsync("Childhood");
            player = Find("FamilyPortrait.Combat.PlayerCombat");
            Assert.That(Damage(player), Is.EqualTo(basis).Within(.0001f));
            Assert.That(Call(player, "EquipSilenced"), Is.EqualTo(true));
            Assert.That(Call(player, "EquipBrokenMicrophone"), Is.EqualTo(true));
            Assert.That(Damage(player), Is.EqualTo(basis * 1.5f).Within(.0001f));
        }

        [UnityTest]
        public IEnumerator LowHealthItemTurnsOnAndOffWithoutChangingTheHealthCap()
        {
            yield return SceneManager.LoadSceneAsync("Childhood");
            var player = Find("FamilyPortrait.Combat.PlayerCombat");
            var health = (Component)Read(player, "Health");
            float max = (float)Read(health, "Max");
            float basis = Damage(player);
            Assert.That(Call(player, "EquipItem", "not_good_enough"), Is.EqualTo(true));
            Assert.That(Damage(player), Is.EqualTo(basis).Within(.0001f));
            Assert.That(Call(health, "ApplyDamage", max * .70f, Vector3.zero, player.gameObject), Is.EqualTo(true));
            Assert.That(Damage(player), Is.EqualTo(basis * 1.25f).Within(.0001f));
            Call(health, "Heal", max * .10f);
            Assert.That(Damage(player), Is.EqualTo(basis).Within(.0001f));
            Assert.That((float)Read(health, "Max"), Is.EqualTo(max));
        }

        [UnityTest]
        public IEnumerator FeedbackAndDelayBothHitAfterReflectingFromAWall()
        {
            yield return SceneManager.LoadSceneAsync("Childhood");
            var player = Find("FamilyPortrait.Combat.PlayerCombat");
            Assert.That(Call(player, "EquipItem", "feedback"), Is.EqualTo(true));
            Assert.That(Call(player, "EquipItem", "delay"), Is.EqualTo(true));
            float basis = Damage(player);
            var controller = player.GetComponent<CharacterController>();
            var centre = new Vector3(300f, 0f, 300f);
            Vector3 direction = Vector3.ProjectOnPlane(Camera.main.transform.right, Vector3.up).normalized;
            Quaternion facing = Quaternion.LookRotation(direction, Vector3.up);
            var ground = Cube("Probe floor", centre - .15f * Vector3.up, Quaternion.identity, new Vector3(14f,.3f,14f));
            var wall = Cube("Probe reflection wall", centre + 2.4f * direction + Vector3.up, facing, new Vector3(5,2,.15f));
            var enemy = Cube("Probe damage target", centre - 1.4f * direction + .7f * Vector3.up, facing, new Vector3(1.7f,1.4f,.30f));
            var health = enemy.AddComponent(GameType("FamilyPortrait.Combat.Health"));
            Call(health, "Configure", 50f, 0f);
            controller.enabled = false;
            player.transform.SetPositionAndRotation(centre, facing);
            controller.enabled = true;
            Physics.SyncTransforms();

            var primarySerial = player.GetType().GetProperty("PrimaryShotSerial", BindingFlags.Instance | BindingFlags.NonPublic);
            uint initialSerial = (uint)primarySerial.GetValue(player);
            pad = InputSystem.AddDevice<Gamepad>();
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = Vector2.right, rightTrigger = 1f });
            float end = Time.realtimeSinceStartup + 4f;
            while (((Vector3)Read(player, "LastShotOrigin")).sqrMagnitude < 10f && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.That(((Vector3)Read(player, "LastShotOrigin")).x, Is.GreaterThan(290f), "Live input must fire one primary attack.");
            InputSystem.QueueStateEvent(pad, default(GamepadState));

            float primary = 50f - basis * .82f;
            float combined = primary - basis * .82f * .48f;
            end = Time.realtimeSinceStartup + 4f;
            while ((float)Read(health, "Current") > combined + .01f && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.That((float)Read(health, "Current"), Is.EqualTo(combined).Within(.03f));
            yield return new WaitForSecondsRealtime(.55f);
            Assert.That((float)Read(health, "Current"), Is.EqualTo(combined).Within(.03f), "An echo cannot recursively repeat itself.");
            Assert.That((uint)primarySerial.GetValue(player), Is.EqualTo(unchecked(initialSerial + 1u)),
                "The stick and trigger were both released after exactly one primary attack.");
            UnityEngine.Object.Destroy(ground);
            UnityEngine.Object.Destroy(wall);
            UnityEngine.Object.Destroy(enemy);
        }

        [UnityTest]
        public IEnumerator ChorusAndSecondVoiceFireThreeWavesInEachDirection()
        {
            yield return SceneManager.LoadSceneAsync("Childhood");
            var player = Find("FamilyPortrait.Combat.PlayerCombat");
            float basis = Damage(player);
            Assert.That(Call(player, "EquipItem", "chorus"), Is.EqualTo(true));
            Assert.That(Call(player, "EquipItem", "second_voice"), Is.EqualTo(true));
            object stats = Read(player, "Stats");
            Assert.That(stats.GetType().GetField("Impulses").GetValue(stats), Is.EqualTo(3));

            Vector3 centre = new(300f,0f,300f);
            Vector3 direction = Vector3.ProjectOnPlane(Camera.main.transform.right,Vector3.up).normalized;
            Quaternion facing = Quaternion.LookRotation(direction,Vector3.up);
            var controller = player.GetComponent<CharacterController>();
            Cube("Probe floor",centre-Vector3.up*.15f,Quaternion.identity,new Vector3(24f,.3f,24f));
            controller.enabled = false;
            player.transform.SetPositionAndRotation(centre,facing);
            controller.enabled = true;
            Physics.SyncTransforms();

            pad = InputSystem.AddDevice<Gamepad>();
            yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState{rightStick=Vector2.right,rightTrigger=1f});
            float deadline=Time.realtimeSinceStartup+4f;
            while (((Vector3)Read(player,"LastShotOrigin")).sqrMagnitude<10f && Time.realtimeSinceStartup<deadline)
                yield return null;
            Assert.That(((Vector3)Read(player,"LastShotOrigin")).x,Is.GreaterThan(290f));
            InputSystem.QueueStateEvent(pad,default(GamepadState));

            Type type=GameType("FamilyPortrait.Combat.CombatProjectile");
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            int front=0, rear=0, angledFront=0, angledRear=0;
            foreach (Component projectile in UnityEngine.Object.FindObjectsByType(type,FindObjectsSortMode.None))
            {
                if ((bool)Read(projectile,"IsHostile"))
                    continue;
                float dot=Vector3.Dot((Vector3)type.GetField("forward",flags).GetValue(projectile),direction);
                float strength=(float)type.GetField("power",flags).GetValue(projectile);
                Assert.That(Mathf.Abs(dot),Is.GreaterThan(.9f));
                if(dot>0f)
                {
                    Assert.That(strength,Is.EqualTo(basis*.50f).Within(.0001f));
                    front++;
                    if(dot<.99f) angledFront++;
                }
                else
                {
                    Assert.That(strength,Is.EqualTo(basis*.35f).Within(.0001f));
                    rear++;
                    if(dot>-.99f) angledRear++;
                }
            }
            Assert.That((front,rear,angledFront,angledRear),Is.EqualTo((3,3,2,2)));
        }

        [UnityTest]
        public IEnumerator DistortionAndOverdriveChargeWithoutInterruptingNormalFire()
        {
            yield return SceneManager.LoadSceneAsync("Childhood");
            var player = Find("FamilyPortrait.Combat.PlayerCombat");
            float basis = Damage(player);
            Assert.That(Call(player,"EquipItem","distortion"), Is.EqualTo(true));
            Assert.That(Call(player,"EquipItem","overdrive"), Is.EqualTo(true));
            Assert.That(Damage(player), Is.EqualTo(basis * 1.12f).Within(.0001f));
            var stats = Read(player,"Stats");
            float radius = (float)stats.GetType().GetField("Radius").GetValue(stats);

            Vector3 centre = new(300f,0f,300f);
            Vector3 direction = Vector3.ProjectOnPlane(Camera.main.transform.right,Vector3.up).normalized;
            var controller = player.GetComponent<CharacterController>();
            Cube("Probe floor",centre-Vector3.up*.15f,Quaternion.identity,new Vector3(24f,.3f,24f));
            controller.enabled = false;
            player.transform.SetPositionAndRotation(centre,Quaternion.LookRotation(direction,Vector3.up));
            controller.enabled = true;
            Physics.SyncTransforms();

            var shots = new System.Collections.Generic.List<(bool charged,float time,float power,float size,bool distorted)>();
            Type projectileType = GameType("FamilyPortrait.Combat.CombatProjectile");
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            Action<bool> onFire = _ =>
            {
                foreach (Component projectile in UnityEngine.Object.FindObjectsByType(projectileType,FindObjectsSortMode.None))
                {
                    if ((bool)Read(projectile,"IsHostile") ||
                        (float)projectileType.GetField("phase",flags).GetValue(projectile) != 0f)
                        continue;
                    shots.Add(((bool)Read(player,"LastShotCharged"), Time.time,
                        (float)projectileType.GetField("power",flags).GetValue(projectile),
                        (float)projectileType.GetField("size",flags).GetValue(projectile),
                        (bool)projectileType.GetField("distorted",flags).GetValue(projectile)));
                }
            };
            var fired = player.GetType().GetEvent("Fired");
            fired.AddEventHandler(player,onFire);
            try
            {
                pad = InputSystem.AddDevice<Gamepad>();
                yield return null;
                InputSystem.QueueStateEvent(pad,new GamepadState{rightStick=Vector2.right,rightTrigger=1f});
                float deadline = Time.realtimeSinceStartup+5f;
                while (!shots.Exists(shot => shot.charged) && Time.realtimeSinceStartup<deadline)
                    yield return null;

                int index = shots.FindIndex(shot => shot.charged);
                Assert.That(index, Is.GreaterThanOrEqualTo(2), "The hold must include normal attacks before the first charged shot.");
                for(int i=0;i<index;i++)
                {
                    Assert.That(shots[i].power, Is.EqualTo(basis*1.12f).Within(.0001f));
                    if(i>0) Assert.That(shots[i].time-shots[i-1].time,Is.LessThan(.85f));
                }
                Assert.That(shots[index].time-shots[index-1].time,Is.LessThan(.85f));
                Assert.That(shots[index].power,Is.EqualTo(basis*1.12f*1.55f).Within(.0001f));
                Assert.That(shots[index].size,Is.EqualTo(radius*1.28f).Within(.0001f));
                Assert.That(shots[index].distorted,Is.True);
                yield return new WaitForSecondsRealtime(.18f);
                Assert.That((float)Read(player,"OverdriveCharge"),Is.GreaterThan(0f));
                InputSystem.QueueStateEvent(pad,default(GamepadState));
                yield return null;
                yield return null;
                Assert.That((float)Read(player,"OverdriveCharge"),Is.Zero);
            }
            finally
            {
                fired.RemoveEventHandler(player,onFire);
            }
        }

        [UnityTest]
        public IEnumerator FamilyItemsHealAndPreventExactlyOneDeath()
        {
            yield return SceneManager.LoadSceneAsync("Childhood");
            var run = Find("FamilyPortrait.Childhood.Stage02Run");
            var player = Find("FamilyPortrait.Combat.PlayerCombat");
            var health = (Component)Read(player,"Health");

            Assert.That(Call(player,"EquipItem","sister_gift"),Is.EqualTo(true));
            Assert.That(Call(health,"ApplyDamage",1.5f,Vector3.zero,null),Is.EqualTo(true));
            Assert.That(Read(health,"Current"),Is.EqualTo(1.5f), "Non-lethal damage must not spend the gift.");
            Assert.That(Call(player,"EquipItem","last_cookie"),Is.EqualTo(true));
            Assert.That(Read(health,"Max"),Is.EqualTo(4f));
            Assert.That(Read(health,"Current"),Is.EqualTo(2.5f));
            Assert.That(Call(player,"EquipItem","last_cookie"),Is.EqualTo(false));
            Assert.That(Read(health,"Current"),Is.EqualTo(2.5f));

            yield return WaitVulnerable(health);
            Assert.That(Call(health,"ApplyDamage",999f,Vector3.zero,null),Is.EqualTo(true));
            Assert.That(Read(health,"Current"),Is.EqualTo(1.5f));
            Assert.That(Read(run,"Dead"),Is.EqualTo(false));
            Assert.That(Read(player,"CanControl"),Is.EqualTo(true));
            Assert.That(Call(health,"ApplyDamage",999f,Vector3.zero,null),Is.EqualTo(false),
                "A save grants a brief opportunity to get clear.");
            Assert.That(Call(player,"EquipItem","sister_gift"),Is.EqualTo(false));
            yield return null;
            Assert.That(GameObject.Find("Reward ink stamp"),Is.Not.Null);

            yield return WaitVulnerable(health);
            Assert.That(Call(health,"ApplyDamage",999f,Vector3.zero,null),Is.EqualTo(true));
            Assert.That(Read(health,"Current"),Is.EqualTo(0f));
            Assert.That(Read(run,"Dead"),Is.EqualTo(true));
            Assert.That(Read(player,"CanControl"),Is.EqualTo(false));

            yield return SceneManager.LoadSceneAsync("Childhood");
            player = Find("FamilyPortrait.Combat.PlayerCombat");
            health = (Component)Read(player,"Health");
            Assert.That(Read(health,"Max"),Is.EqualTo(3f));
            Assert.That(Read(health,"Current"),Is.EqualTo(3f));
            Assert.That(Call(player,"EquipItem","sister_gift"),Is.EqualTo(true));
        }

        private static IEnumerator WaitVulnerable(Component health)
        {
            float deadline = Time.realtimeSinceStartup+4f;
            while((bool)Read(health,"Invulnerable") && Time.realtimeSinceStartup<deadline)
                yield return null;
            Assert.That(Read(health,"Invulnerable"),Is.EqualTo(false));
        }

        private static GameObject Cube(string name, Vector3 position, Quaternion rotation, Vector3 size)
        {
            var obj = new GameObject(name);
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.AddComponent<BoxCollider>().size = size;
            return obj;
        }
    }
}
