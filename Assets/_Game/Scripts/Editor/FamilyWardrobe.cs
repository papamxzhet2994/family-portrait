using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static FamilyPortrait.Editor.ApartmentSet;
using Role = FamilyPortrait.Editor.FamilyActor.Role;

namespace FamilyPortrait.Editor
{
    internal sealed class FamilyWardrobe
    {
        private readonly struct Section
        {
            public readonly float Y, Width, Depth, X, Z, Flex;

            public Section(float y, float width, float depth, float x = 0, float z = 0, float flex = 0)
            {
                Y = y;
                Width = width;
                Depth = depth;
                X = x;
                Z = z;
                Flex = flex;
            }
        }

        private readonly Transform root;
        private readonly Role role;
        private readonly Material skin;
        private readonly Material cloth;
        private readonly Material trim;
        private readonly Material layer;
        private readonly Material pants;
        private readonly Material sole;
        private readonly Material shoe;
        private readonly Material nail;
        private readonly Section[] torso;
        private readonly float shoulder;
        private readonly float armWidth;
        private readonly float upperLength;
        private readonly float foreLength;

        public FamilyWardrobe(Transform root, Role role, Material skin, PrototypeArt art)
        {
            this.root = root;
            this.role = role;
            this.skin = skin;
            string path = $"{InitialPrototypeBuilder.Root}/Art/Textures/Opening/Cloth-{role}.png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            cloth = IntroArtAssets.Material($"{role} wardrobe fabric", "#FFFFFF", texture, .15f);
            if (texture != null && cloth.GetTexture("_BaseMap") == null)
            {
                cloth.SetTexture("_BaseMap", texture);
                EditorUtility.SetDirty(cloth);
            }

            string trimColor;
            string layerColor;
            string pantsColor;
            switch (role)
            {
                case Role.Mother:
                    trimColor = "#54403E";
                    layerColor = "#988C79";
                    pantsColor = "#55514D";
                    shoulder = .164f;
                    armWidth = .83f;
                    upperLength = .255f;
                    foreLength = .232f;
                    torso = new[]
                    {
                        new Section(.774f, .163f, .111f, -.009f, .009f), new Section(.807f, .183f, .123f, -.005f, .008f),
                        new Section(.893f, .178f, .120f, .004f, .012f), new Section(1.025f, .153f, .106f, .008f, .012f),
                        new Section(1.137f, .171f, .127f, 0, -.005f), new Section(1.234f, .183f, .113f, -.003f, .008f),
                        new Section(1.296f, .181f, .095f, -.002f, .017f), new Section(1.365f, .112f, .069f, .002f, .026f),
                        new Section(1.405f, .063f, .051f, .002f, .025f)
                    };
                    break;
                case Role.Father:
                    trimColor = "#655C45";
                    layerColor = "#939481";
                    pantsColor = "#4B4B41";
                    shoulder = .183f;
                    armWidth = 1.05f;
                    upperLength = .274f;
                    foreLength = .243f;
                    torso = new[]
                    {
                        new Section(.794f, .169f, .109f, 0, .016f), new Section(.826f, .189f, .121f, 0, .012f),
                        new Section(.903f, .202f, .138f, -.003f, .001f), new Section(1.019f, .192f, .145f, -.004f, -.004f),
                        new Section(1.127f, .191f, .132f, .004f, .009f), new Section(1.239f, .203f, .120f, .005f, .014f),
                        new Section(1.305f, .198f, .107f, .005f, .015f), new Section(1.365f, .135f, .077f, .001f, .017f),
                        new Section(1.408f, .071f, .057f, 0, .022f)
                    };
                    break;
                case Role.Aunt:
                    trimColor = "#62534D";
                    layerColor = "#A69B8B";
                    pantsColor = "#634D46";
                    shoulder = .161f;
                    armWidth = .88f;
                    upperLength = .25f;
                    foreLength = .223f;
                    torso = new[]
                    {
                        new Section(.753f, .182f, .117f, .007f, .018f), new Section(.788f, .201f, .126f, .009f, .012f),
                        new Section(.897f, .193f, .131f, .003f, .006f), new Section(1.030f, .171f, .117f, -.001f, .003f),
                        new Section(1.148f, .181f, .142f, -.004f, -.004f), new Section(1.241f, .188f, .121f, .003f, .011f),
                        new Section(1.297f, .167f, .102f, .002f, .017f), new Section(1.364f, .107f, .074f, -.003f, .027f),
                        new Section(1.405f, .060f, .048f, -.002f, .024f)
                    };
                    break;
                default:
                    trimColor = "#374144";
                    layerColor = "#807F71";
                    pantsColor = "#4B4845";
                    shoulder = .175f;
                    armWidth = .96f;
                    upperLength = .267f;
                    foreLength = .248f;
                    torso = new[]
                    {
                        new Section(.777f, .164f, .108f, -.005f, .016f), new Section(.819f, .182f, .119f, -.006f, .013f),
                        new Section(.914f, .178f, .119f, -.009f, .012f), new Section(1.020f, .166f, .112f, -.008f, .009f),
                        new Section(1.129f, .176f, .127f, -.003f, .006f), new Section(1.238f, .194f, .121f, .001f, .013f),
                        new Section(1.300f, .190f, .108f, .006f, .013f), new Section(1.366f, .127f, .078f, .007f, .021f),
                        new Section(1.411f, .062f, .055f, .003f, .022f)
                    };
                    break;
            }

            trim = IntroArtAssets.Material($"{role} wardrobe binding", trimColor, art.Cloth.GetTexture("_BaseMap"));
            layer = IntroArtAssets.Material($"{role} wardrobe underlayer", layerColor, art.Cloth.GetTexture("_BaseMap"));
            pants = IntroArtAssets.Material($"{role} wardrobe trousers", pantsColor, art.Cloth.GetTexture("_BaseMap"));
            shoe = IntroArtAssets.Material($"{role} wardrobe leather", role == Role.Aunt ? "#483733" : "#403732",
                art.Bakelite.GetTexture("_BaseMap"), .31f);
            sole = IntroArtAssets.Material("Wardrobe rubber sole", "#32302D", art.Bakelite.GetTexture("_BaseMap"));
            nail = IntroArtAssets.Material($"{role} wardrobe nailbeds", role is Role.Mother or Role.Aunt ? "#AD827C" : "#98746A",
                art.Skin.GetTexture("_BaseMap"), .2f);
        }

