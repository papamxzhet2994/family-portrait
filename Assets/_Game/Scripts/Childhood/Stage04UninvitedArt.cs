using UnityEngine;

namespace FamilyPortrait.Childhood
{
    // One silhouette made from three differently weighted figures. The joints below are art only:
    // attack lanes, hitboxes and detached hostile fragments stay in the shared encounter controller.
    internal static class Stage04UninvitedArt
    {
        private static readonly Color Ink = new(.104f, .086f, .105f);
        private static readonly Color Brass = new(.55f, .36f, .20f);
        private static readonly Color Nacre = new(.79f, .65f, .48f);
        private static readonly Color Pale = new(.94f, .81f, .61f);
        private static readonly Color Clay = new(.58f, .36f, .29f);
        private static readonly Color Bruise = new(.29f, .22f, .32f);
        private static readonly Color Velvet = new(.38f, .22f, .25f);
        private static readonly Color Wool = new(.22f, .33f, .35f);
        private static readonly Color Cuff = new(.48f, .52f, .42f);
        private static readonly Color Watch = new(.94f, .76f, .39f);

        internal static Stage04BossRig Build(Transform root)
        {
            Transform stage = Joint(root, "Uninvited · tangled bodies", Vector3.zero);
            Transform trunk = Joint(stage, "Woven trunk", V(0f, 1.42f, -.06f));
            Transform judge = Joint(trunk, "Judging face", V(-.44f, 1.20f, .28f));
            Transform borrowed = Joint(trunk, "Borrowed face", V(.44f, .80f, .55f));
            Transform foldedFace = Joint(trunk, "Face behind the collar", V(.38f, .98f, -.45f));
            Transform reach = Joint(trunk, "Reaching arm", V(-.72f, .61f, .11f));
            Transform reachFore = Joint(reach, "Long elbow", V(-.72f, -.26f, .30f));
            Transform fold = Joint(trunk, "Folded arm", V(.59f, .56f, .04f));
            Transform foldFore = Joint(fold, "Coiled elbow", V(.48f, -.44f, .24f));
            Transform rear = Joint(trunk, "Rear hands", V(.47f, 1.02f, -.41f));
            Transform shed = Joint(trunk, "Shed bundle", V(-.60f, .09f, -.46f));
            Transform leftFoot = Joint(stage, "Forward knee", V(-.49f, .94f, .27f));
            Transform rightFoot = Joint(stage, "Crossed knee", V(.44f, .98f, -.25f));
            Transform leadJaw = Joint(judge, "Asymmetric jaw", V(.02f, -.24f, .18f));
            Transform reachingFingers = Joint(reachFore, "Invitation fingers", V(-.23f, -.32f, .39f));
            Transform foldingFingers = Joint(foldFore, "Grasping fingers", V(-.15f, .55f, .43f));
            Transform leftLapel = Joint(trunk, "Opening wool lapel", V(-.47f, .49f, .63f));
            Transform rightLapel = Joint(trunk, "Opening velvet lapel", V(.58f, .37f, .62f));
            Transform witness = Joint(trunk, "The face in the lining", V(.11f, .13f, .65f));

            var body = new Stage04BossSculpt();
            // The dark wool volume is not the whole torso: shoulders and an exposed smaller
            // body are pushed across it, reading as two people sharing the same narrow space.
            body.Orb(V(-.20f, .03f, -.05f), V(.77f, .88f, .52f), Wool, 13, 6, .18f);
            body.Orb(V(.35f, .19f, .17f), V(.54f, .73f, .46f), Velvet, 12, 6, .19f);
            body.Orb(V(-.34f, -.34f, .42f), V(.40f, .56f, .28f), Bruise, 10, 5, .21f);
            body.Orb(V(.26f, .21f, .53f), V(.40f, .39f, .19f), Clay, 10, 5, .12f);
            body.Orb(V(.03f, .75f, -.08f), V(.53f, .28f, .37f), Ink, 9, 4, .11f);
            body.Rod(V(-.78f, .48f, .37f), V(-.26f, .83f, .40f), .105f, .072f, Cuff, 7);
            body.Rod(V(-.26f, .83f, .40f), V(.30f, .37f, .62f), .072f, .050f, Cuff, 7);
            body.Rod(V(.72f, .46f, .44f), V(.40f, -.49f, .51f), .086f, .047f, Bruise, 7);
            body.Rod(V(-.39f, .60f, -.44f), V(.21f, -.55f, -.48f), .102f, .071f, Velvet, 7);
            body.Rod(V(.21f, -.55f, -.48f), V(.56f, .35f, -.37f), .071f, .052f, Cuff, 7);

            // Raised tailoring details form the braid. Alternating cloth and exposed cut tabs
            // prevent a pile of smooth blobs when viewed from above.
            for (int i = 0; i < 6; i++)
            {
                float k = i / 5f;
                Vector3 a = V(-.63f + k * .20f, .46f - k * .85f, .44f + k * .16f);
                Vector3 b = a + V(.25f, -.25f, .10f);
                Vector3 c = b + V(.27f, .064f, -.075f);
                body.Rod(a, b, .053f + .015f * k, .044f, i % 2 == 0 ? Cuff : Nacre, 7);
                body.Rod(b, c, .046f, .027f, i % 2 == 0 ? Wool : Clay, 7);
                body.Rod(V(-.42f + .17f * i, .57f - .063f * i, -.39f),
                    V(-.32f + .16f * i, .17f - .12f * i, -.54f), .021f, .016f, Brass, 5);
            }
            // Stitches cross two torn lapels and leave a structural dark gap.
            for (int i = 0; i < 8; i++)
            {
                float y = .37f - .102f * i;
                float x = .27f - .043f * i;
                body.Rod(V(x - .062f, y + .031f, .674f), V(x + .066f, y - .014f, .681f),
                    .014f, .014f, i % 3 == 0 ? Pale : Brass, 5);
            }

            // The humped shoulder is held together with seam ribs rather than round armor.
            for (int i = 0; i < 5; i++)
            {
                float y = .32f + .115f * i;
                float inward = .046f * i;
                body.Rod(V(-.75f + inward, y, -.34f), V(-.44f + inward, y + .087f, -.60f),
                    .037f, .049f, i == 4 ? Brass : Cuff, 6);
                body.Rod(V(-.44f + inward, y + .087f, -.60f), V(.08f + inward, y - .069f, -.48f),
                    .049f, .023f, i == 4 ? Brass : Wool, 6);
            }
            // The sloping collar leaves a cavity around the front mask. The raised barbs
            // and the trailing seam survive foreshortening from the arena camera.
            body.Rod(V(-.67f, .74f, -.26f), V(-.49f, .98f, -.24f), .091f, .065f, Wool, 7);
            body.Rod(V(-.49f, .98f, -.24f), V(-.21f, 1.07f, -.12f), .065f, .025f, Cuff, 7);
            body.Rod(V(.24f, .64f, -.32f), V(.55f, .82f, -.22f), .088f, .059f, Velvet, 7);
            body.Rod(V(.55f, .82f, -.22f), V(.72f, .72f, .08f), .059f, .022f, Bruise, 7);
            body.Rod(V(-.67f, -.45f, .21f), V(-.55f, -.91f, .29f), .144f, .058f, Wool, 7);
            body.Rod(V(.65f, -.20f, .39f), V(.56f, -.75f, .43f), .116f, .038f, Velvet, 7);
            body.Attach(trunk, "Stitched clothes, crossed rib folds");
            Lapel(leftLapel, 1, Wool);
            Lapel(rightLapel, -1, Velvet);
            SculptFace(witness, .82f, Nacre, false, false);

            SculptFace(judge, 1.13f, Nacre, true, false);
            SculptFace(borrowed, .86f, Clay, false, true);
            SculptFace(foldedFace, .80f, Pale, true, true);
            var jaw = new Stage04BossSculpt();
            jaw.Orb(V(.006f, -.057f, .02f), V(.202f, .111f, .16f), Clay, 10, 4, .10f);
            jaw.Rod(V(-.13f, -.025f, .115f), V(.118f, -.035f, .162f), .021f, .018f, Nacre, 6);
            for (int i = 0; i < 4; i++)
                jaw.Rod(V(-.093f + .056f * i, .004f, .158f), V(-.091f + .056f * i, .046f, .163f),
                    .016f, .011f, Pale, 5);
            jaw.Attach(leadJaw, "Flexing lower jaw");

            var reachingSleeve = new Stage04BossSculpt();
            reachingSleeve.Orb(V(-.19f, -.087f, .021f), V(.45f, .273f, .27f), Wool, 9, 5, .10f);
            reachingSleeve.Rod(V(-.13f, .036f, .11f), V(-.63f, -.261f, .33f), .223f, .147f, Cuff, 9);
            reachingSleeve.Rod(V(-.20f, .092f, .278f), V(-.60f, -.071f, .388f), .035f, .026f, Ink, 6);
            reachingSleeve.Attach(reach, "Long sleeve");
            var reachHand = new Stage04BossSculpt();
            reachHand.Rod(V(.02f, 0f, -.12f), V(-.22f, -.24f, .30f), .144f, .099f, Clay, 8);
            reachHand.Torus(V(-.218f, -.237f, .262f), V(-.26f, -.36f, .67f), .112f, .036f, Brass, 10);
            Hand(reachHand, V(-.23f, -.32f, .39f), 1.35f, -1, Nacre, reachingFingers);
            reachHand.Attach(reachFore, "Invitation palm");

            var curled = new Stage04BossSculpt();
            curled.Orb(V(.17f, -.05f, .11f), V(.35f, .26f, .28f), Velvet, 10, 4, .12f);
            curled.Rod(V(.19f, -.13f, .11f), V(.49f, -.45f, .24f), .196f, .142f, Bruise, 9);
            curled.Attach(fold, "Bunched velvet sleeve");
            var foldedHand = new Stage04BossSculpt();
            foldedHand.Rod(V(.02f, 0f, .02f), V(-.11f, .45f, .39f), .124f, .082f, Nacre, 8);
            foldedHand.Torus(V(-.09f, .34f, .30f), V(.08f, .77f, .55f), .104f, .027f, Ink, 10);
            Hand(foldedHand, V(-.15f, .55f, .43f), 1.12f, 1, Clay, foldingFingers);
            foldedHand.Attach(foldFore, "Hand over the throat");

            var back = new Stage04BossSculpt();
            back.Rod(V(-.11f, -.16f, 0f), V(.12f, .41f, -.16f), .155f, .093f, Wool);
            back.Rod(V(.12f, .41f, -.16f), V(.47f, .28f, -.04f), .094f, .068f, Nacre);
            Hand(back, V(.47f, .36f, -.05f), .86f, 1, Nacre);
            back.Rod(V(-.08f, -.04f, -.12f), V(-.32f, .37f, -.22f), .113f, .073f, Velvet, 7);
            Hand(back, V(-.38f, .40f, -.23f), .74f, -1, Clay);
            back.Attach(rear, "Fingers hooked over the shoulders");

            var loose = new Stage04BossSculpt();
            loose.Orb(V(-.10f, -.04f, -.02f), V(.41f, .72f, .40f), Bruise, 10, 5, .22f);
            loose.Orb(V(-.21f, .32f, -.30f), V(.31f, .29f, .27f), Velvet, 9, 5, .16f);
            loose.Rod(V(-.52f, .32f, -.22f), V(.047f, -.59f, .25f), .094f, .040f, Cuff, 7);
            loose.Rod(V(-.38f, -.02f, -.25f), V(-.56f, -.43f, -.09f), .156f, .077f, Nacre);
            Hand(loose, V(-.55f, -.48f, -.077f), .84f, -1, Nacre);
            for (int i = 0; i < 5; i++)
                loose.Rod(V(.17f, .46f - .17f * i, .13f), V(.39f, .42f - .17f * i, .015f),
                    .026f, .009f, i % 2 == 0 ? Brass : Velvet, 5);
            loose.Attach(shed, "Binding torn from the second torso");
            Transform castoff = Joint(shed, "Castoff face", V(-.35f, .28f, .22f));
            castoff.localRotation = Quaternion.Euler(12f, -36f, -38f);
            SculptFace(castoff, .73f, Nacre, false, true);

            Leg(leftFoot, true);
            Leg(rightFoot, false);
            return new Rig(stage, trunk, judge, borrowed, foldedFace, leadJaw, reach, reachFore, fold, foldFore,
                rear, shed, leftFoot, rightFoot, reachingFingers, foldingFingers, leftLapel, rightLapel, witness);
        }

