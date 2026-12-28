using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FamilyPortrait.Environment;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static class ChildhoodAssets
    {
        private const string Root = InitialPrototypeBuilder.Root;
        public const string Art = Root + "/Art/Environment/Childhood";
        public const string Modules = Root + "/Prefabs/Environment/Modules";
        public const string Props = Root + "/Prefabs/Environment/Props";
        public const string Rooms = Root + "/Prefabs/Rooms";
        public const string VolumePath = Root + "/Settings/Childhood Look.asset";
        public const string Mixer = Root + "/Audio/Mixers/Apartment.mixer";
        private const string Materials = Art + "/Materials";
        private const string Models = Art + "/Models";
        private const string Textures = Art + "/Textures";
        public const string Solid = "EnvironmentSolid";
        public const string Decoration = "EnvironmentDecoration";
        public const string Breakable = "EnvironmentBreakable";
        public const string Interactive = "EnvironmentInteractive";

        private static readonly string[] Surfaces = { "Household", "Floorboards", "Wallpaper", "Television" };

        private static readonly (string name, float width, float height, float depth, string layer)[] Furniture =
        {
            ("Bed", 1.77f, 0.62f, 2.98f, Solid),
            ("Wardrobe", 1.93f, 2.72f, 1.03f, Solid),
            ("Desk", 1.98f, 1.07f, 1.10f, Solid),
            ("Chair", .66f, .69f, .66f, Solid),
            ("Nightstand", .86f, .97f, .85f, Interactive),
            ("TVStand", 1.65f, .68f, 1.00f, Solid),
            ("StorageTrunk", 1.17f, .61f, .77f, Solid),
            ("CardboardBoxes", 1.19f, .61f, .96f, Breakable)
        };

        private static readonly string[] Details =
        {
            "Lamp", "Television", "TelevisionScreen", "ToyRabbit", "ToyTruck", "Books", "PictureFamily",
            "PictureHall", "DrawingHouse", "DrawingPeople", "Poster", "WallClock", "Window", "Curtain",
            "Radiator", "Outlet", "LooseWire", "WireDrop", "DeskItems", "Rug", "PlasterPeel"
        };

        public static void Build()
        {
            foreach (string folder in new[] { Materials, Modules, Props, Rooms })
                Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            SetupLayers();
            Dictionary<string, Material> palette = Surfaces.ToDictionary(surface => "Childhood " + surface, LoadMaterial);
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Models }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                string[] slots = model.GetComponentsInChildren<MeshRenderer>()
                    .SelectMany(renderer => renderer.sharedMaterials).Select(material => material.name).Distinct().ToArray();
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                var linked = importer.GetExternalObjectMap();
                bool changed = false;
                foreach (string slot in slots)
                {
                    if (!palette.TryGetValue(slot, out Material replacement))
                        continue;
                    var source = new AssetImporter.SourceAssetIdentifier(typeof(Material), slot);
                    if (linked.TryGetValue(source, out Object mapped) && mapped == replacement)
                        continue;
                    importer.AddRemap(source, replacement);
                    changed = true;
                }
                if (changed) importer.SaveAndReimport();
            }

            BuildModules();
            BuildProps();
            CreateVolume();
            AssetDatabase.SaveAssets();
        }

        private static void BuildModules()
        {
            NewPrefab(Modules, "FloorTile", Solid, m =>
            {
                Visual("FloorTile", m);
                Box(m, new Vector3(0, -.09f, 0), new Vector3(2f, .18f, 2f));
            });
            NewPrefab(Modules, "FloorLanding", Solid, m =>
            {
                Visual("FloorLanding", m);
                Box(m, new Vector3(0, -.09f, .46f), new Vector3(1.84f, .18f, 1.18f));
            });
            NewPrefab(Modules, "Baseboard", Decoration, m => Visual("Baseboard", m));
            foreach (bool cut in new[] { false, true })
            {
                string suffix = cut ? "Cut" : "";
                float height = cut ? .431f : 3f;
                NewPrefab(Modules, $"WallStraight{suffix}", Solid, m =>
                {
                    Visual("WallPlinth", m);
                    if (!cut) Visual("WallStraight", m);
                    Module("Baseboard", m);
                    Box(m, new Vector3(0, height * .5f, 0), new Vector3(2f, height, .22f));
                });
                NewPrefab(Modules, $"WallCorner{suffix}", Solid, m =>
                {
                    Visual(cut ? "CornerPlinth" : "WallCorner", m);
                    Box(m, new Vector3(0, height * .5f, 0), new Vector3(.24f, height, .24f));
                });
                NewPrefab(Modules, $"DoorFrame{suffix}", Solid, m =>
                {
                    Visual($"DoorFrame{suffix}", m);
                    foreach (float x in new[] { -.842f, .842f })
                        Box(m, new Vector3(x, height * .5f, 0), new Vector3(.108f, height, .32f));
                    if (!cut)
                        Box(m, new Vector3(0, 2.55f, 0), new Vector3(1.78f, .114f, .34f));
                });
                NewPrefab(Modules, $"WallWithDoor{suffix}", Solid, m =>
                {
                    Visual("DoorPlinth", m);
                    if (!cut) Visual("WallWithDoor", m);
                    foreach (float x in new[] { -.913f, .913f })
                        Box(m, new Vector3(x, height * .5f, 0), new Vector3(.174f, height, .22f));
                    if (!cut)
                        Box(m, new Vector3(0, 2.783f, 0), new Vector3(1.652f, .435f, .22f));
                });
                NewPrefab(Modules, $"DoorRecess{suffix}", Solid, m =>
                {
                    float recessHeight = cut ? .431f : 2.56f;
                    var center = new Vector3(0, recessHeight * .5f, .149f);
                    var size = new Vector3(1.69f, recessHeight, .17f);
                    Transform backing = ApartmentSet.Shape(m, "Opaque passage end", PrimitiveType.Cube,
                        RecessMaterial(), center, size);
                    backing.gameObject.layer = m.gameObject.layer;
                    backing.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                    Box(m, center, size);
                });
                NewPrefab(Modules, $"Door{suffix}", Interactive, m =>
                {
                    Module($"DoorFrame{suffix}", m);
                    Transform hinge = Node(m, "Hinge", new Vector3(-.788f, 0f, -.004f), Interactive);
                    Visual($"Door{suffix}", hinge, movable: true);
                    Vector3 size = new(1.578f, cut ? .452f : 2.506f, .089f);
                    BoxCollider leaf = Box(hinge, new Vector3(.793f, cut ? .241f : 1.268f, 0), size);
                    Transform bolt = Visual("DoorLock", hinge, movable: true);
                    bolt.localPosition = new Vector3(1.38f, cut ? .38f : 1.06f, -.096f);
                    bolt.localScale = Vector3.one * (cut ? .67f : 1f);
                    bolt.gameObject.SetActive(false);
                    var audio = Sound(m, "Hinge", Vector3.up, "SFX/Dry door hinge.wav", "SFX", .23f, false, false, 1f);
                    var door = m.gameObject.AddComponent<RoomDoor>();
                    InitialPrototypeBuilder.Configure(door, ("leaf", leaf), ("lockIndicator", bolt.gameObject), ("hingeSound", audio));
                });
            }
            NewPrefab(Modules, "LandingGuard", Solid, m =>
            {
                Visual("LandingGuard", m);
                foreach (float x in new[] { -.85f, .85f })
                    Box(m, new Vector3(x, .22f, .47f), new Vector3(.15f, .44f, 1.06f));
                Box(m, new Vector3(0, .203f, .99f), new Vector3(1.79f, .406f, .08f));
            });
            NewPrefab(Modules, "DoorSill", Solid, m =>
            {
                Visual("DoorSill", m);
                Box(m, new Vector3(0, .013f, 0), new Vector3(1.63f, .026f, .43f));
            });
            NewPrefab(Modules, "CeilingDecoration", Decoration, m => Visual("CeilingDecoration", m));
            NewPrefab(Modules, "RoomLight", Decoration, m =>
            {
                Light light = m.gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = PrototypeArt.Hex("#B6C7BB");
                light.intensity = 1.9f;
                light.range = 8.5f;
            });
        }

        private static void BuildProps()
        {
            foreach (var (name, width, height, depth, layer) in Furniture)
            {
                NewPrefab(Props, name, layer, m =>
                {
                    Visual(name, m);
                    if (name == "Desk")
                    {
                        Box(m, new Vector3(0, .986f, 0), new Vector3(width, .165f, depth));
                        Box(m, new Vector3(.54f, .581f, -.04f), new Vector3(.69f, .80f, .87f));
                        foreach (Vector3 center in new[] { new Vector3(-.878f, .45f, -.41f), new Vector3(-.878f, .45f, .41f) })
                            Box(m, center, new Vector3(.11f, .90f, .11f));
                    }
                    else
                    {
                        Vector3 center = new(0, height * .5f, 0);
                        if (name == "CardboardBoxes") center.z = -.04f;
                        if (name == "Wardrobe") center.z = -.063f;
                        if (name == "Nightstand") center.z = -.08f;
                        Box(m, center, new Vector3(width, height, depth));
                    }
                });
            }
            foreach (string detail in Details)
                NewPrefab(Props, detail, Decoration, m => Visual(detail, m, detail is "Curtain" or "TelevisionScreen"));
            NewPrefab(Props, "Obstacle", Solid, m => Prop("StorageTrunk", m, Vector3.zero));
            NewPrefab(Props, "DecorativeProp", Decoration, m => Prop("ToyTruck", m, Vector3.zero));
        }

        public static Transform Node(Transform parent, string name, Vector3 position = default, string layer = "")
        {
            var item = new GameObject(name);
            if (parent) item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.layer = layer.Length > 0 ? LayerMask.NameToLayer(layer) : parent != null ? parent.gameObject.layer : 0;
            return item.transform;
        }

        public static BoxCollider Box(Transform target, Vector3 center, Vector3 size)
        {
            var collider = target.gameObject.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
            return collider;
        }

        public static Transform Module(string name, Transform parent, Vector3 position = default, float yaw = 0f) =>
            Mount($"{Modules}/{name}.prefab", parent, position, yaw);

        public static Transform Prop(string name, Transform parent, Vector3 position, float yaw = 0f) =>
            Mount($"{Props}/{name}.prefab", parent, position, yaw);

        private static Transform Mount(string path, Transform parent, Vector3 position, float yaw)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                throw new FileNotFoundException("Missing Childhood prefab.", path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            return instance.transform;
        }

        private static void NewPrefab(string folder, string name, string layer, Action<Transform> author)
        {
            string path = $"{folder}/{name}.prefab";
            if (File.Exists(path))
                return;
            Transform root = Node(null, name, layer: layer);
            try
            {
                author(root);
                if (PrefabUtility.SaveAsPrefabAsset(root.gameObject, path) == null)
                    throw new IOException($"Could not save {path}");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        private static Transform Visual(string name, Transform parent, bool movable = false)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{name}.fbx");
            if (model == null)
                throw new FileNotFoundException("Export the Childhood Blender kit first.", $"{Models}/{name}.fbx");
            var child = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            child.name = name + " Mesh";
            foreach (Transform item in child.GetComponentsInChildren<Transform>())
                item.gameObject.layer = parent.gameObject.layer;
            if (!movable)
            {
                foreach (MeshRenderer renderer in child.GetComponentsInChildren<MeshRenderer>())
                    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.BatchingStatic);
            }
            return child.transform;
        }

        public static AudioSource Sound(Transform parent, string name, Vector3 position, string file, string bus,
            float level, bool loop, bool auto, float spatial)
        {
            var source = Node(parent, name, position).gameObject.AddComponent<AudioSource>();
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/{file}");
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(Mixer);
            source.outputAudioMixerGroup = mixer.FindMatchingGroups(bus).Single(group => group.name == bus);
            source.loop = loop;
            source.playOnAwake = auto;
            source.spatialBlend = spatial;
            source.dopplerLevel = 0;
            source.volume = level;
            source.minDistance = 1.3f;
            source.maxDistance = 17f;
            return source;
        }

        private static Material LoadMaterial(string surface)
        {
            string path = $"{Materials}/{surface}.mat";
            var asset = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (asset != null) return asset;

            bool screen = surface == "Television";
            bool clothAndPaper = surface == "Household";
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = "Childhood " + surface;
            var texture = Texture(surface, screen ? 256 : clothAndPaper ? 1024 : 512, false, !clothAndPaper);
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Smoothness", screen ? .25f : .07f);
            if (screen)
            {
                material.SetTexture("_EmissionMap", texture);
                material.SetColor("_EmissionColor", new Color(.84f, 1.25f, 1.17f));
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        public static Material DustMaterial()
        {
            string path = $"{Materials}/Dust.mat";
            var ready = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (ready != null) return ready;
            var material = new Material(Shader.Find("FamilyPortrait/Childhood Dust"));
            material.SetTexture("_BaseMap", Texture("Dust", 32, true, false));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Material RecessMaterial()
        {
            string path = $"{Materials}/Door Recess.mat";
            var ready = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (ready != null) return ready;
            var material = new Material(Shader.Find("FamilyPortrait/Threshold Depth") ?? Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", PrototypeArt.Hex("#131815"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Texture2D Texture(string name, int maximum, bool alpha, bool repeat)
        {
            string path = $"{Textures}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new FileNotFoundException("Missing Childhood texture.", path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = alpha;
            importer.filterMode = FilterMode.Trilinear;
            importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.mipmapEnabled = !alpha;
            importer.anisoLevel = repeat ? 4 : 1;
            importer.maxTextureSize = maximum;
            TextureImporterPlatformSettings windows = importer.GetPlatformTextureSettings("Standalone");
            windows.overridden = true;
            windows.format = alpha ? TextureImporterFormat.RGBA32 : TextureImporterFormat.BC7;
            windows.maxTextureSize = maximum;
            importer.SetPlatformTextureSettings(windows);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void CreateVolume()
        {
            if (File.Exists(VolumePath))
                return;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumePath);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.value = .22f;
            color.contrast.value = 6f;
            color.saturation.value = -8f;
            color.colorFilter.value = Color.white;
            var mapping = profile.Add<Tonemapping>(true);
            mapping.mode.value = TonemappingMode.Neutral;
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = .20f;
            vignette.smoothness.value = .48f;
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 1.15f;
            bloom.intensity.value = .15f;
            bloom.scatter.value = .42f;
            bloom.maxIterations.value = 4;
            foreach (VolumeComponent component in profile.components)
                AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
        }

        private static void SetupLayers()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = settings.FindProperty("layers");
            foreach (string name in new[] { Solid, Decoration, Breakable, Interactive })
            {
                int firstFree = -1;
                bool exists = false;
                for (int i = 8; i < layers.arraySize; i++)
                {
                    string current = layers.GetArrayElementAtIndex(i).stringValue;
                    if (current == name) { exists = true; break; }
                    if (firstFree < 0 && current.Length == 0) firstFree = i;
                }
                if (exists) continue;
                if (firstFree < 0) throw new InvalidOperationException($"A free physics layer is required for {name}.");
                layers.GetArrayElementAtIndex(firstFree).stringValue = name;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    [CustomEditor(typeof(RoomOpening))]
    internal sealed class RoomOpeningInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var module = (RoomOpening)target;
            Object doorway = serializedObject.FindProperty("doorway").objectReferenceValue;
            Object wall = serializedObject.FindProperty("wall").objectReferenceValue;
            using (new EditorGUI.DisabledScope(Application.isPlaying || doorway == null || wall == null))
            {
                if (!GUILayout.Button(module.HasDoor ? "Заменить дверной проём стеной" : "Восстановить дверной проём"))
                    return;
                Undo.RecordObjects(new[] { doorway, wall }, "Change Childhood wall opening");
                module.SetDoorEnabled(!module.HasDoor);
                PrefabUtility.RecordPrefabInstancePropertyModifications(doorway);
                PrefabUtility.RecordPrefabInstancePropertyModifications(wall);
            }
        }
    }
}
