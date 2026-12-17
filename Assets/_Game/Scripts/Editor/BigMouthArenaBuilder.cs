using System;
using System.IO;
using System.Linq;
using FamilyPortrait.Childhood;
using FamilyPortrait.Enemies;
using FamilyPortrait.Environment;
using FamilyPortrait.Floors;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Slot = FamilyPortrait.Environment.RoomDressing.SlotKind;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodInteriorBuilder
    {
        private const string BigMouthCharacter = "Assets/_Game/Prefabs/Characters/BigMouth.prefab";
        private const string ArenaMaterials = "Assets/_Game/Floors/ChildhoodI/BossMaterials";

        [MenuItem("Family Portrait/Boss/Build Big Mouth Arena")]
        public static void BuildBigMouthArena()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(BigMouthCharacter);
            if (model == null || model.GetComponent<BigMouth>() == null)
                throw new InvalidOperationException($"Build the BIG MOUTH character prefab first ({BigMouthCharacter}).");
            var floor = AssetDatabase.LoadAssetAtPath<FloorConfiguration>(ChildhoodFloorCatalog.ConfigPath);
            RoomTemplate template = floor.Templates.Single(room => room.Identifier == "dinner-arena");
            string path = AssetDatabase.GetAssetPath(template.Environment);
            var roomPrefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform root = roomPrefab.transform;
                foreach (string oldLayer in new[] { "Stage 04 Interior", "BIG MOUTH · бой и награда" })
                {
                    if (root.Find(oldLayer) is Transform old)
                        Object.DestroyImmediate(old.gameObject);
                }

                Transform interior = Node(root, "Stage 04 Interior");
                var room = new Composition(interior, LoadLibrary(), template);
                DressBigMouthArena(room);
                room.SaveSlots(.78f);
                ApplyFinish(root, new Finish("BedroomParquet", "C3AC97", .78f));

                Transform encounterRoot = Node(root, "BIG MOUTH · бой и награда");
                var boss = ((GameObject)PrefabUtility.InstantiatePrefab(model, encounterRoot))
                    .GetComponent<BigMouth>();
                boss.transform.SetLocalPositionAndRotation(template.EnemySpawns[0], Quaternion.Euler(0, 164f, 0));
                var reward = BuildSilenced(encounterRoot, template.RewardPoint);
                GameObject exit = BuildHatch(encounterRoot);
                var encounter = encounterRoot.gameObject.AddComponent<BigMouthEncounter>();
                InitialPrototypeBuilder.Configure(encounter, ("boss", boss), ("reward", reward), ("exit", exit));
                AfterDinnerBuilder.Install(root);
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(roomPrefab, path);
                if (saved == null || saved.GetComponentInChildren<BigMouthEncounter>(true) == null)
                    throw new IOException($"Could not save boss arena {path}.");
                AssetDatabase.SaveAssets();
                Debug.Log($"FP_BIG_MOUTH_ARENA path={path} size=16x12 clearFloor=12x8");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(roomPrefab);
            }
        }

        private static void DressBigMouthArena(Composition room)
        {
            var photographs = room.Group("Фотографии на месте часов", 0f, 0f);
            room.Put(Slot.WallDecoration, "MountedFamilyPhoto", -4.95f, 5.91f, 2.12f, group: photographs, scale: 1.6f);
            room.Put(Slot.WallDecoration, "SplitPhotoFrame", -3.60f, 5.90f, 1.76f, group: photographs, scale: 1.18f);
            room.Put(Slot.WallDecoration, "EmptyPictureFrame", -2.35f, 5.92f, 2.06f, group: photographs);
            room.Put(Slot.WallDecoration, "MountedFamilyPhoto", 2.45f, 5.92f, 2.02f, group: photographs, scale: 1.25f);
            room.Put(Slot.WallDecoration, "SplitPhotoFrame", 3.70f, 5.90f, 1.77f, group: photographs, scale: 1.35f);
            room.Put(Slot.WallDecoration, "MountedFamilyPhoto", 5.15f, 5.90f, 2.05f, group: photographs, scale: 1.45f);
            room.Put(Slot.WallDecoration, "ChildrensDrawing", -4.52f, 5.88f, 1.36f, group: photographs, scale: 1.32f);
            room.Vary(Slot.WallDecoration, 4.65f, 5.88f, 1.30f, 0f, photographs, "ChildrensDrawing", "MountedFamilyPhoto");
            room.Put(Slot.WallDecoration, "SchoolPinboard", -7.88f, -2.43f, 1.43f, -90f, photographs);
            room.Put(Slot.WallDecoration, "ChildrensDrawing", -7.88f, 2.68f, 1.75f, -90f, photographs);

            var televisions = room.Group("Два экрана, один канал", -5.63f, 4.94f, -8f);
            room.Put(Slot.Corner, "TelevisionStand", 0f, 0f, group: televisions, scale: 1.12f);
            room.Put(Slot.Corner, "WoodTelevision", 0f, -.02f, .59f, group: televisions, scale: 1.12f);
            room.Put(Slot.Corner, "SaggingTelevision", 1.16f, .2f, group: televisions, scale: 1.13f);
            room.Put(Slot.Floor, "CassetteRecorder", .97f, -.52f, yaw: -20f, group: televisions);
            LightAt(televisions, "Бледный свет экранов", new Vector3(.35f, 1.08f, -.68f),
                new Color(.57f, .84f, .83f), 2.45f, 5.8f);

            var toys = room.Group("Забытые игрушки", -6.31f, -4.86f, 15f);
            room.Put(Slot.Corner, "ToyTrunk", 0f, 0f, group: toys);
            room.Put(Slot.Floor, "OpenSeamRabbit", .79f, 0f, yaw: 32f, group: toys, scale: 1.48f);
            room.Put(Slot.Floor, "WoodBuildingBlocks", .54f, .56f, yaw: -12f, group: toys, scale: 1.3f);
            room.Put(Slot.Floor, "FoamPlayMat", 1.04f, -.23f, yaw: 5f, group: toys);
            room.Put(Slot.Floor, "ToyDumpTruck", 1.38f, .28f, yaw: 85f, group: toys);

            var afterGuests = room.Group("После гостей", 5.81f, -4.77f, -15f);
            room.Put(Slot.Corner, "KitchenSpindleChair", 0f, 0f, group: afterGuests, scale: 1.15f);
            room.Put(Slot.Corner, "KitchenSpindleChair", .87f, .12f, yaw: 38f, group: afterGuests, scale: 1.1f);
            room.Put(Slot.Floor, "NewspaperSheets", -.58f, -.24f, yaw: 26f, group: afterGuests);
            room.Put(Slot.Corner, "Sideboard", 6.05f, 5.34f, yaw: -6f);
            room.Put(Slot.Surface, "FamilyAlbum", 6.1f, 5.29f, .97f, -18f);
            room.Put(Slot.Floor, "LivingRoomRug", 0f, .5f, yaw: -8f, scale: 1.21f);
            room.Lamp("BentSconce", 6.63f, 5.87f, 2.53f, 2.75f, "FFB285", 3.7f, 8.2f);
            LightAt(photographs, "Тёплый свет над ковром", new Vector3(2.9f, 4.85f, -1.7f),
                new Color(1f, .79f, .62f), 4.5f, 11.6f);
        }

        private static SilencedPickup BuildSilenced(Transform parent, Vector3 position)
        {
            var root = Node(parent, "Тишина · награда", position);
            var reward = root.gameObject.AddComponent<SilencedPickup>();
            var wood = ArenaMaterial("Dark enamel", new Color(.22f, .13f, .11f));
            var tooth = ArenaMaterial("Worn ceramic", new Color(.75f, .65f, .43f));
            var seal = ArenaMaterial("Tarnished brass", new Color(.67f, .46f, .19f), .22f);
            var visual = Node(root, "Запечатанная пасть", new Vector3(0f, .68f, 0f));
            Part(visual, "Основа", Vector3.zero, new Vector3(.66f, .24f, .34f), wood);
            Part(visual, "Верхняя скоба", Vector3.up * .19f, new Vector3(.75f, .115f, .46f), seal, -7f);
            Part(visual, "Нижняя скоба", Vector3.down * .17f, new Vector3(.72f, .095f, .44f), seal, 5f);
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2f) * .123f;
                float y = .018f * (i % 3);
                Part(visual, "Керамика", new Vector3(x, .07f + y, -.2f), new Vector3(.104f, .115f, .097f), tooth, i * 7f - 18f);
                Part(visual, "Керамика", new Vector3(x - .018f, -.05f - y, -.198f), new Vector3(.095f, .11f, .105f), tooth, 17f - i * 9f);
            }
            Part(visual, "Стяжка", new Vector3(-.23f, 0f, -.27f), new Vector3(.03f, .43f, .03f), seal, roll: -10f);
            Part(visual, "Стяжка", new Vector3(.19f, 0f, -.27f), new Vector3(.03f, .43f, .03f), seal, roll: 14f);
            LightAt(root, "Свет награды", Vector3.up * .42f, new Color(1f, .71f, .33f), 2.38f, 2.66f);
            InitialPrototypeBuilder.Configure(reward, ("visual", visual));
            root.gameObject.SetActive(false);
            return reward;
        }

        private static GameObject BuildHatch(Transform parent)
        {
            var root = Node(parent, "Открытый люк · выход", new Vector3(5.38f, .012f, 3.68f));
            root.localRotation = Quaternion.Euler(0f, -14f, 0f);
            Material wood = ArenaMaterial("Dark enamel", new Color(.22f, .13f, .11f));
            Material metal = ArenaMaterial("Tarnished brass", new Color(.67f, .46f, .19f), .22f);
            Material glow = ArenaMaterial("Light below the hatch", new Color(.76f, .43f, .17f), emission: .59f);
            Part(root, "Лестничный проём", Vector3.zero, new Vector3(1.38f, .028f, 1.64f), wood);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(root, "Продольная рама", Vector3.right * (side * .68f), new Vector3(.075f, .078f, 1.72f), metal);
                Part(root, "Поперечная рама", Vector3.forward * (side * .82f), new Vector3(1.43f, .078f, .065f), metal);
            }
            for (int i = 0; i < 4; i++)
            {
                float z = .57f - i * .29f;
                Part(root, "Ступень", new Vector3(0f, .019f, z), new Vector3(1.23f, .028f, .18f), wood);
                Part(root, "Свет между ступенями", new Vector3(0f, .025f, z - .12f),
                    new Vector3(1.17f - i * .18f, .006f, .036f + i * .012f), glow);
            }
            Transform lid = Node(root, "Поднятая крышка", new Vector3(0f, .58f, .78f));
            lid.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            Part(lid, "Потёртая крышка", Vector3.zero, new Vector3(1.42f, 1.12f, .08f), wood);
            Part(lid, "Нижняя полоса", Vector3.down * .35f, new Vector3(1.42f, .052f, .105f), metal);
            Part(lid, "Верхняя полоса", Vector3.up * .35f, new Vector3(1.42f, .052f, .105f), metal);
            LightAt(root, "Свет из люка", Vector3.up * .18f, new Color(1f, .59f, .29f), 3.25f, 3.12f);
            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        private static Material ArenaMaterial(string label, Color tint, float metallic = 0f, float emission = 0f)
        {
            if (!AssetDatabase.IsValidFolder(ArenaMaterials))
                AssetDatabase.CreateFolder("Assets/_Game/Floors/ChildhoodI", "BossMaterials");
            string path = $"{ArenaMaterials}/{label}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", .29f);
            if (emission > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", tint * emission);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Part(Transform parent, string label, Vector3 position, Vector3 dimensions,
            Material material, float yaw = 0f, float roll = 0f)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = label;
            part.layer = LayerMask.NameToLayer("EnvironmentDecoration");
            part.transform.SetParent(parent, false);
            part.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, roll));
            part.transform.localScale = dimensions;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void LightAt(Transform parent, string label, Vector3 position, Color color,
            float intensity, float range)
        {
            Light light = Node(parent, label, position).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }
    }
}
