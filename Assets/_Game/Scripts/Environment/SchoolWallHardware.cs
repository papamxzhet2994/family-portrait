using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    // Original, non-interactive school hardware. The rear surface is the existing
    // wall panel (not the door plane). Nothing extends into the walkable cross.
    public sealed class SchoolWallHardware : MonoBehaviour
    {
        private Mesh generated;
        private const string Marker = "School - period wall hardware";

        public static void Apply(Transform room, string id, Vector2 dimensions, bool shaped = false)
        {
            if (!room || shaped || !TryPlacement(id, dimensions, out var position, out var bell))
                return;
            if (room.Find(Marker)) return;

            MeshRenderer source = null;
            foreach (var renderer in room.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer.name == "School architecture and furniture") { source = renderer; break; }
            if (!source) return;
            // Keep the palette, normal maps and wear consistent with the baked models.
            var installed = source.sharedMaterials;
            var materials = new Material[3];
            string[] names = { "enamel", "metal", "ink" };
            for (int i = 0; i < names.Length; i++)
            {
                materials[i] = Array.Find(installed, m => m && m.name == names[i]);
                if (!materials[i]) return;
            }

            var geometry = new Builder();
            if (bell) BuildBell(geometry); else BuildSpeaker(geometry);
            Mesh mesh = geometry.Finish(bell ? "School steel lesson bell" : "School enamel PA speaker");
            var child = new GameObject(Marker);
            child.layer = source.gameObject.layer;
            child.transform.SetParent(room, false);
            child.transform.localPosition = position;
            child.AddComponent<SchoolWallHardware>().generated = mesh;
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            var target = child.AddComponent<MeshRenderer>();
            target.sharedMaterials = materials;
            target.shadowCastingMode = ShadowCastingMode.On;
            target.receiveShadows = true;
        }

        // Deliberately opt in only to layouts whose existing north-wall
        // details were measured. Never normalize props by room aspect ratio.
        public static bool TryPlacement(string id, Vector2 size, out Vector3 position, out bool bell)
        {
            position = default;
            bell = false;
            if (id == null) return false;
            bool standard = Mathf.Abs(size.x - 16f) < .02f && Mathf.Abs(size.y - 12f) < .02f;
            bool wide = Mathf.Abs(size.x - 20f) < .02f && Mathf.Abs(size.y - 8.5f) < .02f;
            if (id.EndsWith("-format", StringComparison.Ordinal)) id = id.Substring(0, id.Length - 7);
            float x;
            if (standard)
            {
                switch (id)
                {
                    case "school1-classroom":
                    case "school1-two-blackboards":
                    case "school1-computer-lab":
                    case "school1-biology":
                    case "school1-chemistry":
                        x = 2.42f;
                        break;
                    case "school1-long-corridor":
                    case "school1-glass-corridor":
                    case "school1-returning-corridor":
                    case "school1-vestibule":
                        x = -2.35f;
                        bell = true;
                        break;
                    default: return false;
                }
            }
            else if (wide)
            {
                switch (id)
                {
                    case "school1-long-corridor": x = 5.99f; break;
                    case "school1-glass-corridor": x = -2.70f; break;
                    default: return false;
                }
                bell = true;
            }
            else return false;
            // Room-format authoring keeps the painted upper wall at 5.804*D/12,
            // with a .034 m recess. The legacy panel is at 5.778 +/- .007.
            position = new Vector3(x, 1.99f, standard ? 5.769f : 5.804f * size.y / 12f - .041f);
            return true;
        }

        private void OnDestroy()
        {
            if (!generated) return;
            if (Application.isPlaying) Destroy(generated); else DestroyImmediate(generated);
        }

        private static void BuildSpeaker(Builder b)
        {
            // Rounded pressed enamel housing, separate dark recessed acoustic grille,
            // tilted louvre surfaces, mounting screws and porcelain cable terminal.
            b.Prism(0, -.34f, 0f, .34f, .43f, .045f, .003f, -.146f);
            b.Prism(1, -.313f, .026f, .313f, .407f, .038f, -.147f, -.166f);
            b.Prism(2, -.278f, .067f, .278f, .338f, .024f, -.166f, -.171f);
            for (int i = 0; i < 9; i++)
            {
                float y = .085f + i * .027f;
                b.Prism(0, -.263f, y, .263f, y + .011f, .009f, -.172f, -.185f);
            }
            foreach (float x in new[] { -.283f, .283f })
                foreach (float y in new[] { .052f, .38f })
                    Screw(b, x, y, -.167f, .012f);
            b.Prism(1, -.057f, .375f, .057f, .393f, .006f, -.169f, -.176f);
            b.Prism(0, -.054f, .44f, .054f, .474f, .006f, .003f, -.045f);
            b.Prism(2, -.008f, .429f, .008f, .445f, .003f, -.015f, -.024f);
        }

        private static void BuildBell(Builder b)
        {
            // A school lesson bell: cast wall plate, distinct flared gong shell,
            // dark annulus, central bolt, electromagnetic hammer and inlet trunk.
            b.Prism(0, -.19f, .015f, .19f, .435f, .032f, .003f, -.077f);
            b.Disc(2, 0f, .275f, -.077f, .176f, -.102f, .176f, false);
            b.Disc(1, 0f, .275f, -.102f, .176f, -.133f, .168f, false);
            b.Disc(1, 0f, .275f, -.133f, .168f, -.195f, .118f, false);
            b.Disc(1, 0f, .275f, -.195f, .118f, -.216f, .046f);
            b.Disc(0, 0f, .275f, -.217f, .043f, -.235f, .035f);
            Screw(b, 0f, .275f, -.236f, .017f);
            b.Prism(2, -.071f, .035f, .071f, .087f, .009f, -.077f, -.151f);
            b.Prism(1, -.009f, .082f, .009f, .114f, .004f, -.143f, -.166f);
            b.Disc(1, 0f, .112f, -.143f, .018f, -.176f, .018f);
            foreach (float x in new[] { -.155f, .155f })
                Screw(b, x, .054f, -.078f, .012f);
            b.Prism(2, -.013f, .436f, .013f, .474f, .004f, .003f, -.027f);
            b.Prism(0, -.039f, .445f, .039f, .457f, .003f, -.028f, -.036f);
        }

        private static void Screw(Builder b, float x, float y, float z, float r)
        {
            b.Disc(1, x, y, z, r, z - .007f, r * .88f);
            b.Prism(2, x-r*.58f, y-.0015f, x+r*.58f, y+.0015f, .001f, z-.0075f, z-.009f);
        }

        // Face winding and supplied normals agree; clockwise as seen from the exterior
        // in Unity's left-handed camera coordinates.
        // Independent face vertices provide sharp folds; radial gong facets are
        // small enough to read as rolled metal from the gameplay camera.
        private sealed class Builder
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<Vector3> normals = new List<Vector3>();
            readonly List<int>[] indices = { new List<int>(), new List<int>(), new List<int>() };

            public void Prism(int mat, float l, float b, float r, float t, float cut, float back, float front)
            {
                cut = Mathf.Min(cut, .45f * Mathf.Min(r-l,t-b));
                Vector2[] outline = { new Vector2(l+cut,b), new Vector2(r-cut,b), new Vector2(r,b+cut),
                    new Vector2(r,t-cut), new Vector2(r-cut,t), new Vector2(l+cut,t),
                    new Vector2(l,t-cut), new Vector2(l,b+cut) };
                Ring(mat, (l+r)*.5f, (b+t)*.5f, outline, outline, back, front, true);
            }

            public void Disc(int mat, float x, float y, float back, float radius, float front, float frontRadius, bool cap = true)
            {
                const int sides = 32;
                var a = new Vector2[sides];
                var b = new Vector2[sides];
                for (int i = 0; i < sides; i++)
                {
                    float angle = 2f * Mathf.PI * i / sides;
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    a[i] = new Vector2(x,y)+direction*radius;
                    b[i] = new Vector2(x,y)+direction*frontRadius;
                }
                Ring(mat,x,y,a,b,back,front,false);
                // Only close exposed outward faces. Contiguous profile sections
                // share a rim, without internal cap triangles.
                if (cap) for (int i=0; i<sides; i++)
                    Face(mat, new Vector3(x,y,front), V(b[(i+1)%sides],front), V(b[i],front));
            }

            private static Vector3 V(Vector2 p,float z) => new Vector3(p.x,p.y,z);
            private void Ring(int mat, float x, float y, Vector2[] back, Vector2[] front, float z0,float z1,bool cap)
            {
                for (int i=0; i<back.Length; i++)
                {
                    int j=(i+1)%back.Length;
                    Face(mat,V(back[i],z0),V(front[i],z1),V(front[j],z1),V(back[j],z0));
                    if (cap)
                    {
                        Face(mat,new Vector3(x,y,z0),V(back[i],z0),V(back[j],z0));
                        Face(mat,new Vector3(x,y,z1),V(front[j],z1),V(front[i],z1));
                    }
                }
            }
            private void Face(int mat, params Vector3[] p)
            {
                int first=vertices.Count;
                vertices.AddRange(p);
                // Project by dominant face axis; keep a common 1m scale on
                // baked PBR textures instead of stretching each screw face.
                Vector3 n = Vector3.Cross(p[1]-p[0],p[2]-p[0]);
                for (int i=0; i<p.Length; i++)
                {
                    Vector3 q=p[i];
                    // Vector3.normalized returns zero for tiny but valid screw faces.
                    normals.Add(n / Mathf.Sqrt(Mathf.Max(1e-20f, n.sqrMagnitude)));
                    uv.Add(Mathf.Abs(n.z)>=Mathf.Max(Mathf.Abs(n.x),Mathf.Abs(n.y)) ? new Vector2(q.x,q.y) :
                        Mathf.Abs(n.x)>Mathf.Abs(n.y) ? new Vector2(q.z,q.y) : new Vector2(q.x,q.z));
                }
                for (int i=1; i<p.Length-1; i++)
                { indices[mat].Add(first);indices[mat].Add(first+i);indices[mat].Add(first+i+1); }
            }

            public Mesh Finish(string name)
            {
                var mesh = new Mesh { name=name, hideFlags=HideFlags.DontSave };
                mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.SetNormals(normals); mesh.subMeshCount=3;
                for (int i=0;i<3;i++) mesh.SetTriangles(indices[i],i);
                mesh.RecalculateTangents(); mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
