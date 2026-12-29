using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace FamilyPortrait.Editor
{
    internal static partial class BigMouthShotBuilder
    {
        [MenuItem("Family Portrait/Школа/Собрать атаки Дежурного")]
        public static void BuildDutyStrikes()
        {
            const string folder = "Assets/_Game/Floors/SchoolI/Resources/SchoolI/Enemies/";
            var rulers = new Sculpt();
            rulers.DutyRulers();
            rulers.Save("DutyRulers", folder);
            var compass = new Sculpt();
            compass.DutyCompass();
            compass.Save("DutyCompass", folder);
            AssetDatabase.SaveAssets();
        }

        private sealed partial class Sculpt
        {
            // Existing strike shader channels. Both tools share the lunge clock,
            // committed direction and contact radius, with one submesh each.
            private const int Hinge = 5, Crumb = 7, Thrust = 12;

            internal void DutyRulers()
            {
                var maple = new Color(.98f, .73f, .38f);
                var walnut = new Color(.38f, .14f, .046f);
                for (int side = -1; side <= 1; side += 2)
                {
                    int joint = side * Hinge;
                    var heel = new Vector3(.61f * side, 0, -.19f);
                    var tip = new Vector3(.31f * side, 0, .91f);
                    Vector3 axis = (tip - heel).normalized;
                    Vector3 outside = Cross(up, axis) * side;
                    Vector3 Face(float t) => Vector3.Lerp(heel, tip, t) + up * .053f;
                    ToolBar(heel, tip, .222f, .10f, maple, walnut, joint, .22f);
                    // Burnt graduation marks, a red ten and a chipped lacquer cap.
                    for (int k = 0; k <= 10; k++)
                    {
                        Vector3 at = Face(.23f + .065f * k) + outside * .083f;
                        bool major = k % 5 == 0;
                        ToolStrip(at, at - outside * (major ? .146f : .072f), major ? .032f : .019f,
                            k == 10 ? Blood : Ink, joint);
                    }
                    ToolStrip(Face(.20f) - outside * .071f, Face(.91f) - outside * .076f,
                        .009f, walnut, joint);
                    ToolBar(tip - axis * .066f, tip + axis * .004f, .229f, .108f, Blood, walnut, joint, .44f);
                    Rivet(Face(.114f), .074f, joint);
                }

                // A short, irregular fan of chalk. No particle objects or random state.
                for (int k = -3; k <= 3; k++)
                {
                    var at = new Vector3(.158f * k, -.10f, .86f - .029f * k * k);
                    Vector3 axis = Radial(k * 2.4f);
                    Loft(5, 2, t => at + axis * (.12f * t - .06f),
                        t => Round(.038f - .019f * t), t => Color.Lerp(Bone, Color.white, t),
                        Crumb, .08f, .31f);
                }
            }

            internal void DutyCompass()
            {
                var steel = new Color(.68f, .84f, .93f);
                var blued = new Color(.11f, .22f, .28f);
                // Reverse the hinges so the legs spread as the central needle extends.
                for (int side = -1; side <= 1; side += 2)
                {
                    int joint = -side * Hinge;
                    var root = new Vector3(.078f * side, 0, .012f);
                    var foot = new Vector3(.39f * side, 0, .638f);
                    Vector3 axis = (foot - root).normalized;
                    ToolBar(root, foot, .158f, .112f, steel, blued, joint, .94f);
                    ToolStrip(root + axis * .16f + up * .059f, foot - axis * .11f + up * .059f,
                        .039f, blued, joint);
                    Loft(10, 4, t => foot + axis * (.14f * t - .083f),
                        t => Round(.103f - .011f * Sin(PI * t)),
                        t => t == .5f ? blued : Brass, joint, .88f, .01f);
                    Rivet(foot + up * .09f, .060f, joint);
                    // Mismatched ends, one sharpened lacquer pencil and one steel point.
                    Loft(8, 6, t => foot + axis * (.05f + .19f * t),
                        t => Round(.005f + (side < 0 ? .076f : .056f) * (1f - t * t)),
                        t => side > 0 ? steel : t < .47f ? Blood : t < .8f ? Bone : Ink,
                        joint, .89f, .012f);
                }
                ToolBar(back * .34f, forward * .084f, .162f, .16f, Blood, Ink, 0, .49f);
                Rivet(up * .069f, .176f, 0);
                Loft(10, 9, t => forward * (.06f + .875f * t) + up * .031f,
                    t => Round(.004f + .074f * (1f - t * t)),
                    t => t < .36f ? blued : t < .58f ? Brass : Color.white, Thrust, .99f, .005f);
            }

            private void Rivet(Vector3 center, float radius, int joint)
            {
                Loft(12, 4, t => center + up * (radius * (.67f * t - .17f)),
                    t => Round(radius * (1 - .18f * t * t)),
                    t => t < .34f ? Ink : Brass, joint, .89f, .008f);
                Vector3 head = center + up * (.5f * radius);
                Bead(head, radius * .55f, radius * .23f, Bone, joint);
                Vector3 slot = Radial(.49f) * (radius * .43f);
                head += up * (radius * .24f);
                ToolStrip(head - slot, head + slot, .15f * radius, Ink, joint);
            }

            // Bevelled stock, with separate normals for each face so the narrow
            // polished edge still catches the key light from the gameplay camera.
            private void ToolBar(Vector3 a, Vector3 b, float width, float height, Color top,
                Color side, int joint, float gloss)
            {
                Vector3 across = Cross(up, b - a).normalized;
                float x = width * .5f, y = height * .5f, cut = y * .44f;
                Vector3 Corner(float u, float v) => across * u + up * v;
                Vector3[] edge =
                {
                    Corner(-x + cut, -y), Corner(x - cut, -y), Corner(x, -y + cut), Corner(x, y - cut),
                    Corner(x - cut, y), Corner(-x + cut, y), Corner(-x, y - cut), Corner(-x, -y + cut)
                };
                for (int i = 0; i < edge.Length; i++)
                {
                    Vector3 p = edge[i], q = edge[(i + 1) % edge.Length];
                    Color dye = i == 4 ? top : i == 3 || i == 5 ? Color.Lerp(top, Color.white, .45f) : side;
                    ToolQuad(a + p, a + q, b + q, b + p, dye, joint, gloss);
                }
                for (int i = 1; i < 7; i += 2)
                {
                    ToolQuad(a + edge[0], a + edge[i + 2], a + edge[i + 1], a + edge[i], side, joint, gloss);
                    ToolQuad(b + edge[0], b + edge[i], b + edge[i + 1], b + edge[i + 2], side, joint, gloss);
                }
            }

            private void ToolStrip(Vector3 a, Vector3 b, float width, Color dye, int joint)
            {
                Vector3 d = Cross(up, b - a).normalized * (.5f * width);
                ToolQuad(a - d, b - d, b + d, a + d, dye, joint, .09f);
            }

            private void ToolQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color dye, int joint, float gloss)
            {
                int first = points.Count;
                Vector3 center = (a + c) * .5f;
                var pivot = new Vector4(center.x, center.y, center.z, ++island * 2.399963f);
                points.Add(a);
                points.Add(b);
                points.Add(c);
                points.Add(d);
                for (int i = 0; i < 4; i++)
                {
                    colors.Add(dye);
                    motion.Add(new Vector4(joint, gloss, 0, 1));
                    pivots.Add(pivot);
                }
                Triangle(first, first + 1, first + 2);
                Triangle(first, first + 2, first + 3);
            }
        }
    }
}
