using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal sealed class HeroTextureAtlas
    {
        private const int Columns = 4;
        private const int Cell = 512;
        private const int Size = Columns * Cell;
        private const int Padding = 12;
        private readonly Dictionary<Material, Rect> regions = new Dictionary<Material, Rect>();

        public Material Surface { get; }

        public HeroTextureAtlas(IEnumerable<Material> materials, string outputFolder)
        {
            Material[] palette = materials.Distinct().OrderBy(material => material.name, StringComparer.Ordinal).ToArray();
            Material[] printed = palette.Where(m => m.GetTexture("_BaseMap") != null).ToArray();
            Material[] solid = palette.Where(m => m.GetTexture("_BaseMap") == null).ToArray();
            if (printed.Length > Columns * Columns - 1 || solid.Length > 16)
                throw new InvalidDataException("The hero atlas fits fifteen paint maps and sixteen solid colors.");

            var pixels = new Color32[Size * Size];
            for (int i = 0; i < printed.Length; i++)
                AddPaint(printed[i], i % Columns * Cell, i / Columns * Cell, pixels);

            const int chip = Cell / Columns;
            for (int i = 0; i < solid.Length; i++)
            {
                int x = (Columns - 1) * Cell + i % Columns * chip;
                int y = (Columns - 1) * Cell + i / Columns * chip;
                Color32 color = solid[i].GetColor("_BaseColor");
                color.a = Smoothness(solid[i]);
                for (int row = y; row < y + chip; row++)
                    Array.Fill(pixels, color, row * Size + x, chip);

                regions.Add(solid[i], new Rect((x + chip * 0.5f) / Size, (y + chip * 0.5f) / Size, 0f, 0f));
            }

            Texture2D atlas = WriteAtlas(outputFolder, pixels);
            string materialPath = $"{outputFolder}/Hero Surface.mat";
            Surface = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (Surface == null)
            {
                Surface = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(Surface, materialPath);
            }

            Surface.SetColor("_BaseColor", Color.white);
            Surface.SetTexture("_BaseMap", atlas);
            Surface.SetFloat("_Metallic", 0f);
            Surface.SetFloat("_Smoothness", 1f);
            Surface.SetFloat("_SmoothnessTextureChannel", 1f);
            Surface.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            EditorUtility.SetDirty(Surface);
        }

        public Vector2 Map(Material material, Vector2 uv)
        {
            if (uv.x < -0.001f || uv.x > 1.001f || uv.y < -0.001f || uv.y > 1.001f)
                throw new InvalidDataException($"Hero atlas expects UV0 in [0,1]: {material.name} {uv}");

            Rect usable = regions[material];
            return new Vector2(usable.xMin + usable.width * Mathf.Clamp01(uv.x),
                usable.yMin + usable.height * Mathf.Clamp01(uv.y));
        }

        private void AddPaint(Material material, int x, int y, Color32[] pixels)
        {
            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                string diskPath = AssetDatabase.GetAssetPath(material.GetTexture("_BaseMap"));
                if (!ImageConversion.LoadImage(image, File.ReadAllBytes(diskPath)))
                    throw new InvalidDataException($"Cannot decode paint map: {diskPath}");

                Color32[] source = image.GetPixels32();
                int span = Cell - Padding * 2 - 1;
                byte smoothness = Smoothness(material);
                Color tint = material.GetColor("_BaseColor");
                bool tinted = tint.r != 1f || tint.g != 1f || tint.b != 1f;
                Color linearTint = tint.linear;
                for (int row = 0; row < Cell; row++)
                {
                    int srcY = Mathf.RoundToInt(Mathf.Clamp01((row - Padding) / (float)span) * (image.height - 1));
                    for (int column = 0; column < Cell; column++)
                    {
                        int srcX = Mathf.RoundToInt(Mathf.Clamp01((column - Padding) / (float)span) * (image.width - 1));
                        Color32 sample = source[srcY * image.width + srcX];
                        if (tinted)
                            sample = (((Color)sample).linear * linearTint).gamma;
                        sample.a = smoothness;
                        pixels[(y + row) * Size + x + column] = sample;
                    }
                }

                regions.Add(material, new Rect((x + Padding + 0.5f) / Size, (y + Padding + 0.5f) / Size,
                    span / (float)Size, span / (float)Size));
            }
            finally
            {
                Object.DestroyImmediate(image);
            }
        }

        private static byte Smoothness(Material material) =>
            (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(material.GetFloat("_Smoothness")));

        private static Texture2D WriteAtlas(string folder, Color32[] pixels)
        {
            string path = $"{folder}/Hero Surface.png";
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(path, ImageConversion.EncodeToPNG(texture));
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = Size;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            TextureImporterPlatformSettings windows = importer.GetPlatformTextureSettings("Standalone");
            windows.overridden = true;
            windows.format = TextureImporterFormat.BC7;
            windows.maxTextureSize = Size;
            importer.SetPlatformTextureSettings(windows);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
