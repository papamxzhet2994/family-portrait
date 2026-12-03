using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static FamilyPortrait.Editor.ApartmentSet;
using Role = FamilyPortrait.Editor.FamilyActor.Role;

namespace FamilyPortrait.Editor
{
    internal sealed class FamilyPortraitHead
    {
        private readonly struct Features
        {
            public readonly float Jaw, Cheek, Temple, Nose, EyeWidth, EyeHeight, EyeSlope, Mouth, Part;
            public readonly string Complexion, Hair, Lips;

            public Features(float jaw, float cheek, float temple, float nose, float eyeWidth,
                float eyeHeight, float eyeSlope, float mouth, float part, string complexion, string hair, string lips)
            {
                Jaw = jaw;
                Cheek = cheek;
                Temple = temple;
                Nose = nose;
                EyeWidth = eyeWidth;
                EyeHeight = eyeHeight;
                EyeSlope = eyeSlope;
                Mouth = mouth;
                Part = part;
                Complexion = complexion;
                Hair = hair;
                Lips = lips;
            }
        }

        private static readonly float[] Rows =
        {
            0, .014f, .030f, .047f, .061f, .073f, .081f, .087f, .095f, .103f, .112f,
            .119f, .127f, .135f, .142f, .148f, .153f, .159f, .165f, .171f, .178f,
            .186f, .199f, .217f, .239f, .261f, .279f, .294f, .302f
        };

        private readonly Role role;
        private readonly Features features;
        private readonly PrototypeArt art;
        private readonly Material skin;
        private readonly Material complexion;
        private readonly Material hair;
        private readonly Material lips;
        private readonly Material crease;
        private readonly Material iris;
        private readonly Material sclera;

        public FamilyPortraitHead(Role role, PrototypeArt art, Material skin)
        {
            this.role = role;
            this.art = art;
            this.skin = skin;
            features = role switch
            {
                Role.Mother => new(.064f, .096f, .098f, .035f, .021f, .0088f, -.10f, .031f, -.50f, "#C6A094", "#4A332B", "#8B5752"),
                Role.Father => new(.082f, .100f, .097f, .044f, .020f, .0064f, .07f, .036f, .45f, "#B18D73", "#484038", "#79514A"),
                Role.Aunt => new(.072f, .102f, .099f, .032f, .021f, .0082f, .14f, .033f, .26f, "#BF927B", "#643B2E", "#9B594F"),
                _ => new(.065f, .089f, .093f, .043f, .019f, .0076f, .03f, .031f, -.54f, "#BB9C83", "#342B28", "#81564D")
            };
            const string textures = InitialPrototypeBuilder.Root + "/Art/Textures/Opening/";
            var faceMap = AssetDatabase.LoadAssetAtPath<Texture2D>(textures + $"Face-{role}.png");
            complexion = IntroArtAssets.Material($"{role} · painted portrait", faceMap != null ? "#FFFFFF" : features.Complexion, faceMap);
            hair = IntroArtAssets.Material($"{role} · hair mass", features.Hair, smoothness: .12f);
            lips = IntroArtAssets.Material($"{role} · lip planes", features.Lips, smoothness: .13f);
            iris = IntroArtAssets.Material($"{role} · iris ring", role is Role.Mother or Role.Aunt ? "#574136" : "#59605A");
            crease = IntroArtAssets.Material("Portraits · soft dark creases", "#49312D");
            sclera = IntroArtAssets.Material("Portraits · diffuse sclera", "#B1A38E", smoothness: .19f);
        }

        public (Transform jaw, Transform neutral, Transform mild, Transform fixedSmile) Build(Transform head)
        {
            Model(head, "Continuous face · forehead, nose, cheeks and jaw", Make("continuous complexion", Sculpt), complexion,
                Vector3.zero, Vector3.one);
            Eyes(head);
            Ears(head);
            Hair(head);
            if (role == Role.Father)
                AddAgeLines(head);
            if (role == Role.Uncle)
                Glasses(head);

            var jaw = Group(head, "Jaw", new Vector3(0, .104f, .015f));
            var neutral = Mouth(jaw, "Neutral", 1f, 0, .0028f);
            var mild = Mouth(jaw, "Posed smile", 1.06f, .0052f, .0064f);
            var fixedSmile = Mouth(jaw, "Fixed smile", 1.19f, .0144f, .0115f);
            mild.gameObject.SetActive(false);
            fixedSmile.gameObject.SetActive(false);
            return (jaw, neutral, mild, fixedSmile);
        }

