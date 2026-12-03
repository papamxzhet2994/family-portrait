using System;
using System.Collections.Generic;
using System.Linq;
using FamilyPortrait.Characters;
using UnityEditor;
using UnityEngine;
using static FamilyPortrait.Editor.ApartmentSet;
using static FamilyPortrait.Editor.IntroSequenceBuilder;

namespace FamilyPortrait.Editor
{
    internal static class IntroHeroAppearance
    {
        private const string ModelPath = AssetFolder + "/Young Man Opening Body.fbx";
        private const string TexturePath = AssetFolder + "/Young Man Opening Color.png";

        public static void ApplyMatte(Transform actor)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null)
                throw new InvalidOperationException($"Missing opening body: {ModelPath}");

            var highDetail = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var renderers = actor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var body = renderers.Single(renderer => renderer.name == "Body");
            var bones = body.bones.ToDictionary(bone => bone.name);
            if (body.rootBone != null)
                bones[body.rootBone.name] = body.rootBone;
            body.sharedMesh = highDetail.sharedMesh;
            body.bones = Array.ConvertAll(highDetail.bones, bone => bones[bone.name]);
            if (highDetail.rootBone != null)
                body.rootBone = bones[highDetail.rootBone.name];
            body.localBounds = highDetail.localBounds;
            for (int shape = 0; shape < body.sharedMesh.blendShapeCount; ++shape)
                body.SetBlendShapeWeight(shape, 0f);
            body.sharedMaterial = Matte("Young Man Opening Surface", body.sharedMaterial, CloseupColor(),
                new Color(.78f, .83f, .90f));

            foreach (var renderer in renderers.Where(renderer => renderer != body))
                renderer.sharedMaterial = Matte("Young Man Apartment Surface", renderer.sharedMaterial,
                    renderer.sharedMaterial.GetTexture("_BaseMap"), Color.white);
        }

        private static Material Matte(string name, Material source, Texture color, Color tint)
        {
            string path = AssetFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(source) { name = name };
                material.DisableKeyword("_METALLICSPECGLOSSMAP");
                material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                material.SetTexture("_BaseMap", color);
                material.SetTexture("_MetallicGlossMap", null);
                material.SetColor("_BaseColor", tint);
                material.SetFloat("_Metallic", 0f);
                material.SetFloat("_Smoothness", .18f);
                material.SetFloat("_SpecularHighlights", 0f);
                material.SetFloat("_EnvironmentReflections", 0f);
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        private static Texture2D CloseupColor()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
            TextureImporterPlatformSettings windows = importer.GetPlatformTextureSettings("Standalone");
            if (!windows.overridden || windows.format != TextureImporterFormat.BC7)
            {
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Trilinear;
                windows.overridden = true;
                windows.maxTextureSize = 2048;
                windows.format = TextureImporterFormat.BC7;
                importer.SetPlatformTextureSettings(windows);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        }

        public static GameObject WornHeadphones(Transform actor, Transform face, Transform head, float forward)
        {
            var headset = Group(null, "Red wired headphones · worn");
            headset.position = face.position + actor.TransformVector(new Vector3(0, .033f, -.082f * forward));
            headset.rotation = actor.rotation * Quaternion.Euler(0, forward > 0 ? 0f : 180f, 0);
            headset.SetParent(head, true);
            Material red = IntroArtAssets.Material("Headphones · oxide red", "#84382F", smoothness: .19f);
            Material pads = IntroArtAssets.Material("Headphones · black foam", "#221F20", smoothness: .13f);
            Mesh cup = IntroArtAssets.Mesh("Worn headphone cup", () => FamilyActor.Rings(12,
                (-.024f, .039f, .041f, 0f, 0f), (-.014f, .056f, .055f, 0f, 0f),
                (.018f, .053f, .053f, 0f, 0f), (.025f, .040f, .042f, 0f, 0f)));
            foreach (float side in new[] { -1f, 1f })
            {
                Model(headset, "Foam cushion", cup, pads, new Vector3(side * .094f, 0, -.010f), new Vector3(.84f, .83f, .90f))
                    .localRotation = Quaternion.Euler(0, 0, 90);
                Model(headset, "Red ear cup", cup, red, new Vector3(side * .115f, 0, -.010f), new Vector3(.79f, .70f, .86f))
                    .localRotation = Quaternion.Euler(0, 0, 90);
            }

            Mesh band = IntroArtAssets.Mesh("Worn headphone spring band", Headband);
            Model(headset, "Bent headband", band, red, Vector3.zero, Vector3.one);

            var cable = new[] { new Vector3(-.113f, -.036f, .005f), new Vector3(-.121f, -.105f, .027f),
                new Vector3(-.103f, -.178f, .062f), new Vector3(-.096f, -.242f, .107f),
                new Vector3(-.063f, -.329f, .144f), new Vector3(-.031f, -.428f, .142f) };
            for (int i = 1; i < cable.Length; i++)
                Segment(headset, "Headphone wire", cable[i - 1], cable[i], .0038f, red);
            return headset.gameObject;
        }

        private static Mesh Headband()
        {
            const int sections = 16;
            var vertices = new Vector3[(sections + 1) * 4];
            var indices = new List<int>(sections * 24 + 12);
            for (int ring = 0; ring <= sections; ring++)
            {
                float angle = Mathf.PI * ring / sections;
                var radial = new Vector3(-Mathf.Cos(angle), Mathf.Sin(angle), 0);
                var center = new Vector3(radial.x * .113f, .008f + radial.y * .162f, -.010f);
                Vector3 edge = radial * .0045f;
                var front = new Vector3(0, 0, -.014f);
                int start = ring * 4;
                vertices[start] = center + edge + front;
                vertices[start + 1] = center + edge - front;
                vertices[start + 2] = center - edge - front;
                vertices[start + 3] = center - edge + front;
                if (ring == sections)
                    continue;

                for (int side = 0; side < 4; side++)
                {
                    int a = start + side;
                    int b = start + (side + 1) % 4;
                    indices.AddRange(new[] { a, b, b + 4, a, b + 4, a + 4 });
                }
            }
            int end = sections * 4;
            indices.AddRange(new[] { 0, 3, 2, 0, 2, 1, end, end + 1, end + 2, end, end + 2, end + 3 });
            var mesh = new Mesh { vertices = vertices };
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        public static void FitAtArrival(Transform actor)
        {
            ApplyMatte(actor);
            var rig = actor.GetComponent<HeroRig>();
            rig.TryGetSocket(HeroSocket.Face, out Transform face);
            rig.TryGetSocket(HeroSocket.Mouth, out Transform mouth);
            rig.TryGetSocket(HeroSocket.Head, out Transform skull);
            float forward = Mathf.Sign(actor.InverseTransformDirection(mouth.position - skull.position).z);
            Transform head = skull;
            while (head.name != "Head")
                head = head.parent;
            rig.SetHeadphonesVisible(false);
            WornHeadphones(actor, face, head, forward);
        }
    }
}
