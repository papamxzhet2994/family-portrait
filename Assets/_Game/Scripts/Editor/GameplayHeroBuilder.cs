using System;
using System.IO;
using System.Linq;
using FamilyPortrait.Art;
using FamilyPortrait.Characters;
using FamilyPortrait.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FamilyPortrait.Editor
{
    internal static class GameplayHeroBuilder
    {
        private const string Root = InitialPrototypeBuilder.Root;
        public const string PrefabPath = Root + "/Prefabs/Characters/HeroGameplay.prefab";
        private const string ModelFolder = Root + "/Art/Models/Hero/Gameplay";
        private const string MaterialFolder = Root + "/Art/Materials/Hero/Gameplay";
        private const string PulsePath = Root + "/Art/VFX/Hero Voice Pulse.prefab";

        [MenuItem("Family Portrait/Setup/Build Gameplay Hero")]
        private static void BuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("Family Portrait",
                    "Пересобрать игровой префаб и печёные ассеты из Hero.prefab и подключить героя в тестовой комнате?",
                    "Собрать", "Отмена") || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Build();
        }

        public static void Build()
        {
            var prefab = BuildPrefab();
            Scene scene = EditorSceneManager.OpenScene(InitialPrototypeBuilder.PrototypeScene, OpenSceneMode.Single);
            Install(prefab, scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Unable to save the playable hero in GameplayPrototype.");

            AssetDatabase.SaveAssets();
            Debug.Log("Family Portrait: baked body and accessory, bound movement, installed playable hero.");
        }

        private static GameObject BuildPrefab()
        {
            Directory.CreateDirectory(ModelFolder);
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();
            GameObject editable = HeroAssetsBuilder.LoadOrCreate();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(editable);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = "Hero Gameplay";
            try
            {
                Transform rootBone = instance.GetComponentsInChildren<Transform>().Single(node => node.name == "Root");
                SkinnedMeshRenderer[] sources = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                SkinnedMeshRenderer headset = sources.Single(part => part.name == "Neck_Headphones");
                SkinnedMeshRenderer[] body = sources.Where(part => part != headset).ToArray();
                var atlas = new HeroTextureAtlas(sources.SelectMany(part => part.sharedMaterials), MaterialFolder);
                var gameBody = HeroMeshBake.Bake(instance.transform, rootBone, body, atlas,
                    $"{ModelFolder}/Hero Body.asset", "Hero Body");
                var gameHeadset = HeroMeshBake.Bake(instance.transform, rootBone, new[] { headset }, atlas,
                    $"{ModelFolder}/Hero Headphones.asset", "Neck_Headphones");

                foreach (SkinnedMeshRenderer source in sources)
                {
                    if (source.transform.childCount == 0)
                        UnityEngine.Object.DestroyImmediate(source.gameObject);
                    else
                        UnityEngine.Object.DestroyImmediate(source);
                }

                var hero = instance.GetComponent<HeroRig>();
                InitialPrototypeBuilder.Configure(hero, ("face", gameBody), ("headphones", gameHeadset.gameObject));
                AddGameplayControls(instance);
                return PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath) ??
                    throw new InvalidOperationException("Failed to save the gameplay hero prefab.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        public static void AddGameplayControls(GameObject instance)
        {
            var hero = instance.GetComponent<HeroRig>();
            var controller = instance.AddComponent<CharacterController>();
            controller.height = 1.78f;
            controller.center = new Vector3(0, 0.925f, 0);
            controller.radius = 0.28f;
            controller.stepOffset = 0.15f;
            controller.skinWidth = 0.035f;
            controller.minMoveDistance = 0f;
            controller.slopeLimit = 45f;

            var motor = instance.AddComponent<GameplayHeroMotor>();
            const string actions = "Assets/InputSystem_Actions.inputactions";
            var references = AssetDatabase.LoadAllAssetsAtPath(actions).OfType<InputActionReference>()
                .Where(reference => (reference.hideFlags & HideFlags.HideInHierarchy) == 0).ToArray();
            InputActionReference Action(string name) =>
                references.Single(reference => reference.action.actionMap.name == "Player" && reference.action.name == name);
            InitialPrototypeBuilder.Configure(motor, ("hero", hero), ("moveBinding", Action("Move")),
                ("sprintBinding", Action("Sprint")), ("voiceBinding", Action("Interact")), ("footsteps", CreateFootsteps(instance)));

            var voice = instance.AddComponent<HeroVoiceEffect>();
            InitialPrototypeBuilder.Configure(voice, ("hero", hero), ("pulse", CreatePulse()));
        }

        private static AudioSource CreateFootsteps(GameObject hero)
        {
            var source = hero.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/SFX/Linoleum footstep.wav");
            source.spatialBlend = 0.24f;
            source.volume = 0.46f;
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(Root + "/Audio/Mixers/Apartment.mixer");
            source.outputAudioMixerGroup = mixer.FindMatchingGroups("SFX").Single(group => group.name == "SFX");
            return source;
        }

        private static ScreamWavePreview CreatePulse()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PulsePath);
            if (existing != null)
                return existing.GetComponent<ScreamWavePreview>();

            var source = new GameObject("Hero Voice Pulse").AddComponent<ScreamWavePreview>();
            try
            {
                var renderer = source.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Art/Materials/Hero/Scream Ribbon.mat");
                if (renderer.sharedMaterial == null)
                    throw new InvalidOperationException("Build the character showcase before baking the gameplay voice pulse.");

                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                return PrefabUtility.SaveAsPrefabAsset(source.gameObject, PulsePath).GetComponent<ScreamWavePreview>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source.gameObject);
            }
        }

        public static void Install(GameObject playerPrefab, Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            var room = roots.Single(root => root.name.StartsWith("Prototype room", StringComparison.Ordinal));
            var camera = roots.Select(root => root.GetComponent<Camera>()).Single(candidate => candidate != null);
            var menu = roots.Select(root => root.GetComponent<PrototypeReturn>()).Single(candidate => candidate != null);
            var existing = roots.Select(root => root.GetComponent<GameplayHeroMotor>()).FirstOrDefault(candidate => candidate != null);
            if (existing != null)
                return;

            Transform temporary = room.transform.Find("Scale reference · hero");
            if (temporary != null)
                UnityEngine.Object.DestroyImmediate(temporary.gameObject);

            foreach (string part in new[] { "Concrete slab", "Far wall", "Side wall", "Low crate" })
            {
                var item = room.transform.Find(part);
                if (item != null && item.GetComponent<BoxCollider>() == null)
                    item.gameObject.AddComponent<BoxCollider>();
            }

            Boundary(room.transform, "Left collision", new Vector3(-3.59f, 1.25f, 0), new Vector3(0.20f, 2.5f, 6.7f));
            Boundary(room.transform, "Near collision", new Vector3(0, 1.25f, -3.29f), new Vector3(7.3f, 2.5f, 0.20f));

            Transform lowFill = room.transform.Find("Low fill");
            if (lowFill != null && lowFill.TryGetComponent(out Light light))
                light.intensity = 1.7f;

            Vector3 eye = new Vector3(-3.9f, 8.67f, -2.94f);
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(new Vector3(0, 0.38f, 0) - eye));
            camera.orthographic = true;
            camera.orthographicSize = 4.65f;

            var broadFill = ApartmentSet.Group(room.transform, "Gameplay silhouette fill").gameObject.AddComponent<Light>();
            broadFill.type = LightType.Directional;
            broadFill.color = PrototypeArt.Hex("#BFC5B0");
            broadFill.intensity = 0.31f;
            broadFill.shadows = LightShadows.None;
            broadFill.transform.rotation = Quaternion.LookRotation(new Vector3(0.55f, -0.52f, 0.64f));

            var actor = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            var look = Vector3.ProjectOnPlane(camera.transform.position, Vector3.up);
            actor.transform.SetPositionAndRotation(Vector3.zero, Quaternion.LookRotation(look));
            var motor = actor.GetComponent<GameplayHeroMotor>();
            InitialPrototypeBuilder.Configure(motor, ("view", camera.transform));
            InitialPrototypeBuilder.Configure(menu, ("playerControl", motor));
            AddHelp((RectTransform)menu.transform);
        }

        private static void Boundary(Transform room, string name, Vector3 center, Vector3 size)
        {
            Transform limit = room.Find(name);
            if (limit == null)
                limit = ApartmentSet.Group(room, name, center);

            if (!limit.TryGetComponent(out BoxCollider collider))
                collider = limit.gameObject.AddComponent<BoxCollider>();

            collider.size = size;
        }

        private static void AddHelp(RectTransform canvas)
        {
            if (canvas.Find("Hero controls") != null)
                return;

            RectTransform row = PrototypeUI.Region(canvas, "Hero controls", new Vector2(0, 0),
                new Vector2(46f, 126f), new Vector2(770f, 53f));
            var label = row.gameObject.AddComponent<Text>();
            label.text = "WASD / стик — движение   •   Shift / L3 — бег\nE / Y (△) — крик";
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 20;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = PrototypeArt.Hex("#CEC3A9");
            label.raycastTarget = false;
            row.SetSiblingIndex(canvas.childCount - 2);
        }
    }
}