        private static void Lapel(Transform joint, int side, Color cloth)
        {
            // Long angular flaps split apart at the seams. Light outer piping keeps the fold
            // legible above the two bodies, including on the dark parts of the room.
            var flap = new Stage04BossSculpt();
            var outline = new[] { new Vector2(0f, .10f), new Vector2(side * .31f, -.03f),
                new Vector2(side * .48f, -.34f), new Vector2(side * .18f, -.76f),
                new Vector2(side * .05f, -.55f), new Vector2(-side * .085f, -.25f) };
            flap.Plate(outline, .037f, .052f, cloth);
            flap.Rod(V(0f, .089f, .056f), V(side * .307f, -.037f, .064f), .028f, .024f, Cuff, 7);
            flap.Rod(V(side * .307f, -.037f, .064f), V(side * .47f, -.34f, .064f), .025f, .019f, Cuff, 7);
            flap.Rod(V(side * .47f, -.34f, .064f), V(side * .177f, -.736f, .067f), .019f, .015f, Nacre, 7);
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = V(side * (.32f - .046f * i), -.48f - .059f * i, .070f);
                flap.Rod(p, p + V(-side * .07f, .012f, 0f), .014f, .010f, i == 0 ? Brass : Nacre, 5);
            }
            flap.Attach(joint, "Split coat with a stitched edge");
        }

