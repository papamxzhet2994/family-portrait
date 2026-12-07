using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using FamilyPortrait.Childhood;
using FamilyPortrait.Environment;
using FamilyPortrait.Floors;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Slot = FamilyPortrait.Environment.RoomDressing.SlotKind;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodInteriorBuilder
    {
        private const string Art = "Assets/_Game/Art/Environment/Stage04";
        private const string ExistingMaterials = "Assets/_Game/Art/Environment/Childhood/Materials/";
        private const string Gallery = "Assets/_Game/Scenes/Development/EnvironmentAssetShowcase.unity";

        private enum Use {
            Decorative, WallDecoration, Furniture, Obstacle, Destructible, Interactive, Narrative, Atmospheric
        }

        private readonly struct Model
        {
            public readonly string Category, Name;
            public readonly Use Purpose;
            public readonly GameObject Source;
            public readonly Vector3 Size;

            public Model(string category, string name, Use purpose, GameObject source, Vector3 size)
            {
                Category = category;
                Name = name;
                Purpose = purpose;
                Source = source;
                Size = size;
            }
        }

        [MenuItem("Family Portrait/Stage 04/Build Interior and Gallery")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var models = LoadLibrary();
            var config = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ChildhoodFloorCatalog.ConfigPath);
            foreach (RoomTemplate template in config.Templates)
            {
                if (template.RoomKinds == RoomKind.Start || (template.RoomKinds == RoomKind.Boss &&
                    template.Environment.GetComponentInChildren<BigMouthEncounter>(true) != null))
                    continue;
                BuildRoom(template, models);
            }

            BuildGallery(models, config);
            AssetDatabase.SaveAssets();
            Validate();
            Debug.Log($"CHILDHOOD I: {models.Count} FBX models and {config.Templates.Count - 1} furnished templates.");
        }

        [MenuItem("Family Portrait/Stage 04/Open Gallery")]
        private static void OpenGallery()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(Gallery);
        }

        private static Dictionary<string, Model> LoadLibrary()
        {
            var models = new Dictionary<string, Model>(StringComparer.Ordinal);
            IEnumerable<string> inventory = File.ReadLines(Art + "/Catalog.csv").Skip(1)
                .Concat(File.ReadLines(Art + "/CatalogKenney.csv").Skip(1))
                .Concat(File.ReadLines(Art + "/CatalogRoomStories.csv").Skip(1));
            foreach (string row in inventory)
            {
                string[] fields = row.Split(',');
                string path = $"{Art}/{fields[0]}/{fields[1]}.fbx";
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (source == null)
                    throw new InvalidOperationException($"Missing model at {path}.");
                var size = new Vector3(float.Parse(fields[3], CultureInfo.InvariantCulture),
                    float.Parse(fields[4], CultureInfo.InvariantCulture),
                    float.Parse(fields[5], CultureInfo.InvariantCulture));
                models.Add(fields[1], new Model(fields[0], fields[1], Enum.Parse<Use>(fields[2]), source, size));
            }
            LoadClutterLibrary(models);
            return models;
        }

        private static void BuildRoom(RoomTemplate template, Dictionary<string, Model> models)
        {
            string path = AssetDatabase.GetAssetPath(template.Environment);
            var prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var oldDressing = prefab.transform.Find("Furnishings");
                if (oldDressing != null)
                    Object.DestroyImmediate(oldDressing.gameObject);
                var authored = prefab.transform.Find("Stage 04 Interior");
                if (authored != null)
                    Object.DestroyImmediate(authored.gameObject);

                Transform place = Node(prefab.transform, "Stage 04 Interior");
                var decorator = new Composition(place, models, template);
                string decorId = template.Identifier == CurseRoomId ? "lost-corner" : template.Identifier;
                Finish finish = Dress(decorId, decorator);
                LayerInterior(decorId, decorator);
                DressRoomStories(decorId, decorator);
                DressClutter(decorId, decorator);
                decorator.SaveSlots(finish.Fill);
                AuthorChildhoodProps(template.Identifier, place);
                if (template.Identifier == ChallengeId)
                    AuthorChallengeBell(place);
                else if (template.Identifier == CurseRoomId)
                    AuthorCurseMirror(place);
                ApplyFinish(prefab.transform, finish);
                PrefabUtility.SaveAsPrefabAsset(prefab, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        private readonly struct Finish
        {
            public readonly string Floor, Wall;
            public readonly float Fill;

            public Finish(string floor, string wall, float fill)
            {
                Floor = floor;
                Wall = wall;
                Fill = fill;
            }
        }

        private static void ApplyFinish(Transform shell, Finish finish)
        {
            Material originalFloor = AssetDatabase.LoadAssetAtPath<Material>(ExistingMaterials + "Floorboards.mat");
            Material originalWall = AssetDatabase.LoadAssetAtPath<Material>(ExistingMaterials + "Wallpaper.mat");
            Material floor = Surface(originalFloor, finish.Floor, $"{Art}/Textures/{finish.Floor}.png", Color.white);
            if (!ColorUtility.TryParseHtmlString("#" + finish.Wall, out Color color))
                throw new InvalidOperationException($"Invalid wallpaper color {finish.Wall}.");
            Material wall = Surface(originalWall, "Wallpaper " + finish.Wall, null, color);

            Transform interior = shell.Find("Stage 04 Interior");
            foreach (MeshRenderer renderer in shell.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.transform.IsChildOf(interior))
                    continue;

                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null)
                        continue;
                    if (materials[i] == originalFloor || materials[i].name.StartsWith("Stage04 Floor", StringComparison.Ordinal))
                        materials[i] = floor;
                    else if (materials[i] == originalWall || materials[i].name.StartsWith("Stage04 Wallpaper", StringComparison.Ordinal))
                        materials[i] = wall;
                    else
                        continue;
                    changed = true;
                }
                if (!changed)
                    continue;
                renderer.sharedMaterials = materials;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }

        private static Material Surface(Material source, string name, string texture, Color tint)
        {
            string folder = Art + "/Materials";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder(Art, "Materials");
            string label = "Stage04 " + (texture == null ? name : $"Floor {name}");
            string path = $"{folder}/{label}.mat";
            Material result = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (result == null)
            {
                result = new Material(source);
                AssetDatabase.CreateAsset(result, path);
            }
            else
                result.CopyPropertiesFromMaterial(source);

            result.name = label;
            result.SetColor("_BaseColor", tint);
            if (texture != null)
            {
                var image = AssetDatabase.LoadAssetAtPath<Texture2D>(texture);
                if (image == null)
                    throw new InvalidOperationException($"Missing finish at {texture}.");
                result.SetTexture("_BaseMap", image);
                result.SetTexture("_MainTex", image);
            }
            EditorUtility.SetDirty(result);
            return result;
        }

        private static void BuildGallery(Dictionary<string, Model> models, FloorConfiguration config)
        {
            Scene previous = SceneManager.GetActiveScene();
            bool additive = !Application.isBatchMode && !string.IsNullOrEmpty(previous.path) && previous.path != Gallery;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                additive ? NewSceneMode.Additive : NewSceneMode.Single);
            SceneManager.SetActiveScene(scene);
            try
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.55f, .52f, .49f);
                RenderSettings.fog = false;

                var board = Node(null, "Модели · масштаб 1:1");
                Material floor = AssetDatabase.LoadAssetAtPath<Material>(Art + "/Materials/Stage04 Floor ColdConcrete.mat");
                string[] titles = { "Мебель", "Электроника", "Игрушки", "Личные вещи",
                    "Быт", "Архитектура", "Декорации", "Искажения", "Модели Kenney" };
                int group = 0;
                foreach (var category in models.Values.Where(model => !model.Category.StartsWith("RoomClutter/", StringComparison.Ordinal))
                             .GroupBy(model => model.Category))
                {
                    Vector3 zone = group < 8 ? new Vector3((group % 4 - 1.5f) * 13f, 0f,
                        (group < 4 ? 1f : -1f) * 7f + 6f) : new Vector3(32.5f, 0f, 13f);
                    Transform holder = Node(board, titles[group++], zone);
                    var platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    platform.name = "Площадка";
                    platform.transform.SetParent(holder, false);
                    platform.transform.localPosition = new Vector3(0, -.10f, 0);
                    platform.transform.localScale = new Vector3(12.4f, .20f, 11.6f);
                    platform.GetComponent<Renderer>().sharedMaterial = floor;
                    AddLabel(holder, holder.name, new Vector3(0, .04f, -5.42f), .38f);

                    int index = 0;
                    bool rugs = category.Key == "Decoration";
                    bool kenney = category.Key == "Kenney";
                    int columns = rugs ? 3 : 5;
                    int rows = (category.Count() + columns - 1) / columns;
                    float rowSpacing = Mathf.Min(kenney ? 2.48f : 2.03f, 8.2f / Mathf.Max(1, rows - 1));
                    foreach (Model model in category.OrderBy(model => rugs && model.Name.EndsWith("Mat", StringComparison.Ordinal)))
                    {
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model.Source, holder);
                        if (model.Name == "EntryRunner")
                            instance.transform.Rotate(Vector3.up, 90f, Space.World);
                        FitToBase(instance);
                        Vector3 current = new((index % columns - (columns - 1) * .5f) * (rugs ? 3.86f : 2.37f),
                            0f, (rugs ? 4.13f : 4.3f) - index / columns * rowSpacing);
                        instance.transform.localPosition += current;
                        string label = kenney ? model.Name["Kenney".Length..] : model.Name;
                        AddLabel(holder, label, current + new Vector3(0, .05f, -.87f),
                            .081f * Mathf.Min(1f, 14f / label.Length));
                        index++;
                    }
                }

                var samples = Node(null, "Примеры с игровой камеры");
                string[] sampleIds = { "sonya-window", "playroom-truck", "televisions-twins" };
                for (int i = 0; i < sampleIds.Length; i++)
                {
                    var template = config.Templates.First(room => room.Identifier == sampleIds[i]);
                    var room = (GameObject)PrefabUtility.InstantiatePrefab(template.Environment, samples);
                    room.name = template.Title;
                    room.transform.localPosition = new Vector3((i - 1) * 22.5f, 0, -16f);
                    room.GetComponentInChildren<RoomDressing>(true).Apply(3100 + i);
                    AddLabel(samples, room.name, room.transform.localPosition + new Vector3(0, .04f, -6.5f), .31f);
                    Vector3 target = room.transform.position;
                    Camera detail = Node(room.transform, "Игровой ракурс", new Vector3(3.2f, 11.6f, -12.7f))
                        .gameObject.AddComponent<Camera>();
                    detail.transform.LookAt(target);
                    detail.orthographic = true;
                    detail.orthographicSize = 6.7f;
                    detail.enabled = false;
                }

                Light sun = Node(null, "Галерея · основной свет").gameObject.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.4f;
                sun.transform.rotation = Quaternion.Euler(49, -30, 0);
                sun.shadows = LightShadows.Soft;

                Camera camera = Node(null, "Обзор галереи", new Vector3(14, 53, -47)).gameObject.AddComponent<Camera>();
                camera.transform.LookAt(new Vector3(4, 0, 1));
                camera.orthographic = true;
                camera.orthographicSize = 26;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.085f, .079f, .075f);
                camera.tag = "MainCamera";

                if (!EditorSceneManager.SaveScene(scene, Gallery))
                    throw new IOException($"Could not save {Gallery}.");
            }
            finally
            {
                if (additive)
                {
                    SceneManager.SetActiveScene(previous);
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static void AddLabel(Transform parent, string text, Vector3 position, float size)
        {
            var label = Node(parent, text, position).gameObject.AddComponent<TextMesh>();
            label.text = text;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
            label.anchor = TextAnchor.MiddleCenter;
            label.color = new Color(.97f, .91f, .71f);
            label.characterSize = size;
            label.fontSize = 38;
            label.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private static Transform Node(Transform parent, string name, Vector3 position = default)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = position;
            return node;
        }

        private static Bounds BoundsIn(GameObject model, Transform reference)
        {
            var bounds = new Bounds();
            bool found = false;
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                    continue;
                Bounds mesh = filter.sharedMesh.bounds;
                Matrix4x4 toBase = reference.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 vertex = toBase.MultiplyPoint3x4(new Vector3(
                        (corner & 1) == 0 ? mesh.min.x : mesh.max.x,
                        (corner & 2) == 0 ? mesh.min.y : mesh.max.y,
                        (corner & 4) == 0 ? mesh.min.z : mesh.max.z));
                    if (!found)
                    {
                        bounds = new Bounds(vertex, Vector3.zero);
                        found = true;
                    }
                    else
                        bounds.Encapsulate(vertex);
                }
            }
            if (!found)
                throw new InvalidOperationException($"Invalid model bounds for {model.name}.");
            return bounds;
        }

        private static void FitToBase(GameObject model)
        {
            Vector3 position = model.transform.localPosition;
            position.y -= BoundsIn(model, model.transform.parent).min.y;
            model.transform.localPosition = position;
        }

        private sealed class Composition
        {
            private readonly Transform root;
            private readonly Dictionary<string, Model> models;
            private readonly RoomTemplate template;
            private readonly List<(Slot Kind, Transform Anchor, Vector3 Limit, GameObject[] Choices)> slots = new();
            private readonly int solid = LayerMask.NameToLayer("EnvironmentSolid");
            private readonly int decoration = LayerMask.NameToLayer("EnvironmentDecoration");

            public Composition(Transform root, Dictionary<string, Model> models, RoomTemplate template)
            {
                this.root = root;
                this.models = models;
                this.template = template;
            }

            public Transform Group(string name, float x, float z, float yaw = 0)
            {
                Transform group = Node(root, name, new Vector3(x, 0, z));
                group.localRotation = Quaternion.Euler(0, yaw, 0);
                return group;
            }

            public void Put(Slot kind, string model, float x, float z, float y = 0, float yaw = 0,
                Transform group = null, float scale = 1)
            {
                Vector3 limit = kind switch
                {
                    Slot.Surface => new Vector3(1, .95f, .65f),
                    Slot.WallDecoration => new Vector3(1.7f, 1.75f, .50f),
                    Slot.Floor => new Vector3(4, 1.24f, 3.8f),
                    _ => new Vector3(2.4f, 2.8f, 2.5f)
                };
                PutSlot(kind, x, z, y, yaw, group, scale, limit, model);
            }

            public void Vary(Slot kind, float x, float z, float y, float yaw, Transform group, params string[] choices)
            {
                Vector3 limit = kind switch
                {
                    Slot.Surface => new Vector3(.54f, .55f, .42f),
                    Slot.WallDecoration => new Vector3(.65f, .85f, .22f),
                    _ => new Vector3(.81f, .6f, .8f)
                };
                PutSlot(kind, x, z, y, yaw, group, 1, limit, choices);
            }

            public void Lamp(string model, float x, float z, float baseY, float lightY, string tint, float intensity,
                float range, Transform group = null, float yaw = 0)
            {
                Put(Slot.Light, model, x, z, baseY, yaw, group);
                var light = Node(group ?? root, model + " · свет", new Vector3(x, lightY, z - .36f))
                    .gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.intensity = intensity;
                light.range = range;
                ColorUtility.TryParseHtmlString("#" + tint, out Color color);
                light.color = color;
                light.shadows = LightShadows.None;
            }

            private void PutSlot(Slot kind, float x, float z, float y, float yaw, Transform parent, float scale,
                Vector3 limit, params string[] names)
            {
                parent ??= root;
                Transform anchor = Node(parent, $"{parent.name} / {kind} / {names[0]}",
                    new Vector3(x, y, z));
                anchor.localRotation = Quaternion.Euler(0, yaw, 0);
                var choices = new GameObject[names.Length];
                for (int i = 0; i < names.Length; i++)
                {
                    Model model = models[names[i]];
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(model.Source, anchor);
                    choices[i] = instance;
                    instance.transform.localScale *= scale;
                    Vector3 size = BoundsIn(instance, anchor).size;
                    if (size.x > limit.x || size.y > limit.y || size.z > limit.z)
                        throw new InvalidOperationException($"{template.Identifier}: {model.Name} ({size}) exceeds {kind} {limit}.");
                    FitToBase(instance);
                    bool blocks = model.Purpose is Use.Obstacle or Use.Furniture;
                    if (blocks && kind is not (Slot.Corner or Slot.Wall or Slot.Obstacle))
                        throw new InvalidOperationException($"{model.Name} needs a fixed furniture slot.");
                    foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
                        child.gameObject.layer = blocks ? solid : decoration;
                    if (blocks)
                    {
                        Bounds bounds = BoundsIn(instance, instance.transform);
                        var collider = instance.AddComponent<BoxCollider>();
                        collider.center = bounds.center;
                        collider.size = bounds.size;
                        ValidateClearance(instance.name, BoundsIn(instance, root));
                    }
                    instance.SetActive(i == 0);
                }
                slots.Add((kind, anchor, limit, choices));
            }

            private void ValidateClearance(string model, Bounds bounds)
            {
                Rect footprint = Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z);
                bool crossesAisle = footprint.Overlaps(new Rect(-1.28f, -6, 2.56f, 12)) ||
                                    footprint.Overlaps(new Rect(-8, -1.28f, 16, 2.56f));
                if (crossesAisle || bounds.min.x < -7.94f || bounds.max.x > 7.94f ||
                    bounds.min.z < -5.94f || bounds.max.z > 5.94f)
                    throw new InvalidOperationException($"{template.Identifier}: {model} at {bounds.center} blocks the circulation or walls.");
                foreach (Vector3 point in template.EnemySpawns)
                    if (footprint.Overlaps(new Rect(point.x - .7f, point.z - .7f, 1.4f, 1.4f)))
                        throw new InvalidOperationException($"{template.Identifier}: {model} blocks an enemy spawn.");
            }

            public void SaveSlots(float fill)
            {
                var data = new SerializedObject(root.gameObject.AddComponent<RoomDressing>());
                data.FindProperty("fill").floatValue = fill;
                SerializedProperty array = data.FindProperty("slots");
                array.arraySize = slots.Count;
                for (int i = 0; i < slots.Count; i++)
                {
                    var (kind, anchor, limit, choices) = slots[i];
                    SerializedProperty item = array.GetArrayElementAtIndex(i);
                    item.FindPropertyRelative("kind").enumValueIndex = (int)kind;
                    item.FindPropertyRelative("anchor").objectReferenceValue = anchor;
                    item.FindPropertyRelative("limit").vector3Value = limit;
                    SerializedProperty options = item.FindPropertyRelative("choices");
                    options.arraySize = choices.Length;
                    for (int j = 0; j < choices.Length; j++)
                        options.GetArrayElementAtIndex(j).objectReferenceValue = choices[j];
                }
                data.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