        public void Torso()
        {
            Model(root, "Tailored torso", IntroArtAssets.Mesh($"{role} garment silhouette", () =>
                Fabric(24, torso, .0075f, (int)role + 5, .82f)), cloth, Vector3.zero, Vector3.one);
            Model(root, "Trouser waist", IntroArtAssets.Mesh($"{role} trouser waist", () => Fabric(20, new[]
            {
                new Section(.755f, .112f, .074f, 0, .026f),
                new Section(.794f, .170f, .106f, 0, .014f),
                new Section(.867f, .172f, .109f, 0, .009f),
                new Section(.907f, .158f, .101f, 0, .014f)
            }, .004f, 3, .85f)), pants, Vector3.zero, Vector3.one);
            Model(root, "Neck and collarbone", IntroArtAssets.Mesh("Wardrobe neck and collarbone", () =>
                FamilyActor.Rings(18,
                    (1.333f, 0, 0, 0, .019f), (1.350f, .080f, .066f, 0, .009f),
                    (1.388f, .060f, .056f, 0, .010f), (1.422f, .056f, .049f, 0, .016f),
                    (1.458f, .059f, .051f, 0, .020f), (1.472f, 0, 0, 0, .022f))),
                skin, Vector3.zero, Vector3.one);

            switch (role)
            {
                case Role.Mother:
                    Panel("Faded jersey below cardigan", layer, .004f, (.798f, -.009f, .018f), (1.052f, .003f, .035f),
                        (1.22f, -.003f, .059f), (1.329f, .002f, .080f), (1.365f, .004f, .066f));
                    Panel("Cardigan left edge", trim, .008f, (.793f, -.033f, .010f), (1.052f, -.034f, .012f),
                        (1.22f, -.062f, .013f), (1.335f, -.078f, .015f), (1.371f, -.061f, .012f));
                    Panel("Cardigan right edge", trim, .008f, (.793f, .014f, .010f), (1.052f, .040f, .012f),
                        (1.22f, .056f, .013f), (1.329f, .082f, .015f), (1.363f, .070f, .012f));
                    Panel("Cardigan pocket", trim, .004f, (.882f, .101f, .039f), (.925f, .098f, .046f),
                        (.934f, .101f, .045f));
                    Buttons(4, .825f, .077f, -.031f);
                    break;
                case Role.Father:
                    Panel("Polo beneath sweater", layer, .006f, (1.211f, .004f, .003f), (1.298f, .003f, .051f),
                        (1.344f, .004f, .076f), (1.401f, 0, .064f));
                    Panel("Sweater rib left", trim, .011f, (1.207f, -.003f, .010f), (1.292f, -.053f, .013f),
                        (1.345f, -.079f, .015f), (1.389f, -.072f, .011f));
                    Panel("Sweater rib right", trim, .011f, (1.207f, .012f, .009f), (1.293f, .057f, .012f),
                        (1.350f, .081f, .014f), (1.390f, .070f, .011f));
                    Panel("Inner collar fold", layer, .015f, (1.308f, .026f, .004f), (1.369f, .033f, .034f),
                        (1.407f, .040f, .026f));
                    break;
                case Role.Aunt:
                    Panel("Blouse front facing", trim, .008f, (.860f, .008f, .013f), (1.060f, .003f, .015f),
                        (1.227f, -.004f, .015f), (1.325f, -.013f, .025f), (1.369f, .000f, .052f));
                    Panel("Soft collar left", layer, .015f, (1.268f, -.040f, .005f), (1.337f, -.059f, .029f),
                        (1.399f, -.047f, .017f));
                    Panel("Soft collar right", layer, .015f, (1.264f, .039f, .004f), (1.329f, .063f, .030f),
                        (1.401f, .037f, .018f));
                    Buttons(4, .898f, .096f, .002f);
                    break;
                default:
                    Panel("Faded tee under plaid shirt", layer, .005f, (.799f, -.001f, .014f), (1.065f, .016f, .025f),
                        (1.225f, .014f, .052f), (1.348f, .007f, .057f), (1.401f, .001f, .051f));
                    Panel("Turned placket left", trim, .010f, (.806f, -.019f, .008f), (1.086f, -.015f, .008f),
                        (1.235f, -.039f, .010f), (1.348f, -.062f, .029f), (1.401f, -.047f, .021f));
                    Panel("Turned placket right", trim, .010f, (.799f, .013f, .009f), (1.08f, .046f, .010f),
                        (1.239f, .060f, .011f), (1.341f, .069f, .029f), (1.399f, .049f, .021f));
                    Panel("Upper patch pocket", cloth, .009f, (1.105f, -.107f, .030f), (1.129f, -.101f, .042f),
                        (1.220f, -.102f, .043f));
                    Panel("Pocket topstitch", trim, .013f, (1.207f, -.102f, .044f), (1.215f, -.102f, .044f));
                    break;
            }
        }