        private static void SculptFace(Transform at, float scale, Color skin, bool round, bool shut)
        {
            var face = new Stage04BossSculpt();
            Vector3 S(float x, float y, float z) => V(x, y, z) * scale;
            face.Orb(S(-.035f, .025f, -.058f), S(.29f, .355f, .243f), Ink, 12, 6, .18f);
            face.Orb(S(-.016f, .018f, .038f), S(.281f, .334f, .218f), skin, 12, 6, round ? .097f : .19f);
            face.Orb(S(-.066f, .192f, -.099f), S(.275f, .203f, .218f), round ? Bruise : Velvet, 9, 4, .19f);
            face.Rod(S(-.233f, .174f, -.035f), S(-.124f, .303f, .093f), .050f * scale, .026f * scale, round ? Wool : Velvet, 6);
            face.Rod(S(-.123f, .302f, .094f), S(.103f, .259f, .175f), .027f * scale, .018f * scale, Ink, 6);
            if (round)
            {
                face.Rod(S(-.244f, -.072f, .102f), S(-.139f, -.238f, .141f), .023f * scale, .018f * scale, Brass, 6);
                face.Rod(S(-.139f, -.238f, .141f), S(.012f, -.283f, .169f), .018f * scale, .016f * scale, Nacre, 6);
            }
            face.Orb(S(-.167f, -.083f, .153f), S(.118f, .138f, .100f), skin, 8, 4, .18f);
            face.Orb(S(.167f, -.071f, .149f), S(.106f, .114f, .098f), skin, 8, 4, .14f);
            face.Orb(S(.025f, .020f, .256f), S(.068f, .095f, .075f), skin, 8, 4, .17f);
            face.Orb(S(-.095f, .091f, .229f), S(.088f, .056f, .036f), Ink, 8, 4, .08f);
            face.Orb(S(.117f, .105f, .209f), S(.081f, .056f, .039f), Ink, 8, 4, .11f);

            if (!shut)
            {
                face.Orb(S(-.079f, .091f, .258f), S(.050f, .033f, .021f), Pale, 8, 4);
                face.Orb(S(-.050f, .095f, .276f), S(.023f, .026f, .014f), Watch, 7, 4);
                face.Orb(S(.121f, .103f, .246f), S(.035f, .025f, .016f), Nacre, 7, 4);
                face.Orb(S(.137f, .109f, .259f), S(.015f, .017f, .010f), Ink, 7, 4);
            }
            else
            {
                face.Rod(S(-.165f, .061f, .247f), S(-.025f, .104f, .264f), .011f * scale, .014f * scale, Nacre, 5);
                face.Rod(S(.061f, .138f, .246f), S(.192f, .083f, .222f), .012f * scale, .010f * scale, Nacre, 5);
            }

            face.Rod(S(-.178f, .157f, .213f), S(-.018f, .174f, .253f), .023f * scale, .018f * scale, Bruise, 6);
            face.Rod(S(.052f, .168f, .244f), S(.173f, .166f, .207f), .020f * scale, .013f * scale, Velvet, 6);
            // Give the silhouette cheekbone notches, a sloping nose bridge and a broad
            // forehead streak. Bright facets border the dark sockets without a glow.
            face.Rod(S(-.031f, .184f, .244f), S(.025f, .029f, .310f), .017f * scale, .026f * scale, Nacre, 6);
            face.Rod(S(-.204f, -.014f, .213f), S(-.140f, -.049f, .248f), .025f * scale, .011f * scale, Pale, 6);
            face.Rod(S(.207f, -.010f, .188f), S(.143f, -.061f, .235f), .019f * scale, .010f * scale, Nacre, 6);
            face.Rod(S(-.126f, .247f, .213f), S(.076f, .209f, .245f), .018f * scale, .011f * scale,
                round ? Pale : Brass, 6);
            face.Orb(S(.013f, -.127f, .205f), S(.123f, shut ? .035f : .068f, .056f), Ink, 8, 4, .32f);
            face.Rod(S(-.112f, -.146f, .226f), S(.125f, -.145f, .242f), .016f * scale, .024f * scale, Clay, 6);
            face.Rod(S(-.190f, .227f, .155f), S(-.214f, .040f, .212f), .015f * scale, .012f * scale, Brass, 5);
            for (int i = 0; i < 3; i++)
                face.Rod(S(-.228f + .008f * i, .078f + .046f * i, .199f),
                    S(-.187f + .01f * i, .065f + .046f * i, .221f), .009f * scale, .011f * scale, Nacre, 5);
            face.Attach(at, "Brow, eyes and faceted mask");
        }

