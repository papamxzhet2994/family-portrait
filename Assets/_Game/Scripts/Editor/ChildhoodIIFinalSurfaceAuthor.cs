using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Editor
{
    // Cosmetic cleanup of legacy placeholder geometry left next to the approved rug meshes.
    // The damp marks are a flat multiply-wear surface, not a second wall or a blocker.
    internal static class ChildhoodIIFinalSurfaceAuthor
    {
        private const string Rooms = "Assets/_Game/Floors/ChildhoodII/Rooms/";
        private const string Art = "Assets/_Game/Art/Environment/ChildhoodII/WornDetails/";
        private static readonly string[] Runners = {
            "ch2-crooked-gallery", "ch2-landing", "ch2-linen-canyon", "ch2-nursery-after", "ch2-unclaimed-gifts"
        };

        [MenuItem("Family Portrait/CHILDHOOD II/Fix obsolete fringe and damp marks")]
        public static void BakeAndApply()
        {
            for (int i = 0; i < 4; i++)
            {
                Mesh mesh = BuildDampMark(i);
                string path = Art + mesh.name + ".asset";
                Mesh old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (old)
                {
                    EditorUtility.CopySerialized(mesh, old);
                    UnityEngine.Object.DestroyImmediate(mesh);
                    EditorUtility.SetDirty(old);
                }
                else AssetDatabase.CreateAsset(mesh, path);
            }

            int hidden = 0;
            foreach (string roomId in Runners)
                EditRoom(roomId, room => hidden += HideObsoleteFringe(room));
            if (hidden != 25) throw new InvalidOperationException("Expected 25 legacy fringe placeholders, got " + hidden);

            EditRoom("ch2-television-tide", room =>
            {
                Transform[] marks = room.GetComponentsInChildren<Transform>(true)
                    .Where(t => t.name == "Waterline on the wall")
                    .OrderBy(t => t.localPosition.x).ToArray();
                if (marks.Length != 4) throw new InvalidOperationException("Expected four existing wall marks.");
                Material wear = AssetDatabase.LoadAssetAtPath<Material>(Art + "FP_WornSurface.mat");
                if (!wear) throw new InvalidOperationException("Missing approved surface-wear material.");
                for (int i = 0; i < marks.Length; i++)
                {
                    Transform t = marks[i];
                    EnsureCosmetic(t);
                    var f = t.GetComponent<MeshFilter>();
                    var r = t.GetComponent<MeshRenderer>();
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Art + "WallDampMark" + i + ".asset");
                    if (!f || !r || !mesh) throw new InvalidOperationException("Incomplete wall mark " + i);
                    f.sharedMesh = mesh;
                    r.sharedMaterial = wear;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
            });
            AssetDatabase.SaveAssets();
            Debug.Log("FP_CH2_FINAL_SURFACES fringe=25 damp=4");
        }

        // Called after the existing high-quality runner is installed; its fringe is already woven geometry.
        internal static int HideObsoleteFringe(GameObject room)
        {
            var threads = room.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name == "Frayed edge thread").ToArray();
            foreach (var t in threads)
            {
                EnsureCosmetic(t);
                var r = t.GetComponent<MeshRenderer>();
                if (!r || !t.GetComponent<MeshFilter>())
                    throw new InvalidOperationException("Unexpected legacy thread hierarchy.");
                r.enabled = false;
            }
            return threads.Length;
        }

        private static void EnsureCosmetic(Transform root)
        {
            if (root.GetComponentsInChildren<Collider>(true).Length != 0 ||
                root.GetComponentsInChildren<MonoBehaviour>(true).Length != 0 ||
                root.GetComponentsInChildren<Light>(true).Length != 0)
                throw new InvalidOperationException("Refusing to edit a gameplay object: " + root.name);
        }

        private static void EditRoom(string id, Action<GameObject> apply)
        {
            string path = Rooms + id + ".prefab";
            GameObject room = PrefabUtility.LoadPrefabContents(path);
            try
            {
                apply(room);
                if (!PrefabUtility.SaveAsPrefabAsset(room, path))
                    throw new InvalidOperationException("Could not save " + path);
            }
            finally { PrefabUtility.UnloadPrefabContents(room); }
        }

        private static Mesh BuildDampMark(int variant)
        {
            // The previous cube occupied [-.5,.5]. Put a single, gently irregular
            // feathered mesh on its original room-facing surface so we keep the wall contact.
            // Non-overlapping columns and ordered rows avoid double-multiply seams.
            const int columns = 49;
            const int rows = 4;
            var vertices = new Vector3[columns * rows];
            var colors = new Color[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(columns - 1) * (rows - 1) * 6];
            var random = new System.Random(761 + variant * 29);
            float phase = variant * 1.47f;
            for (int i = 0; i < columns; i++)
            {
                float t = (float)i / (columns - 1);
                float ripple = .045f * Mathf.Sin(t * 25f + phase) +
                    .026f * Mathf.Sin(t * 63f - phase) + .025f * ((float)random.NextDouble() - .5f);
                float drip = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 36f + phase)), 5f) * .17f;
                float fade = Mathf.Clamp01(Mathf.Min(t, 1f - t) / .12f);
                float[] heights = { -.25f - drip + ripple, -.09f + ripple, .075f + ripple, .29f + ripple };
                float[] opacity = { 0f, .20f + .07f * Mathf.Sin(t * 13f + phase),
                    .40f + .07f * Mathf.Cos(t * 21f - phase), 0f };
                for (int j = 0; j < rows; j++)
                {
                    int k = i * rows + j;
                    vertices[k] = new Vector3(t - .5f, heights[j], -.505f);
                    colors[k] = new Color(.26f, .235f, .15f, opacity[j] * fade);
                    uv[k] = new Vector2(t, j / 3f);
                }
            }
            int next = 0;
            for (int i = 0; i < columns - 1; i++)
            for (int j = 0; j < rows - 1; j++)
            {
                int a = i * rows + j, b = a + 1, c = a + rows, d = c + 1;
                triangles[next++] = a; triangles[next++] = b; triangles[next++] = d;
                triangles[next++] = a; triangles[next++] = d; triangles[next++] = c;
            }
            var result = new Mesh { name = "WallDampMark" + variant, vertices = vertices, colors = colors, uv = uv, triangles = triangles };
            result.RecalculateNormals();
            result.RecalculateTangents();
            result.RecalculateBounds();
            return result;
        }
    }
}
