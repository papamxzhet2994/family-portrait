using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Cinematics
{
    // The original transforms remain the owners of animation, lights,
    // collision, crib/CRT state, and destructible glass.
    internal sealed class BedroomDressing : IDisposable
    {
        private const string Path = "FamilyAlbumCut/Bedroom/";

        [Serializable]
        internal struct Furniture
        {
            public Transform anchor;
            public string model;
            public Vector3 offset;
            public Renderer[] replaceOnly;
        }

        [Serializable]
        internal struct Finish
        {
            public Renderer surface;
            public string material;
        }

        private readonly Dictionary<string, Material> palette = new(StringComparer.Ordinal);
        private readonly List<GameObject> instances = new();
        private readonly List<(Renderer renderer, bool visible)> originals = new();
        private readonly List<(Renderer renderer, Material material)> finishes = new();
        private readonly List<(BoxCollider collider, Vector3 center, Vector3 size)> adjustedColliders = new();
        private readonly Dictionary<Renderer, MeshRenderer[]> cutaways = new();

        internal BedroomDressing(Furniture[] furniture, Finish[] surfaces)
        {
            foreach (var piece in furniture)
                Fit(piece);
            foreach (var finish in surfaces)
            {
                if (!finish.surface) continue;
                var material = finish.material == "Wall"
                    ? WallpaperFor(finish.surface.bounds)
                    : Surface(finish.material);
                if (!material) continue;
                finishes.Add((finish.surface, finish.surface.sharedMaterial));
                finish.surface.sharedMaterial = material;
            }
        }

        private void Fit(Furniture piece)
        {
            if (!piece.anchor || string.IsNullOrEmpty(piece.model)) return;
            var model = Resources.Load<GameObject>(Path + piece.model);
            if (!model) return; // Leave the original visible in an incomplete checkout.

            // These are the only renderers we're allowed to hide. Do not disable the
            // old object: a Timeline activation track can still own the anchor.
            var old = piece.replaceOnly is { Length: > 0 } ? piece.replaceOnly :
                piece.anchor.GetComponentsInChildren<Renderer>(true);
            var view = Object.Instantiate(model, piece.anchor, false);
            var renderers = view.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0) { Object.Destroy(view); return; }

            foreach (var renderer in renderers)
            {
                int split = renderer.name.IndexOf("__", StringComparison.Ordinal);
                if (split < 0) continue;
                var material = Surface(renderer.name.Substring(0, split));
                if (material) renderer.sharedMaterial = material;
            }

            var orientation = view.transform;
            // Undo the placeholder's uniform or non-uniform sizing, but not its
            // positioning/rotation. Models are authored in real room metres.
            Vector3 scale = piece.anchor.lossyScale;
            static float Reciprocal(float value) => Mathf.Abs(value) > .0001f ? 1f / value : 1f;
            orientation.localScale = Vector3.Scale(orientation.localScale,
                new(Reciprocal(scale.x), Reciprocal(scale.y), Reciprocal(scale.z)));
            orientation.localPosition = piece.anchor.InverseTransformVector(piece.anchor.rotation * piece.offset);
            view.name = "Bedroom authored / " + piece.model;
            instances.Add(view);
            if (piece.model == "VeneerWardrobe")
                FitWardrobeCollider(piece.anchor, renderers);
            foreach (var renderer in old)
            {
                if (!renderer) continue;
                originals.Add((renderer, renderer.enabled));
                cutaways[renderer] = renderers;
                renderer.enabled = false;
            }
        }

        private void FitWardrobeCollider(Transform anchor, MeshRenderer[] renderers)
        {
            if (!anchor.TryGetComponent<BoxCollider>(out var solid)) return;
            Vector3 min = Vector3.one * float.PositiveInfinity;
            Vector3 max = Vector3.one * float.NegativeInfinity;
            foreach (var renderer in renderers)
            {
                if (!renderer.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) continue;
                if (!renderer.sharedMaterial || renderer.sharedMaterial.name != "OwnerVeneerWardrobe") continue;
                Bounds bounds = filter.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 local = new((corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                        (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                        (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                    Vector3 point = anchor.InverseTransformPoint(filter.transform.TransformPoint(local));
                    min = Vector3.Min(min, point);
                    max = Vector3.Max(max, point);
                }
            }
            if (float.IsInfinity(min.x)) return;
            // Keep the existing collider and its layer; narrow only this
            // room's copy so empty space beside the cabinet is walkable.
            adjustedColliders.Add((solid, solid.center, solid.size));
            solid.center = (min + max) * .5f;
            solid.size = max - min + Vector3.one * .006f;
        }

        internal void AddAlbumProp(string modelName,Transform parent,Vector3 at,float yaw)
        {
            var asset=Resources.Load<GameObject>(Path+modelName);
            if(!asset)return;
            var prop=Object.Instantiate(asset,parent,false);
            prop.transform.SetLocalPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
            foreach(var renderer in prop.GetComponentsInChildren<MeshRenderer>())
            {
                int split=renderer.name.IndexOf("__",StringComparison.Ordinal);
                if(split<0)continue;
                var material=Surface(renderer.name.Substring(0,split));
                if(material)renderer.sharedMaterial=material;
            }
        }

        internal void Frame(Renderer source, bool hidden)
        {
            if (!source || !cutaways.TryGetValue(source, out var matching)) return;
            foreach (var renderer in matching)
                if (renderer) renderer.forceRenderingOff = hidden;
        }

        private Material WallpaperFor(Bounds wall)
        {
            var template = Surface("Wall");
            if (!template) return null;
            // Keep the print in room metres, including the narrow wall strips
            // beside/above the door. A single UV repeat would stretch those.
            Vector2 size = new(Mathf.Max(wall.size.x, wall.size.z), wall.size.y);
            var key = FormattableString.Invariant($"Wallpaper {size.x:F3} x {size.y:F3} at {wall.min.y:F3}");
            if (palette.TryGetValue(key, out var cached)) return cached;
            var material = new Material(template) {name = "Bedroom / " + key};
            Vector2 scale = new(size.x / 1.48f, size.y / 1.30f);
            material.mainTextureScale = scale;
            material.SetTextureScale("_BumpMap", scale);
            // Old lining paper was hung starting at the floor, not the top
            // of each wall segment (notably the panel above the door).
            Vector2 offset = new(0, wall.min.y / 1.30f);
            material.mainTextureOffset = offset;
            material.SetTextureOffset("_BumpMap", offset);
            palette.Add(key, material);
            return material;
        }

        private Material Surface(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (palette.TryGetValue(name, out var prior)) return prior;
            var (color, texture, normal, smooth, metal, tile) = name switch
            {
                "Beech" => ("#B38B5E","Veneer","Veneer",.41f,0f,1f),
                "Walnut" => ("#735440","Veneer","Veneer",.37f,0f,1f),
                "Edge" => ("#9C714C","Veneer","Veneer",.54f,0f,1f),
                "Dark" => ("#53575A","Enamel","Enamel",.34f,0f,1f),
                "PcCase" => ("#343A41","Enamel","Enamel",.40f,.12f,1f),
                "PcTrim" => ("#515A64","Enamel","Enamel",.51f,.28f,1f),
                "PcScreen" => ("#202830","Enamel","",.27f,0f,1f),
                "PcFabric" => ("#303944","Cloth","Cloth",.08f,0f,1f),
                "PcKeys" => ("#444A54","Enamel","Enamel",.17f,0f,1f),
                "PcMark" => ("#A9AAA2","Enamel","Enamel",.20f,0f,1f),
                "ClockDigits" => ("#D7674C","Enamel","Enamel",.45f,0f,1f),
                "Cream" => ("#C0B8A0","Enamel","Enamel",.44f,0f,1f),
                "Ivory" => ("#D6C9A3","Enamel","Enamel",.43f,0f,1f),
                "Sage" => ("#798B7F","Enamel","Enamel",.53f,0f,1f),
                "Steel" => ("#998D7A","Enamel","Enamel",.53f,.68f,1f),
                "Bronze" => ("#AD8957","Enamel","Enamel",.55f,.61f,1f),
                "Blue" => ("#596A76","Cloth","Cloth",.13f,0f,1f),
                "Curtain" => ("#B6A588","Cloth","Cloth",.12f,0f,1f),
                "Rust" => ("#AC624E","Enamel","Enamel",.28f,0f,1f),
                "Paper" => ("#CFC0A0","Cloth","Cloth",.16f,0f,1f),
                "DeskPaint" => ("#FFFFFF","DeskOilPaint","Enamel",.38f,0f,1f),
                "CabinetPaint" => ("#FFFFFF","CabinetOilPaint","Enamel",.33f,0f,1f),
                "PleatedShade" => ("#D4B385","Cloth","",.10f,0f,1f),
                "ShadeBinding" => ("#92664C","Cloth","Cloth",.15f,0f,1f),
                "Maroon" => ("#FFFFFF","LampMaroon","Enamel",.55f,.08f,1f),
                "Score" => ("#FFFFFF","ScorePaper","Cloth",.12f,0f,1f),
                "WornRed" => ("#946560","Cloth","Cloth",.14f,0f,1f),
                "Wool" => ("#596961","Cloth","Cloth",.10f,0f,1f),
                "WoolSeam" => ("#737B64","Cloth","Cloth",.12f,0f,1f),
                "Formica" => ("#A17C55","Veneer","Veneer",.55f,0f,1f),
                "Runner" => ("#FFFFFF","Runner","Cloth",.07f,0f,1f),
                "Glass" => ("#35434D","Enamel","Enamel",.76f,.19f,1f),
                "Lamp" => ("#EAC58D","Enamel","Enamel",.45f,0f,1f),
                "Wall" => ("#FFFFFF","Wallpaper","Wallpaper",.19f,0f,1f),
                "Ceiling" => ("#B9B2A4","Plaster","Plaster",.18f,0f,1.7f),
                "Linoleum" => ("#999287","Lino","Lino",.41f,0f,3.8f),
                _ => ("#FFFFFF","Enamel","Enamel",.38f,0f,1f),
            };
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (!shader) return null;
            ColorUtility.TryParseHtmlString(color, out var tint);
            var surface = new Material(shader) {name = "Bedroom / " + name};
            surface.color = tint;
            surface.mainTexture = Resources.Load<Texture2D>(Path + texture);
            surface.mainTextureScale = Vector2.one * tile;
            surface.SetFloat("_Smoothness", smooth);
            surface.SetFloat("_Metallic", metal);
            var bump = string.IsNullOrEmpty(normal) ? null : Resources.Load<Texture2D>(Path + normal + "Normal");
            if (bump)
            {
                surface.SetTexture("_BumpMap", bump);
                surface.SetTextureScale("_BumpMap", Vector2.one * tile);
                surface.SetFloat("_BumpScale", .55f);
                surface.EnableKeyword("_NORMALMAP");
            }
            if (name is "PleatedShade" or "PcScreen")
            {
                // Linen and the anti-glare display keep broad light, not a sharp point glint.
                surface.SetFloat("_SpecularHighlights", 0);
                surface.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                surface.SetFloat("_EnvironmentReflections", 0);
                surface.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            }
            if (name is "Lamp" or "PleatedShade" or "ClockDigits")
            {
                surface.EnableKeyword("_EMISSION");
                surface.SetColor("_EmissionColor", tint * (name == "PleatedShade" ? .07f : .24f));
            }
            palette.Add(name, surface);
            return surface;
        }

        public void Dispose()
        {
            foreach (var (renderer, material) in finishes)
                if (renderer) renderer.sharedMaterial = material;
            foreach (var (renderer, visible) in originals)
                if (renderer) renderer.enabled = visible;
            foreach (var (collider, center, size) in adjustedColliders)
                if (collider) { collider.center = center; collider.size = size; }
            foreach (var instance in instances)
                if (instance) { instance.SetActive(false); Object.Destroy(instance); }
            foreach (var material in palette.Values)
                if (material) Object.Destroy(material);
        }
    }

    // Owned by SharedBedroom, not the Intro scene. A seek or a camera cut changes
    // neither the displayed model nor its materials. Gameplay keeps these objects.
    internal sealed class BedroomDoorDressing : IDisposable
    {
        private readonly IntroAlbumHeroProps styling;
        private readonly Transform roomLever, hallLever, hinge, hardware;
        private readonly Transform[] models;
        private readonly (Renderer renderer, bool visible)[] old;

        internal Transform RoomPlate { get; }
        internal Transform HallPlate { get; }
        internal int ModelCount => styling.ModelCount;

        internal static BedroomDoorDressing TryCreate(Transform bedroom, Transform hinge, Transform hardware)
        {
            if (!bedroom || !hinge || !hardware || !hinge.Find("Walnut door slab")) return null;
            return new BedroomDoorDressing(bedroom, hinge, hardware);
        }

        private BedroomDoorDressing(Transform bedroom, Transform hinge, Transform hardware)
        {
            this.hinge = hinge;
            this.hardware = hardware;
            var frame = bedroom.Cast<Transform>().Where(n=>n.name.StartsWith("Door frame ",StringComparison.Ordinal));
            old = hinge.GetComponentsInChildren<Renderer>(true)
                .Concat(frame.SelectMany(n=>n.GetComponentsInChildren<Renderer>(true)))
                .Distinct().Select(r=>(r,r.enabled)).ToArray();
            styling = new IntroAlbumHeroProps(bedroom);
            Transform Add(string asset, Transform parent, string title)
            {
                var t = styling.Spawn(asset,parent);
                t.name = "Bedroom authored / " + title;
                return t;
            }
            var leaf = Add("BedroomDoorLeaf",hinge,"Door leaf");
            var surround = Add("BedroomDoorSurround",bedroom,"Door surround");
            surround.localPosition = new Vector3(8.31f,0,0);
            RoomPlate = Add("PatinaLock",hinge,"Room escutcheon");
            HallPlate = Add("PatinaLock",hinge,"Hall escutcheon");
            PlacePlates();
            RoomPlate.localRotation = Quaternion.Euler(0,90,0);
            HallPlate.localRotation = Quaternion.Euler(0,-90,0);
            roomLever = IntroAlbumHeroProps.ArticulateLever(RoomPlate,"Bedroom lever spindle");
            hallLever = IntroAlbumHeroProps.ArticulateLever(HallPlate,"Hall lever spindle",mirrored:true);
            models = new[]{leaf,surround,RoomPlate,HallPlate};
            foreach (var (renderer, _) in old)
                renderer.enabled = false;
        }

        private void PlacePlates()
        {
            if (!hinge || !hardware || !RoomPlate || !HallPlate) return;
            Vector3 spindle = hinge.InverseTransformPoint(hardware.position) - Vector3.up * .030f;
            RoomPlate.localPosition = spindle + Vector3.right * .052f;
            HallPlate.localPosition = spindle - Vector3.right * .052f;
        }

        internal void Press(float fraction)
        {
            PlacePlates();
            // The imported grip extends along the plate's positive X on the room side.
            var pose = Quaternion.AngleAxis(-23 * fraction, Vector3.forward);
            if (roomLever) roomLever.localRotation = pose;
            if (hallLever) hallLever.localRotation = Quaternion.Inverse(pose);
        }

        public void Dispose()
        {
            foreach (var (renderer, visible) in old)
                if (renderer) renderer.enabled = visible;
            foreach (var model in models)
                if (model) { model.gameObject.SetActive(false); Object.Destroy(model.gameObject); }
            styling.Dispose();
        }
    }
}
