using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace FamilyPortrait.Editor
{
    // One static mesh per projectile. Each island carries its pivot and a phase for break-up.
    internal static partial class BigMouthShotBuilder
    {
        private const string Root = "Assets/_Game/Art/Boss/BigMouth_";

        [MenuItem("Family Portrait/CHILDHOOD I/Собрать снаряды Большого Рта")]
        public static void Build()
        {
            var eye = new Sculpt();
            eye.BloodEye();
            eye.Save("BloodEye");
            var jaws = new Sculpt();
            jaws.Grin();
            jaws.Save("Grin");
            var crest = new Sculpt();
            crest.Rupture();
            crest.Save("Rupture");
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Family Portrait/CHILDHOOD I/Собрать глаз и фарфоровую улыбку")]
        public static void BuildClassicShots()
        {
            const string folder = "Assets/_Game/Floors/ChildhoodI/ClassicArt/";
            var eye = new Sculpt();
            eye.GlassEye();
            eye.Save("WatcherEye", folder);
            var smile = new Sculpt();
            smile.PorcelainSmile();
            smile.Save("MockerySmile", folder);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Family Portrait/Школа/Собрать объёмные снаряды пилота")]
        public static void BuildSchoolShots()
        {
            const string folder = "Assets/_Game/Floors/SchoolI/Resources/SchoolI/Enemies/";
            var smile = new Sculpt();
            smile.SchoolSmile();
            smile.Save("SchoolSmile", folder);
            var eye = new Sculpt();
            eye.GlassEye();
            eye.Outline(.115f);
            eye.Save("SchoolEye", folder);
            AssetDatabase.SaveAssets();
        }

        private sealed partial class Sculpt
        {
            private static readonly Color Ink = new(.026f, .005f, .009f);
            private static readonly Color Bone = new(.99f, .88f, .62f);
            private static readonly Color Blood = new(.68f, .032f, .014f);
            private static readonly Color Lip = new(.92f, .083f, .22f);
            private static readonly Color Pulp = new(.24f, .012f, .025f);
            private static readonly Color Amber = new(1f, .34f, .025f);
            private readonly List<Vector3> points = new();
            private readonly List<int> faces = new();
            private readonly List<Color32> colors = new();
            private readonly List<Vector4> motion = new();
            private readonly List<Vector4> pivots = new();
            private int island;

            // Sweep a closed, tapered cross-section along a curved spine. The two local
            // axes are parallel transported so that crooked roots and lips do not flip.
            private void Loft(int sides, int spans, System.Func<float, Vector3> spine,
                System.Func<float, Vector2> width, System.Func<float, Color> dye,
                float flex = 0, float gloss = .5f, float grain = .04f, float tint = 1f)
            {
                float id = ++island * 2.399963f;
                Vector3 pivot = spine(.5f);
                Vector3 axis = Vector3.right;
                int first = points.Count;
                for (int j = 0; j <= spans; j++)
                {
                    float t = j / (float)spans;
                    Vector3 center = spine(t);
                    var tangent = (spine(Min(1, t + .01f)) - spine(Max(0, t - .01f))).normalized;
                    if (Abs(Vector3.Dot(axis, tangent)) > .995f) axis = Vector3.up;
                    axis = Vector3.ProjectOnPlane(axis, tangent).normalized;
                    Vector3 depth = Vector3.Cross(axis, tangent);
                    var radius = width(t);
                    for (int k = 0; k < sides; k++)
                    {
                        float a = 2 * PI * k / sides + .17f;
                        float wrinkle = 1f + grain * Sin(k * 3.42f + t * 5.2f + id);
                        Vector3 ring = axis * (Cos(a) * radius.x) + depth * (Sin(a) * radius.y);
                        points.Add(center + ring * wrinkle);
                        colors.Add(dye(t) * (.93f + .07f * Cos(a + id)));
                        motion.Add(new Vector4(flex, gloss, t, tint));
                        pivots.Add(new Vector4(pivot.x, pivot.y, pivot.z, id));
                        if (j == 0) continue;
                        int index = first + (j-1) * sides + k;
                        int next = first + (j-1) * sides + (k+1) % sides;
                        Triangle(index, index + sides, next);
                        Triangle(next, index + sides, next + sides);
                    }
                }
                int last = first + spans * sides;
                for (int i = 1; i < sides - 1; i++)
                {
                    Triangle(first, first+i, first+i+1);
                    Triangle(last, last+i+1, last+i);
                }
            }

            private void Triangle(int a, int b, int c)
            {
                faces.Add(a);
                faces.Add(b);
                faces.Add(c);
            }

            private static Vector2 Round(float r) => new(r, r);

            internal void GlassEye()
            {
                var jade = new Color(.075f, .94f, .63f);
                var milk = new Color(.93f, 1f, .77f);
                // The pupil faces the overhead camera. Three torn nerves trail along the shot.
                Loft(16, 10, t => Vector3.up * (-.86f + 1.49f*t),
                    t => Round(.96f * Sqrt(1 - Pow(1.63f*t - .98f, 2))),
                    t => Color.Lerp(jade, milk, t), gloss: .88f);
                Loft(16, 8, t => Vector3.up * (.60f + .35f*t),
                    t => Round(.77f - .72f*t*t), t => t < .2f || t > .68f ? Ink : jade, gloss: 1f);
                Loft(7, 3, t => new Vector3(.21f, .9f + .11f*t, .16f),
                    t => Round(.14f-.09f*t), _ => Color.white, tint: 0);
                for (int i = -1; i <= 1; i++)
                {
                    int s = i;
                    Loft(6, 6, t => new Vector3(s*(.29f+.31f*t), -.1f+.18f*Sin(t*5+s),
                            -.51f-t*(1.55f-.58f*Abs(s))), t => Round(.23f-.21f*t),
                        t => Color.Lerp(Ink, jade, t), flex: 2);
                }
            }

            internal void PorcelainSmile()
            {
                var violet = new Color(.63f, .12f, .99f);
                // A crescent of chipped enamel with two long fangs, hinged on the purple gum.
                Loft(10, 12, t => new Vector3(2.12f*t-1.06f, 0, .38f-.94f*Pow(2*t-1,2)),
                    t => Round(.16f+.28f*Sin(PI*t)), t => Color.Lerp(Ink, violet, Sin(PI*t)), 1f);
                for (int i = -3; i <= 3; i++)
                {
                    float x = i*.294f;
                    float length = Abs(i)==2 ? 1.1f : .65f+.08f*Cos(13*x);
                    Loft(6, 5, t => new Vector3(x*(1-.18f*t), .21f+.24f*Sin(t*PI),
                            .43f-.85f*x*x-length*t), t => new Vector2(.171f,.26f)*(1-.9f*t*t),
                        t => Color.Lerp(violet, Bone, Clamp01(3*t)), -1f, .82f, .08f, .32f);
                }
            }

            internal void SchoolSmile()
            {
                PorcelainSmile();
                // A dark palate behind the moving row of teeth, with a folded tongue
                // protruding at the trailing edge. The jaw still hinges independently.
                Loft(16, 10, t => new Vector3(0, -.77f + 1.05f*t, -.12f),
                    t => new Vector2(1.02f,.93f) * Sqrt(Max(.004f,4*t*(1-t))),
                    t => Color.Lerp(Ink, new Color(.37f,.018f,.23f), t), gloss:.32f);
                for (int side = -1; side <= 1; side += 2)
                    Loft(8, 7, t => new Vector3(side*(.21f-.11f*t), .08f+.16f*Sin(t*PI), -.19f-.93f*t),
                        t => new Vector2(.27f,.15f)*(1-.83f*t*t), t => Color.Lerp(Pulp,Lip,t), gloss:.86f);
                Outline(.105f);
            }

            // Bake the inverted hull into the same submesh. Keep joint weights and
            // break-up pivots so the ink edge moves with each fragment in one draw.
            internal void Outline(float width)
            {
                int count = points.Count;
                var normals = new Vector3[count];
                int indices = faces.Count;
                for (int i = 0; i < indices; i += 3)
                {
                    int a = faces[i], b = faces[i+1], c = faces[i+2];
                    Vector3 n = Vector3.Cross(points[b]-points[a], points[c]-points[a]);
                    normals[a] += n;
                    normals[b] += n;
                    normals[c] += n;
                    Triangle(a+count, c+count, b+count);
                }
                for (int i = 0; i < count; ++i)
                {
                    points.Add(points[i] + normals[i].normalized * width);
                    colors.Add(Ink);
                    Vector4 joint = motion[i];
                    joint.w = -1f;
                    motion.Add(joint);
                    pivots.Add(pivots[i]);
                }
            }

            internal void BloodEye()
            {
                // A bruised sclera, sunken iris with concentric amber fibres and a black pupil.
                Loft(20, 12, t => Vector3.up * Lerp(-.91f, .68f, t),
                    t => Round(Sqrt(1f - Pow(Lerp(-.99f, .73f, t), 2)) * .96f),
                    t => Color.Lerp(Pulp, Color.Lerp(Blood, new Color(.99f,.64f,.43f), SmoothStep(0,1,t)),
                        SmoothStep(0,1,t*1.65f)), gloss: .93f, grain: .022f);
                Loft(20, 7, t => Vector3.up * (.65f + .258f * t), t => Round(.68f - .54f * t*t),
                    t => t < .21f ? Pulp : t < .35f ? Blood : t < .72f ? Amber : Ink,
                    gloss: 1f, grain: .025f);
                Loft(16, 4, t => Vector3.up * (.84f + .088f*t), t => Round(.345f - .30f*t*t),
                    _ => Ink, gloss: .76f, tint: 0);
                Loft(7, 4, t => new Vector3(-.18f,.89f+.088f*t,.16f), t => Round(.128f-.091f*t*t),
                    _ => Color.white, gloss: 1f, tint: 0);
                for (int i = 0; i < 10; ++i)
                {
                    float angle = 2.4f * i;
                    Loft(4, 7, t => {
                        float a = angle + .10f * Sin(11*t + angle);
                        float y = Lerp(-.65f, .55f + .16f * Cos(angle), t);
                        float r = .95f * Sqrt(1f - Pow(y/.94f,2));
                        return new Vector3(r*Cos(a),y,r*Sin(a));
                    }, t => Round(.066f - .05f*t), _ => Pulp, gloss: .43f);
                }
                for (int i = -1; i <= 1; i++)
                {
                    int s = i;
                    Loft(7, 7, t => new Vector3(s*(.29f + .16f*t) + .09f*Sin(t*6f+s),
                            -.26f + .21f*Cos(t*4+s), -.66f - t*(s == 0 ? 1.31f : .91f)),
                        t => Round(.024f + .22f*(1-t)), t => Color.Lerp(Blood,Pulp,t), 2f, .92f);
                }
            }

            internal void Grin()
            {
                // Two ridged lip arches and independent, inward-pointing rows of bad teeth.
                Loft(14, 6, t => Vector3.up * (-.55f + .52f*t),
                    t => new Vector2(.98f, .93f) * Sqrt(1-Pow(.97f*(1-t),2)), _ => Ink, tint: 0);
                Loft(10, 5, t => new Vector3(.06f*Sin(t*4f), -.04f + .17f*t, .13f - .57f*t),
                    t => new Vector2(.43f-.15f*t, .13f), t => Color.Lerp(Pulp,Lip,t), -1f,.96f);
                for (int side = -1; side <= 1; side += 2)
                {
                    int s = side;
                    Vector3 LipAt(float t) => new(-.98f*Cos(PI*t), .06f+s*.105f*Sin(PI*t),
                        s*.76f*Sin(PI*t));
                    Loft(9, 14, LipAt, t => new Vector2(.20f,.23f) * (.72f + .31f*Sin(PI*t)),
                        t => Color.Lerp(Pulp,Lip,Sin(PI*t)), s, .96f, .10f);
                    for (int j = 0; j < 7; ++j)
                    {
                        float u = .16f + .68f*j/6f;
                        Vector3 gum = LipAt(u);
                        Vector3 end = new(gum.x*.83f, .32f + .034f*Cos(j*9),
                            gum.z*(.33f+.16f*Sin(j*2.7f+s)));
                        float breadth = .127f + .026f*Cos(j*2.1f);
                        Loft(7, 4, t => Vector3.Lerp(gum,end,t) + Vector3.up*.088f*Sin(PI*t),
                            t => new Vector2(breadth,.124f) * (.69f + .31f*Sin(PI*t)),
                            t => Color.Lerp(Pulp, Bone, Clamp01(2.9f*t)), s, .62f,.09f,.16f);
                    }
                }
            }

            internal void Rupture()
            {
                // A moving crack of blackened parquet, a glowing gum and three hooked incisors.
                for (int i = 0; i < 7; ++i)
                {
                    float a = i * 2.4f;
                    Vector3 basePoint = new(.62f*Cos(a),-1.10f,.68f*Sin(a));
                    Vector3 point = new(.88f*Cos(a),-.28f + .18f*Cos(2*a),.71f*Sin(a)-.24f);
                    Loft(5, 3, t => Vector3.Lerp(basePoint,point,t),
                        t => new Vector2(.37f,.29f)*(1.08f-t*.57f),
                        t => Color.Lerp(Ink,new Color(.41f,.145f,.037f),t*t), 3f,.11f,.21f);
                }
                Loft(12, 4, t => Vector3.up * (-1.10f + .82f*t),
                    t => new Vector2(.93f,.81f) * (.81f+.25f*Sin(t*PI)),
                    t => Color.Lerp(Pulp,Amber,t), 3f,.71f);
                for (int i = -1; i <= 1; i++)
                {
                    int s = i;
                    Loft(7, 7, t => new Vector3(s*(.49f+.30f*t),-.67f + t*(s==0 ? 1.98f : 1.35f),
                        .26f + .39f*t - 1.04f*t*t - .28f*Abs(s)),
                        t => new Vector2(.36f,.42f)*(s==0 ? 1f : .73f)*(.99f-.90f*t*t),
                        t => t<.24f ? Color.Lerp(Blood,Amber,t*4) : Color.Lerp(Amber, Bone, Clamp01(t*2-.5f)),
                        3f,.55f,.13f,.62f);
                }
            }

            internal void Save(string name, string root = Root)
            {
                string path = root + name + ".asset";
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                bool create = !mesh;
                if (create) mesh = new Mesh { name = root == Root ? "BigMouth_" + name : name };
                else mesh.Clear();
                mesh.SetVertices(points);
                mesh.SetColors(colors);
                mesh.SetUVs(0, motion);
                mesh.SetUVs(1, pivots);
                mesh.SetTriangles(faces, 0);
                mesh.RecalculateNormals();
                if (create) AssetDatabase.CreateAsset(mesh, path);
                else EditorUtility.SetDirty(mesh);
            }
        }
    }
}