        public Transform Arm(int side, out Transform elbow)
        {
            string hand = side < 0 ? "Left" : "Right";
            Transform upper = Group(root, $"{hand} shoulder", new Vector3(side * shoulder, 1.284f, .020f));
            elbow = Group(upper, $"{hand} elbow", new Vector3(side * .010f, -upperLength, .005f));
            float cuffEnd = role == Role.Aunt ? -.170f : -foreLength + .010f;
            float sleeveBottom = cuffEnd - upperLength;
            float w = armWidth;
            var sleeve = new[]
            {
                new Section(sleeveBottom, .033f*w, .037f*w, .010f*side, -.003f, 1),
                new Section(sleeveBottom + .027f, .046f*w, .044f*w, .011f*side, .000f, 1),
                new Section(-upperLength - .092f, .054f*w, .054f*w, .012f*side, .009f, 1),
                new Section(-upperLength - .049f, .058f*w, .059f*w, .012f*side, .006f, .92f),
                new Section(-upperLength - .021f, .058f*w, .060f*w, .011f*side, .005f, .75f),
                new Section(-upperLength, .059f*w, .060f*w, .010f*side, .005f, .52f),
                new Section(-upperLength + .026f, .063f*w, .062f*w, .009f*side, .007f, .24f),
                new Section(-upperLength + .070f, .065f*w, .071f*w, .011f*side, .013f, 0),
                new Section(-.082f, .078f*w, .076f*w, .004f*side, .008f, 0),
                new Section(-.023f, .088f*w, .078f*w, -.008f*side, .001f, 0),
                new Section(.030f, .071f*w, .063f*w, -.025f*side, .001f, 0),
                new Section(.056f, .032f*w, .049f*w, -.039f*side, .001f, 0),
                new Section(.062f, 0, 0, -.047f*side, .003f, 0)
            };
            Skin(upper, elbow, $"{role} {hand} shaped continuous sleeve", sleeve, cloth, (int)role + side + 10, .0056f);

            Mesh cuff = IntroArtAssets.Mesh($"{role} woven sleeve binding", () => Fabric(14, new[]
            {
                new Section(-.018f, .034f*w, .036f*w), new Section(-.012f, .036f*w, .036f*w),
                new Section(.015f, .041f*w, .043f*w), new Section(.024f, .039f*w, .042f*w)
            }, .0012f, 3, .82f));
            Model(elbow, "Wrist binding", cuff, trim, new Vector3(.001f * side, cuffEnd, -.008f), Vector3.one);
            if (role == Role.Aunt)
            {
                Mesh wrist = IntroArtAssets.Mesh("Aunt uncovered forearm", () => Fabric(14, new[]
                {
                    new Section(-.062f, .028f, .025f), new Section(-.037f, .030f, .027f),
                    new Section(.008f, .035f, .031f), new Section(.020f, .037f, .033f)
                }, 0, 4, .85f));
                Model(elbow, "Uncovered forearm", wrist, skin, new Vector3(0, cuffEnd, -.007f), Vector3.one);
            }
            BuildHand(elbow, side, w);
            return upper;
        }