        private static void Hand(Stage04BossSculpt shape, Vector3 start, float size, int side, Color skin,
            Transform fingerJoint = null)
        {
            Vector3 P(float x, float y, float z) => start + V(x * side, y, z) * size;
            shape.Orb(P(0, .001f, .07f), V(.132f, .104f, .17f) * size, skin, 9, 4, .15f);
            shape.Rod(P(.092f, .013f, .065f), P(.199f, .059f, .129f),
                .047f * size, .034f * size, skin, 6);
            shape.Rod(P(.199f, .059f, .129f), P(.224f, .118f, .205f),
                .034f * size, .023f * size, skin, 6);
            shape.Orb(P(.203f, .113f, .207f), V(.028f, .020f, .039f) * size, Pale, 7, 3, .11f);
            // Raised tendons make the wide, flattened hands read separately from faces.
            for (int i = 0; i < 3; i++)
            {
                float across = -.071f + .065f * i;
                shape.Rod(P(across * .61f, .077f, .021f), P(across, .109f, .153f),
                    .015f * size, .011f * size, Nacre, 5);
            }
            var fingers = fingerJoint == null ? shape : new Stage04BossSculpt();
            if (fingerJoint != null)
                fingerJoint.localPosition = P(0f, .03f, .13f);
            Vector3 firstJoint = fingerJoint == null ? Vector3.zero : fingerJoint.localPosition;
            for (int i = 0; i < 4; i++)
            {
                float u = -.101f + .061f * i;
                float length = .256f + (i == 1 || i == 2 ? .066f : 0f);
                Vector3 first = P(u, .018f + .007f * i, .173f) - firstJoint;
                Vector3 bend = P(u * 1.58f, .089f + .027f * i, length) - firstJoint;
                Vector3 last = P(u * 1.65f, .049f + .021f * i, length + .112f) - firstJoint;
                fingers.Rod(first, bend, .034f * size, .027f * size, skin, 6);
                fingers.Rod(bend, last, .028f * size, .021f * size, skin, 6);
                fingers.Orb(last, V(.026f, .020f, .039f) * size, Pale, 7, 3, .11f);
            }
            if (fingerJoint != null)
                fingers.Attach(fingerJoint, "Articulated knuckle fan");
            shape.Rod(P(-.071f, .095f, .064f), P(.073f, .104f, .107f),
                .014f * size, .010f * size, Clay, 5);
        }

