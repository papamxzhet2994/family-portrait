using System;
using System.Collections.Generic;
using System.IO;
using FamilyPortrait.Floors;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static class ChildhoodFloorCatalog
    {
        internal const string ConfigPath = "Assets/_Game/Settings/Childhood I Floor.asset";
        private const string Content = "Assets/_Game/Floors/ChildhoodI";
        private const string ShellPath = Content + "/Apartment shell.prefab";
        private const string Props = "Assets/_Game/Prefabs/Environment/Props/";

        private readonly struct Prop
        {
            public readonly string Name;
            public readonly Vector3 At;
            public readonly float Yaw;

            public Prop(string name, float x, float z, float yaw = 0f, float y = 0f)
            {
                Name = name;
                At = new Vector3(x, y, z);
                Yaw = yaw;
            }
        }

        [MenuItem("Family Portrait/Stage 03/Create Childhood I Catalog")]
        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ConfigPath) != null)
                return;

            Directory.CreateDirectory(Content + "/Layout");
            Directory.CreateDirectory(Content + "/Rooms");
            AssetDatabase.Refresh();

            var shell = AssetDatabase.LoadAssetAtPath<GameObject>(ShellPath);
            if (shell == null)
            {
                var root = new GameObject("Apartment shell");
                try
                {
                    ChildhoodShowcaseBuilder.LayoutEnvelope(root.transform);
                    CompleteCollisionEnvelope(root);
                    shell = PrefabUtility.SaveAsPrefabAsset(root, ShellPath);
                }
                finally
                {
                    Object.DestroyImmediate(root);
                }
            }

            var templates = new List<RoomTemplate>(22);
            Add("bedroom", "Спальня Адама", RoomKind.Start, 0, "#D0D9C6");
            Add("hall-shoes", "Коридор · у порога", RoomKind.Combat, 0, "#DAC09B",
                new("StorageTrunk", -6, 3.8f, -12), new("Rug", 0, 0), new("PictureFamily", -4, 5.96f, 0, 1.8f));
            Add("hall-clock", "Коридор · часы", RoomKind.Combat, 1, "#D5B282",
                new("Wardrobe", 6.4f, 4.3f, -19), new("Rug", .6f, -.3f, 3), new("WallClock", 2.8f, 5.95f, 0, 2.2f));
            Add("playroom-truck", "Игровая · грузовик", RoomKind.Combat, 0, "#B8D7BC",
                new("ToyTruck", -4.7f, -2.6f, -21), new("Rug", .1f, 0, 9), new("CardboardBoxes", 5.1f, 2.5f, 10));
            Add("playroom-rabbit", "Игровая · потерянный кролик", RoomKind.Combat, 1, "#C8BBD3",
                new("ToyRabbit", 3.6f, -3.2f, -34), new("Rug", 0, -.5f, 17), new("StorageTrunk", -5.4f, 2.7f, -17));
            Add("toys-corner", "Груда игрушек", RoomKind.Combat, 2, "#D4C1AE",
                new("ToyTruck", 4.7f, 2.9f, 23), new("ToyRabbit", 5.2f, 3.4f, -21),
                new("ToyTruck", -4.7f, -3.4f, 80), new("CardboardBoxes", -6, 3.5f, 16));
            Add("storage-stacks", "Кладовка · коробки", RoomKind.Combat, 1, "#CEB397",
                new("CardboardBoxes", 5.6f, 3.7f, 20), new("CardboardBoxes", -5.7f, -3.9f, -11), new("StorageTrunk", 5, -3.8f, 20));
            Add("storage-paper", "Кладовка · мокрая бумага", RoomKind.Combat, 2, "#C3B99A",
                new("Books", -3.85f, -2.7f, 13), new("CardboardBoxes", 5, 3.9f, -21), new("Wardrobe", -6.4f, 3.9f, 15));
            Add("living-set", "Гостиная · пустое кресло", RoomKind.Combat, 1, "#E4BC95",
                new("Chair", 4.6f, 2.9f, 161), new("TVStand", -5.8f, 4.65f, -12),
                new("Television", -5.8f, 4.65f, -12, .68f), new("Rug", .8f, -.1f, 11));
            Add("living-after", "Гостиная · после гостей", RoomKind.Combat, 2, "#D7C6A0",
                new("Desk", 4.9f, 4.4f, -7), new("Chair", 4.5f, 3.35f, 23), new("DeskItems", 4.9f, 4.4f, -7, 1.085f),
                new("Chair", -5.1f, -4.35f, 87));
            Add("sonya-stacks", "Комната Сони · учебники", RoomKind.Combat, 1, "#ADBFCF",
                new("Desk", -5.1f, 4.4f, 6), new("Books", -4.9f, 4.35f, -12, 1.085f),
                new("Bed", 5.7f, 3.65f, 8), new("Poster", 3.7f, 5.94f, 0, 1.9f));
            Add("sonya-window", "Комната Сони · окно", RoomKind.Combat, 2, "#9ACBD1",
                new("Window", -4.4f, 5.86f, 0, 1.94f), new("Curtain", -5.2f, 5.65f, -3, 2.77f),
                new("Nightstand", 4.9f, -3.5f, 19), new("Books", 4.9f, -3.5f, 19, .985f));
            Add("photographs-wall", "Семейная стенка", RoomKind.Combat, 1, "#E2C8A4",
                new("PictureFamily", -4.9f, 5.95f, 0, 1.9f), new("PictureHall", -2.4f, 5.95f, 0, 1.6f),
                new("PictureFamily", 2.5f, 5.95f, 0, 1.4f), new("PictureHall", 5f, 5.95f, 0, 2.05f));
            Add("televisions-single", "Телевизионная · тихий канал", RoomKind.Combat, 2, "#96D2C0",
                new("TVStand", 5f, 4f, -15), new("Television", 5f, 4f, -15, .69f), new("TelevisionScreen", 5f, 4f, -15, .69f),
                new("Chair", 4f, 2.5f, 180));
            Add("televisions-twins", "Телевизионная · два экрана", RoomKind.Combat, 3, "#A2CBD6",
                new("TVStand", -5.1f, 4.1f, 12), new("Television", -5.1f, 4.1f, 12, .69f),
                new("TelevisionScreen", -5.1f, 4.1f, 12, .69f), new("Television", 4.9f, -4.05f, 162),
                new("TelevisionScreen", 4.9f, -4.05f, 162));
            Add("wardrobes", "Непропорциональная мебель", RoomKind.Combat, 3, "#C5A692",
                new("Wardrobe", 6.2f, 3.7f, -11), new("Wardrobe", -6.2f, 3.5f, 12), new("StorageTrunk", 5.3f, -3.7f, -15));
            Add("gift-room", "Коробка с подарком", RoomKind.Treasure, 0, "#F6D3A3",
                new("Rug", 0, 0), new("CardboardBoxes", -4.8f, 3.7f, 12), new("DrawingPeople", 3.9f, 5.95f, 0, 1.75f));
            Add("keepsake-room", "Шкафчик с личными вещами", RoomKind.Treasure, 1, "#D6CFAC",
                new("Nightstand", 4.8f, 3.8f, -18), new("Books", 4.8f, 3.8f, -18, .98f), new("Rug", 0, 0, 2));
            Add("exchange", "Обменная", RoomKind.Shop, 0, "#E3CCAD",
                new("Desk", 4.8f, 4.2f, -14), new("Chair", 4.3f, 3.1f, 151), new("StorageTrunk", -5.7f, 4f, 9));
            Add("lost-corner", "За простенком", RoomKind.Secret, 1, "#B4B8CA",
                new("PlasterPeel", -3.9f, 5.95f, 0, 1.65f), new("StorageTrunk", 4.8f, 4.2f, -12),
                new("PictureFamily", 3.85f, 5.95f, 0, 1.7f));
            Add("photo-event", "Неподписанный снимок", RoomKind.Event, 0, "#C7C4AF",
                new("PictureHall", -3.5f, 5.95f, 0, 1.95f), new("PictureFamily", 3.4f, 5.95f, 0, 1.95f));
            Add("dinner-arena", "Опустевшая гостиная", RoomKind.Boss, 3, "#DDAC91",
                new("Chair", -5.8f, 3.9f, 41), new("Chair", 5.7f, -3.9f, -125), new("Rug", 0, 0),
                new("PictureFamily", 3.2f, 5.95f, 0, 1.8f));

            var config = ScriptableObject.CreateInstance<FloorConfiguration>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            var data = new SerializedObject(config);
            var list = data.FindProperty("templates");
            list.arraySize = templates.Count;
            for (int i = 0; i < templates.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = templates[i];
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log($"CHILDHOOD I: {templates.Count} room templates were installed.");

            void Add(string id, string title, RoomKind kind, int difficulty, string tint, params Prop[] props)
            {
                string path = $"{Content}/Layout/{id}.asset";
                RoomTemplate template = AssetDatabase.LoadAssetAtPath<RoomTemplate>(path);
                if (template != null)
                {
                    templates.Add(template);
                    return;
                }

                bool start = kind == RoomKind.Start;
                var environment = start ? null : CreateEnvironment(id, props, shell);
                template = ScriptableObject.CreateInstance<RoomTemplate>();
                AssetDatabase.CreateAsset(template, path);
                var fields = new SerializedObject(template);
                fields.FindProperty("identifier").stringValue = id;
                fields.FindProperty("title").stringValue = title;
                fields.FindProperty("environment").objectReferenceValue = environment;
                fields.FindProperty("roomKinds").intValue = (int)kind;
                fields.FindProperty("supportedExits").intValue = (int)(start ? RoomExits.West : RoomExits.All);
                fields.FindProperty("roomSize").vector2Value = start ? new Vector2(4.47f, 4.51f) : new Vector2(16f, 12f);
                fields.FindProperty("difficulty").intValue = difficulty;
                fields.FindProperty("weight").intValue = 10;
                ColorUtility.TryParseHtmlString(tint, out Color color);
                fields.FindProperty("fillColor").colorValue = color;
                if (start)
                    SetPoints(fields.FindProperty("entryPoints"), Vector3.zero, Vector3.zero, Vector3.zero,
                        new Vector3(-2.32f, .008f, -.23f));
                else
                    SetPoints(fields.FindProperty("entryPoints"), new Vector3(0, .03f, 4.65f), new Vector3(6.65f, .03f, 0),
                    new Vector3(0, .03f, -4.65f), new Vector3(-6.65f, .03f, 0));
                if (kind == RoomKind.Boss)
                    SetPoints(fields.FindProperty("enemySpawns"), Vector3.up * .03f);
                else if (kind == RoomKind.Combat)
                    SetPoints(fields.FindProperty("enemySpawns"), new Vector3(-2.8f, .03f, 2.3f),
                    new Vector3(2.8f, .03f, 2.3f), new Vector3(-2.8f, .03f, -2.3f), new Vector3(2.8f, .03f, -2.3f));
                fields.ApplyModifiedPropertiesWithoutUndo();
                templates.Add(template);
            }
        }

        internal static void CompleteCollisionEnvelope(GameObject room)
        {
            foreach (BoxCollider collider in room.GetComponentsInChildren<BoxCollider>(true))
            {
                Vector3 size = collider.size;
                if (size.y < .37f || size.y > .58f)
                    continue;

                // The cut modules keep the walls out of the camera's way.
                // Their cast volumes still have to stop impulses and aiming cues at chest height.
                Vector3 center = collider.center;
                center.y += (2.8f - size.y) * .5f;
                size.y = 2.8f;
                collider.size = size;
                collider.center = center;
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
            }
        }

        private static GameObject CreateEnvironment(string id, Prop[] props, GameObject shell)
        {
            string path = $"{Content}/Rooms/{id}.prefab";
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (saved != null)
                return saved;
            if (shell == null)
                throw new InvalidOperationException("The apartment shell prefab was not created.");

            var room = (GameObject)PrefabUtility.InstantiatePrefab(shell);
            try
            {
                room.name = id;
                var dressing = new GameObject("Furnishings").transform;
                dressing.SetParent(room.transform, false);
                foreach (Prop item in props)
                {
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(Props + item.Name + ".prefab");
                    if (source == null)
                        throw new InvalidOperationException($"Room prop is missing: {item.Name}");
                    var prop = (GameObject)PrefabUtility.InstantiatePrefab(source, dressing);
                    prop.transform.SetLocalPositionAndRotation(item.At, Quaternion.Euler(0f, item.Yaw, 0f));
                }
                return PrefabUtility.SaveAsPrefabAsset(room, path) ??
                    throw new IOException($"Could not save room prefab at {path}.");
            }
            finally
            {
                Object.DestroyImmediate(room);
            }
        }

        private static void SetPoints(SerializedProperty property, params Vector3[] points)
        {
            property.arraySize = points.Length;
            for (int i = 0; i < points.Length; i++)
                property.GetArrayElementAtIndex(i).vector3Value = points[i];
        }
    }
}
