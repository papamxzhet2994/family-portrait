using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FamilyPortrait.Editor
{
    internal sealed class PrototypeArt
    {
        private const string Root = InitialPrototypeBuilder.Root;
        public readonly Material Wallpaper, HallPaint, Plaster, Wood, Floor, Cloth, Cream, Frosting,
            Aluminum, Bakelite, Screen, Paper, Photo, PhotoB, Ember, Lampshade, DullGlass, MirrorBack,
            Black, Skin, Hair, Burgundy, Olive, Charcoal, HeroFabric, CorridorPaint;
        public readonly Mesh Plate, Tumbler, Shade, FacialPlanes, Cake;
        public readonly Texture2D MenuShade;

        public PrototypeArt()
        {
            Wallpaper = Surface("Worn Wallpaper", "#B6A673", Texture("Wallpaper", Pattern.Wallpaper));
            HallPaint = Surface("Damp Green Paint", "#657465", Texture("Damp Plaster", Pattern.Plaster));
            Plaster = Surface("Aged Plaster", "#A3997D", Texture("Damp Plaster", Pattern.Plaster));
            Wood = Surface("Varnished Walnut", "#745242", Texture("Walnut Grain", Pattern.Wood));
            Floor = Surface("Scuffed Linoleum", "#6B6453", Texture("Linoleum", Pattern.Floor), 0.18f);
            Cloth = Surface("Old Table Cloth", "#B8977A", Texture("Table Cloth", Pattern.Cloth), 0.16f);
            Cream = Surface("Chipped Ivory Enamel", "#B9AF9B", Texture("Damp Plaster", Pattern.Plaster), 0.32f);
            Frosting = Surface("Dried Pink Frosting", "#B48170", Texture("Table Cloth", Pattern.Cloth));
            Aluminum = Surface("Oxidized Steel", "#686866", Texture("Walnut Grain", Pattern.Wood), 0.43f);
            Bakelite = Surface("Dark Bakelite", "#322824", Texture("Damp Plaster", Pattern.Plaster), 0.26f);
            Screen = Surface("Unlit CRT Phosphor", "#879D83", Texture("CRT Phosphor", Pattern.Crt), 0f, true);
            Paper = Surface("Aged Paper", "#BAA079", Texture("Damp Plaster", Pattern.Plaster));
            Photo = Surface("Family Photograph A", "#F5DD9F", Texture("Family Photograph A", Pattern.Photo));
            PhotoB = Surface("Family Photograph B", "#E0C499", Texture("Family Photograph B", Pattern.PhotoB));
            Ember = Surface("Candle Flame", "#FFB94C", null, 0f, true);
            Lampshade = Surface("Lamp Fabric", "#DD9855", Texture("Table Cloth", Pattern.Cloth), 0f, true);
            DullGlass = Surface("Smoked Drinking Glass", "#778680", Texture("Damp Plaster", Pattern.Plaster), 0.66f);
            MirrorBack = Surface("Tarnished Mirror Well", "#516A69", Texture("Damp Plaster", Pattern.Plaster), 0.25f);
            Black = Surface("Soot Black", "#262424", Texture("Damp Plaster", Pattern.Plaster));
            Skin = Surface("Muted Skin", "#A48470", Texture("Damp Plaster", Pattern.Plaster));
            Hair = Surface("Dark Hair", "#35302C", null);
            Burgundy = Surface("Faded Burgundy Knit", "#684437", Texture("Table Cloth", Pattern.Cloth));
            Olive = Surface("Olive Work Shirt", "#606449", Texture("Table Cloth", Pattern.Cloth));
            Charcoal = Surface("Charcoal Cardigan", "#474743", Texture("Table Cloth", Pattern.Cloth));
            HeroFabric = Surface("Grey Green Sweatshirt", "#777969", Texture("Table Cloth", Pattern.Cloth));
            CorridorPaint = Surface("Cold Concrete", "#4A5C59", Texture("Damp Plaster", Pattern.Plaster));
            MenuShade = Texture("Menu Gradient", Pattern.Gradient);

            Plate = Lathe("Tableware Plate", 24, new (float, float)[]
                { (0f, 0.2f), (0.73f, 0.2f), (0.91f, 0.48f), (1f, 0.66f), (0.98f, 0.96f),
                  (0.87f, 0.9f), (0.68f, 0.46f), (0f, 0.46f) });
            Tumbler = Lathe("Faceted Tumbler", 10, new (float, float)[]
                { (0f, 0f), (0.68f, 0f), (0.75f, 0.08f), (1f, 1f),
                  (0.83f, 1f), (0.64f, 0.17f), (0f, 0.17f) });
            Shade = Lathe("Pleated Lampshade", 14, new (float, float)[]
                { (0.93f, 0f), (1f, 0f), (0.68f, 1f), (0.60f, 1f), (0.93f, 0f) });
            FacialPlanes = Lathe("Faceted Head", 8, new (float, float)[]
                { (0f, 0f), (0.56f, 0.02f), (0.81f, 0.18f), (1f, 0.47f),
                  (0.92f, 0.77f), (0.67f, 0.96f), (0f, 1f) });
            Cake = Lathe("Birthday Layer Cake", 24, new (float, float)[]
                { (0f, 0f), (0.94f, 0f), (1f, 0.12f), (1f, 0.88f),
                  (0.96f, 1f), (0f, 1f) });
        }

        public static Color Hex(string color)
        {
            if (!ColorUtility.TryParseHtmlString(color, out Color parsed))
                throw new ArgumentException(color);

            return parsed;
        }

        public VolumeProfile Profile(string title, float grain, float vignette)
        {
            string path = $"{Root}/Settings/{title}.asset";
            VolumeProfile existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing != null)
                return existing;

            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var colors = profile.Add<ColorAdjustments>(true);
            colors.contrast.value = 12f;
            colors.saturation.value = -13f;
            colors.colorFilter.value = Hex("#F4EADB");

            var glow = profile.Add<Bloom>();
            glow.threshold.Override(1.02f);
            glow.intensity.Override(.18f);
            glow.scatter.Override(.56f);

            var vignetteSettings = profile.Add<Vignette>(true);
            vignetteSettings.intensity.value = vignette;
            vignetteSettings.smoothness.value = 0.45f;
            vignetteSettings.color.value = Hex("#161613");

            var grainSettings = profile.Add<FilmGrain>(true);
            grainSettings.type.value = FilmGrainLookup.Thin1;
            grainSettings.intensity.value = grain;
            grainSettings.response.value = 0.75f;

            foreach (VolumeComponent component in profile.components)
            {
                component.name = component.GetType().Name;
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private enum Pattern { Wallpaper, Plaster, Wood, Floor, Cloth, Crt, Photo, PhotoB, Gradient }

        private static Material Surface(string name, string color, Texture2D texture,
            float smoothness = 0.12f, bool unlit = false)
        {
            string path = $"{Root}/Art/Materials/{name}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                return existing;

            var material = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", Hex(color));
            if (texture != null)
                material.SetTexture("_BaseMap", texture);
            if (!unlit)
                material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Texture2D Texture(string name, Pattern pattern)
        {
            string path = $"{Root}/Art/Textures/{name}.png";
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
                return existing;

            const int size = 128;
            var image = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var random = new System.Random((int)pattern + 421);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                float weather = Mathf.PerlinNoise(u * 7f + 6f, v * 8f) * 0.25f
                    + (float)random.NextDouble() * 0.11f;
                float value = pattern switch
                {
                    Pattern.Wallpaper => WallpaperPixel(u, v) + weather,
                    Pattern.Plaster => 0.64f + weather - 0.21f * Mathf.Pow(Mathf.PerlinNoise(u * 4f + 2f, v * 4f), 3f),
                    Pattern.Wood => 0.56f + weather + 0.12f * Mathf.Sin(v * 157f + 7f * Mathf.PerlinNoise(u * 3f, v * 12f)),
                    Pattern.Floor => 0.62f + weather - (x % 32 < 2 || y % 32 < 2 ? 0.3f : 0f),
                    Pattern.Cloth => 0.66f + weather - (x % 8 < 2 ? 0.12f : 0f) - (y % 8 < 2 ? 0.10f : 0f),
                    Pattern.Crt => 0.17f + 0.55f * weather + (y % 4 == 0 ? 0.12f : 0f),
                    Pattern.Photo => Photograph(u, v, false) + weather * 0.35f,
                    Pattern.PhotoB => Photograph(u, v, true) + weather * 0.35f,
                    _ => 0.04f
                };
                float alpha = pattern == Pattern.Gradient
                    ? 0.90f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, 0.73f, u)))
                    : 1f;
                image.SetPixel(x, y, new Color(value, value, value, alpha));
            }

            File.WriteAllBytes(path, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = pattern == Pattern.Gradient ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.mipmapEnabled = pattern != Pattern.Gradient;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = pattern == Pattern.Gradient ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
            importer.userData = "Family Portrait Stage 01 temporary procedural texture";
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static float WallpaperPixel(float u, float v)
        {
            float x = Mathf.Repeat(u * 4f, 1f) - 0.5f;
            float y = Mathf.Repeat(v * 3f + Mathf.Floor(u * 4f) * 0.5f, 1f) - 0.5f;
            float petal = Mathf.Abs(x) * 2.25f + Mathf.Abs(y) * 1.7f;
            return 0.68f - (Mathf.Abs(petal - 0.45f) < 0.075f ? 0.23f : 0f)
                - (Mathf.Abs(x) < 0.085f ? 0.12f : 0f);
        }

        private static float Photograph(float u, float v, bool alternate)
        {
            if (u < 0.06f || u > 0.94f || v < 0.08f || v > 0.92f)
                return 0.9f;

            for (int person = 0; person < (alternate ? 2 : 3); person++)
            {
                float x = alternate ? 0.33f + person * 0.32f : 0.25f + person * 0.25f;
                float head = 0.64f + (person == 1 ? 0.11f : 0f);
                if (Mathf.Pow((u - x) / 0.086f, 2f) + Mathf.Pow((v - head) / 0.15f, 2f) < 1f)
                    return 0.31f + 0.11f * person;
                if (v < head - 0.09f && Mathf.Abs(u - x) < 0.12f + (head - v) * 0.06f)
                    return 0.19f + 0.11f * person;
            }

            return 0.56f + v * 0.12f;
        }

        private static Mesh Lathe(string name, int sides, (float radius, float height)[] profile)
        {
            string path = $"{Root}/Art/Models/{name}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
                return existing;

            var vertices = new Vector3[(sides + 1) * profile.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[sides * (profile.Length - 1) * 6];
            int stride = sides + 1;
            int next = 0;
            for (int row = 0; row < profile.Length; row++)
            for (int side = 0; side <= sides; side++)
            {
                float turn = side / (float)sides;
                float angle = turn * 2f * Mathf.PI;
                int index = row * stride + side;
                vertices[index] = new Vector3(Mathf.Cos(angle) * profile[row].radius,
                    profile[row].height, Mathf.Sin(angle) * profile[row].radius);
                uv[index] = new Vector2(turn, row / (float)(profile.Length - 1));
                if (row == 0 || side == sides)
                    continue;

                triangles[next++] = index - stride;
                triangles[next++] = index;
                triangles[next++] = index + 1;
                triangles[next++] = index - stride;
                triangles[next++] = index + 1;
                triangles[next++] = index - stride + 1;
            }

            var mesh = new Mesh { name = name, vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