        private Mesh Sculpt()
        {
            const int around = 56;
            var shape = new Surface();
            for (int row = 0; row < Rows.Length; row++)
            for (int column = 0; column <= around; column++)
            {
                float u = column / (float)around;
                float y = Rows[row];
                shape.Add(Point((u - .5f) * 2 * Mathf.PI, y), new Vector2(u, y / .302f));
                if (row > 0 && column > 0)
                {
                    int slot = shape.Count - 1;
                    shape.Quad(slot - around - 2, slot - 1, slot - around - 1, slot);
                }
            }

            Mesh mesh = shape.ToMesh();
            Vector3[] normals = mesh.normals;
            for (int row = 0; row < Rows.Length; row++)
            {
                int left = row * (around + 1);
                int right = left + around;
                normals[left] = normals[right] = (normals[left] + normals[right]).normalized;
            }
            mesh.normals = normals;
            return mesh;
        }

        private Vector3 Point(float angle, float y)
        {
            float width = Width(y);
            float x = Mathf.Sin(angle) * width;
            float depth = Radius(y);
            float center = .012f + .020f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.025f, .245f, y));
            float z = center - depth * Mathf.Cos(angle);
            if (Mathf.Abs(angle) <= Mathf.PI * .48f)
                z += Relief(x, y) * Mathf.SmoothStep(0, 1, Mathf.Cos(angle));
            return new Vector3(x, y, z);
        }

        private float DepthAt(float x, float y) =>
            Point(Mathf.Asin(Mathf.Clamp(x / Width(y), -.995f, .995f)), y).z;

        private float Width(float y) => Profile(y, (0, .003f), (.014f, features.Jaw * .64f),
            (.034f, features.Jaw * .94f), (.060f, features.Jaw), (.086f, features.Cheek * .87f),
            (.126f, features.Cheek), (.156f, features.Cheek * .97f), (.193f, features.Temple),
            (.230f, features.Temple * .99f), (.264f, features.Temple * .82f), (.287f, .058f), (.302f, .003f));

        private static float Radius(float y) => Profile(y, (0, .003f), (.014f, .043f), (.042f, .065f),
            (.074f, .082f), (.115f, .090f), (.154f, .101f), (.192f, .100f),
            (.230f, .106f), (.260f, .093f), (.286f, .062f), (.302f, .003f));

        private float Relief(float x, float y)
        {
            float side = Mathf.Abs(x);
            float orbital = .016f * Bell(side, .043f, .024f) * Bell(y, .153f, .0165f);
            float innerLid = .007f * Bell(side, .032f, .018f) * Bell(y, .144f, .009f);
            float brow = .010f * Bell(side, .043f, .031f) * Bell(y, .175f, .011f);
            float cheek = .012f * Bell(side, .056f, .027f) * Bell(y, .124f, .019f);
            float mouth = .012f * Bell(x, 0, .040f) * Bell(y, .083f, .013f);
            float chin = .008f * Bell(x, 0, .032f) * Bell(y, .043f, .015f);
            float nose = features.Nose * (.84f * Bell(y, .117f, .014f) * Bell(x, 0, .016f)
                + .51f * Bell(y, .143f, .027f) * Bell(x, 0, .012f));
            float nostrils = .012f * Bell(side, .017f, .008f) * Bell(y, .108f, .006f);
            return orbital + innerLid - brow - cheek - mouth - chin - nose - nostrils;
        }

        private void Eyes(Transform head)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .043f;
                float y = .155f + (role == Role.Mother && side > 0 ? .0017f : 0f);
                var eye = Group(head, side < 0 ? "Left eye · inset" : "Right eye · inset");
                string suffix = side < 0 ? "left" : "right";
                float slope = features.EyeSlope * side;
                Vector3 EyePoint(float t, float height, float layer)
                {
                    float px = x + t * features.EyeWidth;
                    float py = y + t * features.EyeWidth * slope + height;
                    return new Vector3(px, py, DepthAt(px, py) - layer);
                }

                float Curve(float t) => Mathf.Sqrt(Mathf.Max(0, 1 - t * t)) * (1f - .12f * t * side);
                Model(eye, "Socket seam", Make("orbital seam " + suffix, () => Ribbon((t, up) =>
                    EyePoint(t * 1.05f, (up ? 1f : -.73f) * features.EyeHeight * 1.30f * Curve(t), .0015f))), crease, Vector3.zero, Vector3.one);
                Model(eye, "Eye white under lids", Make("almond sclera " + suffix, () => Ribbon((t, up) =>
                    EyePoint(t, (up ? 1f : -.74f) * features.EyeHeight * Curve(t), .0039f))), sclera, Vector3.zero, Vector3.one);
                float irisWidth = role == Role.Father ? .006f : .0065f;
                Vector3 pupil = EyePoint(role == Role.Aunt ? .14f : -.06f, .0005f, .005f);
                Model(eye, "Iris", Make("iris shape", () => Disc(12)), iris, pupil, new Vector3(irisWidth, features.EyeHeight * .74f, 1));
                Model(eye, "Pupil", Make("iris shape", () => Disc(12)), art.Black, pupil + Vector3.back * .0007f,
                    new Vector3(.0033f, features.EyeHeight * .39f, 1));
                Model(eye, "Upper eyelid · crease", Make("upper crease " + suffix, () => Ribbon((t, up) =>
                {
                    float offset = features.EyeHeight * Curve(t) * 1.12f + (up ? .002f * Curve(t) : 0);
                    return EyePoint(t * 1.12f, offset, .0047f);
                })), crease, Vector3.zero, Vector3.one);
                Model(eye, "Brow", Make("tapered brow " + suffix, () => Ribbon((t, up) =>
                {
                    float lifted = .017f + .0036f * Curve(t) + slope * t * .013f;
                    float thickness = (role == Role.Father ? .0052f : .0034f) * Curve(t);
                    return EyePoint(t * 1.17f, lifted + (up ? thickness : -thickness * .52f), .003f);
                })), hair, Vector3.zero, Vector3.one);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (role == Role.Father ? .020f : .017f);
                const float y = .1064f;
                Transform nostril = Model(head, "Nostril shade", Make("iris shape", () => Disc(12)), crease,
                    new Vector3(x, y, DepthAt(x, y) - .0021f), new Vector3(.0057f, .00165f, 1f));
                nostril.localRotation = Quaternion.Euler(0, -side * 27, -side * 13);
            }
        }

        private void Ears(Transform head)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 p = new(side * (features.Cheek * .93f), .133f, .032f);
                var ear = Model(head, "Ear · helix and lobe", Make("outer ear", () => FamilyActor.Rings(11,
                    (-.034f, .003f, .003f, 0, .005f), (-.025f, .011f, .012f, 0, .003f),
                    (-.012f, .016f, .015f, 0, 0), (.006f, .015f, .017f, 0, -.002f),
                    (.020f, .011f, .014f, .002f, -.003f), (.027f, .006f, .007f, .002f, -.004f),
                    (.030f, .002f, .003f, .002f, -.004f))), skin, p, Vector3.one);
                ear.localRotation = Quaternion.Euler(6, -side * 27, side * 11);
                Model(ear, "Concha", Make("iris shape", () => Disc(12)), lips,
                    new Vector3(0, -.001f, -.0132f), new Vector3(.006f, .013f, 1f));
                if (role == Role.Mother)
                    Model(ear, "Small oxidized stud", Make("ear stud", () => FamilyActor.Rings(8,
                        (-.003f, .002f, .002f, 0, 0), (0, .004f, .004f, 0, 0), (.003f, .002f, .002f, 0, 0))),
                        art.Aluminum, new Vector3(0, -.023f, -.015f), Vector3.one);
            }
        }

        private void AddAgeLines(Transform head)
        {
            Material darkerSkin = IntroArtAssets.Material("Father · warm skin folds", "#9A7461");
            for (int i = 0; i < 2; i++)
            {
                int fold = i;
                Model(head, "Subtle forehead crease", Make($"forehead line {i}", () => Ribbon((t, up) =>
                {
                    float x = t * (.055f - fold * .006f);
                    float y = .199f + fold * .012f + .0034f * (1f - t * t) + .0013f * t;
                    if (up)
                        y += .002f * (1f - t * t);
                    return new Vector3(x, y, DepthAt(x, y) - .0013f);
                })), darkerSkin, Vector3.zero, Vector3.one);
            }
        }

        private Transform Mouth(Transform jaw, string label, float width, float smile, float opening)
        {
            Transform root = Group(jaw, label);
            float span = features.Mouth * width;
            Vector3 Part(float t, float lift, float layer)
            {
                float x = span * t;
                float y = .082f + smile * Mathf.Pow(Mathf.Abs(t), 1.8f) + lift;
                return new Vector3(x, y, DepthAt(x, y) - layer) - jaw.localPosition;
            }
            float Rim(float t) => Mathf.Pow(Mathf.Max(0, 1 - t * t), .77f);
            Model(root, "Dry lip surface", Make(label + " · lip ribbon", () => Ribbon((t, up) =>
            {
                float lip = (up ? opening * .47f + .0044f + .001f * Mathf.Cos(t * Mathf.PI * 3f) : -opening * .61f - .0058f) * Rim(t);
                return Part(t, lip, .0031f);
            })), lips, Vector3.zero, Vector3.one);
            Model(root, "Shade between lips", Make(label + " · parted lip seam", () => Ribbon((t, up) =>
                Part(t * .998f, (up ? .44f : -.55f) * opening * Rim(t), .0051f))), crease, Vector3.zero, Vector3.one);
            if (opening > .004)
                Model(root, "Upper teeth under lip", Make(label + " · teeth", () => Ribbon((t, up) =>
                    Part(t * .76f, (up ? .37f : -.05f) * opening * Rim(t * .76f), .0063f))), sclera, Vector3.zero, Vector3.one);
            return root;
        }

        private void Hair(Transform head)
        {
            Model(head, "Fitted hair mass", Make("hair cap", Scalp), hair, Vector3.zero, Vector3.one);
            Color baseColor = PrototypeArt.Hex(features.Hair);
            for (int index = 0; index < 3; index++)
            {
                float tone = index == 0 ? .88f : index == 1 ? 1.14f : 1.28f;
                string hex = "#" + ColorUtility.ToHtmlStringRGB(baseColor * tone);
                Material detail = IntroArtAssets.Material($"{role} · hair lock tone {index}", hex, smoothness: .13f);
                int variant = index;
                Model(head, $"Grouped locks {index + 1}", Make($"hair lock group {index}", () => Locks(variant)), detail, Vector3.zero, Vector3.one);
            }
            if (role == Role.Mother)
            {
                var bun = Model(head, "Tied low bun", Make("tied bun", () => FamilyActor.Rings(14,
                    (-.045f,.006f,.009f,0,0), (-.028f,.037f,.032f,0,.001f), (0f,.053f,.043f,0,0),
                    (.028f,.038f,.032f,-.004f,0), (.043f,.007f,.009f,-.006f,0))),
                    hair, new Vector3(.012f, .162f, .135f), Vector3.one);
                bun.localRotation = Quaternion.Euler(10, -12, -22);
            }
        }

        private float Hairline(float angle)
        {
            float c = Mathf.Max(0, Mathf.Cos(angle));
            float corner = Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.Abs(angle) * 1.56f)), 4f) * c;
            return role switch
            {
                Role.Mother => .133f + .100f * c + .012f * Mathf.Sin(angle * 2f) * c,
                Role.Father => .145f + .096f * c + .052f * corner,
                Role.Aunt => .087f + .131f * Mathf.Pow(c, 2.8f) + .012f * Mathf.Sin(angle * 5),
                _ => .136f + .100f * c + .018f * corner - .022f * Mathf.Sin(angle * 2) * c
            };
        }

        private Vector3 HairPoint(float angle, float t, float outwards)
        {
            float y = Mathf.Lerp(Hairline(angle), .3016f, t);
            float fluting = (role == Role.Aunt ? .0055f : .0026f) * Mathf.Sin(angle * 17f + 6f * t);
            float thickness = (role == Role.Father ? .0045f : .010f) + fluting * Mathf.Sin(t * Mathf.PI);
            Vector3 point = Point(angle, y);
            point.x += Mathf.Sin(angle) * (thickness + outwards) * (1 - t * .9f);
            point.z -= Mathf.Cos(angle) * (thickness + outwards) * (1 - t * .9f);
            point.y += Mathf.Pow(t, 3f) * (role == Role.Aunt ? .014f : .009f);
            return point;
        }

        private Mesh Scalp()
        {
            const int around = 56;
            var shape = new Surface();
            for (int row = 0; row <= 13; row++)
            for (int col = 0; col <= around; col++)
            {
                float t = row / 13f;
                float u = col / (float)around;
                shape.Add(HairPoint((u - .5f) * Mathf.PI * 2, t, 0f), new Vector2(u, t));
                if (row > 0 && col > 0)
                {
                    int i = shape.Count - 1;
                    shape.Quad(i - around - 2, i - 1, i - around - 1, i);
                }
            }
            return shape.ToMesh();
        }

        private Mesh Locks(int variant)
        {
            var shape = new Surface();
            for (int i = variant; i < 45; i += 3)
            {
                float angle = -.07f + (i / 45f - .5f) * Mathf.PI * 2f;
                float sweep = Mathf.Sin(angle - features.Part) * (role == Role.Father ? .24f : .47f);
                for (int j = 0; j <= 10; j++)
                {
                    float fraction = j / 10f;
                    float t = .015f + fraction * (.73f + .20f * Mathf.Sin(i * 19.2f));
                    float center = angle + sweep * fraction + .125f * Mathf.Sin(fraction * 3 + angle);
                    float span = (.013f + .010f * Mathf.Sin(i * 23.7f + 1)) * Mathf.Sin(fraction * 2.7f + .26f);
                    shape.Add(HairPoint(center - span, t, .0026f), new Vector2(0, t));
                    shape.Add(HairPoint(center + span, t, .0026f), new Vector2(1, t));
                    if (j > 0)
                    {
                        int vertex = shape.Count - 4;
                        shape.Quad(vertex, vertex + 2, vertex + 1, vertex + 3);
                    }
                }
            }
            return shape.ToMesh();
        }

        private void Glasses(Transform head)
        {
            Material rim = IntroArtAssets.Material("Portraits · matte tortoiseshell", "#452D24", smoothness: .19f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .044f;
                var previous = new Vector3(x + .030f, .157f, -.100f);
                for (int i = 1; i <= 14; i++)
                {
                    float a = Mathf.PI * 2 * i / 14;
                    float X = x + .030f * Mathf.Sign(Mathf.Cos(a)) * Mathf.Pow(Mathf.Abs(Mathf.Cos(a)), .65f);
                    float Y = .157f + .019f * Mathf.Sign(Mathf.Sin(a)) * Mathf.Pow(Mathf.Abs(Mathf.Sin(a)), .65f);
                    Vector3 next = new(X, Y, -.106f + Mathf.Abs(X) * .10f);
                    Segment(head, "Fine glasses frame", previous, next, .0035f, rim);
                    previous = next;
                }
                Segment(head, "Glasses arm", new Vector3(side * .075f, .162f, -.098f),
                    new Vector3(side * .095f, .156f, .035f), .004f, rim);
            }
            Segment(head, "Bridged glasses frame", new Vector3(-.015f, .163f, -.104f), new Vector3(.015f, .164f, -.104f), .004f, rim);
        }

        private Mesh Make(string name, Func<Mesh> shape) => IntroArtAssets.Mesh($"Portrait II · {role} · {name}", shape);

        private static Mesh Ribbon(Func<float, bool, Vector3> at)
        {
            var shape = new Surface();
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 6f - 1f;
                shape.Add(at(t, false), new Vector2(i / 12f, 0));
                shape.Add(at(t, true), new Vector2(i / 12f, 1));
                if (i > 0)
                {
                    int vertex = i * 2 - 2;
                    shape.Quad(vertex, vertex + 1, vertex + 2, vertex + 3);
                }
            }
            return shape.ToMesh();
        }

        private static Mesh Disc(int count)
        {
            var shape = new Surface();
            shape.Add(Vector3.zero, new Vector2(.5f, .5f));
            for (int i = 0; i <= count; i++)
            {
                float angle = -Mathf.PI * 2 * i / count;
                var vertex = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                shape.Add(vertex, (Vector2)vertex * .5f + Vector2.one * .5f);
                if (i > 0)
                    shape.Triangle(0, i, i + 1);
            }
            return shape.ToMesh();
        }

        private static float Profile(float y, params (float y, float amount)[] profile)
        {
            for (int i = 1; i < profile.Length; i++)
            {
                if (y > profile[i].y)
                    continue;
                return Mathf.Lerp(profile[i - 1].amount, profile[i].amount, Mathf.InverseLerp(profile[i - 1].y, profile[i].y, y));
            }
            return profile[^1].amount;
        }

        private static float Bell(float value, float center, float extent)
        {
            float scaled = (value - center) / extent;
            return Mathf.Exp(-scaled * scaled);
        }

        private sealed class Surface
        {
            private readonly List<Vector3> vertices = new();
            private readonly List<Vector2> uv = new();
            private readonly List<int> triangles = new();
            public int Count => vertices.Count;

            public void Add(Vector3 position, Vector2 texcoord)
            {
                vertices.Add(position);
                uv.Add(texcoord);
            }

            public void Triangle(int a, int b, int c)
            {
                if (Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]).sqrMagnitude <= 1e-17f)
                    return;
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
            }

            public void Quad(int a, int b, int c, int d)
            {
                Triangle(a, b, c);
                Triangle(c, b, d);
            }

            public Mesh ToMesh()
            {
                var mesh = new Mesh();
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
