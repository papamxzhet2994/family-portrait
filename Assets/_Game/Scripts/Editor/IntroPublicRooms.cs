using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static FamilyPortrait.Editor.ApartmentSet;
using static FamilyPortrait.Editor.InitialPrototypeBuilder;

namespace FamilyPortrait.Editor
{
    internal static class IntroPublicRooms
    {
        internal const string MaterialsPath = Root + "/Art/Materials/Intro/Apartments";
        private const string Dressing = "Apartment · interior dressing";

        public static void Apply(Transform apartment)
        {
            Transform dining = apartment.Cast<Transform>().Single(room => room.Find("Birthday table") != null);
            Transform hall = apartment.Cast<Transform>().Single(room => room.Find("Hall floor") != null);
            var art = new PrototypeArt();
            if (!AssetDatabase.IsValidFolder(MaterialsPath))
                AssetDatabase.CreateFolder(Root + "/Art/Materials/Intro", "Apartments");

            if (dining.Find(Dressing) == null)
                DressDining(dining, art);
            if (hall.Find(Dressing) == null)
                DressHall(hall, art);
        }

        private static void DressDining(Transform dining, PrototypeArt art)
        {
            Transform dressing = Group(dining, Dressing);
            Material panel = Finish("Dining · worn olive paneling", art.HallPaint, "#646047", new Vector2(4, 1));
            Material edge = Finish("Dining · stained timber trim", art.Wood, "#5D493C");

            // These wall finishes sit against the existing room envelope and outside the blocking.
            Flat(dressing, "Dining panel · window wall", new(0, .45f, 3.328f), new(9.06f, .74f, .012f), panel);
            Flat(dressing, "Dining panel · window wall rail", new(0, .835f, 3.318f), new(9.06f, .053f, .022f), edge);
            Flat(dressing, "Dining panel · street wall", new(-4.449f, .45f, -.03f), new(.018f, .74f, 6.72f), panel);
            Flat(dressing, "Dining panel · street wall rail", new(-4.436f, .835f, -.03f), new(.023f, .053f, 6.72f), edge);
            foreach (float z in new[] { -2.2f, 2.2f })
            {
                Flat(dressing, "Dining panel · doorway return", new(4.451f, .45f, z), new(.014f, .74f, 2.53f), panel);
                Flat(dressing, "Dining panel · doorway return rail", new(4.439f, .835f, z), new(.022f, .053f, 2.53f), edge);
            }

            Transform window = dining.Find("Window and curtains");
            foreach (Transform child in window)
            {
                if (child.name.StartsWith("Curtain fold", StringComparison.Ordinal) ||
                    child.name.StartsWith("Radiator fin", StringComparison.Ordinal))
                    Hide(child);
            }
            Prop("Curtain", dressing, new(-3.708f, 2.62f, 3.082f), new(.67f, .84f, .82f), yaw: 2);
            Prop("Curtain", dressing, new(-2.086f, 2.62f, 3.082f), new(.66f, .85f, .81f), yaw: -3);
            Prop("Radiator", dressing, new(-2.912f, .055f, 3.188f), Vector3.one * .59f);

            Transform sideboard = dining.Find("Sideboard and CRT");
            Transform screen = sideboard.Find("Woodgrain television");
            Hide(screen);
            Transform television = Group(dressing, "Sideboard · original beveled CRT",
                dressing.InverseTransformPoint(screen.position));
            television.localRotation = Quaternion.Inverse(dressing.rotation) * screen.rotation;
            Vector3 scale = new(.76f, .695f, .632f);
            Prop("Television", television, Vector3.zero, scale);
            Prop("TelevisionScreen", television, Vector3.zero, scale);
            Prop("Books", dressing, new(3.47f, .903f, 2.674f), Vector3.one * .26f, yaw: -7);
            Prop("WireDrop", dressing, new(3.58f, .05f, 3.235f), Vector3.one * .9f);

            Material runner = Finish("Dining · terracotta table runner", art.Cloth, "#82614E", new Vector2(3.2f, .95f));
            Transform cloth = dining.Find("Birthday table/Printed table runner");
            var renderer = cloth.GetComponent<Renderer>();
            renderer.sharedMaterial = runner;
            Remember(renderer);
            for (float side = -1; side <= 1; side += 2)
            {
                Flat(dressing, "Runner · woven border", new(.55f, .826f, .695f + side * .172f),
                    new(2.50f, .0025f, .018f), art.Paper);
            }

            PaintLight(dining.Find("Window spill"), "#A8B9CF", 1.16f);
            PaintLight(dining.Find("Sodium light in doorway"), "#C8AA80", .68f);
        }

