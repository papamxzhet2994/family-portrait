using System;
using System.Collections.Generic;
using FamilyPortrait.Childhood;
using FamilyPortrait.Saving;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Characters
{
    /// <summary>A static illustration of the archived run's last Adam. Never reads or edits the live actor.</summary>
    internal sealed class AdamDossierPreview : IDisposable
    {
        private const int PortraitLayer = 30;
        private const int Width = 448;
        private const int Height = 300;
        private static readonly Vector3 PortraitOrigin = new(2048f, 64f, 2048f);
        private const string SourcePath = "AdamDossier/Source";
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private readonly List<Swatch> swatches = new();
        private readonly HashSet<string> equipped = new(StringComparer.Ordinal);
        private readonly List<string> keyParts = new();
        private AdamDossierSource source;
        private AdamMutationCatalog catalog;
        private ItemRewardCatalog items;
        private Texture2D portrait;
        private string textureKey, swatchKey;

        internal readonly struct Swatch
        {
            public string ItemId { get; }
            public string Name { get; }
            public Color Color { get; }
            public Sprite Icon { get; }

            internal Swatch(string itemId, string name, Color color, Sprite icon)
            {
                ItemId = itemId;
                Name = name;
                Color = color;
                Icon = icon;
            }
        }

        public Texture GetTexture(RunReport report)
        {
            if (report == null) return null;
            string key = Select(report);
            if (textureKey == key) return portrait;
            ReleaseTexture();
            textureKey = key;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
                GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset)
                return null;

            source ??= Resources.Load<AdamDossierSource>(SourcePath);
            if (source == null || source.actor == null || source.openingBody == null ||
                source.openingSurface == null || source.shader == null || !source.shader.isSupported)
                return null;

            try { portrait = Render(); }
            catch (Exception ex) { Debug.LogWarning("Adam dossier portrait unavailable: " + ex.Message); }
            return portrait;
        }

        public IReadOnlyList<Swatch> GetSwatches(RunReport report)
        {
            if (report == null) return Array.Empty<Swatch>();
            string key = Select(report);
            if (swatchKey == key) return swatches;
            swatchKey = key;
            swatches.Clear();
            if (catalog == null) return swatches;

            items ??= Resources.Load<ItemRewardCatalog>(ItemRewardCatalog.ResourcePath);
            foreach (var entry in catalog.Entries)
            {
                if (!equipped.Contains(entry.itemId)) continue;
                // The live look chooses one visual per slot; still keep an entry for a
                // skin atlas or morph that isn't excluded by a mount conflict.
                if (entry.visual != null && entry.skinMarks == AdamSkinMarks.None &&
                    string.IsNullOrEmpty(entry.shape) && !WinsSlot(entry))
                    continue;

                CatalogPickup pickup = null;
                if (items != null)
                    foreach (var candidate in items.Entries())
                        if (candidate != null && candidate.ItemId == entry.itemId)
                        {
                            pickup = candidate;
                            break;
                        }

                swatches.Add(new Swatch(entry.itemId, pickup != null ? pickup.ItemName : SwatchName(entry.itemId),
                    SwatchColor(entry), pickup != null ? pickup.Icon : null));
            }
            return swatches;
        }

        public void Draw(RunReport report, Vector2 size)
        {
            if (report == null) return;
            Rect card = GUILayoutUtility.GetRect(size.x, size.y);
            Texture texture = Event.current.type == EventType.Repaint ? GetTexture(report) : portrait;
            if (texture != null)
            {
                GUI.DrawTexture(card, texture, ScaleMode.ScaleToFit, true);
                return;
            }

            var marks = GetSwatches(report);
            if (marks.Count == 0)
            {
                GUI.Label(card, "Без видимых мутаций");
                return;
            }
            float height = Mathf.Min(23f, size.y / marks.Count);
            Rect part = new(card.x + 3f, card.y, 13f, Mathf.Min(13f, height));
            Color previous = GUI.color;
            foreach (var mark in marks)
            {
                if (mark.Icon != null)
                {
                    Rect uv = mark.Icon.rect;
                    uv.x /= mark.Icon.texture.width;
                    uv.y /= mark.Icon.texture.height;
                    uv.width /= mark.Icon.texture.width;
                    uv.height /= mark.Icon.texture.height;
                    GUI.DrawTextureWithTexCoords(part, mark.Icon.texture, uv, true);
                }
                else
                {
                    GUI.color = mark.Color;
                    GUI.DrawTexture(part, Texture2D.whiteTexture);
                    GUI.color = previous;
                }
                GUI.Label(new Rect(card.x + 23f, part.y - 3f, card.width - 26f, height + 4f), mark.Name);
                part.y += height;
            }
        }

        private string Select(RunReport report)
        {
            catalog ??= Resources.Load<AdamMutationCatalog>(AdamMutationCatalog.ResourcePath);
            equipped.Clear();
            keyParts.Clear();
            if (catalog != null)
            {
                var history = report.mutationIds;
                // Early/incomplete journals saved the complete item set but no dedicated visuals.
                if (history == null || history.Length == 0) history = report.itemIds;
                if (history != null)
                    foreach (var entry in catalog.Entries)
                        if (!string.IsNullOrEmpty(entry.itemId) &&
                            !(report.build?.giftSpent == true && entry.hideAfterGiftSpent) &&
                            Array.IndexOf(history, entry.itemId) >= 0 && equipped.Add(entry.itemId))
                            keyParts.Add(entry.itemId);
            }
            keyParts.Sort(StringComparer.Ordinal);
            return string.Join("|", keyParts);
        }

        private bool WinsSlot(AdamMutationCatalog.Entry entry)
        {
            foreach (var other in catalog.Entries)
                if (other.visual != null && other.slot == entry.slot && equipped.Contains(other.itemId) &&
                    (other.priority > entry.priority || other.priority == entry.priority &&
                        string.CompareOrdinal(other.itemId, entry.itemId) < 0))
                    return false;
            return true;
        }

        private Texture2D Render()
        {
            // Inactive source keeps every gameplay script and audio component asleep.
            var pose = new GameObject("Adam dossier source") { hideFlags = HideFlags.HideAndDontSave };
            pose.SetActive(false);
            var stage = new GameObject("Adam dossier still") { hideFlags = HideFlags.HideAndDontSave };
            stage.transform.position = PortraitOrigin;
            stage.SetActive(false);
            var owned = new List<Object>();
            RenderTexture target = null;
            try
            {
                var copy = Object.Instantiate(source.actor, pose.transform, false);
                var rig = copy.GetComponentInChildren<HeroRig>(true);
                var mounts = copy.GetComponentInChildren<AdamMutationMounts>(true);
                if (rig == null || rig.Face == null || mounts == null) return null;

                rig.Face.sharedMesh = source.openingBody;
                rig.Face.sharedMaterial = source.openingSurface;
                rig.Face.localBounds = source.openingBody.bounds;
                // Mirror Childhood's old actor: its neck headset mesh is disabled in-scene.
                rig.SetHeadphonesVisible(false);
                if (source.idle != null) source.idle.SampleAnimation(copy, 0f);
                new AdamRunMutationLook(mounts).Refresh(null, equipped);

                var properties = new MaterialPropertyBlock();
                foreach (var renderer in copy.GetComponentsInChildren<Renderer>(true))
                {
                    if (!renderer.enabled || renderer.forceRenderingOff || !ActiveBelow(renderer.transform, copy.transform))
                        continue;
                    Mesh mesh;
                    if (renderer is SkinnedMeshRenderer skinned)
                    {
                        if (skinned.sharedMesh == null) continue;
                        mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
                        owned.Add(mesh);
                        skinned.BakeMesh(mesh, false);
                    }
                    else if (renderer is MeshRenderer && renderer.TryGetComponent(out MeshFilter filter))
                        mesh = filter.sharedMesh;
                    else
                        continue;
                    if (mesh == null || mesh.vertexCount == 0) continue;

                    var model = new GameObject(renderer.name) { layer = PortraitLayer };
                    model.transform.SetParent(stage.transform, false);
                    var original = renderer.transform;
                    model.transform.localPosition = original.position;
                    model.transform.localRotation = original.rotation;
                    model.transform.localScale = original.lossyScale;
                    model.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var display = model.AddComponent<MeshRenderer>();
                    display.shadowCastingMode = ShadowCastingMode.Off;
                    display.receiveShadows = false;
                    display.lightProbeUsage = LightProbeUsage.Off;
                    display.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        var originalMaterial = materials[i];
                        if (originalMaterial == null) continue;
                        var neutral = new Material(source.shader) { hideFlags = HideFlags.HideAndDontSave };
                        owned.Add(neutral);
                        renderer.GetPropertyBlock(properties, i);
                        Texture atlas = properties.GetTexture(BaseMap);
                        if (atlas == null && originalMaterial.HasProperty(BaseMap))
                            atlas = originalMaterial.GetTexture(BaseMap);
                        neutral.SetTexture(BaseMap, atlas != null ? atlas : Texture2D.whiteTexture);
                        if (originalMaterial.HasProperty(BaseColor))
                            neutral.SetColor(BaseColor, originalMaterial.GetColor(BaseColor));
                        if (originalMaterial.HasProperty("_AlphaClip") && originalMaterial.GetFloat("_AlphaClip") > .5f)
                            neutral.SetFloat("_Cutoff", originalMaterial.GetFloat("_Cutoff"));
                        materials[i] = neutral;
                    }
                    display.sharedMaterials = materials;
                }

                if (stage.transform.childCount == 0) return null;
                var cameraObject = new GameObject("Portrait camera") { layer = PortraitLayer };
                cameraObject.transform.SetParent(stage.transform, false);
                var camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false;
                Vector3 face = rig.TryGetSocket(HeroSocket.Face, out var faceSocket)
                    ? faceSocket.position : Vector3.up * 1.53f;
                Vector3 facing = rig.TryGetSocket(HeroSocket.Back, out var back) &&
                    rig.TryGetSocket(HeroSocket.Chest, out var chest)
                    ? Vector3.ProjectOnPlane(chest.position - back.position, Vector3.up) : copy.transform.forward;
                if (facing.sqrMagnitude < .0001f) facing = copy.transform.forward;
                facing = Quaternion.AngleAxis(-15f, Vector3.up) * facing.normalized;
                Vector3 center = PortraitOrigin + face - .35f * Vector3.up;
                camera.transform.position = center + facing * 3.6f + .38f * Vector3.up;
                camera.transform.LookAt(center);
                camera.orthographic = true;
                camera.orthographicSize = .68f;
                camera.aspect = (float)Width / Height;
                camera.nearClipPlane = .05f;
                camera.farClipPlane = 8f;
                camera.cullingMask = 1 << PortraitLayer;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
                camera.useOcclusionCulling = false;
                camera.allowHDR = false;
                camera.allowMSAA = false;
                var options = camera.GetUniversalAdditionalCameraData();
                options.renderPostProcessing = false;
                options.renderShadows = false;
                options.volumeLayerMask = 0;

                target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32)
                {
                    name = "Adam dossier portrait", hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
                };
                if (!target.Create()) return null;

                stage.SetActive(true);
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request)) return null;
                RenderPipeline.SubmitRenderRequest(camera, request);
                return Snapshot(target);
            }
            finally
            {
                stage.SetActive(false);
                Destroy(stage);
                Destroy(pose);
                foreach (var value in owned) Destroy(value);
                if (target != null)
                {
                    target.Release();
                    Destroy(target);
                }
            }
        }

        private static Texture2D Snapshot(RenderTexture target)
        {
            // Validate that a portrait was actually drawn. Unsupported render paths and
            // inactive skinning shouldn't hide the useful asset-based fallback.
            var result = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave, name = "Adam dossier still",
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            RenderTexture previous = RenderTexture.active;
            bool keep = false;
            try
            {
                RenderTexture.active = target;
                result.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                int covered = 0;
                for (int y = 16; y < target.height; y += 16)
                    for (int x = 16; x < target.width; x += 16)
                    {
                        Color pixel = result.GetPixel(x, y);
                        if (pixel.a > .2f && pixel.maxColorComponent > .08f)
                            covered++;
                    }
                if (covered < 8) return null;
                result.Apply(false, true);
                keep = true;
                return result;
            }
            finally
            {
                RenderTexture.active = previous;
                if (!keep) Destroy(result);
            }
        }

        private static bool ActiveBelow(Transform node, Transform root)
        {
            for (; node != null; node = node.parent)
            {
                if (node == root) return true;
                if (!node.gameObject.activeSelf) return false;
            }
            return false;
        }

        private static Color SwatchColor(AdamMutationCatalog.Entry entry)
        {
            var renderer = entry.visual != null ? entry.visual.GetComponentInChildren<Renderer>(true) : null;
            var material = renderer != null ? renderer.sharedMaterial : null;
            if (material != null && material.HasProperty(BaseColor))
                return material.GetColor(BaseColor);
            // Representative tones of the authored atlas marks (both use the same old base atlas).
            return entry.skinMarks == AdamSkinMarks.Mute ? new Color(.57f, .43f, .54f) :
                entry.skinMarks == AdamSkinMarks.ScreamInside ? new Color(.60f, .30f, .25f) : new Color(.70f, .57f, .43f);
        }

        private static string SwatchName(string itemId) => itemId switch
        {
            "broken_microphone" => "Сломанный микрофон",
            "distortion" => "Искажение",
            "sister_gift" => "Подарок Сони",
            "fuzz" => "Фузз",
            "broken_jaw" => "Сломанная челюсть",
            "delay" => "Задержка",
            "mute" => "Немой",
            "screaming_inside" => "Крик внутри",
            _ => itemId
        };

        public void Dispose()
        {
            ReleaseTexture();
            textureKey = swatchKey = null;
            swatches.Clear();
            equipped.Clear();
            keyParts.Clear();
        }

        private void ReleaseTexture()
        {
            if (portrait == null) return;
            Destroy(portrait);
            portrait = null;
        }

        private static void Destroy(Object value)
        {
            if (Application.isPlaying) Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }
    }
}
