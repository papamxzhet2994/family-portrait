using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    internal static partial class ExpansionItemArt
    {
        private static readonly Color32 Black = new(25, 23, 29, 255);
        private static readonly Color32 Coal = new(54, 51, 60, 255);
        private static readonly Color32 Pewter = new(134, 140, 142, 255);
        private static readonly Color32 Wood = new(105, 71, 56, 255);
        private static readonly Color32 Brass = new(180, 125, 64, 255);
        private static readonly Color32 Bone = new(225, 209, 157, 255);
        private static readonly Color32 Oxide = new(132, 50, 37, 255);
        private static readonly Color32 Lead = new(72, 81, 93, 255);

        private static Vector3 P(float x, float y, float z) => new(x, y, z);
        private static readonly Vector3 FaceUp = new Vector3(0f, .35f, .937f).normalized;
        private static readonly Vector3 FaceTangent = Vector3.Cross(FaceUp, Vector3.right);
        private static Color32 Tone(Color32 ink, float light) => new(
            (byte)Mathf.Min(255f, ink.r * light), (byte)Mathf.Min(255f, ink.g * light), (byte)Mathf.Min(255f, ink.b * light), 255);
        private static readonly Vector3 Front = Vector3.forward;
        private static readonly Vector3 Up = Vector3.up;

        private static Sculpture Sculpt(int index)
        {
            var f = new Sculpture();
            Color32 ink = Accent[index], rim = Tone(ink, .58f), gleam = Tone(ink, 1.27f);
            switch (index)
            {
                case 0:
                {
                    Vector3 anchor = P(0f, .27f, -.21f), mouth = P(0f, .47f, .24f);
                    Vector3 axis = (mouth - anchor).normalized;
                    f.Bevel(P(0, .055f, -.073f), P(.50f, .11f, .45f), Coal, .035f);
                    f.Box(P(0, .148f, -.135f), P(.22f, .13f, .17f), Lead);
                    f.Cylinder(anchor - axis * .07f, anchor + axis * .06f, .11f, .118f, 10, Pewter);
                    f.Horn(anchor, mouth, new[] { .12f, .143f, .19f, .27f, .339f }, 10, rim);
                    f.Horn(anchor + axis * .11f, mouth + axis * .008f,
                        new[] { .083f, .095f, .142f, .225f, .306f }, 10, Black, inside: true);
                    f.Torus(mouth, axis, .325f, .022f, 12, 4, gleam);
                    f.Torus(Vector3.Lerp(anchor, mouth, .57f), axis, .214f, .014f, 10, 4, ink);
                    break;
                }
                case 1:
                {
                    Vector3 center = P(0, .42f, .015f);
                    f.Bevel(P(0, .037f, -.049f), P(.52f, .074f, .29f), Wood, .04f);
                    f.Rod(P(0, .07f, -.12f), center - Front * .05f, .041f, 6, Brass);
                    f.Oval(center - FaceUp * .026f, FaceUp, .306f, .336f, .075f, 16, Wood);
                    f.Oval(center + FaceUp * .015f, FaceUp, .275f, .302f, .026f, 16, Pewter);
                    f.Oval(center + FaceUp * .034f, FaceUp, .249f, .278f, .016f, 14, ink);
                    Vector3 glass = center + FaceUp * .046f;
                    Vector3 slit = FaceTangent * .096f + Vector3.right * -.047f;
                    var spike = glass + slit;
                    f.Rod(glass + FaceTangent * .243f - Vector3.right * .104f, spike, .013f, 5, Black);
                    f.Rod(spike, glass + FaceTangent * -.03f + Vector3.right * .074f, .012f, 5, Black);
                    f.Rod(glass + FaceTangent * -.03f + Vector3.right * .074f,
                        glass + FaceTangent * -.215f + Vector3.right * .122f, .011f, 5, Black);
                    f.Rod(spike, glass + Vector3.right * -.205f, .009f, 5, Black);
                    f.Rod(spike, glass + Vector3.right * .205f + FaceTangent * .127f, .009f, 5, Black);
                    f.Rod(glass + FaceTangent * .155f + Vector3.right * .171f,
                        glass + FaceTangent * -.079f + Vector3.right * .205f, .008f, 5, gleam);
                    break;
                }
                case 2:
                    f.Bevel(P(0, .225f, 0), P(.69f, .42f, .28f), Wood, .043f);
                    f.Box(P(0, .075f, 0), P(.56f, .14f, .22f), Coal);
                    f.Bevel(P(-.107f, .242f, .152f), P(.387f, .256f, .039f), Lead, .023f);
                    for (int i = 0; i < 6; i++)
                        f.Box(P(-.107f, .153f + i * .035f, .175f), P(.328f - .011f * i, .011f, .008f), Black);
                    f.Oval(P(.204f, .255f, .168f), Front, .085f, .098f, .025f, 11, Brass);
                    f.Oval(P(.204f, .255f, .184f), Front, .055f, .068f, .017f, 9, ink);
                    f.Rod(P(.204f, .253f, .197f), P(.233f, .294f, .198f), .009f, 4, Black);
                    f.Rod(P(-.234f, .413f, -.034f), P(-.287f, .613f, -.046f), .016f, 5, Pewter);
                    f.Rod(P(-.287f, .613f, -.046f), P(-.143f, .676f, -.094f), .010f, 5, ink);
                    f.Rod(P(-.092f, .68f, -.125f), P(-.004f, .724f, -.148f), .010f, 5, Pewter);
                    break;
                case 3:
                {
                    f.Bevel(P(0, .081f, 0), P(.62f, .16f, .51f), Coal, .06f);
                    f.Bevel(P(0, .163f, 0), P(.51f, .041f, .428f), Oxide, .028f);
                    f.Torus(P(0, .239f, 0), Up, .11f, .025f, 9, 4, gleam);
                    Vector3 core = P(0, .255f, -.010f);
                    for (int b = 0; b < 6; b++)
                    {
                        float a = b * Mathf.PI / 3f + .27f;
                        Vector3 ray = P(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        Vector3 tang = Vector3.Cross(Up, ray);
                        Vector3 last = core;
                        for (int j = 1; j <= 5; j++)
                        {
                            float u = j / 5f;
                            Vector3 to = core + Vector3.Scale(ray, P(1.18f, 0, .89f)) * (u * .219f) +
                                tang * (.032f * Mathf.Sin(u * 7f + b) * Mathf.Sin(u * Mathf.PI)) + Up * (Mathf.Sin(u * Mathf.PI) * .097f);
                            f.Rod(last, to, j < 3 ? .016f : .012f, 5, j % 3 == 0 ? ink : Bone);
                            last = to;
                        }
                        f.Cylinder(last - Up * .098f, last - Up * .004f, .032f, .023f, 7, Brass);
                    }
                    break;
                }
                case 4:
                    f.Box(P(0, .047f, -.04f), P(.57f, .09f, .39f), Black);
                    f.Bevel(P(0, .284f, -.024f), P(.66f, .484f, .447f), Lead, .073f);
                    f.Bevel(P(-.047f, .30f, .216f), P(.48f, .355f, .055f), Black, .049f);
                    f.Bevel(P(-.049f, .307f, .254f), P(.385f, .269f, .035f), rim, .050f);
                    for (int i = 0; i < 6; i++)
                        f.Box(P(-.050f, .215f + i * .036f, .278f), P(.30f + (i % 2) * .026f, .008f, .006f), Tone(ink, i == 2 ? .98f : .72f));
                    f.Box(P(-.055f, .292f, .285f), P(.226f, .034f, .008f), gleam);
                    f.Oval(P(.237f, .19f, .235f), Front, .038f, .040f, .038f, 8, Pewter);
                    f.Oval(P(.237f, .29f, .235f), Front, .040f, .042f, .036f, 8, Black);
                    f.Rod(P(-.041f, .509f, -.022f), P(-.214f, .647f, -.086f), .016f, 5, Pewter);
                    f.Rod(P(-.041f, .509f, -.022f), P(.112f, .702f, -.140f), .011f, 5, Pewter);
                    break;
                case 5:
                    f.Oval(P(0, .061f, .012f), Up, .313f, .228f, .103f, 13, Black);
                    f.Torus(P(0, .112f, .012f), Up, .221f, .028f, 13, 5, Brass);
                    f.Oval(P(0, .126f, .012f), Up, .196f, .187f, .031f, 11, Coal);
                    Mask(f, P(0, .395f, -.028f), .85f, ink, 0f);
                    Mask(f, P(-.224f, .230f, .066f), .61f, rim, -.028f);
                    Mask(f, P(.212f, .241f, .082f), .59f, Tone(ink, .75f), .022f);
                    break;
                case 6:
                {
                    f.Bevel(P(0, .070f, .020f), P(.57f, .14f, .52f), Wood, .052f);
                    f.Oval(P(0, .158f, .010f), Up, .208f, .190f, .050f, 12, Lead);
                    f.Torus(P(0, .182f, .010f), Up, .149f, .064f, 13, 4, Brass);
                    Vector3 tip = P(.031f, .202f, .057f), stem = P(-.078f, .428f, -.040f), handle = P(-.164f, .578f, -.121f);
                    f.Cylinder(tip, stem, .010f, .059f, 7, Pewter);
                    f.Cylinder(stem, handle, .091f, .074f, 9, ink);
                    f.Cylinder(stem, Vector3.Lerp(stem, handle, .14f), .102f, .095f, 8, Coal);
                    f.Torus(Vector3.Lerp(stem, handle, .83f), (handle - stem).normalized, .074f, .016f, 8, 4, gleam);
                    break;
                }
                case 7:
                {
                    Vector3 ear = P(0, .346f, .015f);
                    f.Bevel(P(0, .035f, -.013f), P(.49f, .070f, .311f), Lead, .031f);
                    f.Rod(P(-.109f, .074f, -.054f), ear - FaceUp * .045f, .042f, 6, Pewter);
                    f.Oval(ear, FaceUp, .251f, .298f, .092f, 15, rim);
                    f.Oval(ear + FaceUp * .049f, FaceUp, .208f, .252f, .046f, 13, ink);
                    f.Oval(ear + FaceUp * .075f, FaceUp, .151f, .196f, .022f, 12, Oxide);
                    f.Oval(ear + FaceUp * .091f, FaceUp, .111f, .14f, .014f, 10, Black);
                    Vector3 shell = ear + FaceUp * .103f;
                    f.Rod(shell - Vector3.right * .089f + FaceTangent * .099f, shell + FaceTangent * .025f,
                        .012f, 5, gleam);
                    f.Rod(shell + FaceTangent * .025f, shell + Vector3.right * .013f - FaceTangent * .056f,
                        .017f, 5, Bone);
                    f.Rod(shell + Vector3.right * .013f - FaceTangent * .056f,
                        shell + Vector3.right * .103f - FaceTangent * .017f, .010f, 5, gleam);
                    break;
                }
                case 8:
                {
                    f.Bevel(P(0, .088f, 0), P(.665f, .176f, .47f), Wood, .037f);
                    f.Box(P(0, .187f, .027f), P(.56f, .032f, .295f), Black);
                    f.Box(P(0, .208f, .082f), P(.524f, .018f, .161f), Bone);
                    for (int i = 0; i < 8; i++)
                        f.Box(P(-.221f + i * .066f, .220f, .082f), P(.005f, .006f, .147f), Tone(Bone, .63f));
                    Vector3 last = P(-.252f, .226f, .087f);
                    float[] wobble = { .087f, .105f, .031f, .145f, .045f, .131f, .077f, .092f, .083f };
                    for (int i = 1; i < wobble.Length; i++)
                    {
                        Vector3 next = P(-.252f + i * .063f, .226f, wobble[i]);
                        f.Rod(last, next, .008f, 5, Oxide);
                        last = next;
                    }
                    f.Rod(P(-.215f, .186f, -.132f), P(-.215f, .548f, -.132f), .031f, 6, Lead);
                    f.Rod(P(-.215f, .548f, -.132f), P(.223f, .548f, -.132f), .026f, 6, Brass);
                    f.Rod(P(.106f, .548f, -.130f), P(.033f, .320f, -.058f), .015f, 6, Pewter);
                    f.Oval(P(.028f, .31f, -.057f), Front, .072f, .068f, .062f, 9, gleam);
                    break;
                }
                case 9:
                    f.Bevel(P(0, .065f, .022f), P(.414f, .129f, .41f), Coal, .046f);
                    f.Cylinder(P(0, .111f, 0), P(-.026f, .292f, .013f), .109f, .135f, 8, Oxide);
                    f.Bevel(P(-.024f, .360f, .026f), P(.326f, .232f, .223f), Oxide, .043f);
                    for (int i = 0; i < 4; i++)
                        f.Bevel(P(-.144f + i * .081f, .495f - .014f * i, .064f), P(.102f, .148f-.014f*i, .172f), i % 2 == 0 ? ink : gleam, .023f);
                    f.Bevel(P(.145f, .370f, .122f), P(.137f, .165f, .118f), ink, .026f);
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 ray = P(Mathf.Sin(i * Mathf.PI / 2f + .64f), 0f, Mathf.Cos(i * Mathf.PI / 2f + .64f));
                        f.Cylinder(ray * .105f + Up * .126f, ray * .241f + Up * .189f, .033f, .007f, 5, Brass);
                    }
                    break;
                case 10:
                {
                    Vector3 center = P(0f, .236f, -.016f);
                    Vector3 front = P(0f, .87f, .49f).normalized;
                    Vector3 vv = Vector3.Cross(front, Vector3.right);
                    f.Bevel(P(0, .047f, -.014f), P(.58f, .094f, .415f), Coal, .038f);
                    f.Panel(center, front, .620f, .418f, .071f, Lead);
                    f.Panel(center + front * .039f, front, .546f, .340f, .018f, Black);
                    f.Panel(center + front * .050f - vv * .152f, front, .517f, .043f, .014f, Tone(Brass, .73f));
                    for (int i = 0; i < 14; i++)
                    {
                        int column = i * 7 % 11, row = i * 3 / 5 % 5;
                        if (i > 6 && (column + row) % 4 == 0)
                            continue;
                        Vector3 p = center + front * (.066f + i % 3 * .004f) + Vector3.right * ((column - 5) * .042f)
                            + vv * ((row - 2) * .050f);
                        Color32 pixels = i % 4 == 0 ? new Color32(209, 83, 169, 255) : i % 3 == 0 ? gleam : ink;
                        f.Panel(p, front, .038f, .041f, .011f, pixels);
                    }
                    f.Panel(center + vv * .131f + Vector3.right * .249f + front * .116f, front, .064f, .065f, .024f, gleam);
                    break;
                }
                case 12:
                {
                    // A pair of concertina lungs on a wooden stand, sharing a brass mouthpiece.
                    f.Bevel(P(0, .04f, 0), P(.64f, .08f, .34f), Wood, .04f);
                    f.Rod(P(0, .06f, 0), P(0, .64f, 0), .039f, 10, Brass);
                    f.Cylinder(P(0, .62f, 0), P(0, .69f, .04f), .047f, .087f, 12, Bone);
                    f.Rod(P(0, .69f, .04f), P(0, .698f, .045f), .059f, 12, Black);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 foot = P(side * .173f, .105f, .02f);
                        Vector3 tip = P(side * .103f, .491f, -.01f);
                        f.Rod(tip, P(0, .573f, 0), .033f, 9, Brass);
                        f.Cylinder(foot, tip, .116f, .074f, 12, rim);
                        for (int j = 0; j < 6; j++)
                        {
                            float t = j / 6f;
                            float r = Mathf.Lerp(.144f, .091f, t);
                            Vector3 a = Vector3.Lerp(foot, tip, t);
                            Vector3 b = Vector3.Lerp(foot, tip, t + 1f / 6f);
                            f.Cylinder(a, (a + b) * .5f, r * .78f, r, 12, ink);
                            f.Cylinder((a + b) * .5f, b, r, r * .78f, 12, rim);
                        }
                        f.Torus(foot, Up, .112f, .016f, 14, 5, Brass);
                        f.Torus(tip, Up, .073f, .015f, 12, 5, Bone);
                    }
                    break;
                }
                default:
                {
                    Vector3 center = P(0f, .323f, .011f);
                    f.Bevel(P(0, .036f, -.026f), P(.511f, .072f, .32f), Wood, .035f);
                    f.Rod(center - FaceUp * .046f, P(0, .054f, -.155f), .036f, 6, Coal);
                    f.Panel(center, FaceUp, .505f, .478f, .101f, Wood);
                    f.Panel(center + FaceUp * .057f, FaceUp, .435f, .421f, .025f, Brass);
                    f.Panel(center + FaceUp * .075f, FaceUp, .385f, .373f, .018f, ink);
                    Vector3 page = center + FaceUp * .090f;
                    f.Oval(page + FaceTangent * .050f, FaceUp, .072f, .084f, .012f, 11, Tone(Wood, .74f));
                    f.Oval(page - FaceTangent * .098f, FaceUp, .134f, .066f, .012f, 12, Tone(Wood, .74f));
                    f.Panel(page + FaceTangent * -.015f - Vector3.right * .084f, FaceUp, .171f, .068f, .020f, Bone);
                    f.Panel(page + FaceTangent * .078f + Vector3.right * .123f, FaceUp, .073f, .134f, .017f, Bone);
                    f.Rod(page - Vector3.right * .205f + FaceTangent * .18f,
                        page + Vector3.right * .165f - FaceTangent * .17f, .013f, 6, Oxide);
                    break;
                }
            }
            return f;
        }

        private static void Mask(Sculpture f, Vector3 center, float s, Color32 shade, float skew)
        {
            Vector3 at = center + P(skew, -.047f * s, -.017f);
            f.Oval(at, FaceUp, .136f * s, .162f * s, .102f * s, 9, Coal);
            f.Oval(at + FaceUp * (.047f * s), FaceUp, .096f * s, .123f * s, .029f * s, 8, shade);
            for (int h = -1; h <= 1; h += 2)
            {
                var socket = at + P(.068f * s * h, .066f * s, .018f);
                f.Cylinder(socket, socket + P(h * .051f * s, .142f * s, -.015f), .042f * s, .004f, 5, Black);
                Vector3 eye = at + FaceUp * (.072f * s) + Vector3.right * (.041f * h * s) + FaceTangent * .032f * s;
                f.Rod(eye - P(.021f * s, .004f * h, 0f), eye + P(.021f * s, .004f * h, 0f), .012f * s, 5, Bone);
            }
            f.Rod(at - Up * .11f * s, at - Up * .22f * s + Front * -.04f, .038f * s, 6, shade);
        }

        private sealed class Sculpture
        {
            private readonly List<Vector3> corners = new(1500), normals = new(1500);
            private readonly List<Color32> patches = new(1500);
            private readonly List<int> indices = new(1500);

            internal Mesh Build(string name)
            {
                var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                mesh.SetVertices(corners);
                mesh.SetNormals(normals);
                mesh.SetColors(patches);
                mesh.SetTriangles(indices, 0, true);
                return mesh;
            }

            private void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Color32 color)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < 1E-12f)
                    return;
                if (Vector3.Dot(normal, outward) < 0f)
                {
                    (b, c) = (c, b);
                    normal = -normal;
                }
                normal.Normalize();
                indices.Add(corners.Count);
                indices.Add(corners.Count + 1);
                indices.Add(corners.Count + 2);
                corners.Add(a);
                corners.Add(b);
                corners.Add(c);
                for (int i = 0; i < 3; i++)
                {
                    normals.Add(normal);
                    patches.Add(color);
                }
            }

            private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Color32 color)
            {
                Triangle(a, b, c, outward, color);
                Triangle(a, c, d, outward, color);
            }

            internal void Box(Vector3 center, Vector3 dims, Color32 color) => Panel(center, Front, dims.x, dims.y, dims.z, color);

            internal void Panel(Vector3 center, Vector3 toward, float width, float height, float depth, Color32 color)
            {
                Vector3 up = Vector3.Cross(toward, Vector3.right).normalized;
                Vector3 u = Vector3.right * (width * .5f), v = up * (height * .5f), w = toward * (depth * .5f);
                Vector3 A = center - u - v - w, B = center + u - v - w, C = center + u + v - w, D = center - u + v - w;
                Vector3 E = A + w * 2f, F = B + w * 2f, G = C + w * 2f, H = D + w * 2f;
                Face(A, B, C, D, -w, Tone(color, .85f));
                Face(E, F, G, H, w, color);
                Face(A, E, H, D, -u, Tone(color, .81f));
                Face(B, C, G, F, u, Tone(color, .92f));
                Face(A, B, F, E, -v, Tone(color, .70f));
                Face(D, C, G, H, v, Tone(color, 1.12f));
            }

            internal void Bevel(Vector3 center, Vector3 dims, Color32 color, float chop)
            {
                float x = dims.x * .5f, y = dims.y * .5f, z = dims.z * .5f;
                float trim = Mathf.Clamp(chop, .002f, Mathf.Min(x, z) * .85f);
                float bevel = Mathf.Min(y * .52f, trim * .67f);
                var edge = new[] { P(x-trim,0,z), P(-x+trim,0,z), P(-x,0,z-trim), P(-x,0,-z+trim),
                    P(-x+trim,0,-z), P(x-trim,0,-z), P(x,0,-z+trim), P(x,0,z-trim) };
                for (int i = 0; i < 8; i++)
                {
                    Vector3 a = edge[i], b = edge[(i+1)%8];
                    Vector3 c = Vector3.Scale(a, P(1f-bevel/x,1f,1f-bevel/z));
                    Vector3 d = Vector3.Scale(b, P(1f-bevel/x,1f,1f-bevel/z));
                    Vector3 top = center + Up*y, bottom = center - Up*y;
                    Vector3 A = center+a+Up*(y-bevel), B = center+b+Up*(y-bevel);
                    Vector3 C = center+a-Up*(y-bevel), D = center+b-Up*(y-bevel);
                    Face(A, B, D, C, a+b, Tone(color, i % 2 == 0 ? .98f : .84f));
                    Face(top+c, top+d, B, A, a+b+Up, Tone(color, 1.18f));
                    Face(bottom+c, bottom+d, D, C, a+b-Up, Tone(color, .76f));
                    Triangle(top, top+c, top+d, Up, Tone(color, 1.06f));
                    Triangle(bottom, bottom+c, bottom+d, -Up, Tone(color, .67f));
                }
            }

            internal void Rod(Vector3 from, Vector3 to, float width, int sides, Color32 color) =>
                Cylinder(from, to, width, width, sides, color);

            internal void Cylinder(Vector3 from, Vector3 to, float radius0, float radius1, int sides, Color32 color)
            {
                Vector3 axis = (to-from).normalized;
                if (axis.sqrMagnitude < .5f)
                    return;
                Axes(axis, out var u, out var v);
                for (int i = 0; i < sides; i++)
                {
                    Vector3 a = Polar(u,v,i,sides), b = Polar(u,v,i+1,sides);
                    Face(from+a*radius0,from+b*radius0,to+b*radius1,to+a*radius1,a+b,Tone(color,.83f+.17f*(i%3)*.5f));
                    Triangle(from,from+a*radius0,from+b*radius0,-axis,Tone(color,.72f));
                    Triangle(to,to+a*radius1,to+b*radius1,axis,color);
                }
            }

            internal void Oval(Vector3 center, Vector3 axis, float radiusX, float radiusY, float thickness, int sides, Color32 color)
            {
                Vector3 u = Vector3.right * radiusX;
                Vector3 v = Vector3.Cross(axis, Vector3.right).normalized * radiusY;
                Vector3 front = center + axis * (thickness*.5f), back = center-axis*(thickness*.5f);
                for (int i=0;i<sides;i++)
                {
                    Vector3 a = Polar(u,v,i,sides), b = Polar(u,v,i+1,sides);
                    Triangle(front,front+a,front+b,axis,color);
                    Triangle(back,back+a,back+b,-axis,Tone(color,.69f));
                    Face(front+a,front+b,back+b,back+a,a+b,Tone(color,i%2==0?.76f:.88f));
                }
            }

            internal void Horn(Vector3 from, Vector3 to, float[] spans, int sides, Color32 color, bool inside = false)
            {
                Vector3 axis = (to - from).normalized;
                Axes(axis,out var u,out var v);
                for (int j = 1; j < spans.Length; j++)
                {
                    Vector3 root = Vector3.Lerp(from,to,(j-1f)/(spans.Length-1f));
                    Vector3 tip = Vector3.Lerp(from,to,j/(spans.Length-1f));
                    for(int i=0;i<sides;i++)
                    {
                        Vector3 a = Polar(u,v,i,sides), b = Polar(u,v,i+1,sides);
                        Face(root+a*spans[j-1],root+b*spans[j-1],tip+b*spans[j],tip+a*spans[j],
                            (a+b)*(inside?-1f:1f),Tone(color,(i%3)*.065f+.84f+.04f*j));
                    }
                }
            }

            internal void Torus(Vector3 center, Vector3 axis, float radius, float wire, int spans, int rings, Color32 color)
            {
                Axes(axis,out var u,out var v);
                for(int i=0;i<spans;i++)
                {
                    Vector3 a = Polar(u,v,i,spans), b = Polar(u,v,i+1,spans);
                    Vector3 A = center+a*radius, B = center+b*radius;
                    for(int j=0;j<rings;j++)
                    {
                        Vector3 c = Polar(a,axis,j,rings), d = Polar(a,axis,j+1,rings);
                        Vector3 e = Polar(b,axis,j,rings), f = Polar(b,axis,j+1,rings);
                        Face(A+c*wire,B+e*wire,B+f*wire,A+d*wire,c+d+e+f,Tone(color,.78f+.074f*j));
                    }
                }
            }

            private static void Axes(Vector3 axis,out Vector3 u,out Vector3 v)
            {
                u = Vector3.Cross(Mathf.Abs(Vector3.Dot(axis,Up))>.9f?Front:Up,axis).normalized;
                v = Vector3.Cross(axis,u);
            }

            private static Vector3 Polar(Vector3 u,Vector3 v,int step,int total)
            {
                float a = 2f*Mathf.PI*step/total;
                return u*Mathf.Cos(a)+v*Mathf.Sin(a);
            }
        }
    }
}