        internal static void AimDiningKey(Light light)
        {
            light.type = LightType.Spot;
            light.transform.localPosition = new Vector3(-.22f, 1.72f, -.84f);
            light.transform.localRotation = Quaternion.LookRotation(new Vector3(.78f, 1.25f, 1.87f) - light.transform.localPosition);
            light.range = 7f;
            light.spotAngle = 91f;
            light.innerSpotAngle = 65f;
            light.renderMode = LightRenderMode.ForcePixel;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = .92f;
            light.shadowBias = .045f;
            light.shadowNormalBias = .23f;
            // URP stores its custom resolution in the same field exposed by its Light inspector.
            var lightSettings = new SerializedObject(light);
            lightSettings.FindProperty("m_Shadows.m_Resolution").intValue = 1024;
            lightSettings.ApplyModifiedPropertiesWithoutUndo();
            var data = light.GetUniversalAdditionalLightData();
            data.usePipelineSettings = false;
            var settings = new SerializedObject(data);
            settings.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue =
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierCustom;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void DressHall(Transform hall, PrototypeArt art)
        {
            Transform dressing = Group(hall, Dressing);
            Material paint = Finish("Hall · washable lower wall", art.HallPaint, "#555C50", new Vector2(3.3f, 1));
            Material edge = Finish("Hall · worn border strip", art.Wood, "#51463D");

            foreach (float sign in new[] { -1f, 1f })
            {
                Flat(dressing, "Hall · painted waist height", new(6.415f, .555f, sign * .807f),
                    new(3.68f, .868f, .012f), paint);
                Flat(dressing, "Hall · worn border strip", new(6.415f, .995f, sign * .794f),
                    new(3.68f, .037f, .021f), edge);
            }

            Material ivory = Finish("Hall · dulled switch enamel", art.Cream, "#A09B80");
            Flat(dressing, "Hall · old switch plate", new(7.86f, 1.185f, .798f), new(.091f, .121f, .026f), ivory);
            Flat(dressing, "Hall · switch rocker", new(7.86f, 1.19f, .778f), new(.039f, .062f, .023f), art.Bakelite)
                .localRotation = Quaternion.Euler(12, 0, 0);
            Flat(dressing, "Hall · narrow junction cover", new(8.145f, 2.025f, .797f), new(.111f, .158f, .031f), ivory);
            Flat(dressing, "Hall · plastered electrical conduit", new(8.145f, 2.349f, .799f),
                new(.022f, .50f, .018f), paint);

            // The additional family card sits on the quiet wall opposite the coat rack.
            Transform frame = Prop("PictureHall", dressing, new(7.035f, 1.56f, -.794f), Vector3.one * .58f, yaw: 180);
            frame.localRotation = Quaternion.Euler(0, 180, 5);
            PaintLight(hall.Find("Weak hallway ceiling light"), "#DBBD9E", 1.26f);
        }

        private static Transform Flat(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            Transform item = Box(parent, name, position.x, position.y, position.z, size.x, size.y, size.z, material);
            item.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return item;
        }

        private static Transform Prop(string name, Transform parent, Vector3 position, Vector3 scale, float yaw = 0)
        {
            Transform item = ChildhoodAssets.Prop(name, parent, position, yaw);
            item.localScale = scale;
            foreach (Collider collision in item.GetComponentsInChildren<Collider>(true))
            {
                collision.enabled = false;
                Remember(collision);
            }
            return item;
        }

        private static Material Finish(string title, Material source, string color, Vector2? tiling = null)
        {
            string path = $"{MaterialsPath}/{title}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            material = new Material(source) { name = title };
            material.SetColor("_BaseColor", PrototypeArt.Hex(color));
            material.SetFloat("_Smoothness", .15f);
            if (tiling.HasValue)
                material.SetTextureScale("_BaseMap", tiling.Value);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void PaintLight(Transform anchor, string tint, float intensity)
        {
            Light light = anchor.GetComponent<Light>();
            light.color = PrototypeArt.Hex(tint);
            light.intensity = intensity;
            Remember(light);
        }

        private static void Hide(Transform item)
        {
            item.gameObject.SetActive(false);
            Remember(item.gameObject);
        }

        private static void Remember(UnityEngine.Object item)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(item))
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
        }
    }
}
