using System;
using System.IO;
using System.Linq;
using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static class BigMouthPrefabBuilder
    {
        private const string ModelPath = "Assets/_Game/Art/Boss/BigMouth.fbx";
        private const string ControllerPath = "Assets/_Game/Art/Boss/BigMouth.controller";
        internal const string PrefabPath = "Assets/_Game/Prefabs/Characters/BigMouth.prefab";

        private static readonly string[] States =
        {
            "Idle", "Intro", "Move", "TelegraphBite", "TelegraphScream", "TelegraphSpit", "TelegraphLaugh",
            "TelegraphSlam", "Bite", "Scream", "ProjectileAttack", "Laugh", "Slam", "Recovery",
            "PhaseTransition", "Hurt", "Death", "TelegraphMilkTeeth", "MilkTeeth", "TelegraphKnell", "Knell"
        };

        [MenuItem("Family Portrait/CHILDHOOD I/Собрать префаб BIG MOUTH")]
        public static void Build()
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null)
                throw new FileNotFoundException($"Boss model missing: {ModelPath}");
            var clips = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().ToArray();
            var motions = States.Select(state => FindClip(clips, state)).ToArray();
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) ??
                AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            for (int i = 0; i < States.Length; i++)
            {
                string stateName = States[i];
                AnimatorState state = machine.states.FirstOrDefault(prior => prior.state.name == stateName).state;
                state ??= machine.AddState(stateName, new Vector3(245f + i % 3 * 175f, 35f + i / 3 * 58f));
                state.motion = motions[i];
                if (i == 0)
                    machine.defaultState = state;
            }

            var root = new GameObject("BIG MOUTH", typeof(CharacterController), typeof(Health));
            try
            {
                GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                var animator = visual.GetComponent<Animator>() ?? visual.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var body = root.GetComponent<CharacterController>();
                body.radius = 1.12f;
                body.height = 2.85f;
                body.center = new Vector3(0f, body.height * .5f, 0f);
                body.skinWidth = .075f;
                body.stepOffset = .10f;
                body.minMoveDistance = 0f;
                var head = root.AddComponent<CapsuleCollider>();
                head.isTrigger = true;
                head.direction = 0;
                head.center = new Vector3(0f, 1.72f, .20f);
                head.radius = .94f;
                head.height = 3.44f;
                var boss = root.AddComponent<BigMouth>();
                Transform[] pieces = visual.GetComponentsInChildren<Transform>(true);
                Transform mouth = pieces.FirstOrDefault(part => part.name == "MouthSocket");
                Transform jaw = pieces.FirstOrDefault(part => part.name == "Jaw");
                GameObject wounds = pieces.FirstOrDefault(part => part.name == "PhaseWounds")?.gameObject;
                if (mouth == null || jaw == null || wounds == null)
                    throw new InvalidDataException("BigMouth.fbx must contain MouthSocket, Jaw and PhaseWounds.");
                wounds.SetActive(false);
                InitialPrototypeBuilder.Configure(boss,
                    ("enamel", AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Boss/BigMouth_Enamel.mat")),
                    ("bloodEye", AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Boss/BigMouth_BloodEye.asset")),
                    ("grin", AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Boss/BigMouth_Grin.asset")),
                    ("rupture", AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Boss/BigMouth_Rupture.asset")),
                    ("projectileFinish", AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Boss/BigMouth_Projectiles.mat")),
                    ("animator", animator), ("mouth", mouth), ("jaw", jaw), ("phaseWounds", wounds),
                    ("breath", LoadSound("Breath")), ("grind", LoadSound("Grind")), ("laugh", LoadSound("Laugh")),
                    ("inhale", LoadSound("Inhale")), ("shoutSound", LoadSound("Shout")), ("biteSound", LoadSound("Bite")),
                    ("spitSound", LoadSound("Spit")), ("slam", LoadSound("Slam")), ("hurt", LoadSound("Hurt")),
                    ("phaseSound", LoadSound("Phase")), ("death", LoadSound("Death")),
                    ("milkSnap", LoadSound("MilkTeeth")), ("knellSound", LoadSound("Knell")),
                    ("hurtLow", LoadSound("HurtLow")), ("hurtHigh", LoadSound("HurtHigh")),
                    ("burstSound", LoadSound("Burst")),
                    ("remains", AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Boss/BigMouth_Remains.mat")));
                EditorUtility.SetDirty(controller);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool saved);
                if (!saved)
                    throw new IOException($"Could not save boss prefab: {PrefabPath}");
                AssetDatabase.SaveAssets();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static AnimationClip FindClip(AnimationClip[] clips, string name)
        {
            var clip = clips.FirstOrDefault(motion => motion.name == name);
            return clip != null ? clip : throw new InvalidDataException($"Missing clip {name}: " +
                string.Join(", ", clips.Select(motion => motion.name)));
        }

        private static AudioClip LoadSound(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Game/Audio/Boss/BigMouth{name}.wav");
            if (clip == null)
                Debug.LogWarning($"Temporary Big Mouth cue missing: {name}");
            return clip;
        }
    }
}