        public Transform Leg(int side, out Transform knee)
        {
            string foot = side < 0 ? "Left" : "Right";
            float fit = role == Role.Aunt ? 1.12f : role == Role.Mother ? .91f : 1f;
            Transform hip = Group(root, $"{foot} hip", new Vector3(.100f * side, .862f, .015f));
            knee = Group(hip, $"{foot} knee", new Vector3(.011f * side, -.381f, -.003f));
            var leg = new[]
            {
                new Section(-.811f, .053f * fit, .051f * fit, .011f * side, .006f, 1),
                new Section(-.791f, .057f * fit, .059f * fit, .010f * side, .004f, 1),
                new Section(-.759f, .055f * fit, .053f * fit, .010f * side, .013f, 1),
                new Section(-.696f, .058f * fit, .057f * fit, .013f * side, .010f, 1),
                new Section(-.598f, .065f * fit, .070f * fit, .011f * side, .013f, 1),
                new Section(-.467f, .066f * fit, .072f * fit, .010f * side, .008f, 1),
                new Section(-.414f, .067f * fit, .067f * fit, .011f * side, -.001f, .86f),
                new Section(-.382f, .074f * fit, .069f * fit, .009f * side, -.010f, .58f),
                new Section(-.351f, .075f * fit, .075f * fit, .008f * side, -.007f, .31f),
                new Section(-.311f, .078f * fit, .085f * fit, .008f * side, -.004f, .06f),
                new Section(-.227f, .090f * fit, .086f * fit, .009f * side, .003f, 0),
                new Section(-.104f, .095f * fit, .092f * fit, .008f * side, .005f, 0),
                new Section(.002f, .101f * fit, .094f * fit, .001f * side, .010f, 0),
                new Section(.043f, .079f * fit, .082f * fit, -.014f * side, .017f, 0),
                new Section(.059f, 0, 0, -.026f * side, .023f, 0)
            };
            Skin(hip, knee, $"{role} {foot} shaped continuous trouser", leg, pants, (int)role + side + 20, .0061f);
            BuildShoe(knee, side);
            return hip;
        }

