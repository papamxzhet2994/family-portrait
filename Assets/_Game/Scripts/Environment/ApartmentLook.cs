using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    // One shared library for both floors. Each room keeps its own lights and renderer overrides.
    public sealed class ApartmentLook : ScriptableObject
    {
        [Serializable]
        public sealed class Scheme
        {
            public string room;
            public Material paper;
            public Texture2D window;
            public Color daylight, lamp;
            public Vector3 source;
            public Vector2 focus;
            public float exposure;
            public Mesh hanging;
        }

        public RoomLightRig rig;
        public ChildhoodInterior interior;
        public Material oak, linoleum, terrazzo, tile, cement, walnut, ash, ornaments, shade;
        public Mesh cornice, pulls, drawers;
        public Scheme[] rooms;

        [Serializable]
        public sealed class NightLighting
        {
            [Range(0, 3)] public float moonlight = 1.9f;
            [Range(0, 2)] public float ceilingFill = .42f;
            [Range(0, 3)] public float lamps = 1.65f;
            [Range(0, 2)] public float scattering = 1f;
            [Range(0, 2)] public float windowDepth = 1f;
        }

        [Header("Детство I · свет в квартире")]
        public NightLighting night = new();

        public RoomLightRig Apply(Transform room, string id, Vector2 dimensions, Light fill, Transform hero) =>
            ApplyInterior(room, id, dimensions, fill, hero, false);

        public RoomLightRig ApplyShaped(Transform room, string id, Vector2 dimensions, Light fill, Transform hero,
            ReadOnlySpan<Vector4> cutouts) =>
            ApplyInterior(room, id, dimensions, fill, hero, true, cutouts);

        private RoomLightRig ApplyInterior(Transform room, string id, Vector2 dimensions, Light fill, Transform hero,
            bool shapedInterior, ReadOnlySpan<Vector4> cutouts = default)
        {
            // The school uses the same optical rig but never the apartment's
            // wall, hardware, ornaments or furniture-footprint authoring pass.
            if (id != null && id.StartsWith("school1-", StringComparison.Ordinal))
            {
                SchoolWallHardware.Apply(room, id, dimensions, shapedInterior || room.name.Contains("-shape", StringComparison.Ordinal));
                return ApplySchool(room, id, dimensions, fill, hero, cutouts);
            }
            Scheme scheme = Array.Find(rooms, item => item.room == id);
            if (scheme == null) return null;
            bool start = id == "bedroom";
            if (start && room.GetComponentInChildren<RoomLightRig>(true) is RoomLightRig existing)
            {
                existing.gameObject.SetActive(true);
                existing.FilmTime(-1);
                existing.ConfigureFill(fill, hero);
                return existing;
            }
            Vector3 center = Vector3.zero;
            var surfaces = room.GetComponentsInChildren<MeshRenderer>(true);
            if (start)
            {
                foreach (var surface in surfaces)
                    if (surface.sharedMaterial && surface.sharedMaterial.name == "Bedroom · Oak strip floor")
                    {
                        center = room.InverseTransformPoint(surface.bounds.center);
                        center.y = 0;
                        break;
                    }
            }

            bool upstairs = id.StartsWith("ch2-", StringComparison.Ordinal);
            bool useNight = !upstairs && !id.EndsWith("-arena", StringComparison.Ordinal);
            var fixtures = room.GetComponentsInChildren<Light>(true);
            var lights = Instantiate(rig, room, false);
            lights.transform.localPosition = center;
            // The distorted apartment has a separate lighting balance. Bosses keep
            // their deliberately staged arenas, and the first-floor night rig is unchanged.
            bool distortedInterior = upstairs && id is not ("ch2-puppet-master" or "ch2-other-me" or "ch2-uninvited");
            lights.Arrange(scheme, dimensions, start, useNight ? night : null, fixtures, distortedInterior);
            if (!start && !upstairs) lights.AlignChildhoodWindow(room, dimensions, useNight);
            lights.DressFloor(id, dimensions, cutouts);
            lights.ConfigureFill(fill, hero);

            if (shapedInterior) lights.GroundShapedFurniture(room, surfaces, shade, cutouts, distortedInterior);
            else lights.GroundFurniture(room, surfaces, shade, distortedInterior);
            var slots = new List<Material>(4);
            foreach (MeshRenderer surface in surfaces)
            {
                if (!surface.enabled || !surface.gameObject.activeSelf) continue;
                string label = surface.name;
                bool wall = label is "WallStraight Mesh" or "WallWithDoor Mesh";
                bool floor = label == "FloorTile Mesh";
                bool wood = label is "TallWardrobe" or "Sideboard" or "DrawerChest" or "ToyTrunk" or
                    "OpenBookcase" or "ShoeBench" or "KitchenSpindleChair" or "WritingDesk" or
                    "StereoSpeaker" or "Wardrobe Mesh" or "Desk Mesh" or "Chair Mesh" or
                    "Door Mesh" or "DoorFrame Mesh" or "Baseboard Mesh" or "Bed Mesh";
                if (!wall && !floor && !wood && !upstairs) continue;
                surface.GetSharedMaterials(slots);
                bool changed = false;
                for (int i = 0; i < slots.Count; ++i)
                {
                    var current = slots[i];
                    if (!current) continue;
                    Material next = null;
                    bool authoredDistortion = distortedInterior && current.name is
                        ("Torn silver wallpaper" or "Wet hallway plaster" or "Discoloured bath tile");
                    if (wall && i == 1 && !authoredDistortion) next = scheme.paper;
                    else if (floor && i == 1) next = current.name switch
                    {
                        "Stage04 Floor HallLinoleum" => linoleum,
                        "Stage04 Floor ColdConcrete" => cement,
                        "Stage04 Floor MutedMosaic" => terrazzo,
                        "Stage04 Floor WashroomTile" => tile,
                        "Stage04 Floor BedroomParquet" => oak,
                        _ => null // Retain the distorted floor textures upstairs.
                    };
                    else if (wood && current.name == "Household") next = walnut;
                    else if (current.name == "Washed ash veneer") next = ash;
                    if (!next) continue;
                    slots[i] = next;
                    changed = true;
                }
                if (changed) surface.SetSharedMaterials(slots);
                if (label is "TallWardrobe" or "DrawerChest" or "Sideboard")
                    Hardware(surface, label == "TallWardrobe");
            }
            // A corner-void interior has its own recessed wall dressing. The
            // rectangular north cornice/hanging would float across a cutout.
            if (!start && !shapedInterior) DressWall(room, surfaces, scheme, dimensions);
            if (id == "ch2-static-archive") AccentArchiveReceivers(room);
            return lights;
        }

        // Real authored phosphor sources only: the existing local reading point
        // remains in place. No extra light, material instance, shadow, or
        // animation is added, and the gameplay boss receiver is excluded.
        private static void AccentArchiveReceivers(Transform room)
        {
            Transform set = room.Find("Authored set");
            if (!set) return;
            var screens = new List<MeshRenderer>(4);
            for (int i = 1; i <= 4; i++)
            {
                Transform receiver = set.Find("Fitted archive CRT " + i);
                if (!receiver || !receiver.gameObject.activeSelf) return;
                MeshRenderer chosen = null;
                foreach (var draw in receiver.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (draw.name != "ScreenGlass" || !draw.enabled || !draw.gameObject.activeSelf) continue;
                    Material material = draw.sharedMaterial;
                    if (!material || material.name != "FP_CH2_ArchiveCRT_Glass" ||
                        !material.IsKeywordEnabled("_EMISSION") || !material.HasProperty("_EmissionColor") || chosen)
                        return; // Do not partially update an altered set.
                    chosen = draw;
                }
                if (!chosen) return;
                screens.Add(chosen);
            }
            int emissionId = Shader.PropertyToID("_EmissionColor");
            var block = new MaterialPropertyBlock();
            foreach (var screen in screens)
            {
                screen.GetPropertyBlock(block);
                Color emission = screen.sharedMaterial.GetColor(emissionId);
                block.SetColor(emissionId,new Color(emission.r*1.20f,emission.g*1.20f,emission.b*1.20f,emission.a));
                screen.SetPropertyBlock(block);
            }
        }

        private RoomLightRig ApplySchool(Transform room, string id, Vector2 dimensions, Light fill, Transform hero,
            ReadOnlySpan<Vector4> cutouts)
        {
            if (!rig) return null;
            var existing = room.GetComponentInChildren<RoomLightRig>(true);
            if (existing)
            {
                existing.ConfigureFill(fill, hero);
                if (!cutouts.IsEmpty) existing.DressFloor(id, dimensions, cutouts);
                existing.GroundSchoolFurniture(room, shade);
                return existing;
            }
            var fixtures = room.GetComponentsInChildren<Light>(true);
            var scheme = SchoolInteriorLighting.VolumeScheme(this, id, fixtures);
            if (scheme == null) return null;
            var lights = Instantiate(rig, room, false);
            lights.transform.localPosition = Vector3.zero;
            lights.Arrange(scheme, dimensions, false, null, fixtures, schoolInterior: true);
            lights.DressFloor(id, dimensions, cutouts);
            SchoolInteriorLighting.RetireFluorescentSpills(fixtures);
            lights.ConfigureFill(fill, hero);
            // The school room mesh is baked into one renderer, so its per-prop
            // contact footprints are authored separately from that huge AABB.
            lights.GroundSchoolFurniture(room, shade);
            return lights;
        }

        private void Hardware(MeshRenderer surface, bool wardrobe)
        {
            // Derive the front from the oriented mesh, including yawed versions of a prop.
            Transform pivot = surface.transform;
            Bounds local = surface.localBounds;
            Vector3 extent = Vector3.Scale(local.size, pivot.lossyScale);
            // Stage 04 FBXs are Z-up with the fronts along local +Y.
            Vector3 normal = pivot.TransformDirection(Vector3.up);
            Vector3 front = surface.bounds.center + normal * (Mathf.Abs(extent.y) * .5f + .012f);
            var grip = Detail(pivot, wardrobe ? pulls : drawers);
            grip.SetPositionAndRotation(front, Quaternion.LookRotation(-normal));
            grip.localScale = new Vector3(Mathf.Abs(local.size.x), Mathf.Abs(local.size.z), 1 / Mathf.Abs(pivot.lossyScale.y));
        }

        private void DressWall(Transform room, MeshRenderer[] surfaces, Scheme scheme, Vector2 size)
        {
            float depth = size.y * .5f;
            float half = size.x * .5f;
            float side = scheme.source.x > 0 ? -1 : 1;
            var reliefSpans = RoomRelief.SecondFloorWallArtKeepouts(scheme.room,size,Array.Empty<Vector4>());
            for (int i = -1; i <= 1; i += 2)
            {
                var rail = Detail(room, cornice);
                rail.localPosition = new Vector3(i*(half+1)*.5f, 2.92f, depth-.045f);
                rail.localScale = new Vector3(half-1, 1, 1);
            }
            // The chosen span must be identical to the authored first-fit search. Fetch each
            // renderer's world bounds only once, not once for every attempted span.
            var occupiedBounds = new List<Bounds>(surfaces.Length);
            foreach (var surface in surfaces)
            {
                if (!surface.enabled) continue;
                string name = surface.name;
                if (name.StartsWith("Wall", StringComparison.Ordinal) || name == "Baseboard Mesh") continue;
                occupiedBounds.Add(surface.bounds);
            }
            // Pick an unoccupied span after variant props and resized shells have been placed.
            for (int pass = 0; pass < 2; ++pass, side = -side)
            for (float x = 2.2f; x < half-.96f; x += .55f)
            {
                Vector3 point = new(side*x, 2.52f, depth-.1f);
                var localSpace = new Bounds(point + Vector3.down*.5f, new Vector3(1.82f,1.33f,.32f));
                // The original first-fit hanging remains, but not on top of a second-floor niche.
                bool reliefConflict=false;
                foreach(var span in reliefSpans)if(span.Intersects(localSpace)){reliefConflict=true;break;}
                if(reliefConflict)continue;
                var space = new Bounds(room.TransformPoint(localSpace.center), localSpace.size);
                bool occupied = false;
                foreach (Bounds bounds in occupiedBounds)
                {
                    if (!bounds.Intersects(space)) continue;
                    occupied = true;
                    break;
                }
                if (occupied) continue;
                Detail(room, scheme.hanging).localPosition = point;
                return;
            }
        }

        private Transform Detail(Transform parent, Mesh mesh)
        {
            var obj = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = ornaments;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return obj.transform;
        }
    }
}