        private static void Leg(Transform joint, bool left)
        {
            var leg = new Stage04BossSculpt();
            float side = left ? -1f : 1f;
            leg.Rod(V(-side * .11f, .10f, -.12f), V(side * .10f, -.37f, .16f),
                .21f, .165f, left ? Wool : Velvet, 9);
            leg.Orb(V(side * .10f, -.25f, .19f), V(.225f, .24f, .194f), left ? Bruise : Cuff, 9, 4, .10f);
            leg.Rod(V(side * .10f, -.31f, .08f), V(side * .20f, -.79f, -.10f), .15f, .112f, left ? Wool : Nacre, 8);
            leg.Orb(V(side * .23f, -.818f, .080f), V(.173f, .137f, .28f), Ink, 9, 4, .10f);
            leg.Rod(V(side * .34f, -.835f, -.071f), V(side * .34f, -.85f, .16f), .027f, .030f, Brass, 6);
            leg.Attach(joint, "Split trouser cuff and worn shoe");
        }

        private static Vector3 V(float x, float y, float z) => new(x, y, z);
        private static Transform Joint(Transform parent, string name, Vector3 point) =>
            Stage04BossSculpt.Joint(parent, name, point);

        private sealed class Rig : Stage04BossRig
        {
            private readonly Transform stage, trunk, judge, borrowed, hidden, jaw, reach, fore, fold, wrist, rear,
                shed, legLeft, legRight, reachDigits, foldDigits, leftLapel, rightLapel, witness;
            private readonly Vector3 shedRest, trunkRest, leftRest, rightRest, foreRest, wristRest;
            private int observedPhase;
            private float phaseChangedAt = -2f;