        private void BuildShoe(Transform knee, int side)
        {
            bool narrow = role is Role.Mother or Role.Aunt;
            float width = narrow ? .061f : .069f;
            float length = narrow ? .109f : .122f;
            Transform foot = Group(knee, "Foot", new Vector3(0, -.481f, .003f));
            foot.localRotation = Quaternion.Euler(0, side * 4f, 0);
            Mesh bottom = IntroArtAssets.Mesh($"{role} separate shaped sole", () => Fabric(20, new[]
            {
                new Section(0, 0, 0, 0, -.033f), new Section(0, width - .006f, length - .004f, 0, -.035f),
                new Section(.009f, width + .003f, length, 0, -.035f),
                new Section(.019f, width + .001f, length, 0, -.035f),
                new Section(.023f, 0, 0, 0, -.035f)
            }, .0009f, 3, .7f));
            Model(foot, "Rounded welt and rubber sole", bottom, sole, Vector3.zero, Vector3.one);
            Mesh upper = IntroArtAssets.Mesh($"{role} folded leather upper", () => Fabric(20, new[]
            {
                new Section(.017f, width, length, 0, -.034f), new Section(.032f, width, length, 0, -.033f),
                new Section(.048f, width - .005f, length - .009f, 0, -.036f),
                new Section(.061f, width - .010f, length - .021f, 0, -.032f),
                new Section(.089f, .049f, .068f, 0, .006f), new Section(.107f, .043f, .042f, 0, .020f),
                new Section(.115f, 0, 0, 0, .021f)
            }, .0017f, 9, .74f));
            Model(foot, "Creased leather", upper, shoe, Vector3.zero, Vector3.one);
        }

        private void BuildHand(Transform elbow, int side, float scale)
        {
            string hand = side < 0 ? "Left" : "Right";
            Transform palm = Group(elbow, hand + " hand", new Vector3(.001f * side, -foreLength, -.005f));
            palm.localRotation = Quaternion.Euler(0, side * -17f, side * 4f);
            palm.localScale = Vector3.one * Mathf.Lerp(.90f, 1.08f, Mathf.InverseLerp(.83f, 1.05f, scale));
            Mesh fingers = IntroArtAssets.Mesh($"{role} {hand} relaxed hand", () => HandMesh(side));
            Model(palm, "Palm, four fingers and opposable thumb", fingers, skin, Vector3.zero, Vector3.one);
            Mesh nails = IntroArtAssets.Mesh($"{role} {hand} muted nails", () => Fingernails(side));
            Model(palm, "Nailbeds", nails, nail, Vector3.zero, Vector3.one);
        }

        private static readonly float[] FingerBaseX = { -.029f, -.011f, .008f, .025f };
        private static readonly float[] FingerLength = { .061f, .070f, .066f, .051f };
        private static readonly float[] FingerBaseY = { -.069f, -.075f, -.073f, -.065f };

        private static Mesh HandMesh(int side)
        {
            var parts = new List<CombineInstance>();
            AddPart(parts, Fabric(12, new[]
            {
                new Section(-.080f, .028f, .016f, -.002f * side, -.001f),
                new Section(-.072f, .038f, .024f, -.002f * side, .001f),
                new Section(-.049f, .040f, .028f, -.002f * side, .006f),
                new Section(-.022f, .031f, .023f, .002f * side, .003f),
                new Section(.004f, .026f, .024f, 0, .003f),
                new Section(.019f, .0265f, .024f, 0, .002f)
            }, .0010f, 7, .8f));

            for (int i = 0; i < FingerBaseX.Length; i++)
            {
                float x = FingerBaseX[i] * side;
                float y = FingerBaseY[i];
                float length = FingerLength[i];
                float z = .001f + .003f * i;
                float spread = side * (-.005f + .004f * i);
                AddPart(parts, Fabric(8, new[]
                {
                    new Section(y - length, 0, 0, x + spread, z - .020f),
                    new Section(y - length + .006f, .0067f, .007f, x + spread, z - .018f),
                    new Section(y - length * .76f, .0071f, .008f, x + spread * .8f, z - .012f),
                    new Section(y - length * .53f, .0081f, .009f, x + spread * .65f, z - .006f),
                    new Section(y - length * .25f, .0084f, .010f, x + spread * .35f, z - .002f),
                    new Section(y + .004f, .0103f, .012f, x, z),
                    new Section(y + .014f, .010f, .011f, x, z + .001f)
                }, .0004f, i + 2, .85f));
            }
            AddPart(parts, Fabric(9, new[]
            {
                new Section(-.094f, 0, 0, .058f * side, -.022f),
                new Section(-.086f, .008f, .010f, .057f * side, -.018f),
                new Section(-.070f, .010f, .013f, .052f * side, -.012f),
                new Section(-.054f, .012f, .015f, .044f * side, -.004f),
                new Section(-.035f, .016f, .016f, .026f * side, .004f),
                new Section(-.027f, .013f, .013f, .024f * side, .009f)
            }, .0008f, 13, .86f));
            return Combine(parts);
        }

