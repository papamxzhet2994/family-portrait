using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Childhood
{
    // An authored low-poly double: tailored lofts, asymmetrical face plates and a shared
    // pixel atlas. Geometry is skinned to the actual hierarchy, not a set of primitive props.
    internal static class Stage04OtherMeArt
    {
        private enum Ink
        {
            Canvas, Jacket, Folds, Stitch, Denim, Shoe, Sole, Hair,
            Skin, Scar, Teeth, Soot, Red, Foam, Amber, Glass
        }

        private enum Joint
        {
            Pelvis, Chest, Throat, Head, Jaw, LeftPad, RightPad, LeftBrow, RightBrow,
            LeftCollar, LeftShoulder, LeftElbow, LeftHand, LeftThumb, LeftClaw,
            RightCollar, RightShoulder, RightElbow, RightHand, RightThumb, RightClaw,
            LeftHip, LeftKnee, LeftAnkle, LeftToe, RightHip, RightKnee, RightAnkle, RightToe,
            Cable, CrownSplinter, LeftSplinter, RightSplinter, BackSplinter, Headband, RibFan, SplitSeam, Count
        }

        private const float Tau = Mathf.PI * 2f;
        private static Mesh sharedSkin;
        private static Material livingMaterial, echoMaterial;
        private static Mesh approvedSkin;
        private static Material[] approvedLiving, approvedEcho;
        private static readonly string[] ApprovedSlots = { "00Cloth", "01Void", "02Collar", "03Patch", "04Thread", "05Sleeve", "06Fracture", "07Headphones", "08Metal" };
        private const string ApprovedRoot = "OtherMeEmptyShadow/";

        internal static Stage04BossRig Build(Transform root) => BuildCore(root, false);
        internal static Stage04BossRig BuildReflection(Transform root) => BuildCore(root, true);

        // These cues affect bones only. Strike orientation and beat state are locked by the encounter.
        internal static void SetSweepSide(Stage04BossRig rig, int side)
        {
            if (rig is OtherMeRig other) other.SweepSide = side < 0 ? -1 : 1;
        }

        internal static void SetActionState(Stage04BossRig rig, bool hasFollow, bool rushing)
        {
            if (rig is OtherMeRig other)
            {
                other.HasFollow = hasFollow;
                other.LiveRush = rushing;
            }
        }

        private static Stage04BossRig BuildCore(Transform root, bool echo)
        {
            var scaffold = new GameObject(echo ? "Other Me · reflected silhouette" : "Other Me · stitched anatomy").transform;
            scaffold.SetParent(root, false);
            var bones = Skeleton(scaffold);
            var skin = scaffold.gameObject.AddComponent<SkinnedMeshRenderer>();
            // Approved Empty Shadow is a native mesh already in the exact procedural
            // skeleton rest space. Never instantiate the FBX armature or its unit scale.
            if (TryApprovedSkin(bones, out Mesh native, out Material[] real, out Material[] cold))
            {
                skin.sharedMesh = native;
                skin.sharedMaterials = echo ? cold : real;
            }
            else
            {
                // Old procedural art remains a safe fallback only for missing/corrupt assets.
                if (sharedSkin == null) sharedSkin = Sculpt(scaffold, bones);
                if (livingMaterial == null) livingMaterial = Surface(false);
                if (echo && echoMaterial == null) echoMaterial = Surface(true);
                skin.sharedMesh = sharedSkin;
                skin.sharedMaterial = echo ? echoMaterial : livingMaterial;
            }
            skin.bones = bones;
            skin.rootBone = bones[(int)Joint.Pelvis];
            skin.localBounds = new Bounds(new Vector3(0f, 1.24f, 0f), new Vector3(5.3f, 5f, 4.7f));
            skin.shadowCastingMode = echo ? ShadowCastingMode.Off : ShadowCastingMode.On;
            skin.receiveShadows = !echo;
            var rig = new OtherMeRig(bones, echo);
            rig.Pose(0f, 0, -1, 0f, 0f, 0f, 0f);
            return rig;
        }

        private static bool TryApprovedSkin(Transform[] bones, out Mesh mesh, out Material[] living, out Material[] cold)
        {
            if (approvedSkin == null) approvedSkin = Resources.Load<Mesh>(ApprovedRoot + "NativeSkin");
            if (approvedLiving == null) approvedLiving = LoadMaterials("Real_");
            if (approvedEcho == null) approvedEcho = LoadMaterials("Echo_");
            mesh = approvedSkin; living = approvedLiving; cold = approvedEcho;
            if (!mesh || living == null || cold == null || mesh.subMeshCount != ApprovedSlots.Length || mesh.bindposes.Length != bones.Length)
                return false;
            // Verify the exact enum-order bind contract on each real skeleton before
            // the first Pose. No hidden compensating scale or offset on live bones.
            var scaffold = bones[(int)Joint.Pelvis].parent;
            var poses = mesh.bindposes;
            for (int i = 0; i < bones.Length; i++)
            {
                Matrix4x4 actual = bones[i].worldToLocalMatrix * scaffold.localToWorldMatrix;
                for (int j = 0; j < 16; ++j)
                    if (Mathf.Abs(actual[j] - poses[i][j]) > .0003f) return false;
            }
            return true;
        }
        private static Material[] LoadMaterials(string prefix)
        {
            var set = new Material[ApprovedSlots.Length];
            for (int i = 0; i < set.Length; i++)
            {
                set[i] = Resources.Load<Material>(ApprovedRoot + prefix + ApprovedSlots[i]);
                if (!set[i]) return null;
            }
            return set;
        }

        private static Transform[] Skeleton(Transform root)
        {
            var bones = new Transform[(int)Joint.Count];
            Put(Joint.Pelvis, null, new(0f, 1.055f, 0f));
            Put(Joint.Chest, Joint.Pelvis, new(0f, .22f, 0f));
            Put(Joint.Throat, Joint.Chest, new(-.018f, .48f, .035f));
            Put(Joint.Head, Joint.Throat, new(-.025f, .135f, .036f));
            Put(Joint.Jaw, Joint.Head, new(-.018f, .143f, .120f));
            Put(Joint.LeftPad, Joint.Head, new(-.342f, .254f, -.012f));
            Put(Joint.RightPad, Joint.Head, new(.333f, .310f, -.032f));
            Put(Joint.LeftBrow, Joint.Head, new(-.134f, .302f, .261f));
            Put(Joint.RightBrow, Joint.Head, new(.133f, .347f, .241f));
            Arm(true);
            Arm(false);
            Leg(true);
            Leg(false);
            Put(Joint.Cable, Joint.LeftPad, new(-.05f, -.14f, -.08f));
            Put(Joint.CrownSplinter, Joint.Head, new(.31f, .49f, .012f));
            Put(Joint.LeftSplinter, Joint.Head, new(-.44f, .13f, .08f));
            Put(Joint.RightSplinter, Joint.Chest, new(.45f, .28f, .12f));
            Put(Joint.BackSplinter, Joint.Chest, new(-.21f, .60f, -.25f));
            Put(Joint.Headband, Joint.Head, Vector3.zero);
            Put(Joint.RibFan, Joint.Chest, new(-.22f, .11f, -.14f));
            Put(Joint.SplitSeam, Joint.Pelvis, new(.066f, .23f, -.028f));
            return bones;

            void Put(Joint joint, Joint? parent, Vector3 socket)
            {
                var t = new GameObject(joint.ToString()).transform;
                t.SetParent(parent.HasValue ? bones[(int)parent.Value] : root, false);
                t.localPosition = socket;
                bones[(int)joint] = t;
            }
            void Arm(bool left)
            {
                float side = left ? -1f : 1f;
                Joint collar = left ? Joint.LeftCollar : Joint.RightCollar;
                Joint shoulder = left ? Joint.LeftShoulder : Joint.RightShoulder;
                Joint elbow = left ? Joint.LeftElbow : Joint.RightElbow;
                Joint hand = left ? Joint.LeftHand : Joint.RightHand;
                Put(collar, Joint.Chest, new(side * .32f, .393f, -.005f));
                Put(shoulder, collar, new(side * .072f, -.042f, 0f));
                Put(elbow, shoulder, new(0f, left ? -.365f : -.47f, 0f));
                Put(hand, elbow, new(0f, left ? -.32f : -.42f, -.012f));
                Put(left ? Joint.LeftThumb : Joint.RightThumb, hand, new(-side * .055f, -.073f, .026f));
                Put(left ? Joint.LeftClaw : Joint.RightClaw, hand, new(side * .028f, -.104f, .022f));
            }
            void Leg(bool left)
            {
                float side = left ? -1f : 1f;
                Joint hip = left ? Joint.LeftHip : Joint.RightHip;
                Joint knee = left ? Joint.LeftKnee : Joint.RightKnee;
                Joint ankle = left ? Joint.LeftAnkle : Joint.RightAnkle;
                Put(hip, Joint.Pelvis, new(side * .173f, -.075f, 0f));
                Put(knee, hip, new(side * .025f, -.441f, .039f));
                Put(ankle, knee, new(-side * .018f, -.398f, -.021f));
                Put(left ? Joint.LeftToe : Joint.RightToe, ankle, new(0f, -.012f, .17f));
            }
        }

        private static Mesh Sculpt(Transform root, Transform[] bones)
        {
            var skin = new Sculptor(bones, root);
            skin.Loft(Joint.Pelvis, Ink.Denim, 10, .09f, new(-.176f, .224f, .155f),
                new(-.023f, .280f, .183f), new(.15f, .254f, .16f));
            skin.Loft(Joint.Pelvis, Ink.Jacket, 10, .09f, new(.095f, .262f, .180f, .02f),
                new(.18f, .29f, .195f, .018f), new(.265f, .277f, .177f, -.012f));
            skin.Loft(Joint.Chest, Ink.Jacket, 11, .13f, new(-.065f, .267f, .176f),
                new(.06f, .274f, .188f, .02f), new(.213f, .333f, .21f, -.026f),
                new(.351f, .334f, .218f, .017f), new(.435f, .278f, .187f, .018f),
                new(.507f, .126f, .113f, -.036f));
            // Mismatched coat quarters: a hollow fold and a torn high lapel.
            skin.Plate(Joint.Chest, Ink.Canvas, .186f, .024f, new(-.28f, .11f), new(-.302f, .305f),
                new(-.227f, .419f), new(-.024f, .462f), new(-.043f, .319f), new(-.086f, .087f));
            skin.Plate(Joint.Chest, Ink.Folds, .209f, .022f, new(.028f, .445f), new(.215f, .393f),
                new(.246f, .254f), new(.160f, .291f), new(.081f, .10f), new(.049f, .241f));
            skin.Plate(Joint.Chest, Ink.Stitch, .226f, .008f, new(.046f, .10f), new(.019f, .109f),
                new(-.015f, .341f), new(.005f, .435f), new(.034f, .357f));
            for (int i = 0; i < 10; i++)
            {
                float y = .112f + i * .023f, x = Mathf.Lerp(.025f, .002f, i / 9f);
                skin.Rod(Joint.Chest, new(x - .018f, y - .005f, .246f), new(x + .012f, y + .002f, .246f),
                    .0055f, .0055f, Ink.Stitch, 5);
            }
            skin.Plate(Joint.Chest, Ink.Folds, .181f, .027f, new(-.218f, .015f), new(-.125f, .085f),
                new(-.10f, .026f), new(-.134f, -.017f), new(-.186f, -.016f));
            skin.Plate(Joint.Chest, Ink.Red, .235f, .01f, new(.146f, .326f), new(.221f, .313f),
                new(.201f, .261f), new(.139f, .277f));
            skin.Plate(Joint.Chest, Ink.Stitch, .248f, .005f, new(.151f, .307f), new(.180f, .303f),
                new(.203f, .309f), new(.182f, .291f), new(.165f, .288f));
            skin.Rod(Joint.Chest, new(-.095f, .43f, .214f), new(-.101f, .379f, .245f), .012f, .005f, Ink.Stitch);
            skin.Rod(Joint.Chest, new(.078f, .453f, .17f), new(.086f, .33f, .233f), .010f, .006f, Ink.Stitch);
            // Pale shoulder tape follows the cloth folds and makes the hunched shoulder readable
            // against dark rooms even when the camera is high behind him.
            skin.Path(Joint.Chest, new[] { new Vector3(-.278f, .377f, .087f), new(-.289f, .416f, -.024f),
                new(-.243f, .438f, -.113f), new(-.172f, .416f, -.166f) }, .0105f, .008f, Ink.Stitch, 5);
            skin.Path(Joint.Chest, new[] { new Vector3(-.235f, .424f, .059f), new(-.240f, .449f, -.038f),
                new(-.208f, .446f, -.114f) }, .009f, .006f, Ink.Stitch, 5);
            skin.Loft(Joint.Throat, Ink.Scar, 8, .10f, new(-.045f, .116f, .093f),
                new(.06f, .092f, .088f, -.015f), new(.23f, .108f, .095f, .017f));
            skin.Rod(Joint.Throat, new(-.083f, .017f, .06f), new(.055f, .173f, .068f), .017f, .013f, Ink.Soot, 5);

            // The higher right orbit and sheared mandible define the silhouette even from overhead.
            skin.Loft(Joint.Head, Ink.Skin, 12, .18f, new(-.02f, .112f, .138f, -.038f, -.022f),
                new(.077f, .225f, .182f, -.048f), new(.208f, .312f, .242f, -.017f),
                new(.344f, .31f, .25f, .011f), new(.458f, .278f, .214f, .043f),
                new(.519f, .182f, .158f, .071f), new(.558f, .067f, .071f, .091f));
            skin.Loft(Joint.Head, Ink.Hair, 12, .24f, new(.365f, .284f, .181f, .02f, -.064f),
                new(.459f, .289f, .212f, .04f, -.042f), new(.537f, .255f, .191f, .06f, -.027f),
                new(.599f, .167f, .138f, .078f), new(.644f, .051f, .062f, .112f, -.041f));
            skin.Plate(Joint.Head, Ink.Hair, .231f, .037f, new(-.244f, .398f), new(-.201f, .492f),
                new(.095f, .555f), new(.227f, .498f), new(.218f, .432f), new(.088f, .455f),
                new(.018f, .343f), new(-.034f, .432f), new(-.181f, .367f), new(-.160f, .431f));
            skin.Plate(Joint.Head, Ink.Scar, .205f, .026f, new(-.290f, .213f), new(-.217f, .278f),
                new(-.103f, .229f), new(-.128f, .168f), new(-.217f, .107f), new(-.278f, .148f));
            skin.Plate(Joint.Head, Ink.Scar, .203f, .028f, new(.14f, .277f), new(.248f, .31f),
                new(.277f, .245f), new(.245f, .154f), new(.159f, .087f), new(.109f, .142f));
            skin.Plate(Joint.Head, Ink.Soot, .275f, .015f, new(-.063f, .230f), new(-.181f, .202f),
                new(-.231f, .132f), new(-.138f, .094f), new(.034f, .143f), new(.170f, .171f),
                new(.193f, .233f), new(.052f, .202f));
            skin.Plate(Joint.Head, Ink.Teeth, .283f, .011f, new(-.145f, .190f), new(-.073f, .215f),
                new(-.019f, .207f), new(-.026f, .181f), new(-.073f, .182f), new(-.092f, .164f),
                new(-.106f, .186f), new(-.130f, .165f));
            skin.Plate(Joint.Head, Ink.Teeth, .286f, .009f, new(.06f, .199f), new(.124f, .217f),
                new(.167f, .220f), new(.148f, .198f), new(.119f, .189f), new(.109f, .203f), new(.070f, .180f));
            skin.Wedge(Joint.Head, Ink.Skin, new(-.031f, .308f, .225f), new(.067f, .274f, .237f),
                new(.016f, .229f, .271f), new(-.017f, .267f, .356f));
            // The dark fault line crosses forehead, brow and cheek in different depths.
            // Back bevel and pale displaced edge keep the split visible under shallow top light.
            skin.Plate(Joint.Head, Ink.Soot, .254f, .017f, new(.074f, .438f), new(.098f, .443f),
                new(.105f, .397f), new(.093f, .365f), new(.135f, .333f), new(.110f, .267f),
                new(.086f, .269f), new(.108f, .330f), new(.070f, .356f), new(.083f, .401f));
            skin.Path(Joint.Head, new[] { new Vector3(.116f, .393f, .258f), new(.104f, .367f, .270f),
                new(.140f, .332f, .275f), new(.124f, .296f, .257f) }, .010f, .0065f, Ink.Teeth, 5);
            skin.Loft(Joint.Jaw, Ink.Scar, 9, .18f, new(-.122f, .089f, .126f, -.061f, .015f),
                new(-.080f, .172f, .125f, -.057f, .035f), new(.007f, .187f, .111f, -.021f, .043f));
            skin.Plate(Joint.Jaw, Ink.Teeth, .176f, .018f, new(-.13f, .005f), new(-.096f, .035f),
                new(-.066f, .010f), new(-.029f, .041f), new(-.002f, .015f), new(.057f, .027f),
                new(.095f, .008f), new(.074f, -.022f), new(-.114f, -.032f));
            skin.Plate(Joint.Jaw, Ink.Skin, .174f, .020f, new(-.146f, -.036f), new(-.15f, -.064f),
                new(-.091f, -.107f), new(.021f, -.108f), new(.104f, -.061f), new(.101f, -.027f));
            Brow(Joint.LeftBrow, true);
            Brow(Joint.RightBrow, false);
            Headphones();
            Arm(Joint.LeftCollar, Joint.LeftShoulder, Joint.LeftElbow, Joint.LeftHand, Joint.LeftThumb,
                Joint.LeftClaw, .365f, .32f, true);
            Arm(Joint.RightCollar, Joint.RightShoulder, Joint.RightElbow, Joint.RightHand, Joint.RightThumb,
                Joint.RightClaw, .47f, .42f, false);
            Leg(Joint.LeftHip, Joint.LeftKnee, Joint.LeftAnkle, Joint.LeftToe, true);
            Leg(Joint.RightHip, Joint.RightKnee, Joint.RightAnkle, Joint.RightToe, false);
            Shard(Joint.CrownSplinter, .34f, Ink.Glass);
            Shard(Joint.LeftSplinter, .26f, Ink.Scar);
            Shard(Joint.RightSplinter, .43f, Ink.Glass);
            Shard(Joint.BackSplinter, .38f, Ink.Canvas);
            OpenAnatomy();
            return skin.Complete();

            void Brow(Joint joint, bool left)
            {
                float width = left ? .106f : .127f, height = left ? .036f : .052f;
                skin.Plate(joint, Ink.Soot, .013f, .021f, new(-width, -height * .4f),
                    new(-width * .53f, height * .78f), new(width * .29f, height),
                    new(width, -height * .3f), new(width * .18f, -height * .85f));
                skin.Plate(joint, left ? Ink.Teeth : Ink.Amber, .031f, .01f, new(-width * .73f, -.004f),
                    new(-width * .25f, height * .31f), new(width * .78f, height * .19f),
                    new(width * .25f, -height * .41f));
                skin.Plate(joint, Ink.Soot, .046f, .007f, new(-.016f, -.006f), new(-.005f, .019f),
                    new(.015f, .023f), new(.028f, -.012f), new(.005f, -.016f));
                skin.Plate(joint, Ink.Hair, .031f, .019f, new(-width * .91f, height * .73f),
                    new(-width * .49f, height * 1.47f), new(width * .55f, height * 1.13f),
                    new(width * .92f, height * .67f), new(width * .22f, height * .81f));
            }

            void OpenAnatomy()
            {
                // Three scabbed slats project past only one shoulder. The empty space between
                // them is the tell even from the gameplay camera; avoid a solid shoulder pad.
                for (int i = 0; i < 3; i++)
                {
                    float y = .095f * i, z = -.087f * i;
                    Vector3 root = new(.055f, y, z + .147f);
                    Vector3 bend = new(-.251f - .046f * i, y + .083f, z + .075f);
                    Vector3 ridge = new(-.482f - .074f * i, y + .195f, z - .063f - .026f * i);
                    Vector3 tip = new(-.442f - .078f * i, y + .277f + .034f * i, z - .19f - .012f * i);
                    skin.Path(Joint.RibFan, new[] { root, bend, ridge, tip }, .050f - .004f * i, .015f,
                        i == 1 ? Ink.Glass : Ink.Teeth, 5);
                    skin.Wedge(Joint.RibFan, Ink.Scar, bend + Vector3.down * .035f, ridge,
                        ridge + new Vector3(.02f, .014f, .068f), Vector3.Lerp(bend, tip, .69f) + Vector3.down * .062f);
                }
                // A thin torn seam connects the offset halves of the torso, leaving a broad
                // dark gap on either side instead of moving a solid trunk upward with the coat.
                skin.Path(Joint.SplitSeam, new[] { new Vector3(-.081f, -.045f, .016f),
                    new Vector3(-.013f, .082f, -.033f), new Vector3(.123f, .165f, -.035f),
                    new Vector3(.172f, .275f, -.102f) }, .050f, .028f, Ink.Soot, 5);
                skin.Path(Joint.SplitSeam, new[] { new Vector3(-.058f, -.029f, .050f),
                    new Vector3(.009f, .082f, .018f), new Vector3(.138f, .139f, -.014f),
                    new Vector3(.186f, .256f, -.067f) }, .015f, .010f, Ink.Red, 5);
            }

            void Headphones()
            {
                // Three plates and solder bridges leave a real gap over the cracked right cup.
                var band = new[] { new Vector3(-.338f, .252f, -.024f), new(-.357f, .412f, -.064f),
                    new(-.273f, .563f, -.075f), new(-.125f, .674f, -.077f), new(.027f, .689f, -.057f),
                    new(.164f, .645f, -.040f), new(.222f, .573f, -.018f) };
                skin.Path(Joint.Headband, band, .056f, .045f, Ink.Red, 7);
                var rubbedRidge = new Vector3[band.Length - 2];
                for (int i = 0; i < rubbedRidge.Length; i++)
                    rubbedRidge[i] = band[i + 1] + new Vector3(.004f, .018f, .045f);
                skin.Path(Joint.Headband, rubbedRidge, .016f, .013f, Ink.Scar, 5);
                // Old electrical tape pulls the two sides together. A torn cream band, not
                // emissive paint, doubles as an overhead marker absent from the reflections.
                skin.Path(Joint.Headband, new[] { new Vector3(-.155f, .670f, -.099f), new(-.123f, .682f, -.075f),
                    new(-.089f, .696f, -.055f) }, .046f, .041f, Ink.Stitch, 6);
                skin.Rod(Joint.Headband, new(-.135f, .704f, -.114f), new(-.112f, .720f, -.042f),
                    .010f, .007f, Ink.Scar, 5);
                var lining = new Vector3[band.Length - 1];
                for (int i = 0; i < lining.Length; i++)
                    lining[i] = band[i] + new Vector3(.003f, -.032f, .025f);
                skin.Path(Joint.Headband, lining, .027f, .022f, Ink.Foam, 6);
                skin.Path(Joint.RightPad, new[] { new Vector3(.025f, .016f, -.032f), new(.119f, .108f, -.029f),
                    new(.116f, .215f, -.031f), new(.053f, .27f, -.060f) }, .036f, .018f, Ink.Red, 6);
                skin.Rod(Joint.RightPad, new(.119f, .215f, -.03f), new(.045f, .288f, -.018f), .008f, .006f, Ink.Amber, 5);
                skin.Rod(Joint.RightPad, new(.087f, .229f, -.054f), new(.052f, .279f, -.095f), .009f, .005f, Ink.Stitch, 5);
                Cup(Joint.LeftPad, -1f);
                Cup(Joint.RightPad, 1f);
                skin.Path(Joint.Cable, new[] { new Vector3(-.06f, .034f, -.032f), new(-.074f, -.101f, -.028f),
                    new(.028f, -.216f, -.015f), new(.061f, -.346f, .116f), new(.154f, -.441f, .184f),
                    new(.254f, -.437f, .129f), new(.279f, -.371f, .088f) }, .021f, .012f, Ink.Red, 6);
                skin.Rod(Joint.Cable, new(.276f, -.38f, .09f), new(.299f, -.339f, .067f), .011f, .008f, Ink.Amber, 5);
            }

            void Cup(Joint joint, float side)
            {
                Vector3 center = new(side * .016f, 0f, -.005f);
                skin.RadialShell(joint, center, Vector3.right * side, Ink.Foam, 9, .132f, .114f, .067f);
                skin.RadialShell(joint, center + Vector3.right * (side * .051f), Vector3.right * side,
                    Ink.Red, side < 0f ? 9 : 7, .122f, .119f, .061f);
                skin.RadialShell(joint, center + Vector3.right * (side * .112f), Vector3.right * side,
                    side < 0f ? Ink.Red : Ink.Soot, 7, .084f, .083f, .023f);
                for (int i = 0; i < (side < 0f ? 3 : 5); i++)
                {
                    float y = -.061f + i * .021f;
                    skin.Rod(joint, new(side * .146f, y, -.033f), new(side * .149f, y + .012f, .033f),
                        .005f, .005f, side < 0f ? Ink.Foam : Ink.Amber, 5);
                }
            }

            void Arm(Joint collar, Joint shoulder, Joint elbow, Joint hand, Joint thumb, Joint claw,
                float upper, float lower, bool left)
            {
                float side = left ? -1f : 1f;
                skin.Loft(collar, Ink.Jacket, 8, .21f, new(-.167f, .161f, .152f), new(-.085f, .17f, .144f),
                    new(.07f, .154f, .136f, -side * .014f), new(.128f, .075f, .086f, -side * .045f));
                skin.Loft(shoulder, left ? Ink.Canvas : Ink.Jacket, 9, .24f,
                    new(-upper - .051f, .108f, .096f, side * .016f), new(-upper + .026f, .115f, .112f, side * .031f),
                    new(-upper * .37f, .149f, .131f, side * .018f), new(-.019f, .145f, .142f), new(.092f, .098f, .092f));
                skin.Loft(elbow, left ? Ink.Jacket : Ink.Canvas, 8, .18f, new(-lower - .014f, .080f, .073f),
                    new(-lower + .012f, .094f, .08f), new(-lower * .58f, .106f, .105f),
                    new(-.095f, .129f, .107f, side * .014f), new(.044f, .114f, .099f));
                skin.Loft(elbow, Ink.Foam, 8, .04f, new(-lower - .026f, .076f, .067f),
                    new(-lower + .025f, .085f, .078f));
                skin.Loft(hand, Ink.Skin, 8, .23f, new(-.128f, left ? .07f : .093f, .059f, side * .018f),
                    new(-.076f, .107f, .064f, side * .023f), new(-.004f, .074f, .065f), new(.025f, .064f, .058f));
                skin.Rod(thumb, Vector3.zero, new(-side * .024f, -.053f, .031f), .031f, .013f, Ink.Scar, 6);
                for (int i = 0; i < 4; i++)
                {
                    float x = side * (-.057f + .038f * i), extension = (left ? .131f : .171f) - .018f * (i % 3);
                    Vector3 middle = new(x + side * .015f, -extension * .52f, .024f);
                    Vector3 tip = new(x - side * .013f, -extension, .063f + i * .004f);
                    skin.Rod(claw, new(x, -.011f, 0f), middle, .024f, .018f, Ink.Skin, 5);
                    skin.Rod(claw, middle, tip, .018f, .010f, Ink.Scar, 5);
                    skin.Rod(claw, tip, tip + new Vector3(-side * .005f, -.028f, .022f), .012f, .0025f, Ink.Teeth, 5);
                }
            }
            void Leg(Joint hip, Joint knee, Joint ankle, Joint toe, bool left)
            {
                float side = left ? -1f : 1f;
                skin.Loft(hip, Ink.Denim, 9, .24f, new(-.49f, .111f, .113f),
                    new(-.38f, .142f, .138f, side * .01f), new(-.135f, .168f, .15f),
                    new(.05f, .146f, .142f, side * .025f));
                skin.Loft(knee, Ink.Denim, 8, .16f, new(-.411f, .088f, .093f),
                    new(-.333f, .104f, .102f), new(-.126f, .132f, .12f), new(.057f, .139f, .126f));
                if (!left)
                {
                    skin.Plate(knee, Ink.Scar, .117f, .012f, new(-.091f, -.117f), new(-.078f, -.038f),
                        new(-.014f, -.083f), new(.062f, -.033f), new(.031f, -.122f), new(-.029f, -.166f));
                    skin.Rod(knee, new(-.053f, -.065f, .136f), new(.061f, -.098f, .134f),
                        .006f, .005f, Ink.Stitch, 5);
                }
                skin.Loft(ankle, Ink.Shoe, 9, .14f, new(-.106f, .103f, .157f, 0f, .052f),
                    new(-.048f, .111f, .168f, 0f, .054f), new(.021f, .100f, .16f, 0f, .035f),
                    new(.087f, .087f, .087f, 0f, -.016f));
                skin.Loft(toe, Ink.Sole, 9, .08f, new(-.116f, .114f, .109f, 0f, .03f),
                    new(-.082f, .117f, .116f, 0f, .035f), new(-.060f, .112f, .110f, 0f, .035f));
                skin.Loft(toe, Ink.Shoe, 9, .16f, new(-.07f, .11f, .107f, 0f, .028f),
                    new(-.027f, .105f, .106f, 0f, .015f), new(.01f, .090f, .09f, 0f, -.018f));
                for (int i = 0; i < 3; i++)
                    skin.Rod(toe, new(-.052f, -.002f + i * .011f, -.015f - i * .027f),
                        new(.055f, .007f + i * .011f, -.021f - i * .027f), .0065f, .0065f, Ink.Stitch, 5);
            }

            void Shard(Joint joint, float extent, Ink tone)
            {
                skin.Plate(joint, tone, extent * .052f, extent * .085f, new(-extent * .27f, -extent * .55f),
                    new(-extent * .34f, extent * .08f), new(extent * .03f, extent * .63f),
                    new(extent * .28f, extent * .045f), new(extent * .15f, -extent * .25f));
                skin.Plate(joint, Ink.Teeth, extent * .10f, extent * .025f, new(-extent * .11f, -extent * .20f),
                    new(-extent * .015f, extent * .52f), new(extent * .055f, extent * .48f),
                    new(extent * .02f, extent * .06f));
            }
        }

        private sealed class OtherMeRig : Stage04BossRig
        {
            private readonly Transform[] bones;
            private readonly Vector3[] bind;
            private readonly bool echo;
            private int observedPhase = -1;
            private float phaseEnteredAt;
            internal int SweepSide { get; set; } = 1;
            internal bool HasFollow { get; set; }
            internal bool LiveRush { get; set; }
            internal OtherMeRig(Transform[] skeleton, bool echo)
            {
                bones = skeleton;
                bind = new Vector3[skeleton.Length];
                for (int i = 0; i < bones.Length; i++)
                    bind[i] = bones[i].localPosition;
                this.echo = echo;
            }

            internal override void Pose(float time, int phase, int attack, float action, float stride, float hurt, float death)
            {
                float t = Mathf.Clamp01(action), movement = Mathf.Clamp01(stride), pain = Mathf.Clamp01(hurt);
                float ageOut = Mathf.Clamp01(death);
                float grasp = RiseAndFall(ageOut, .025f, .275f, .61f);
                float ending = Ease(ageOut, .12f, .87f), buckle = ending * ending;
                float drop = Ease(ageOut, .52f, 1f);
                if (observedPhase != phase)
                {
                    observedPhase = phase;
                    phaseEnteredAt = time;
                }
                float fractureTime = phase < 2 ? 0f : Mathf.Clamp01((time - phaseEnteredAt) / .40f);
                float final = Ease(fractureTime, 0f, 1f);
                float shear = phase < 2 ? 0f : RiseAndFall(fractureTime, .02f, .46f, .93f);
                float fractured = final * (echo ? .56f : 1f) * (1f - .24f * ending);
                float instability = phase == 0 ? 0f : .42f + .58f * final;
                float glitch = Mathf.Sin(time * 15.9f + Mathf.Sin(time * 7.3f) * .81f) * instability;
                float cadence = FootPhase(time * Mathf.Lerp(7.7f, 12.2f, final)) - (echo ? .73f : 0f);
                float step = Mathf.Sin(cadence) * movement;
                float late = Mathf.Sin(cadence + .64f + final * .5f) * movement;
                float rest = Mathf.Sin(time * 2.45f);
                float gather = attack >= 0 ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.05f, .64f, t)) : 0f;
                float jerk = attack >= 0 ? RiseAndFall(t, .54f, .65f, .83f) : 0f;
                float release = attack >= 0 ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.66f, .98f, t)) : 0f;
                gather *= 1f - release;
                float shift = attack == 3 ? RiseAndFall(t, .20f, .62f, .98f) : 0f;
                float sweepSign = attack == 3 ? SweepSide : 1f;
                float signedShift = shift * sweepSign;
                // The torso coils against the selected shoulder, then snaps in the same direction
                // as the actual locked instantaneous strike at .65. Lean is tied to actual rush motion.
                float sweepSnap = attack == 3 ? RiseAndFall(t, .55f, .65f, .83f) : 0f;
                float rushDrive = attack == 3 && LiveRush ? Ease(t, .65f, .74f) * (1f - Ease(t, .89f, 1f)) : 0f;
                float listening = attack == -2 ? RiseAndFall(t, 0f, .34f, .89f) : 0f;
                float twitch = attack == -2 ? RiseAndFall(t, .42f, .53f, .82f) : 0f;
                // Separate scalar beats build distinct silhouettes from the same weighted rig.
                // Hand-to-ear mimic, locked-in breath, face guard and wind-back should be
                // recognizable before the release, even from the far side of the arena.
                float mimic = attack == 0 ? Ease(t, .06f, .29f) * (1f - Ease(t, .55f, .68f)) : 0f;
                float mimicSnap = attack == 0 ? jerk : 0f;
                float pressure = attack == 1 ? Ease(t, .16f, .57f) * (1f - Ease(t, .56f, .66f)) : 0f;
                float pulse = attack == 1 ? jerk : 0f;
                float mirror = attack == 2 ? Ease(t, .12f, .46f) * (1f - Ease(t, .51f, .67f)) : 0f;
                float mirrorOpen = attack == 2 ? RiseAndFall(t, .53f, .65f, .90f) : 0f;
                float windBack = attack == 3 ? RiseAndFall(t, .13f, .49f, .635f) : 0f;
                float tear = attack == 4 ? Mathf.Max(gather * .82f, jerk) : 0f;
                // The delayed return is a second restrained inhalation/brace, only if the encounter
                // really scheduled its follow beat. A mid-action phase change must not invent a tell.
                bool returnArmed = attack >= 0 && HasFollow && !echo;
                float returnGather = returnArmed ? Ease(t, .69f, .82f) * (1f - Ease(t, .85f, .89f)) : 0f;
                float returnRecoil = returnArmed ? RiseAndFall(t, .84f, .89f, .985f) : 0f;
                float jaw = (attack is 0 or 1 or 4 ? jerk : 0f) * (attack == 1 ? 1f : .73f) + .43f * returnRecoil;

                for (int i = 0; i < bones.Length; i++)
                {
                    bones[i].localPosition = bind[i];
                    bones[i].localRotation = Quaternion.identity;
                    bones[i].localScale = Vector3.one;
                }

                Shift(Joint.Pelvis, new(.054f * step + .14f * signedShift - .16f * final - .57f * buckle - .058f * windBack * sweepSign,
                    .018f + .023f * rest + .045f * Mathf.Abs(step) - .021f * final - .045f * pulse - .63f * ending +
                    .026f * shear - .024f * pressure - .057f * windBack - .036f * returnGather - .045f * rushDrive,
                    -.042f * pulse - .069f * windBack + .17f * buckle));
                Rot(Joint.Pelvis, 5f + 6f * step + 13f * final + 39f * buckle + 8f * windBack + 14f * rushDrive,
                    -9f * late - 33f * signedShift + 8f * glitch + 34f * buckle,
                    -6f * step + 11f * final - 31f * buckle - 7f * windBack * sweepSign);
                Shift(Joint.Chest, new((.232f + .026f * glitch) * fractured,
                    (.245f - .044f * pulse) * fractured, -.139f * fractured - .058f * pressure));
                Rot(Joint.Chest, 7f + 3f * rest + 23f * final - 20f * pulse - 15f * pain + 29f * buckle
                    + 12f * pressure - 14f * mimicSnap + 17f * grasp - 12f * mirrorOpen + 18f * windBack
                    + 16f * rushDrive + 12f * returnGather,
                    8f * late + 24f * signedShift - 13f * mirror + 11f * glitch + 16f * buckle + 13f * listening -
                    24f * windBack * sweepSign + 38f * sweepSnap * sweepSign + 9f * mirrorOpen,
                    -5f + 7f * step - 13f * final + 19f * tear - 20f * pain - 19f * shear);
                Scale(Joint.Chest, 1f + .19f * final - .085f * pulse + .12f * pressure,
                    1f - .16f * final - .08f * pulse - .09f * pressure - .035f * returnGather,
                    1f + .14f * mirror + .09f * pulse + .13f * pressure + .08f * returnGather);
                Rot(Joint.Throat, -8f - 19f * mimic + 16f * pulse + 10f * final, 12f * mirror - 8f * glitch,
                    11f + 26f * final + 22f * pain + 51f * buckle);
                Rot(Joint.Head, 6f + 8f * mimic - 16f * pulse - 18f * final - 9f * glitch - 19f * pain -
                    17f * returnRecoil + 19f * pressure - 15f * mimicSnap + 19f * grasp + 12f * returnGather,
                    -13f * mirror + 16f * signedShift + 12f * sweepSnap * sweepSign + 10f * step + 14f * glitch + 37f * listening - 45f * twitch, -8f - 11f * mimic - 29f * final +
                    22f * tear + 8f * pain - 31f * buckle + 24f * listening - 12f * shear - 9f * mirrorOpen);
                Shift(Joint.Head, new(.018f * mirror + .135f * fractured, .014f * rest - .034f * final,
                    -.045f * mimic + .13f * fractured));
                Scale(Joint.Head, 1f - .06f * final + .11f * mirror, 1f + .14f * final + .048f * jerk,
                    1f - .21f * final + .09f * pulse);
                Rot(Joint.Jaw, -4f - 14f * final - 47f * jaw - 7f * pain - 24f * ending, 8f * tear,
                    -5f - 13f * final - 14f * jaw);
                Shift(Joint.Jaw, new(.007f * rest - .052f * final, -.021f * jaw - .022f * final, .022f * pulse));
                Rot(Joint.LeftPad, 12f * glitch + 13f * pulse, 9f * mirror - 12f * buckle, 8f + 13f * instability + 5f * jerk);
                Rot(Joint.RightPad, -21f * pulse + 13f * pain, -7f * mirror, -14f - 24f * instability - 25f * tear);
                Rot(Joint.LeftBrow, 0f, 0f, 6f + 11f * mimic + 13f * pain);
                Rot(Joint.RightBrow, 0f, 0f, -8f - 13f * mirror + 6f * glitch - 15f * jerk);
                Rot(Joint.Cable, 10f * late - 29f * jerk + 18f * pulse, 12f * step, -3f - 13f * glitch + 11f * mirror);
                Shift(Joint.RightPad, new(.066f * drop, -.109f * drop, -.047f * drop));
                Shift(Joint.Headband, new(-.075f * fractured + .142f * drop, .081f * fractured - .068f * drop,
                    -.024f * fractured - .095f * drop));
                Rot(Joint.Headband, 11f * fractured * glitch + 29f * drop, 8f * fractured, -18f * fractured - 22f * drop);
                if (echo)
                {
                    // Copies still look human, but never have the raised arch or its cable.
                    // This is a geometric clue, even through greyscale / reduced effects.
                    Scale(Joint.Headband, .0001f, .0001f, .0001f);
                    Scale(Joint.Cable, .0001f, .0001f, .0001f);
                    Scale(Joint.RightPad, .66f, .73f, .80f);
                }
                float exposed = Mathf.Max(.0001f, fractured);
                Scale(Joint.RibFan, exposed, exposed, exposed);
                Scale(Joint.SplitSeam, exposed, exposed, exposed);
                Rot(Joint.RibFan, 15f * glitch * fractured + 11f * returnRecoil, -20f * tear + 14f * returnRecoil,
                    -19f * fractured + 26f * tear - 16f * returnRecoil);
                Rot(Joint.SplitSeam, -6f * glitch * fractured, -9f * signedShift, -5f * rest * fractured);
                Arm(true);
                Arm(false);
                Leg(true);
                Leg(false);
                Fragment(Joint.CrownSplinter, 0f, new(.26f, .13f, -.075f));
                Fragment(Joint.LeftSplinter, 1.7f, new(-.34f, -.08f, .10f));
                Fragment(Joint.RightSplinter, 3.46f, new(.38f, .073f, .19f));
                Fragment(Joint.BackSplinter, 4.95f, new(-.28f, .19f, -.26f));

                void Arm(bool left)
                {
                    float sign = left ? -1f : 1f, swing = left ? step : -late;
                    Joint collar = left ? Joint.LeftCollar : Joint.RightCollar;
                    Joint upper = left ? Joint.LeftShoulder : Joint.RightShoulder;
                    Joint elbow = left ? Joint.LeftElbow : Joint.RightElbow;
                    Joint hand = left ? Joint.LeftHand : Joint.RightHand;
                    Joint thumb = left ? Joint.LeftThumb : Joint.RightThumb;
                    Joint claw = left ? Joint.LeftClaw : Joint.RightClaw;
                    float hunch = left ? final * 1.33f : final * .73f;
                    float guard = (left ? mirror : mirror * .83f) + (left ? listening : .29f * twitch);
                    bool leading = left == (SweepSide < 0);
                    float cross = shift * (leading ? 1f : .51f) + sweepSnap * (leading ? .28f : -.08f);
                    float listenGesture = left ? mimic : .09f * mimic;
                    float holdFace = grasp * (left ? 1f : .56f);
                    float wind = windBack * (leading ? 1f : -.23f);
                    Rot(collar, -6f * mirror + 12f * pain, sign * (8f * final + 13f * glitch),
                        sign * (5f + 13f * hunch - 15f * cross));
                    Rot(upper, 16f * swing - 48f * listenGesture - 23f * mimicSnap + 26f * pressure + 33f * pulse -
                        58f * guard - 62f * cross + (left ? 16f : -34f) * tear - 16f * buckle - 43f * holdFace +
                        33f * wind - 17f * mirrorOpen - 20f * returnGather,
                        sign * (10f + 31f * guard - 26f * pulse + 49f * cross + 20f * tear - 26f * wind - 21f * mirrorOpen),
                        sign * (8f + 20f * hunch + 27f * pulse - 22f * guard + 46f * tear - 33f * ending -
                        12f * pressure + 28f * mirrorOpen + 22f * wind));
                    Scale(upper, 1f + .12f * hunch, left ? 1f + .43f * final : 1f + .28f * final, 1f);
                    Rot(elbow, -15f - 12f * swing - 37f * guard - 44f * listenGesture + 14f * mimicSnap + 18f * pulse +
                        15f * cross - 31f * tear - 25f * buckle - 38f * holdFace - 23f * pressure -
                        17f * wind + 23f * mirrorOpen - 21f * returnGather, sign * (7f + 21f * glitch),
                        sign * (5f + 24f * hunch + 15f * pulse + 13f * pain));
                    Scale(elbow, 1f - .11f * final, 1f + (left ? .50f : .19f) * final, 1f + .12f * hunch);
                    Rot(hand, -17f * rest - 25f * jerk + 28f * guard + 34f * ending - 23f * holdFace,
                        sign * (13f * glitch + 29f * tear - 41f * mirrorOpen),
                        sign * (14f * hunch + 10f * jerk + 37f * listenGesture - 19f * wind));
                    Rot(claw, -24f * guard - 15f * mimic + 37f * jerk + 47f * ending, 8f * glitch, 0f);
                    Rot(thumb, -22f * guard + 23f * tear, sign * 13f * jerk, sign * (-9f + 21f * buckle));
                }
                void Leg(bool left)
                {
                    float side = left ? -1f : 1f, swing = left ? -step : late;
                    Joint hip = left ? Joint.LeftHip : Joint.RightHip;
                    Joint knee = left ? Joint.LeftKnee : Joint.RightKnee;
                    Joint ankle = left ? Joint.LeftAnkle : Joint.RightAnkle;
                    Joint toe = left ? Joint.LeftToe : Joint.RightToe;
                    Rot(hip, 27f * swing - 17f * final - 27f * buckle,
                        side * (12f * signedShift - 5f * glitch), side * (5f + 16f * final + 26f * shift + 31f * buckle));
                    Scale(hip, 1f + .08f * final, left ? 1f - .11f * final : 1f + .14f * final, 1f);
                    float bend = 14f + Mathf.Max(0f, -swing) * 32f + 24f * final + 13f * pulse + 41f * buckle + 12f * windBack + 9f * rushDrive;
                    Rot(knee, bend, side * 4f * glitch, -side * (2f + 9f * final));
                    Rot(ankle, -bend * .54f - 11f * swing, side * (5f + 16f * shift), -side * 9f * final);
                    Rot(toe, -12f * Mathf.Max(0f, swing) + 35f * ending, 0f, 4f * glitch);
                }
                void Fragment(Joint joint, float offset, Vector3 drift)
                {
                    float floor = phase == 0 ? 0f : .28f + .72f * final;
                    float spread = Mathf.Max(floor, tear) * (1f - ending * .46f);
                    if (echo)
                        spread *= .72f;
                    float loop = time * (2.7f + offset * .16f) + offset;
                    Shift(joint, drift * (spread * (1f + .24f * Mathf.Sin(loop))) +
                        new Vector3(.05f * Mathf.Cos(loop), .08f * Mathf.Sin(loop * 1.17f) - .25f * ending, .026f) * spread);
                    Rot(joint, 26f * Mathf.Sin(loop) + offset * 14f, loop * Mathf.Rad2Deg,
                        17f * glitch + 30f * Mathf.Sin(loop * .8f));
                    float visible = Mathf.Max(.0001f, spread * (1f - ageOut * ageOut * .95f));
                    Scale(joint, visible, visible, visible);
                }
            }

            private static float RiseAndFall(float value, float start, float apex, float end) => value < apex
                ? Ease(value, start, apex) : 1f - Ease(value, apex, end);
            private static float Ease(float value, float start, float end) =>
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, value));

            private void Rot(Joint joint, float x, float y, float z) => bones[(int)joint].localRotation = Quaternion.Euler(x, y, z);
            private void Shift(Joint joint, Vector3 offset) => bones[(int)joint].localPosition = bind[(int)joint] + offset;
            private void Scale(Joint joint, float x, float y, float z) => bones[(int)joint].localScale = new Vector3(x, y, z);
        }

        private readonly struct Ring
        {
            internal readonly float Y, Width, Depth, X, Z;
            internal Ring(float y, float width, float depth, float x = 0f, float z = 0f)
            {
                Y = y; Width = width; Depth = depth; X = x; Z = z;
            }
        }

        private sealed class Sculptor
        {
            private readonly List<Vector3> vertices = new(4200);
            private readonly List<Vector2> uv = new(4200);
            private readonly List<BoneWeight> weights = new(4200);
            private readonly List<int> indices = new(4200);
            private readonly Matrix4x4[] toMesh, bindPoses;
            private int shape;

            internal Sculptor(Transform[] bones, Transform root)
            {
                toMesh = new Matrix4x4[bones.Length];
                bindPoses = new Matrix4x4[bones.Length];
                for (int i = 0; i < bones.Length; i++)
                {
                    toMesh[i] = root.worldToLocalMatrix * bones[i].localToWorldMatrix;
                    bindPoses[i] = bones[i].worldToLocalMatrix * root.localToWorldMatrix;
                }
            }

            internal Mesh Complete()
            {
                var mesh = new Mesh { name = "Other Me · tailored atlas and 37-bone skin", hideFlags = HideFlags.DontSave };
                if (vertices.Count > ushort.MaxValue)
                    mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(indices, 0, true);
                mesh.boneWeights = weights.ToArray();
                mesh.bindposes = bindPoses;
                mesh.RecalculateNormals();
                return mesh;
            }

            internal void Loft(Joint bone, Ink material, int sides, float irregularity, params Ring[] rings)
            {
                var vertices = new Vector3[rings.Length, sides];
                int n = ++shape;
                for (int row = 0; row < rings.Length; row++)
                {
                    Ring station = rings[row];
                    for (int i = 0; i < sides; i++)
                    {
                        float angle = (i + .18f) * Tau / sides;
                        float wrinkle = 1f + irregularity * Mathf.Sin(i * 2.873f + row * .719f + n * .47f) * .55f;
                        float y = station.Y + irregularity * .055f * Mathf.Cos(i * 2.24f + n * .79f + row * .73f);
                        vertices[row, i] = new Vector3(station.X + Mathf.Cos(angle) * station.Width * wrinkle, y,
                            station.Z + Mathf.Sin(angle) * station.Depth * wrinkle);
                    }
                }
                for (int row = 0; row < rings.Length - 1; row++)
                {
                    Vector3 middle = new((rings[row].X + rings[row + 1].X) * .5f,
                        (rings[row].Y + rings[row + 1].Y) * .5f, (rings[row].Z + rings[row + 1].Z) * .5f);
                    for (int i = 0; i < sides; i++)
                    {
                        int next = (i + 1) % sides;
                        Vector3 a = vertices[row, i], b = vertices[row, next],
                            c = vertices[row + 1, next], d = vertices[row + 1, i];
                        Vector3 normal = (a + b + c + d) * .25f - middle;
                        normal.y = 0f;
                        Quad(bone, material, a, b, c, d, normal, row, i, rings.Length - 1, sides);
                    }
                }
                for (int end = 0; end < 2; end++)
                {
                    int row = end == 0 ? 0 : rings.Length - 1;
                    Vector3 middle = new(rings[row].X, rings[row].Y, rings[row].Z);
                    for (int i = 0; i < sides; i++)
                        Face(bone, material, middle, vertices[row, i], vertices[row, (i + 1) % sides],
                            end == 0 ? Vector3.down : Vector3.up);
                }
            }

            internal void Rod(Joint bone, Vector3 start, Vector3 end, float firstRadius, float lastRadius, Ink material,
                int sides = 6) => Path(bone, new[] { start, end }, firstRadius, lastRadius, material, sides);

            internal void Path(Joint bone, Vector3[] spine, float firstRadius, float lastRadius, Ink material, int sides)
            {
                if (spine.Length < 2)
                    return;
                Vector3[,] sections = new Vector3[spine.Length, sides];
                for (int p = 0; p < spine.Length; p++)
                {
                    Vector3 direction = (spine[Mathf.Min(spine.Length - 1, p + 1)] - spine[Mathf.Max(0, p - 1)]).normalized;
                    if (direction.sqrMagnitude < .001f)
                        direction = Vector3.up;
                    Vector3 right = Vector3.Cross(direction, Mathf.Abs(Vector3.Dot(direction, Vector3.forward)) > .90f
                        ? Vector3.up : Vector3.forward).normalized;
                    Vector3 outwards = Vector3.Cross(right, direction);
                    float radius = Mathf.Lerp(firstRadius, lastRadius, p / (spine.Length - 1f));
                    for (int i = 0; i < sides; i++)
                    {
                        float a = i * Tau / sides;
                        sections[p, i] = spine[p] + (right * Mathf.Cos(a) + outwards * Mathf.Sin(a)) * radius;
                    }
                }
                Shell(bone, sections, spine, material);
            }

            internal void RadialShell(Joint bone, Vector3 center, Vector3 outward, Ink material, int sides,
                float height, float width, float depth)
            {
                Vector3 cross = Vector3.Cross(outward, Vector3.up).normalized;
                var rings = new Vector3[4, sides];
                var spine = new[] { center, center + outward * (depth * .22f),
                    center + outward * (depth * .81f), center + outward * depth };
                for (int j = 0; j < spine.Length; j++)
                for (int i = 0; i < sides; i++)
                {
                    float angle = (i + .29f) * Tau / sides;
                    float lip = j == 0 ? .80f : j == 1 ? 1f : j == 2 ? .98f : .78f;
                    rings[j, i] = spine[j] +
                        Vector3.up * (height * lip * Mathf.Cos(angle)) + cross * (width * lip * Mathf.Sin(angle));
                }
                Shell(bone, rings, spine, material);
            }

            private void Shell(Joint bone, Vector3[,] rings, Vector3[] spine, Ink material)
            {
                int sides = rings.GetLength(1);
                for (int p = 1; p < spine.Length; p++)
                for (int i = 0; i < sides; i++)
                {
                    int next = (i + 1) % sides;
                    Vector3 a = rings[p - 1, i], b = rings[p - 1, next], c = rings[p, next], d = rings[p, i];
                    Quad(bone, material, a, b, c, d, (a + b + c + d) * .25f - (spine[p - 1] + spine[p]) * .5f,
                        p - 1, i, spine.Length - 1, sides);
                }
                Vector3 axis = spine[^1] - spine[0];
                for (int i = 0; i < sides; i++)
                {
                    int next = (i + 1) % sides, last = spine.Length - 1;
                    Face(bone, material, spine[0], rings[0, i], rings[0, next], -axis);
                    Face(bone, material, spine[last], rings[last, i], rings[last, next], axis);
                }
            }

            internal void Plate(Joint bone, Ink material, float front, float depth, params Vector2[] outline)
            {
                // Ear clipping keeps concave lapels, the eyelid and broken teeth from filling
                // across their open notches. Each edge has a unique shaded bevel wall.
                int count = outline.Length;
                if (count < 3)
                    return;
                var order = new int[count];
                float signed = 0f;
                for (int i = 0; i < count; i++)
                {
                    order[i] = i;
                    signed += Cross2(outline[i], outline[(i + 1) % count]);
                }
                if (signed < 0f)
                    System.Array.Reverse(order);
                int n = count, patience = count * count;
                while (n >= 3 && --patience > 0)
                {
                    bool clipped = false;
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 a = outline[order[(i + n - 1) % n]], b = outline[order[i]], c = outline[order[(i + 1) % n]];
                        if (Cross2(b - a, c - a) <= .000001f)
                            continue;
                        bool inside = false;
                        for (int j = 0; j < n && !inside; j++)
                        {
                            if (j == i || j == (i + n - 1) % n || j == (i + 1) % n)
                                continue;
                            Vector2 q = outline[order[j]];
                            inside = Cross2(b - a, q - a) > .000001f && Cross2(c - b, q - b) > .000001f &&
                                Cross2(a - c, q - c) > .000001f;
                        }
                        if (inside)
                            continue;
                        Face(bone, material, At(a, front), At(b, front), At(c, front), Vector3.forward);
                        Face(bone, material, At(c, front - depth), At(b, front - depth), At(a, front - depth), Vector3.back);
                        for (int j = i; j < n - 1; j++)
                            order[j] = order[j + 1];
                        n--;
                        clipped = true;
                        break;
                    }
                    if (!clipped)
                        break;
                }
                for (int i = 0; i < count; i++)
                {
                    Vector2 a = outline[i], b = outline[(i + 1) % count];
                    Vector3 outside = new(b.y - a.y, a.x - b.x, 0f);
                    if (signed < 0f)
                        outside = -outside;
                    Quad(bone, material, At(a, front - depth), At(b, front - depth), At(b, front), At(a, front),
                        outside, 0, i, 1, count);
                }
            }

            internal void Wedge(Joint bone, Ink material, Vector3 a, Vector3 b, Vector3 c, Vector3 tip)
            {
                Vector3 center = (a + b + c + tip) * .25f;
                Face(bone, material, a, b, c, (a + b + c) / 3f - center);
                Face(bone, material, b, a, tip, (b + a + tip) / 3f - center);
                Face(bone, material, c, b, tip, (c + b + tip) / 3f - center);
                Face(bone, material, a, c, tip, (a + c + tip) / 3f - center);
            }

            private void Face(Joint bone, Ink ink, Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
            {
                float salt = (shape * 17 + indices.Count / 3 * 7) % 17 / 17f;
                Write(bone, ink, a, b, c, normal, new(.08f + salt * .30f, .09f),
                    new(.85f, .25f + salt * .28f), new(.21f + salt * .25f, .91f));
            }

            private void Quad(Joint bone, Ink ink, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal,
                int v, int u, int columns, int rows)
            {
                float x0 = (float)u / rows, x1 = (float)(u + 1) / rows;
                float y0 = (float)v / columns, y1 = (float)(v + 1) / columns;
                Write(bone, ink, a, b, c, normal, new(x0, y0), new(x1, y0), new(x1, y1));
                Write(bone, ink, a, c, d, normal, new(x0, y0), new(x1, y1), new(x0, y1));
            }

            private void Write(Joint bone, Ink ink, Vector3 a, Vector3 b, Vector3 c, Vector3 facing,
                Vector2 ta, Vector2 tb, Vector2 tc)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < 0.00000000001f)
                    return;
                if (Vector3.Dot(normal, facing) < 0f)
                {
                    (b, c) = (c, b);
                    (tb, tc) = (tc, tb);
                }
                int j = (int)bone;
                int index = vertices.Count;
                vertices.Add(toMesh[j].MultiplyPoint3x4(a));
                vertices.Add(toMesh[j].MultiplyPoint3x4(b));
                vertices.Add(toMesh[j].MultiplyPoint3x4(c));
                uv.Add(Tile(ink, ta));
                uv.Add(Tile(ink, tb));
                uv.Add(Tile(ink, tc));
                var rigid = new BoneWeight { boneIndex0 = j, weight0 = 1f };
                weights.Add(rigid); weights.Add(rigid); weights.Add(rigid);
                indices.Add(index); indices.Add(index + 1); indices.Add(index + 2);
            }

            private static Vector2 Tile(Ink color, Vector2 uv)
            {
                int tile = (int)color;
                return new Vector2((tile % 4 * 32f + 1.5f + uv.x * 29f) / 128f,
                    (tile / 4 * 32f + 1.5f + uv.y * 29f) / 128f);
            }

            private static Vector3 At(Vector2 point, float z) => new(point.x, point.y, z);
            private static float Cross2(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        }

        private static Material Surface(bool reflection)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Unlit/Texture");
            var material = new Material(shader)
            {
                name = reflection ? "Other Me · desaturated glass duplicate" : "Other Me · ink, denim, and broken lacquer",
                hideFlags = HideFlags.DontSave
            };
            Texture2D atlas = Atlas(reflection, false);
            Texture2D glow = Atlas(reflection, true);
            material.mainTexture = atlas;
            material.SetTexture("_BaseMap", atlas);
            material.SetTexture("_EmissionMap", glow);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.white);
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_Color", Color.white);
            material.SetFloat("_Smoothness", reflection ? .12f : .23f);
            material.SetFloat("_Metallic", .035f);
            if (reflection)
            {
                material.SetOverrideTag("RenderType", "Transparent");
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.EnableKeyword("_ALPHABLEND_ON");
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Mode", 2f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (int)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.renderQueue = (int)RenderQueue.Transparent;
            }
            return material;
        }

        private static Texture2D Atlas(bool reflection, bool emission)
        {
            var palette = new Color32[]
            {
                new(81,78,88,255), new(95,102,114,255), new(53,58,68,255), new(184,167,140,255),
                new(61,74,95,255), new(42,43,56,255), new(140,126,126,255), new(42,36,47,255),
                new(187,157,150,255), new(121,85,91,255), new(209,197,173,255), new(43,27,42,255),
                new(146,65,57,255), new(96,81,91,255), new(242,184,114,255), new(147,159,180,255)
            };
            var pixels = new Color32[128 * 128];
            for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                int tx = x & 31, ty = y & 31, id = x / 32 + y / 32 * 4;
                Ink ink = (Ink)id;
                uint grain = Grain(tx, ty, id);
                Color32 color;
                if (emission)
                {
                    color = reflection
                        ? (ink is Ink.Glass or Ink.Skin or Ink.Red ? new Color32(14, 33, 39, 255) :
                            ink is Ink.Amber ? new Color32(28, 48, 57, 255) : new Color32(6, 12, 14, 255))
                        : ink is Ink.Amber ? new Color32(145, 71, 19, 255) :
                        ink is Ink.Glass ? new Color32(24, 13, 30, 255) : new Color32(0, 0, 0, 255);
                }
                else
                {
                    Color32 tint = palette[id];
                    float noise = ((grain & 15u) - 7.5f) * 1.05f;
                    if (ink is Ink.Canvas or Ink.Jacket or Ink.Denim or Ink.Stitch)
                    {
                        // Cross-hatch follows the actual seam UVs on the clothes.
                        noise += (tx * 3 + ty * 4) % 7 == 0 ? 14f : (tx + 2 * ty) % 5 == 0 ? -8f : 0f;
                        if ((tx == 1 || tx == 29) && ty % 4 < 2)
                            noise += 22f;
                        noise += Mathf.Floor(Mathf.Sin(tx * .29f + ty * .18f) * 2f) * 2.5f;
                    }
                    else if (ink is Ink.Skin or Ink.Scar)
                    {
                        int wrinkle = (tx + ty / 3 + id * 3) % 13;
                        noise += wrinkle == 1 && ty % 5 > 1 ? -19f : wrinkle == 2 && ty % 5 > 1 ? 8f : 0f;
                        noise += grain % 29u == 5u ? -21f : 0f;
                    }
                    else if (ink is Ink.Red or Ink.Foam or Ink.Glass)
                    {
                        int scratch = (tx + ty * 2 + id) % 14;
                        noise += scratch is 0 or 1 ? 20f : scratch == 2 ? -14f : 0f;
                        noise += (tx == 4 + ty / 6 || (tx % 13 == 4 && ty % 6 < 4)) ? 23f : 0f;
                    }
                    else
                        noise += (tx + ty * 3) % 9 == 0 ? 9f : 0f;
                    if (!reflection)
                        color = new Color32(Sample(tint.r + noise), Sample(tint.g + noise), Sample(tint.b + noise), 255);
                    else
                    {
                        float luminance = tint.r * .36f + tint.g * .44f + tint.b * .20f + noise;
                        float scan = (ty + (tx >> 3)) % 5 == 0 ? 16f : 0f;
                        color = new Color32(Sample(luminance * .38f + 13f), Sample(luminance * .65f + 35f + scan),
                            Sample(luminance * .79f + 48f + scan), (byte)(ty % 4 == 0 ? 83 : 126));
                    }
                }
                pixels[y * 128 + x] = color;
            }
            var texture = new Texture2D(128, 128, TextureFormat.RGBA32, false, emission)
            {
                name = (reflection ? "Glass duplicate" : "Stitched pigment") + (emission ? " · emission" : " · 16 PS1 swatches"),
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static byte Sample(float value) => (byte)Mathf.Clamp(Mathf.RoundToInt(value), 0, 255);

        private static uint Grain(int x, int y, int surface)
        {
            unchecked
            {
                uint h = (uint)(x * 0x119DE1F3 + y * 0x1B873593 + surface * 0x2E5BE93D);
                h ^= h >> 15;
                h *= 0x85EBCA6Bu;
                return h ^ (h >> 13);
            }
        }
    }
}
