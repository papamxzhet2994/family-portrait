using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace FamilyPortrait.Editor
{
    internal static partial class BigMouthShotBuilder
    {
        private const string StrikeRoot = "Assets/_Game/Floors/ChildhoodI/Resources";

        [MenuItem("Family Portrait/CHILDHOOD I/Собрать объёмные атаки")]
        public static void BuildStrikes()
        {
            const string folder = StrikeRoot + "/ChildhoodStrikes/";
            if (!AssetDatabase.IsValidFolder(StrikeRoot + "/ChildhoodStrikes"))
                AssetDatabase.CreateFolder(StrikeRoot, "ChildhoodStrikes");
            if (!AssetDatabase.LoadAssetAtPath<Material>(folder + "Surface.mat"))
                AssetDatabase.CopyAsset(Root + "Projectiles.mat", folder + "Surface.mat");
            void Bake(string name, System.Action<Sculpt> build)
            {
                var sculpt = new Sculpt();
                build(sculpt);
                sculpt.Save(name, folder);
            }

            Bake("Whisper", m => m.Mandibles(true));
            Bake("Mite", m => m.Mandibles(false));
            Bake("Crawler", m => m.Rake());
            Bake("Tantrum", m => m.Knuckles());
            Bake("Toy", m => m.Clockwork());
            Bake("Watcher", m => m.Muzzle(0));
            Bake("Mockery", m => m.Muzzle(1));
            Bake("Spitter", m => m.Muzzle(2));
            Bake("Spittle", m => m.Spittle());
            Bake("Counter", m => m.Quills(true));
            Bake("Tick", m => m.Quills(false));
            Bake("Popper", m => m.Burst());
            Bake("WindUp", m => m.Ratchet());
            Bake("Dustling", m => m.Lint());
            Bake("Fly", m => m.Sting(1));
            Bake("Splitter", m => m.Sting(2));
            Bake("SplitterWhelp", m => m.Sting(3));
            Bake("Infection", m => m.Sludge());
            AssetDatabase.SaveAssets();
        }

        // Local forward is the committed aim. One unit is the contact radius.
        // Each closed section carries its own pivot for the vertex animation.
        private sealed partial class Sculpt
        {
            private static readonly Color Brass = new(.85f, .52f, .23f);
            private static readonly Color Bile = new(.72f, .89f, .29f);
            private static readonly Color Violet = new(.82f, .55f, .95f);
            private static Vector3 Radial(float a) => new(Cos(a), 0f, Sin(a));
            private static Vector3 Dial(float a) => new(Cos(a), Sin(a), 0f);

            private void Bead(Vector3 center, float radius, float height, Color dye, int joint = 0)
            {
                Loft(8, 6, t => center + up * ((2*t-1)*height),
                    t => Round(radius * Sqrt(Max(.004f, 4*t*(1-t)))),
                    t => Color.Lerp(dye * .52f, dye, t*1.6f), joint, .88f);
            }

            private void Fang(Vector3 start, Vector3 reach, Vector3 bend, float root, Color dye, int joint = 0)
            {
                Loft(7, 7, t => start + reach*t + bend*(t*t),
                    t => new Vector2(root, root*.73f) * (.018f + Pow(1-t, .76f)),
                    t => Color.Lerp(Pulp, dye, SmoothStep(.12f, 1, t*2.85f)), joint, .83f);
            }

            internal void Mandibles(bool whisper)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int joint = side * (whisper ? 4 : 5);
                    Vector3 Jaw(float t) => new(side*(.21f + .47f*Sin(PI*t*.87f) - .29f*t*t),
                        (whisper ? .33f : .12f) * side * Sin(PI*t), .08f + .91f*t);
                    Loft(9, 15, Jaw, t => Round(.13f * (1-t*t) + .009f),
                        t => Color.Lerp(whisper ? Pulp : Blood, Bone, t*t), joint);
                    for (int k = 0; k < (whisper ? 7 : 3); k++)
                    {
                        float f = .26f + k*(whisper ? .105f : .24f);
                        Fang(Jaw(f), left * (side * (.25f + .06f*Sin(k*3.7f))),
                            back*.13f, .077f, Bone, joint);
                    }
                }
            }

            internal void Rake()
            {
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 wrist = new(.21f*k, .035f, .17f);
                    Vector3 joint = new(.32f*k, .30f + .08f*Cos(k*2), .64f);
                    Loft(8, 4, t => Vector3.Lerp(wrist, joint, t), t => Round(.087f-.026f*t),
                        t => Color.Lerp(Pulp, Bone, t), 9);
                    Bead(joint, .097f, .104f, Blood, 9);
                    Fang(joint, new(.08f*k, .12f, .56f), new(0,-.52f,-.21f-.09f*Abs(k)), .102f, Bone, 9);
                }
            }

            internal void Knuckles()
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var palm = new Vector3(.43f*side, 0, .52f);
                    Bead(palm, .31f, .27f, Pulp, side*10);
                    for (int k = -1; k <= 1; k++)
                    {
                        var knuckle = palm + new Vector3(.14f*k, .08f-.05f*Abs(k), .14f-.045f*k*side);
                        Bead(knuckle, .118f, .17f, Blood, side*10);
                        Fang(knuckle, forward*.30f, down*.15f, .096f, Bone, side*10);
                    }
                }
            }

            internal void Clockwork()
            {
                Loft(6, 62, t => Radial(t*PI*5) * (.39f + .43f*t) + up*(.04f+.23f*t),
                    t => Round(.042f), t => Color.Lerp(Brass, Bone, t), 6, .9f);
                for (int k = 0; k < 15; k++)
                {
                    Vector3 ray = Radial(k*2.4f);
                    Fang(ray*(.57f+.14f*Sin(k)), ray*.24f, up*.16f, .096f, k%3 == 0 ? Brass : Bone, 7);
                }
            }

            internal void Muzzle(int kind)
            {
                Color color = kind == 0 ? Amber : kind == 1 ? Lip : Bile;
                int count = kind == 1 ? 12 : 8;
                for (int k = 0; k < count; k++)
                {
                    float a = k*PI*2/count;
                    Vector3 ray = Dial(a);
                    if (kind == 1) ray.y *= .57f;
                    Vector3 root = ray*.43f;
                    if (kind == 2)
                        Bead(root + forward*(.18f*Cos(k*8)), .16f, .21f, Bile, 11);
                    else
                    {
                        Vector3 curl = kind == 0 ? Dial(a+PI*.5f)*.38f : -ray*.30f;
                        Fang(root, ray*.42f+forward*.42f, curl, .14f, kind == 0 ? Amber : Bone, 11);
                        Bead(root, .16f, .15f, color, 11);
                    }
                }
            }

            internal void Spittle()
            {
                Bead(zero, .87f, .82f, Bile, 3);
                for (int k = 0; k < 10; k++)
                {
                    var root = Dial(k*2.4f)*.71f + forward*(.39f*Sin(k*3.5f));
                    Bead(root, .31f, .27f, k%3 == 0 ? Bone : Bile, 3);
                    if (k%2 == 0) Fang(root, back*1.2f, down*.42f, .17f, Bile, 2);
                }
            }

            internal void Quills(bool wave)
            {
                for (int k = 0; k < 12; k++)
                {
                    Vector3 ray = Radial(PI*k/6);
                    if (wave)
                        Fang(ray*.57f-down*.04f, up*(1.24f+.65f*Sin(k*5)) + ray*.49f,
                            back*.86f, .32f, Violet, 3);
                    else
                        Fang(ray*.33f, ray*.62f + up*(.44f+.19f*Sin(k*5)),
                            -ray*.13f, .12f, k%2 == 0 ? Brass : Bone, 6);
                }
            }

            internal void Burst()
            {
                for (int k = 0; k < 25; k++)
                {
                    var ray = Radial(k*2.4f);
                    var center = ray*(.55f+.26f*Sin(k*7.2f)) + up*.11f;
                    if (k%3 == 0) Bead(center, .11f, .145f, Blood, 7);
                    else Fang(center, ray*.24f, up*.08f, .095f, k%2 == 0 ? Lip : Bone, 7);
                }
            }

            internal void Ratchet()
            {
                Loft(7, 30, t => Radial(t*PI*2)*.69f, t => Round(.097f), t => Brass, 8);
                for (int k = 0; k < 12; k++)
                {
                    float a = PI*k/6;
                    Fang(Radial(a)*.67f, Radial(a)*.3f, Radial(a-1.57f)*.22f, .128f, Bone, 8);
                }
            }

            internal void Lint()
            {
                for (int k = 0; k < 9; k++)
                {
                    Vector3 Thread(float t) => Radial(k*.698f + 2.2f*t) * (.32f+t*.61f)
                        + up * (.16f*Sin(k+5*t));
                    Loft(6, 12, Thread, t => Round(.049f-.02f*t), t => Color.Lerp(Ink, Bone, t), 8);
                    Bead(Thread(.89f), .082f, .047f, Brass, 8);
                }
            }

            internal void Sting(int type)
            {
                for (int k = 0; k < type; k++)
                {
                    float side = k - (type-1)*.5f;
                    var root = new Vector3(side*.29f, 0f, .26f);
                    Color hue = type == 1 ? Bile : Violet;
                    Fang(root, new(.23f*side,.22f,.82f-.26f*Abs(side)), down*.33f, .14f, Bone, 12);
                    for (int j = 0; j < 3; j++)
                        Bead(root+new Vector3(side*.045f, .05f, .122f)*j, .152f-.025f*j, .13f, hue, 12);
                }
            }

            internal void Sludge()
            {
                Bead(zero, .87f, .057f, Bile*.6f);
                for (int k = 0; k < 19; k++)
                {
                    var spot = Radial(k*2.4f)*(.49f+.31f*Cos(k*3.73f));
                    Bead(spot, .21f, .068f, Bile*.73f);
                    Bead(spot+up*.039f, .107f, .12f, Bile, 13);
                }
            }
        }
    }
}
