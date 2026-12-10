using System;
using System.Collections.Generic;
using FamilyPortrait.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Characters
{
    // All geometry is additive on the gameplay rig. No replacement texture, mesh or animation.
    internal sealed class ExpansionCharacterLook
    {
        private readonly AdamMutationMounts mounts;
        private readonly Dictionary<string, GameObject> overlays = new(StringComparer.Ordinal);
        private static readonly (string id, AdamMutationSlot slot)[] Accessories =
        {
            ("damaged_eardrum", AdamMutationSlot.Head),
            ("pressure_point", AdamMutationSlot.Neck),
            ("dead_channel", AdamMutationSlot.Back),
            ("aftershock", AdamMutationSlot.LeftHand)
        };
        private static readonly Dictionary<Color32, Material> palette = new();
        private static Mesh box, shard, ghost;

        internal ExpansionCharacterLook(AdamMutationMounts mounts) => this.mounts = mounts;

        internal void Refresh(PlayerCombat player, ISet<string> previewIds)
        {
            if (mounts == null)
                return;
            foreach (var (id, slot) in Accessories)
            {
                bool shouldShow = previewIds != null ? previewIds.Contains(id) : player != null && player.OwnsItem(id);
                if (overlays.TryGetValue(id, out GameObject active))
                {
                    if (shouldShow && active != null)
                        continue;
                    if (active != null)
                    {
                        active.SetActive(false);
                        if (Application.isPlaying) UnityEngine.Object.Destroy(active);
                        else UnityEngine.Object.DestroyImmediate(active);
                    }
                    overlays.Remove(id);
                }
                if (!shouldShow || !mounts.TryGetMount(slot, out Transform mount) ||
                    !mounts.TryGetRestBasis(slot, out Quaternion rotation, out Vector3 scale))
                    continue;

                var node = new GameObject("Adam mutation · " + id);
                Transform visual = node.transform;
                visual.SetParent(mount, false);
                visual.localRotation = rotation;
                visual.localScale = scale;
                switch (id)
                {
                    case "damaged_eardrum": DrawEar(visual); break;
                    case "pressure_point": DrawThroat(visual); break;
                    case "dead_channel": DrawReceiver(visual); break;
                    case "aftershock": DrawWrist(visual); break;
                }
                if (visual.childCount > 0) overlays[id] = node;
                else if (Application.isPlaying) UnityEngine.Object.Destroy(node);
                else UnityEngine.Object.DestroyImmediate(node);
            }
        }

        internal void ListVisible(PlayerCombat player, List<string> destination)
        {
            if (player == null) return;
            foreach (var (id, _) in Accessories)
                if (overlays.TryGetValue(id, out GameObject visual) && visual != null &&
                    visual.activeSelf && player.OwnsItem(id))
                    destination.Add(id);
        }

        private static readonly Color32 Graphite = new(39, 43, 47, 255);
        private static readonly Color32 Steel = new(136, 155, 164, 255);
        private static readonly Color32 Linen = new(184, 177, 154, 255);
        private static readonly Color32 Oxide = new(159, 73, 52, 255);
        private static readonly Color32 DullSignal = new(126, 181, 164, 255);

        private static void DrawEar(Transform root)
        {
            // The brace is below and behind the left cup; Delay's opposite cup and
            // the front jaw mutations keep their own silhouette.
            Vector3 ear = new(-.163f, -.104f, -.028f);
            Piece(root, "Bent ear brace", Shard, ear, new(.061f, .113f, .097f), Graphite,
                Quaternion.Euler(12, -15, 5));
            for (int i = 0; i < 4; i++)
            {
                Vector3 at = ear + new Vector3(-.038f + i * .006f, -.034f + .022f * i, .008f);
                Piece(root, "Frayed linen strip", Box, at, new(.014f, .019f, .079f),
                    i % 2 == 0 ? Linen : Steel, Quaternion.Euler(20f - 9f * i, 9f, -21f + 10f * i));
            }
            Link(root, "Exposed copper", ear + new Vector3(-.044f, -.049f, .033f),
                ear + new Vector3(-.051f, -.105f, .053f), .015f, Oxide);
        }

        private static void DrawThroat(Transform root)
        {
            var left = new Vector3(-.080f, -.007f, .039f);
            var right = new Vector3(.080f, -.007f, .039f);
            Vector3 center = new(0f, -.018f, .103f);
            Link(root, "Left etched jaw", left, center, .033f, Graphite);
            Link(root, "Right etched jaw", center, right, .033f, Graphite);
            Piece(root, "Compression throat plate", Box, center + Vector3.forward * .01f,
                new(.072f, .048f, .026f), Steel, Quaternion.Euler(-9, 0, -4));
            for (int i = -1; i <= 1; i++)
                Piece(root, "Exposed pressure pin", Shard, center + new Vector3(.021f * i, .006f, .024f),
                    new(.014f, .031f, .017f), Oxide, Quaternion.Euler(12, 0, 0));
        }

        private static void DrawReceiver(Transform root)
        {
            Vector3 seat = new(.145f, .027f, -.052f);
            Piece(root, "Back receiver", Box, seat, new(.14f, .19f, .06f), Graphite,
                Quaternion.Euler(-6, 8, 12));
            for (int i = 0; i < 3; i++)
                Piece(root, "Scorched contacts", Box, seat + new Vector3(-.04f + .035f * i, .052f, -.036f),
                    new(.016f, .062f, .012f), Oxide, Quaternion.Euler(0, 0, 13));
            Vector3 bend = seat + new Vector3(.074f, .25f, -.025f);
            Vector3 tip = bend + new Vector3(.025f, .135f, -.05f);
            Link(root, "Crooked TV antenna", seat, bend, .019f, Steel);
            Link(root, "Loose upper antenna", bend, tip, .018f, Steel);
            Piece(root, "Dead dial at tip", Shard, tip, new(.05f, .052f, .044f), DullSignal, Quaternion.identity);
        }

        private static void DrawWrist(Transform root)
        {
            Piece(root, "Cracked solid wrist wrap", Shard, new Vector3(0f, .019f, -.013f),
                new(.103f, .117f, .122f), Graphite, Quaternion.identity);
            for (int i = -1; i <= 1; i++)
            {
                Vector3 start = new Vector3(i * .029f, -.018f, .041f);
                Vector3 tip = start + new Vector3(.014f * i, .071f - .013f * Mathf.Abs(i), .043f);
                Link(root, "Fractured splint", start, tip, .018f, i == 0 ? Oxide : Linen);
                Piece(root, "Split knuckle point", Shard, tip,
                    new(.027f, .048f, .041f), Steel, Quaternion.Euler(-22, 0, -20f * i));
            }
        }

        internal static Transform MakeShade(Transform parent, int silhouette)
        {
            var root = new GameObject("Spectral mask").transform;
            root.SetParent(parent, false);
            var ink = new Color32(52, 45, 70, 255);
            var wine = new Color32(104, 59, 113, 255);
            var ember = new Color32(218, 194, 237, 255);
            Vector3 size = silhouette switch
            {
                1 => new(.45f, .44f, .29f),
                2 => new(.29f, .56f, .31f),
                _ => new(.37f, .49f, .34f)
            };
            Piece(root, "Faceted shade shell", Ghost, Vector3.zero, size, ink, Quaternion.identity);
            for (int i = -1; i <= 1; i += 2)
            {
                var eye = new Vector3(i * size.x * .21f, .049f, size.z * .43f);
                Piece(root, "Dark eye socket", Box, eye, new(.088f, .061f, .013f), Graphite,
                    Quaternion.Euler(0, 0, i * 18f));
                Piece(root, "Pale ember", Shard, eye + Vector3.forward * .018f,
                    new(.046f, .023f, .026f), ember, Quaternion.Euler(0, 0, -i * 13f));
                var edge = new Vector3(i * size.x * .40f, .14f, -.022f);
                Piece(root, "Lifted torn edge", Shard, edge, new(.092f, .21f, .12f), wine,
                    Quaternion.Euler(14, 0, -i * (silhouette == 2 ? 18 : 30)));
                var tail = new Vector3(i * .068f, -.21f, -.026f + .028f * i);
                Piece(root, "Tapering ink fragment", Shard, tail, new(.069f, .231f, .08f), wine,
                    Quaternion.Euler(19, 0, i * 16));
            }
            return root;
        }

        private static Mesh Box => box ??= BeveledHardware();

        private static Mesh BeveledHardware()
        {
            // Eight clipped corners on each face, authored as flat facets to match
            // the other aged metal components and avoid a stock cube silhouette.
            var vertices = new Vector3[16];
            var faces = new System.Collections.Generic.List<int>(84);
            var perimeter = new[]
            {
                new Vector2(-.37f, -.5f), new Vector2(.35f, -.5f), new Vector2(.5f, -.34f),
                new Vector2(.5f, .34f), new Vector2(.37f, .5f), new Vector2(-.36f, .5f),
                new Vector2(-.5f, .33f), new Vector2(-.5f, -.35f)
            };
            for (int i = 0; i < 8; i++)
            {
                vertices[i] = new Vector3(perimeter[i].x, perimeter[i].y, -.5f);
                vertices[i + 8] = new Vector3(perimeter[i].x * .88f, perimeter[i].y * .89f, .5f);
                int next = (i + 1) & 7;
                faces.AddRange(new[] { i, next, i + 8, i + 8, next, next + 8 });
                if (i is > 0 and < 7)
                    faces.AddRange(new[] { 0, i, next, 8, i + 8, next + 8 });
            }
            return Polyhedron("Bent item hardware", vertices, faces.ToArray());
        }
        private static Mesh Shard => shard ??= Polyhedron("Angular splinter", new[]
        {
            new Vector3(0,.5f,0), new(-.5f,-.11f,0), new(0,-.08f,.5f),
            new(.5f,-.11f,0), new(0,-.17f,-.5f), new(0,-.5f,0)
        }, new[] {0,2,1, 0,3,2, 0,4,3, 0,1,4, 5,1,2, 5,2,3, 5,3,4, 5,4,1 });
        private static Mesh Ghost => ghost ??= Polyhedron("Hollow mask", new[]
        {
            new Vector3(0,.51f,-.09f), new(-.5f,.14f,.02f), new(-.27f,.26f,.39f),
            new(.28f,.22f,.40f), new(.50f,.12f,0), new(.20f,.22f,-.41f),
            new(-.19f,.17f,-.45f), new(0,-.43f,.04f), new(-.17f,-.18f,.31f),
            new(.21f,-.24f,.32f)
        }, new[] {0,2,1, 0,3,2, 0,4,3, 0,5,4, 0,6,5, 0,1,6,
            1,2,8, 2,3,8, 3,9,8, 3,4,9, 4,7,9, 4,5,7, 5,6,7, 6,1,7, 1,8,7, 8,9,7});

        private static Mesh Polyhedron(string name, Vector3[] source, int[] faces)
        {
            // Duplicate corners so the lighting keeps the desired angular silhouette.
            var vertices = new Vector3[faces.Length];
            var indices = new int[faces.Length];
            for (int i = 0; i < faces.Length; i += 3)
            {
                Vector3 a = source[faces[i]], b = source[faces[i + 1]], c = source[faces[i + 2]];
                bool reverse = Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f;
                vertices[i] = a;
                vertices[i + 1] = reverse ? c : b;
                vertices[i + 2] = reverse ? b : c;
                indices[i] = i; indices[i + 1] = i + 1; indices[i + 2] = i + 2;
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static void Link(Transform parent, string label, Vector3 a, Vector3 b, float width, Color32 color)
        {
            Vector3 delta = b - a;
            Piece(parent, label, Box, (a + b) * .5f, new Vector3(width, delta.magnitude, width),
                color, Quaternion.FromToRotation(Vector3.up, delta));
        }

        private static void Piece(Transform parent, string label, Mesh mesh, Vector3 position, Vector3 scale,
            Color32 color, Quaternion rotation)
        {
            if (!palette.TryGetValue(color, out Material material) || material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (shader == null) return;
                material = new Material(shader) { name = "Expansion · character pigment", color = color };
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .21f);
                palette[color] = material;
            }

            var piece = new GameObject(label);
            Transform t = piece.transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localRotation = rotation;
            t.localScale = scale;
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