        private static Mesh Fingernails(int side)
        {
            var parts = new List<CombineInstance>();
            for (int i = 0; i < FingerBaseX.Length; i++)
            {
                float x = FingerBaseX[i] * side + side * (-.005f + .004f * i);
                float y = FingerBaseY[i] - FingerLength[i] + .013f;
                float z = .001f + .003f * i - .012f;
                AddPart(parts, FamilyActor.Rings(8,
                    (y - .008f, 0, 0, x, z - .0005f), (y - .005f, .0044f, .0020f, x, z),
                    (y + .004f, .0041f, .0020f, x, z + .0021f), (y + .007f, 0, 0, x, z + .0019f)));
            }
            return Combine(parts);
        }

        private static void AddPart(List<CombineInstance> parts, Mesh mesh) => parts.Add(new CombineInstance
        {
            mesh = mesh,
            transform = Matrix4x4.identity
        });

        private static Mesh Combine(List<CombineInstance> parts)
        {
            var combined = new Mesh();
            combined.CombineMeshes(parts.ToArray());
            foreach (CombineInstance part in parts)
                UnityEngine.Object.DestroyImmediate(part.mesh);
            return combined;
        }

        private static void Skin(Transform proximal, Transform distal, string meshName, Section[] sections, Material material,
            int seed, float rumple)
        {
            Transform item = Group(proximal, meshName);
            var renderer = item.gameObject.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.rootBone = proximal;
            renderer.bones = new[] { proximal, distal };
            renderer.sharedMesh = IntroArtAssets.Mesh(meshName, () =>
            {
                Mesh mesh = Fabric(18, sections, rumple, seed, .84f, true);
                mesh.bindposes = new[] { Matrix4x4.identity, distal.worldToLocalMatrix * item.localToWorldMatrix };
                return mesh;
            });
            Bounds bounds = renderer.sharedMesh.bounds;
            bounds.Expand(new Vector3(.34f, .30f, .94f));
            renderer.localBounds = bounds;
        }

        private void Buttons(int count, float from, float step, float x)
        {
            Mesh button = IntroArtAssets.Mesh("Wardrobe flattened button", () => FamilyActor.Rings(10,
                (0, 0, 0, 0, 0), (0, .0068f, .0068f, 0, 0), (.002f, .0068f, .0068f, 0, 0),
                (.003f, .005f, .005f, 0, 0), (.003f, 0, 0, 0, 0)));
            for (int i = 0; i < count; i++)
            {
                float y = from + step * i;
                var buttonModel = Model(root, "Sewn button", button, layer, new Vector3(x, y, Front(x, y) - .012f), Vector3.one);
                buttonModel.localRotation = Quaternion.Euler(-90, 8f * i, 0);
            }
        }

        private void Panel(string name, Material material, float raised, params (float y, float x, float halfWidth)[] edges)
        {
            Mesh mesh = IntroArtAssets.Mesh($"{role} {name}", () =>
            {
                const int span = 5;
                var vertices = new List<Vector3>();
                var uv = new List<Vector2>();
                var faces = new List<int>();
                for (int row = 0; row < edges.Length; row++)
                {
                    var (y, xCenter, half) = edges[row];
                    for (int i = 0; i <= span; i++)
                    {
                        float column = i / (float)span;
                        float x = xCenter + (column * 2f - 1f) * half;
                        vertices.Add(new Vector3(x, y, Front(x, y) - raised));
                        uv.Add(new Vector2(column * .78f, y * 1.58f));
                    }
                    if (row > 0) Stitch(faces, (row - 1) * (span + 1), row * (span + 1), span, true, true);
                }
                return MeshFrom(vertices, uv, faces);
            });
            Model(root, name, mesh, material, Vector3.zero, Vector3.one);
        }

