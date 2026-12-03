using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FamilyPortrait.Characters;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal static class HeroAssetsBuilder
    {
        private const string Root = InitialPrototypeBuilder.Root;
        public const string ModelPath = Root + "/Art/Models/Hero/Hero.fbx";
        public const string PrefabPath = Root + "/Prefabs/Characters/Hero.prefab";
        public const string AnimatorPath = Root + "/Art/Animations/Hero";
        private const string MaterialPath = Root + "/Art/Materials/Hero";
        private const string TexturePath = Root + "/Art/Textures/Hero";
        private static readonly string[] MotionNames = { "Idle", "Walk", "Run", "Scream", "Hurt", "Death" };

        private static readonly (string name, string color, float roughness)[] Palette =
        {
            ("Skin", "#B9927C", .88f), ("Hands", "#B9927C", .91f), ("Lips", "#875A54", .87f),
            ("Mouth", "#3B2528", .91f), ("Lid", "#57403E", .90f), ("Sclera", "#B7AA92", .71f),
            ("Iris", "#596358", .67f), ("Pupil", "#242124", .70f), ("Brow", "#322929", .98f),
            ("Teeth", "#BBAA8F", .83f), ("Jersey", "#7B7D6E", .97f), ("Seams", "#626357", .98f),
            ("Denim", "#42484B", .98f), ("Cuff", "#515452", .97f), ("Canvas", "#554A43", .95f),
            ("Sole", "#ABA18B", .96f), ("Hair", "#352E2E", .91f), ("Fringe", "#3D3331", .91f),
            ("Headphones", "#343334", .91f), ("Tape", "#A45A49", .95f)
        };

        public static GameObject LoadOrCreate() => LoadOrCreate(ModelPath, PrefabPath, AnimatorPath, ApplyHeroMaterials);

        public static GameObject LoadOrCreate(string modelPath, string prefabPath, string animatorPath,
            Action<ModelImporter> remapMaterials)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab)
                return prefab;

            Directory.CreateDirectory(animatorPath);
            AssetDatabase.Refresh();
            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (importer == null)
                throw new FileNotFoundException("Export the character FBX from Blender before creating the prefab.", modelPath);

            ConfigureImport(importer, remapMaterials);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var controller = LoadOrCreateController(model, modelPath, animatorPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = Path.GetFileNameWithoutExtension(prefabPath);
            try
            {
                var animator = instance.GetComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var face = instance.GetComponentsInChildren<SkinnedMeshRenderer>().Single(renderer => renderer.sharedMesh.blendShapeCount > 0);
                var accessory = instance.GetComponentsInChildren<SkinnedMeshRenderer>().Single(renderer => renderer.name == "Neck_Headphones");
                var hero = instance.AddComponent<HeroRig>();

                InitialPrototypeBuilder.Configure(hero, ("animator", animator), ("face", face),
                    ("headphones", accessory.gameObject));
                var properties = new SerializedObject(hero);
                SerializedProperty sockets = properties.FindProperty("sockets");
                var types = (HeroSocket[])Enum.GetValues(typeof(HeroSocket));
                sockets.arraySize = types.Length;
                Transform[] bones = instance.GetComponentsInChildren<Transform>();
                for (int i = 0; i < types.Length; i++)
                {
                    HeroSocket type = types[i];
                    Transform bone = bones.Single(node => node.name == $"Socket_{type}");
                    var mount = new GameObject($"{type} Mount").transform;
                    mount.SetParent(bone, false);
                    mount.SetPositionAndRotation(bone.position, Quaternion.LookRotation(bone.up, Vector3.up));
                    Vector3 scale = bone.lossyScale;
                    mount.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
                    SerializedProperty entry = sockets.GetArrayElementAtIndex(i);
                    entry.FindPropertyRelative("type").enumValueIndex = i;
                    entry.FindPropertyRelative("anchor").objectReferenceValue = mount;
                }

                properties.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(instance, prefabPath) ??
                    throw new InvalidOperationException("Failed to save the hero prefab.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static void ConfigureImport(ModelImporter importer, Action<ModelImporter> remapMaterials)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.preserveHierarchy = true;
            importer.importBlendShapes = true;
            importer.optimizeGameObjects = false;
            importer.importCameras = false;
            importer.importLights = false;
            if (importer.materialImportMode == ModelImporterMaterialImportMode.None)
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;

            remapMaterials(importer);

            var takes = importer.defaultClipAnimations;
            if (takes.Length == 0)
                throw new InvalidDataException("Hero.fbx contains no animation takes.");

            foreach (ModelImporterClipAnimation take in takes)
            {
                string motion = take.name.Split('|').Last();
                take.name = motion;
                take.loopTime = motion is "Idle" or "Walk" or "Run";
                take.loopPose = take.loopTime;
            }

            importer.clipAnimations = takes;
            importer.SaveAndReimport();
        }

        private static void ApplyHeroMaterials(ModelImporter importer)
        {
            Directory.CreateDirectory(MaterialPath);
            AssetDatabase.Refresh();
            foreach ((string name, string color, float roughness) in Palette)
            {
                string path = $"{MaterialPath}/{name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Lit");
                    material = new Material(shader);
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturePath}/Hero_{name}.png");
                    material.SetColor("_BaseColor", texture ? Color.white : PrototypeArt.Hex(color));
                    material.SetTexture("_BaseMap", texture);
                    material.SetFloat("_Smoothness", 1f - roughness);
                    material.SetFloat("_Metallic", 0f);
                    if (name is "Lid" or "Sclera" or "Iris" or "Pupil" or "Brow")
                        material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
                    AssetDatabase.CreateAsset(material, path);
                }

                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), material);
            }
        }

        private static AnimatorController LoadOrCreateController(GameObject model, string modelPath, string animatorPath)
        {
            string path = $"{animatorPath}/Hero.controller";
            var ready = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (ready != null)
                return ready;

            var sourceClips = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                .ToDictionary(clip => clip.name);
            var clips = new Dictionary<string, AnimationClip>();
            foreach (string name in MotionNames)
            {
                string target = $"{animatorPath}/{name}.anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(target);
                if (clip == null)
                {
                    clip = UnityEngine.Object.Instantiate(sourceClips[name]);
                    clip.name = name;
                    AssetDatabase.CreateAsset(clip, target);
                }

                clips.Add(name, clip);
            }

            AvatarMask mask = LoadOrCreateMask(model, animatorPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            AnimatorStateMachine baseLayer = controller.layers[0].stateMachine;
            var tree = new BlendTree { name = "In-place locomotion", blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(clips["Idle"], 0f);
            tree.AddChild(clips["Walk"], 0.5f);
            tree.AddChild(clips["Run"], 1f);
            var locomotion = baseLayer.AddState("Locomotion", new Vector3(306f, 60f));
            locomotion.motion = tree;
            baseLayer.defaultState = locomotion;

            var hurt = baseLayer.AddState("Hurt", new Vector3(310f, 160f));
            hurt.motion = clips["Hurt"];
            var recover = hurt.AddTransition(locomotion);
            recover.hasExitTime = true;
            recover.exitTime = 0.88f;
            recover.hasFixedDuration = true;
            recover.duration = 0.08f;
            var death = baseLayer.AddState("Death", new Vector3(310f, 235f));
            death.motion = clips["Death"];

            controller.AddLayer("Upper Body");
            AnimatorControllerLayer[] layers = controller.layers;
            AnimatorControllerLayer upper = layers[1];
            upper.avatarMask = mask;
            upper.blendingMode = AnimatorLayerBlendingMode.Override;
            upper.defaultWeight = 0f;
            var empty = upper.stateMachine.AddState("Rest", new Vector3(280f, 55f));
            upper.stateMachine.defaultState = empty;
            var scream = upper.stateMachine.AddState("Scream", new Vector3(280f, 140f));
            scream.motion = clips["Scream"];
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static AvatarMask LoadOrCreateMask(GameObject model, string animatorPath)
        {
            string path = $"{animatorPath}/UpperBody.mask";
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            if (mask != null)
                return mask;

            mask = new AvatarMask();
            Transform[] hierarchy = model.GetComponentsInChildren<Transform>(true);
            Transform spine = hierarchy.Single(item => item.name == "Spine");
            mask.transformCount = hierarchy.Length;
            for (int i = 0; i < hierarchy.Length; i++)
            {
                Transform part = hierarchy[i];
                mask.SetTransformPath(i, AnimationUtility.CalculateTransformPath(part, model.transform));
                mask.SetTransformActive(i, part.IsChildOf(spine));
            }

            AssetDatabase.CreateAsset(mask, path);
            return mask;
        }
    }
}