            internal Rig(Transform stage, Transform trunk, Transform judge, Transform borrowed, Transform hidden,
                Transform jaw, Transform reach, Transform fore, Transform fold, Transform wrist, Transform rear,
                Transform shed, Transform legLeft, Transform legRight, Transform reachDigits, Transform foldDigits,
                Transform leftLapel, Transform rightLapel, Transform witness)
            {
                this.stage = stage; this.trunk = trunk; this.judge = judge; this.borrowed = borrowed; this.hidden = hidden;
                this.jaw = jaw; this.reach = reach; this.fore = fore; this.fold = fold; this.wrist = wrist;
                this.rear = rear; this.shed = shed; this.legLeft = legLeft; this.legRight = legRight;
                this.reachDigits = reachDigits; this.foldDigits = foldDigits; this.leftLapel = leftLapel;
                this.rightLapel = rightLapel; this.witness = witness;
                foreRest = fore.localPosition; wristRest = wrist.localPosition;
                shedRest = shed.localPosition; trunkRest = trunk.localPosition;
                leftRest = legLeft.localPosition; rightRest = legRight.localPosition;
                Pose(0f, 0, -1, 0f, 0f, 0f, 0f);
            }

            internal override void Pose(float time, int phase, int attack, float action, float stride, float hurt, float death)
            {
                if (observedPhase != phase)
                {
                    observedPhase = phase;
                    phaseChangedAt = time;
                }

                float twistPhase = phase == 0 ? 0f : phase == 2 ? 1f : Eased(time - phaseChangedAt, 0f, .45f);
                float peelPhase = phase == 2 ? Eased(time - phaseChangedAt, 0f, .58f) : 0f;
                float beat = time * (phase == 2 ? 10.1f : 7.7f);
                float quiet = Mathf.Sin(time * 2.85f);
                float step = Mathf.Sin(FootPhase(beat)) * stride;
                float held = attack >= 0 ? Eased(action, .04f, .51f) * (1f - Eased(action, .58f, .674f)) : 0f;
                float release = attack >= 0 ? Accent(action, .56f, .65f, .93f) : 0f;
                float jolt = attack >= 0 ? Accent(action, .618f, .652f, .745f) : 0f;
                float coil = attack == 0 ? Accent(action, .06f, .48f, .646f) : 0f;
                float spreadPose = attack == 2 ? Accent(action, .35f, .64f, .94f) : 0f;
                float rush = attack == 0 ? release : 0f;
                float slaps = attack == 1 ? release : 0f;
                float nearHands = attack == 1 ? Accent(action, .53f, .65f, .80f) : 0f;
                float longHand = attack == 1 ? Accent(action, .76f, .89f, .99f) : 0f;
                float delayedWave = attack == 4 ? Accent(action, .81f, .89f, .99f) : 0f;
                float wave = attack == 2 ? release : 0f;
                float breakApart = attack == 3 ? Accent(action, .46f, .69f, .98f) : 0f;
                float inversion = attack == 4 ? Accent(action, .21f, .66f, .97f) : 0f;
                // Windup and release are separate from counterweight recovery. The latter is
                // deliberately late and leans away, so it isn't a second impact animation.
                float brace = attack >= 0 ? Accent(action, .05f, .46f, .644f) *
                    (attack == 0 ? 1f : attack == 1 ? .78f : attack == 2 ? .54f : .65f) : 0f;
                bool hasFollowup = attack is 1 or 4;
                float recover = attack >= 0 ? Accent(action, hasFollowup ? .897f : .677f,
                    hasFollowup ? .948f : .819f, 1f) : 0f;
                float knees = Eased(death, .09f, .50f);
                quiet *= 1f - Eased(death, .28f, .74f);
                float buckle = Accent(death, .09f, .34f, .61f);
                float ended = Eased(death, .32f, 1f);
                float deathTwist = Accent(death, .13f, .52f, .92f);
                float firstStir = attack == -2 ? Accent(action, 0f, .36f, .83f) : 0f;
                float secondStir = attack == -2 ? Accent(action, .27f, .58f, .98f) : 0f;


                stage.localPosition = V(.068f * quiet - .18f * ended,
                    -.19f * knees - .36f * ended, .065f * step + .22f * rush - .095f * coil - .09f * recover);
                stage.localRotation = Quaternion.Euler(13f * rush - 10f * coil - 12f * hurt + 53f * ended - 9f * recover,
                    -9f * wave + 17f * deathTwist, 4f * step + 15f * inversion + 10f * buckle - 27f * ended);
                trunk.localPosition = trunkRest + V(.075f * quiet + .09f * inversion,
                    .11f * Mathf.Abs(step) - .29f * rush - .22f * peelPhase + .15f * wave - .16f * brace -
                    .12f * recover - .11f * knees,
                    -.19f * held + .29f * rush + .09f * jolt - .07f * coil + .15f * longHand -
                    .14f * delayedWave - .15f * recover);
                trunk.localRotation = Quaternion.Euler(-9f * held + 13f * jolt + 8f * rush + 16f * inversion -
                    11f * recover + 16f * buckle,
                    6f * step - 12f * slaps + 12f * nearHands + 22f * firstStir + 16f * deathTwist,
                    -11f + 6f * quiet - 13f * hurt + 18f * peelPhase - 11f * secondStir - 13f * recover +
                    21f * ended);

                judge.localRotation = Quaternion.Euler(-31f - 13f * held + 22f * jolt - 15f * inversion +
                    20f * recover + 32f * ended, -13f + 9f * step + 27f * rush - 38f * firstStir,
                    -18f + 6f * quiet + 14f * hurt - 19f * buckle);
                borrowed.localRotation = Quaternion.Euler(-36f - 14f * wave + 27f * hurt - 17f * recover +
                    31f * buckle, 19f - 35f * inversion + 42f * secondStir + 18f * deathTwist,
                    27f - 9f * quiet - 23f * peelPhase + 24f * ended);
                hidden.localRotation = Quaternion.Euler(-19f - 27f * peelPhase,
                    158f - 84f * peelPhase - 43f * inversion, -24f + 19f * deathTwist - 25f * peelPhase);
                float gape = .22f * twistPhase + .72f * peelPhase + .34f * spreadPose + .24f * inversion +
                    .28f * delayedWave + .24f * recover + .32f * ended;
                leftLapel.localRotation = Quaternion.Euler(-4f + 18f * spreadPose, -69f * gape,
                    -8f - 18f * gape + 7f * quiet);
                rightLapel.localRotation = Quaternion.Euler(3f - 13f * spreadPose, 67f * gape,
                    11f + 28f * gape - 4f * quiet);
                float reveal = Mathf.Clamp01((peelPhase - .18f) * 1.27f + .24f * inversion);
                if (witness.gameObject.activeSelf != (reveal > .01f))
                    witness.gameObject.SetActive(reveal > .01f);
                witness.localScale = Vector3.one * Mathf.Lerp(.28f, .87f, reveal);
                witness.localRotation = Quaternion.Euler(-42f - 12f * spreadPose, 6f + 32f * inversion,
                    18f - 23f * inversion + 5f * quiet);
                jaw.localRotation = Quaternion.Euler(8f + 38f * wave + 29f * rush + 19f * inversion + 25f * secondStir +
                    19f * deathTwist - 7f * brace, 6f * slaps + 11f * ended, 5f + 19f * buckle);

                reach.localRotation = Quaternion.Euler(7f + 15f * held - 29f * slaps + 18f * hurt,
                    -16f + 31f * slaps + 20f * inversion,
                    -9f + 19f * step + 34f * held - 51f * slaps + 18f * wave);
                fore.localPosition = foreRest + V(-.12f * slaps + .10f * brace,
                    -.085f * coil - .14f * recover - .15f * ended, .22f * slaps + .085f * rush -
                    .18f * recover + .11f * buckle);
                fore.localRotation = Quaternion.Euler(-8f - 38f * rush + 28f * nearHands,
                    -16f - 31f * held + 23f * slaps + 17f * longHand,
                    14f + 32f * spreadPose - 29f * jolt + 31f * ended - 18f * recover);
                reachDigits.localRotation = Quaternion.Euler(28f * held - 39f * slaps - 18f * spreadPose +
                    54f * coil + 18f * ended, -11f * slaps + 12f * peelPhase, 7f * hurt);
                fold.localRotation = Quaternion.Euler(-9f + 21f * rush - 35f * nearHands,
                    21f - 33f * wave + 12f * breakApart,
                    -13f - 13f * step - 29f * held + 57f * nearHands - 22f * inversion);
                wrist.localPosition = wristRest + V(.15f * nearHands,
                    -.09f * coil + .11f * brace - .13f * ended, .235f * nearHands - .093f * recover);
                wrist.localRotation = Quaternion.Euler(28f - 43f * nearHands - 22f * spreadPose,
                    -26f + 57f * inversion + 34f * rush + 24f * recover,
                    -19f - 29f * nearHands + 6f * quiet + 31f * buckle - 47f * ended);
                foldDigits.localRotation = Quaternion.Euler(21f + 35f * held - 63f * nearHands +
                    39f * inversion + 12f * ended, 16f * nearHands, -8f * spreadPose);
                rear.localRotation = Quaternion.Euler(12f - 29f * wave + 53f * longHand - 37f * delayedWave,
                    -24f - 22f * breakApart + 40f * inversion + 20f * longHand,
                    7f + 10f * quiet - 24f * hurt + 31f * longHand - 22f * recover + 41f * ended);

                // On an isolated fragment strike the side figure unwinds and recoils. In the
                // last phase it remains a much lower castoff, unmasking the torso and freeing
                // the arm silhouette rather than merely multiplying the same animation speed.
                shed.localPosition = shedRest + V(-.79f * breakApart - .73f * peelPhase,
                    -.58f * peelPhase + .24f * breakApart - .35f * ended,
                    -.44f * breakApart - .52f * peelPhase);
                shed.localRotation = Quaternion.Euler(12f + 41f * breakApart + 36f * peelPhase + 66f * ended,
                    -19f - 58f * breakApart + 93f * peelPhase, -29f + 51f * breakApart + 47f * peelPhase);
                shed.localScale = Vector3.one * (1f - .49f * peelPhase - .10f * ended);

                legLeft.localPosition = leftRest + V(-.18f * inversion - .23f * peelPhase,
                    .13f * Mathf.Max(0f, step) + .13f * knees, .095f * step + .13f * coil + .11f * brace);
                legRight.localPosition = rightRest + V(.15f * inversion + .15f * peelPhase + .10f * brace,
                    .11f * Mathf.Max(0f, -step) + .11f * buckle, -.12f * step - .23f * coil - .075f * brace);
                legLeft.localRotation = Quaternion.Euler(17f * step - 24f * rush - 23f * knees - 32f * ended,
                    -12f + 23f * inversion - 9f * brace, 13f + 18f * buckle + 17f * ended);
                legRight.localRotation = Quaternion.Euler(-19f * step + 7f * wave - 19f * buckle - 68f * ended,
                    15f - 20f * inversion + 14f * recover, -21f - 14f * ended);
            }

            private static float Eased(float t, float lo, float hi) =>
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lo, hi, t));

            private static float Accent(float t, float lo, float top, float hi) =>
                Eased(t, lo, top) * (1f - Eased(t, top, hi));
        }
    }
}