        private float Front(float x, float y)
        {
            int above = 1;
            while (above < torso.Length - 1 && y > torso[above].Y)
                above++;
            Section low = torso[above - 1];
            Section high = torso[above];
            float blend = Mathf.InverseLerp(low.Y, high.Y, y);
            x -= Mathf.Lerp(low.X, high.X, blend);
            float width = Mathf.Lerp(low.Width, high.Width, blend);
            float depth = Mathf.Lerp(low.Depth, high.Depth, blend);
            float angle = Mathf.Asin(Mathf.Pow(Mathf.Clamp01(Mathf.Abs(x) / width), 1f / .82f));
            return Mathf.Lerp(low.Z, high.Z, blend) - Mathf.Pow(Mathf.Max(0, Mathf.Cos(angle)), .82f) * depth;
        }

        private static Mesh Fabric(int sides, IReadOnlyList<Section> sections, float rumple, int seed,
            float boxiness, bool weighted = false)
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var faces = new List<int>();
            var weights = weighted ? new List<BoneWeight>() : null;
            float firstY = sections[0].Y;
            float lastY = sections[sections.Count - 1].Y;
            int span = sides + 1;
            for (int row = 0; row < sections.Count; row++)
            {
                Section section = sections[row];
                for (int i = 0; i <= sides; i++)
                {
                    float u = i / (float)sides;
                    float angle = Mathf.PI * (1f + 2f * u);
                    float sin = Mathf.Sin(angle);
                    float cos = Mathf.Cos(angle);
                    float shapeX = Mathf.Sign(sin) * Mathf.Pow(Mathf.Abs(sin), boxiness);
                    float shapeZ = -Mathf.Sign(cos) * Mathf.Pow(Mathf.Abs(cos), boxiness);
                    float fold = Mathf.Sin(angle * 9f + section.Y * 35f + seed) * .32f
                        + Mathf.Sin(angle * 5f - section.Y * 42f - row * .20f + seed * .67f) * .47f
                        + Mathf.Sin(angle * 2f + section.Y * 17f - seed) * .21f;
                    float offset = section.Width > 0 ? fold * rumple : 0f;
                    float y = section.Y + offset * .28f;
                    vertices.Add(new Vector3(section.X + shapeX * (section.Width + offset), y,
                        section.Z + shapeZ * (section.Depth + offset)));
                    uv.Add(new Vector2(u, Mathf.InverseLerp(firstY, lastY, section.Y)));
                    if (weights != null)
                    {
                        bool useDistal = section.Flex >= .5f;
                        weights.Add(new BoneWeight
                        {
                            boneIndex0 = useDistal ? 1 : 0,
                            boneIndex1 = useDistal ? 0 : 1,
                            weight0 = Mathf.Max(section.Flex, 1 - section.Flex),
                            weight1 = Mathf.Min(section.Flex, 1 - section.Flex)
                        });
                    }
                }
                if (row > 0)
                    Stitch(faces, (row - 1) * span, row * span, sides,
                        sections[row - 1].Width > 0, section.Width > 0);
            }
            Mesh mesh = MeshFrom(vertices, uv, faces);
            Vector3[] normals = mesh.normals;
            for (int row = 0; row < sections.Count; row++)
            {
                int first = row * span;
                int last = first + sides;
                Vector3 seam = (normals[first] + normals[last]).normalized;
                normals[first] = seam;
                normals[last] = seam;
            }
            mesh.normals = normals;
            if (weights != null)
                mesh.boneWeights = weights.ToArray();
            return mesh;
        }

        private static void Stitch(List<int> faces, int bottom, int top, int sides, bool lower, bool upper)
        {
            for (int i = 0; i < sides; i++)
            {
                if (lower)
                {
                    faces.Add(bottom + i);
                    faces.Add(top + i);
                    faces.Add(bottom + i + 1);
                }
                if (upper)
                {
                    faces.Add(bottom + i + 1);
                    faces.Add(top + i);
                    faces.Add(top + i + 1);
                }
            }
        }

        private static Mesh MeshFrom(List<Vector3> vertices, List<Vector2> uv, List<int> faces)
        {
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
