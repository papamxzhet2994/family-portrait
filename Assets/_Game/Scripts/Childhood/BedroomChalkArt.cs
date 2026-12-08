using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    // Five hand-drawn floor pictograms. Meshes face +Z so the caller can lay them flat.
    internal static class BedroomChalkArt
    {
        internal static Mesh Build(int kind)
        {
            var art = new Drawing(unchecked(9173u + 757u * (uint)kind));
            switch (kind)
            {
                case 0: // Walking: crooked four-way arrows with two small heel marks.
                    art.Line(.025f, 0, -.40f, 0, -.20f, .013f, -.06f);
                    art.Line(.025f, -.11f, -.29f, .002f, -.41f, .107f, -.30f);
                    art.Line(.026f, .006f, .06f, -.006f, .23f, -.021f, .41f);
                    art.Line(.025f, -.136f, .283f, -.019f, .42f, .099f, .309f);
                    art.Line(.027f, -.071f, -.011f, -.221f, .009f, -.419f, .009f);
                    art.Line(.023f, -.302f, -.107f, -.425f, .008f, -.313f, .117f);
                    art.Line(.024f, .073f, .004f, .257f, -.005f, .426f, .012f);
                    art.Line(.025f, .311f, .119f, .428f, .012f, .318f, -.104f);
                    art.Line(.020f, -.04f, .014f, -.022f, .042f);
                    art.Line(.018f, .027f, -.045f, .049f, -.028f);
                    break;
                case 1: // Scream: teeth, an open mouth and waves pointing toward a crosshair.
                    art.Loop(.031f, -.456f, .007f, -.386f, .125f, -.295f, .139f, -.164f, .080f,
                        -.075f, .03f, -.187f, -.077f, -.295f, -.122f, -.411f, -.078f);
                    art.Line(.018f, -.39f, .085f, -.317f, .045f, -.242f, .062f, -.159f, .073f);
                    art.Line(.017f, -.35f, -.099f, -.298f, -.056f, -.222f, -.071f);
                    art.Line(.025f, -.015f, .153f, .054f, .073f, .061f, .002f, .037f, -.082f, -.003f, -.138f);
                    art.Line(.026f, .094f, .246f, .170f, .140f, .194f, .021f, .17f, -.113f, .11f, -.204f);
                    art.Line(.020f, .282f, .015f, .351f, .016f);
                    art.Line(.020f, .411f, .015f, .461f, .022f);
                    art.Line(.019f, .381f, -.080f, .381f, -.013f);
                    art.Line(.019f, .378f, .048f, .376f, .107f);
                    break;
                case 2: // Active object: press a raised switch, with two excited chalk ticks.
                    art.Loop(.029f, -.349f, -.232f, -.309f, -.097f, -.117f, -.073f,
                        .253f, -.078f, .324f, -.195f, .278f, -.283f, -.267f, -.282f);
                    art.Line(.025f, -.334f, -.205f, -.125f, -.206f, .111f, -.214f, .308f, -.191f);
                    art.Line(.030f, -.153f, -.073f, -.132f, .027f, -.059f, .063f,
                        .068f, .072f, .148f, .037f, .176f, -.076f);
                    art.Line(.027f, -.32f, .247f, -.226f, .353f, -.157f, .371f, -.101f, .336f,
                        -.113f, .289f, -.181f, .224f, -.081f, .252f, .079f, .218f,
                        .121f, .18f, .095f, .145f, -.106f, .147f, -.222f, .112f, -.309f, .139f);
                    art.Line(.019f, .217f, .178f, .265f, .226f);
                    art.Line(.020f, .249f, .12f, .318f, .133f);
                    break;
                case 3: // Resource: one round coin against a short, offset stack.
                    art.Loop(.029f, -.405f, .092f, -.356f, .188f, -.256f, .248f, -.145f, .23f,
                        -.06f, .152f, -.043f, .033f, -.085f, -.067f, -.193f, -.114f,
                        -.301f, -.095f, -.387f, -.023f);
                    art.Line(.021f, -.251f, .142f, -.21f, .157f, -.221f, -.022f);
                    art.Line(.019f, -.286f, -.023f, -.163f, -.020f);
                    art.Loop(.027f, -.04f, .015f, .018f, .078f, .159f, .103f, .326f, .072f,
                        .377f, .02f, .331f, -.039f, .169f, -.068f, .027f, -.052f);
                    art.Line(.024f, -.039f, .008f, -.02f, -.199f, .050f, -.248f, .189f, -.262f,
                        .315f, -.243f, .37f, -.206f, .376f, .015f);
                    art.Line(.022f, -.028f, -.094f, .046f, -.14f, .169f, -.155f, .281f, -.143f, .375f, -.106f);
                    art.Line(.022f, -.023f, -.151f, .064f, -.198f, .202f, -.212f, .312f, -.193f, .371f, -.162f);
                    art.Line(.018f, .353f, .161f, .414f, .22f);
                    art.Line(.017f, .391f, .111f, .452f, .114f);
                    break;
                case 4: // Inspect: a little ajar door and a finger reaching for the latch.
                    art.Line(.029f, -.035f, -.372f, -.035f, .345f, .349f, .385f, .356f, -.356f);
                    art.Loop(.030f, -.029f, .334f, .254f, .237f, .261f, -.279f, -.037f, -.372f);
                    art.Loop(.022f, .159f, -.002f, .184f, .019f, .209f, .004f, .203f, -.022f, .178f, -.024f);
                    art.Line(.027f, -.459f, -.177f, -.356f, -.106f, -.295f, -.112f, -.234f, -.14f,
                        -.096f, -.093f, .064f, -.058f, .108f, -.021f, .076f, .016f, -.170f, -.033f,
                        -.211f, .009f, -.259f, .037f, -.310f, .010f, -.382f, -.031f, -.459f, -.033f);
                    art.Line(.019f, -.165f, -.223f, -.108f, -.238f, -.070f, -.226f);
                    art.Line(.020f, .105f, .082f, .09f, .131f);
                    art.Line(.019f, .169f, .075f, .178f, .13f);
                    break;
                default:
                    return null;
            }
            return art.Finish(kind);
        }

        private sealed class Drawing
        {
            private readonly List<Vector3> vertices = new();
            private readonly List<int> triangles = new();
            private readonly List<Color32> colors = new();
            private uint seed;

            internal Drawing(uint seed) => this.seed = seed;
            internal void Line(float width, params float[] xy) => Stroke(false, width, xy);
            internal void Loop(float width, params float[] xy) => Stroke(true, width, xy);

            private float Noise()
            {
                seed = unchecked(seed * 1664525u + 1013904223u);
                return ((seed >> 16) & 255) / 255f - .5f;
            }

            private void Stroke(bool closed, float width, float[] xy)
            {
                int count = xy.Length / 2;
                var points = new Vector2[count];
                int first = vertices.Count;
                for (int i = 0; i < count; i++)
                    points[i] = new Vector2(xy[i * 2] + .010f * Noise(), xy[i * 2 + 1] + .010f * Noise());
                for (int i = 0; i < count; i++)
                {
                    bool head = !closed && i == 0;
                    bool tail = !closed && i == count - 1;
                    Vector2 toNext = tail ? points[i] - points[i - 1] : points[(i + 1) % count] - points[i];
                    Vector2 fromLast = head ? toNext : points[i] - points[(i + count - 1) % count];
                    Vector2 left = Vector2.Perpendicular(fromLast.normalized);
                    Vector2 right = Vector2.Perpendicular(toNext.normalized);
                    Vector2 bisector = (left + right).normalized;
                    if (bisector.sqrMagnitude < .01f) bisector = right;
                    // One shared pair per join avoids overlap seams; a bounded miter prevents
                    // acute pivots from throwing a spike beyond the hand-painted outline.
                    float factor = 1f / Mathf.Max(.66f, Vector2.Dot(bisector, left));
                    float half = width * .5f * (1f + .34f * Noise()) * (head || tail ? .70f : 1f);
                    Vector2 side = bisector * (half * factor);
                    vertices.Add(points[i] + side);
                    vertices.Add(points[i] - side);
                    byte alpha = (byte)Mathf.Clamp(Mathf.RoundToInt((head || tail ? 195f : 228f) + 32f * Noise()), 0, 255);
                    colors.Add(new Color32(255, 255, 255, alpha));
                    colors.Add(new Color32(255, 255, 255, alpha));

                    if (tail) continue;
                    int a = first + i * 2;
                    int b = first + (i + 1) % count * 2;
                    triangles.Add(a); triangles.Add(a + 1); triangles.Add(b);
                    triangles.Add(a + 1); triangles.Add(b + 1); triangles.Add(b);
                }
            }

            internal Mesh Finish(int kind)
            {
                var mesh = new Mesh { name = $"Bedroom chalk {kind}" };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0, true);
                mesh.RecalculateNormals();
                return mesh;
            }
        }
    }
}
