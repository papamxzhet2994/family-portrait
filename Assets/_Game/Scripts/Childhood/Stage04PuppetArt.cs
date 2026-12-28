using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using UnityEngine;
using static FamilyPortrait.Childhood.Stage04BossSculpt;

namespace FamilyPortrait.Childhood
{
    internal static class Stage04PuppetArt
    {
        private static readonly Color Soot = new(.105f, .083f, .095f);
        private static readonly Color Bridle = new(.22f, .155f, .128f);
        private static readonly Color Walnut = new(.43f, .268f, .178f);
        private static readonly Color EdgeWood = new(.68f, .43f, .25f);
        private static readonly Color Bone = new(.85f, .79f, .64f);
        private static readonly Color Ivory = new(.99f, .91f, .75f);
        private static readonly Color Tin = new(.375f, .420f, .465f);
        private static readonly Color Bronze = new(.66f, .43f, .23f);
        private static readonly Color Red = new(.60f, .25f, .24f);
        private static readonly Color DullRed = new(.41f, .193f, .204f);
        private static readonly Color Green = new(.185f, .342f, .319f);
        private static readonly Color StaleGold = new(.72f, .573f, .374f);
        private static readonly Color Cord = new(.77f, .50f, .39f, .90f);
        private static readonly Color HotCord = new(.99f, .77f, .49f, .76f);
        private static readonly Vector3 Up = Vector3.up, Front = Vector3.forward;
        private static Vector3 P(float x, float y, float z) => new(x, y, z);
        private static Vector2 V(float x, float y) => new(x, y);

        internal static Stage04BossRig Build(Transform root, GameObject model, Material finish) =>
            root == null ? null : new Body(root, PuppetShell.Load(model, finish));

        internal static Vector3 Hand(Stage04BossRig rig, int side) => ((Body)rig).Wrist(side);
        internal static Vector3 Yoke(Stage04BossRig rig) => ((Body)rig).Controller;

        private sealed class Body : Stage04BossRig
        {
            internal sealed class ClawArm
            {
                internal Transform Shoulder, Elbow, Claw, Tip;
                internal readonly Transform[] Hooks = new Transform[3];
                internal readonly Transform[] HookJoints = new Transform[3];
            }

            internal sealed class Stilt
            {
                internal Transform Thigh, Shin, Shoe;
            }

            private sealed class CordLine
            {
                internal Transform Tie, Peg;
                internal Vector3 Hook;
            }

            internal const float YokeHinge = .19f;
            private readonly Transform carriage, hips, ribs, skull, jaw, bar, leftYoke, rightYoke, plate, pennant, ratchet;
            private readonly ClawArm[] arms = new ClawArm[2];
            private readonly Stilt[] legs = new Stilt[2];
            private readonly CordLine[] lines = new CordLine[8];
            private readonly Vector3 plateRest = P(.167f, .025f, .284f);
            private float fraysAt = -1f;

            private readonly BossCueMesh cords;
            private readonly FoeRig motion;
            internal Vector3 Wrist(int side) => arms[side].Tip.position;
            internal Vector3 Controller => bar.position;
            internal override void Release() => cords.Release();

            internal Body(Transform root, PuppetShell shell)
            {
                carriage = Joint(root, "Puppet Master · motion root", Vector3.zero);
                carriage.gameObject.AddComponent<Stage04BossMeshLease>();
                hips = Joint(carriage, "Hanging belt", P(0, 1.24f, -.06f));
                ribs = Joint(hips, "Hollow restraining cage", P(0, .44f, .036f));
                skull = Joint(ribs, "Cut paper skull", P(.01f, .73f, .045f));
                jaw = Joint(skull, "Hinged mouth", P(.022f, -.19f, .247f));
                plate = Joint(skull, "Loose cheek shell", plateRest);
                pennant = Joint(ribs, "Pinned scrap collar", P(-.36f, .31f, .216f));
                ratchet = Joint(ribs, "Ratchet wheel · exposed chest", P(-.014f, -.019f, .199f));
                bar = Joint(carriage, "Broken marionette yoke", P(0, 3.14f, -.095f));

                leftYoke = Joint(bar, "Left ratchet wing", P(-YokeHinge, 0f, 0f));
                rightYoke = Joint(bar, "Right broken wing", P(YokeHinge, 0f, 0f));
                if (shell == null)
                {
                    SculptHips(hips);
                    SculptRibs(ribs, pennant, ratchet);
                    SculptSkull(skull, jaw, plate);
                    SculptBar(bar, leftYoke, rightYoke);
                }
                else
                {
                    shell.Mount("Belt", hips);
                    shell.Mount("Chest", ribs);
                    shell.Mount("Clock", ratchet);
                    shell.Mount("Rosette", pennant);
                    shell.Mount("Mask", skull);
                    shell.Mount("Jaw", jaw);
                    shell.Mount("Cheek", plate);
                    shell.Mount("Yoke", bar);
                    shell.Mount("WingL", leftYoke);
                    shell.Mount("WingR", rightYoke);
                }
                for (int i = 0; i < 2; i++)
                {
                    float sign = i == 0 ? -1f : 1f;
                    arms[i] = MakeArm(ribs, sign, shell);
                    legs[i] = MakeLeg(hips, sign, shell);
                }

                Transform pin = Joint(skull, "Crown pull ring", P(-.052f, .455f, -.046f));
                Transform back = Joint(ribs, "Back pull ring", P(.08f, .43f, -.26f));
                MakeLine(0, pin, P(0, -.014f, .22f));
                MakeLine(1, arms[0].Tip, P(-1.088f, -.13f, 0f));
                MakeLine(2, arms[1].Tip, P(1.088f, -.13f, 0f));
                MakeLine(3, arms[0].Elbow, P(-.655f, -.13f, 0f));
                MakeLine(4, arms[1].Elbow, P(.655f, -.13f, 0f));
                MakeLine(5, legs[0].Shin, P(-.488f, -.13f, -.04f));
                MakeLine(6, legs[1].Shin, P(.488f, -.13f, -.04f));
                MakeLine(7, back, P(0f, -.04f, -.38f));
                motion = new FoeRig(carriage, includeNamedHinges: true);
                cords = new BossCueMesh(carriage, "Waxed flax / eight suspension cords", true);
                Pose(0f, 0, -1, 0f, 0f, 0f, 0f);
            }

            private void MakeLine(int index, Transform tie, Vector3 hook)
            {
                float wing = Mathf.Abs(hook.x) > YokeHinge ? Mathf.Sign(hook.x) : 0f;
                lines[index] = new CordLine { Tie = tie,
                    Peg = wing < 0f ? leftYoke : wing > 0f ? rightYoke : bar,
                    Hook = hook - Vector3.right * (wing * YokeHinge) };
            }

            internal override void Pose(float time, int phase, int attack, float action, float stride, float hurt, float death)
            {
                action = Mathf.Clamp01(action);
                float deathTime = Mathf.Clamp01(death);
                float barDrop = Smooth(Mathf.InverseLerp(.35f, .99f, deathTime));
                death = Smooth(Mathf.InverseLerp(.12f, .99f, deathTime));
                float load = Smooth(Mathf.InverseLerp(.06f, .63f, action));
                float letGo = 1f - Smooth(Mathf.InverseLerp(.65f, .99f, action));
                float anticipation = action < .65f ? load : load * letGo;
                float lash = action < .59f ? 0f : Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.59f, 1f, action));
                float fractured = phase >= 2 ? 1f : 0f;
                float shake = fractured * (.23f * Mathf.Sin(time * 10f) + .13f * Mathf.Sin(time * 17f));
                if (phase >= 2 && fraysAt < 0f)
                    fraysAt = time;
                else if (phase < 2)
                    fraysAt = -1f;
                float sinceSnap = fraysAt < 0f ? 0f : Mathf.Max(0f, time - fraysAt);
                float loose = fraysAt < 0f ? 0f : Smooth(sinceSnap / .49f);
                float springBack = Mathf.Sin(35f * sinceSnap) * loose * Mathf.Exp(-4.2f * sinceSnap);
                float panic = Mathf.Lerp(.25f, 1f, fractured);
                float breath = Mathf.Sin(time * 2.8f);
                float gait = Mathf.Clamp01(stride);
                // A suspended rush travels several metres in a single stride.
                if (attack == 4 || attack == 6)
                    gait *= 1f - Smooth(Mathf.InverseLerp(0f, .14f, action));
                float cadence = FootPhase(time * 8.3f);
                float alive = 1f - death;
                float dropped = attack == -2 ? 1f - Smooth(Mathf.InverseLerp(.06f, .81f, action)) : 0f;
                float riseSnap = attack == -2 ? Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.37f, .91f, action)) : 0f;
                float recoil = Mathf.Clamp01(hurt) * alive;

                carriage.localPosition = P(0f, (.021f * breath + gait * .029f * Mathf.Abs(Mathf.Sin(cadence))) * alive,
                    0f);
                carriage.localRotation = Quaternion.identity;
                hips.localPosition = P((.031f * Mathf.Sin(time * 2.7f) - .084f * loose) * alive,
                    1.24f - .53f * death - .31f * dropped - .098f * loose * alive, -.06f);
                hips.localRotation = Quaternion.Euler((4f * breath + 5f * loose) * alive, 5f * shake,
                    (.2f * breath + 9f * shake - 10f * loose) * alive - 17f * death);
                float turn = 6f * breath + 13f * shake, lean = 6f * recoil + 10f * loose, cant = 4f * breath + 7f * shake;
                float left = 0f, right = 0f, billow = 0f, steer = 0f;
                float brace = action <= .65f ? 0f : Smooth(Mathf.InverseLerp(.65f, .74f, action)) *
                    (1f - Smooth(Mathf.InverseLerp(.78f, .99f, action)));
                float contact = Contact(action, .54f, .65f, .69f, .86f);
                float stroke = .72f * contact + .28f * Contact(action, .54f, .74f, .79f, 1f);
                float secondBeat = Contact(action, .80f, .89f, .92f, 1f);
                float grip = 0f, flutter = 0f;
                float tuck = 0f, kneeBend = 0f, split = 0f, lunge = 0f;
                switch (attack)
                {
                    case -2:
                        // Control bar takes the weight first; the limbs are pulled out of a loose pile.
                        lean = 34f * dropped - 12f * riseSnap;
                        turn = -26f * dropped + 9f * riseSnap;
                        cant = 13f * dropped + 6f * riseSnap;
                        left = 37f * dropped + 16f * riseSnap;
                        right = -12f * dropped + 21f * riseSnap;
                        billow = riseSnap;
                        break;
                    case 0:
                        // The broad left hand braces; the unequal claw stays readable on the outside
                        // of the wind-up, then leads the whole shoulder across the three hooks.
                        turn -= 37f * anticipation - 76f * stroke;
                        lean += 8f * anticipation + 14f * stroke;
                        right = -35f * anticipation + 118f * stroke;
                        left = 30f * anticipation + 17f * lash;
                        if (phase>0)
                        {
                            left += 78f*secondBeat;
                            turn -= 38f*secondBeat;
                            lean += 14f*secondBeat;
                        }
                        steer = 43f * stroke;
                        billow = .65f * anticipation * (1f - .55f * brace);
                        grip = contact;
                        flutter = .88f * anticipation * (1f - contact);
                        break;
                    case 1:
                        // Hands move apart as the cables tighten, then both elbow joints buckle
                        // inward on release. The yoke, not the claw, leads this attack.
                        lean -= 28f * anticipation - 21f * brace;
                        right = 72f * anticipation - 32f * brace + 18f * secondBeat;
                        left = 63f * anticipation - 26f * brace + 56f * secondBeat;
                        cant += 11f * brace - 18f * secondBeat;
                        steer = -17f * anticipation + 29f * brace - 16f * secondBeat;
                        billow = Mathf.Clamp01(anticipation * .94f + lash * .13f + secondBeat * .41f);
                        grip = Mathf.Clamp01(contact * .67f + secondBeat);
                        flutter = billow * (1f - grip);
                        break;
                    case 2:
                        float open = Contact(action,.025f,.4f,.42f,.71f);
                        float snap = Contact(action,.44f,.701f,.76f,.99f);
                        lean += 26f*snap-16f*open;
                        left = right = 62f*open+89f*snap;
                        steer = -42f*open+51f*snap;
                        billow = flutter = open;
                        grip = snap;
                        break;
                    case 3:
                        float first = Contact(action,.03f,.3f,.34f,.59f);
                        float next = Contact(action,.24f,.5f,.53f,.78f);
                        float toss = Contact(action,.33f,.43f,.48f,.64f);
                        float retoss = Contact(action,.52f,.62f,.67f,.83f);
                        cant += 14f*(next-first);
                        turn += 31f*(toss-retoss);
                        left = 64f*first+42f*toss;
                        right = 64f*next+42f*retoss;
                        steer = 23f*(toss-retoss);
                        billow = Mathf.Max(first,next);
                        grip = Mathf.Max(toss,retoss);
                        break;
                    case 4:
                        float wind = Contact(action,0f,.26f,.31f,.52f);
                        float dash = Contact(action,.24f,.39f,.55f,.71f);
                        float cut = Contact(action,.5f,.74f,.79f,1f);
                        lean += 38f*dash-19f*wind+14f*cut;
                        turn += 29f*wind-54f*cut;
                        cant += 16f*dash-12f*cut;
                        left = 55f*wind-22f*dash+27f*cut;
                        right = 38f*wind+87f*dash+79f*cut;
                        steer = -41f*dash+49f*cut;
                        billow = wind;
                        grip = cut;
                        flutter = dash;
                        lunge = Contact(action, .18f, .36f, .58f, .86f);
                        split = 34f*lunge - 13f*cut;
                        kneeBend = 24f*lunge + 13f*cut;
                        break;
                    case 5:
                        float swing = Mathf.Cos(Mathf.PI * Smooth(Mathf.InverseLerp(.38f, .84f, action)));
                        float weight = Contact(action, 0f, .35f, .84f, 1f);
                        turn += 46f * swing * weight;
                        cant -= 22f * swing * weight;
                        lean -= 17f * weight;
                        left = (75f + swing * 36f) * weight;
                        right = (75f - swing * 36f) * weight;
                        steer = -23f * swing * weight;
                        billow = grip = weight;
                        break;
                    case 6:
                        float airborne = Contact(action,.045f,.265f,.325f,.49f);
                        float slam = Contact(action,.34f,.49f,.56f,.76f);
                        float pulled = Contact(action,.76f,.88f,.91f,1f);
                        // The wires first yank the body up. The yoke hangs behind
                        // for the drop, then hauls the puppet back out of the dust.
                        carriage.localPosition += Up*(1.55f*airborne+.49f*pulled);
                        hips.localPosition += Up*(.12f*airborne-.31f*slam);
                        lean += 48f*slam-22f*airborne-19f*pulled;
                        cant += 13f*airborne-11f*slam;
                        left = 79f*airborne+53f*slam+32f*pulled;
                        right = 96f*airborne+67f*slam+41f*pulled;
                        steer = -24f*airborne+21f*slam;
                        billow = Mathf.Max(airborne,pulled);
                        flutter = airborne;
                        grip = slam;
                        tuck = 35f*airborne + 59f*slam + 17f*pulled;
                        kneeBend = 71f*airborne + 87f*slam + 46f*pulled;
                        split = 18f*airborne - 7f*slam - 12f*pulled;
                        break;
                }

                ribs.localRotation = Quaternion.Euler((lean + .85f * breath) * alive + 47f * death,
                    turn * alive + 12f * death, cant * alive - 28f * death);
                skull.localRotation = Quaternion.Euler((-.38f * lean + 5.2f * breath - 8f * recoil) * alive + 28f * death,
                    (-.46f * turn + 10f * shake) * alive, (9f * breath + 21f * shake) * alive - 35f * death + 17f * dropped - 8f * riseSnap);
                jaw.localRotation = Quaternion.Euler(39f * death + (2f + 3f * breath + 8f * panic + 19f * lash +
                    10f * anticipation + 13f * grip + 10f * recoil) * alive, 0f, 4f * fractured * alive);
                pennant.localRotation = Quaternion.Euler((6f * breath + 17f * lash) * alive, 8f * shake, -13f * death);
                float barAlive = 1f - barDrop;
                float tumble = Mathf.Sin(Mathf.PI * barDrop);
                ratchet.localRotation = Quaternion.Euler(0f, 0f, (8f * breath + 71f * anticipation +
                    83f * contact + 152f * secondBeat) * alive - 72f * barDrop);
                bar.localPosition = P(.057f * breath * barAlive + .26f * barDrop,
                    3.14f + .12f * billow * barAlive + .41f * Mathf.Sin(deathTime * Mathf.PI) - .87f * barDrop - .92f * dropped, -.095f - .38f * barDrop);
                bar.localRotation = Quaternion.Euler((-9f * billow + 3f * breath) * barAlive + 11f * barDrop + 16f * tumble,
                    (8f * shake - .29f * turn) * barAlive + 41f * barDrop,
                    (12f * shake + 4f * breath) * barAlive - 13f * barDrop - 42f * tumble + 36f * dropped - 9f * riseSnap);
                bar.localPosition -= Up * (.18f * loose * alive);
                leftYoke.localRotation = Quaternion.Euler(-14f * loose - 10f * springBack, 12f * loose,
                    18f * loose + 9f * billow + 31f * springBack);
                rightYoke.localRotation = Quaternion.Euler(23f * loose + 20f * springBack, -20f * loose,
                    -41f * loose - 8f * billow - 48f * springBack);
                plate.localPosition = plateRest + P(.24f * loose + .17f * death, -.16f * loose - .11f * death,
                    -.012f * loose + .13f * death);
                plate.localRotation = Quaternion.Euler((25f * loose + 3.2f * shake) * alive + 41f * death,
                    -23f * loose + 21f * springBack, -64f * loose + 27f * death);

                for (int i = 0; i < arms.Length; i++)
                {
                    float sign = i == 0 ? -1f : 1f;
                    float release = Smooth(Mathf.InverseLerp(i == 0 ? .31f : .07f, i == 0 ? .98f : .72f, deathTime));
                    float lift = i == 0 ? left + 10f * loose : right - 12f * loose + 18f * springBack;
                    float lagged = Mathf.Sin(cadence + i * 2.1f) * gait;
                    if (deathTime <= 0f) lift = Mathf.Min(lift,93f);
                    arms[i].Shoulder.localRotation = Quaternion.Euler(
                        (-lift + lagged * 13f + recoil * 8f) * (1f - release) - (i == 0 ? 71f : 39f) * release,
                        sign * (-9f - steer + shake * 11f) * alive,
                        sign * ((12f + lift * .31f + 5f * shake + (i == 0 ? 9f : 20f) * loose) * alive - 13f * death));
                    arms[i].Elbow.localRotation = Quaternion.Euler(
                        (-28f + lift * .32f - lash * 17f - 11f * lagged) * alive + (i == 0 ? 25f : 12f) * death,
                        sign * (17f * shake + lift * .16f) * alive, sign * (7f + 9f * anticipation) * alive);
                    if (deathTime > 0f)
                    {
                        // On release the broken arms tumble with their parent joints.
                        arms[i].Claw.localRotation = Quaternion.Euler(
                            (9f + 19f * anticipation + 21f * lash + 11f * shake + (i == 0 ? -15f : 17f) * grip) *
                            (1f - release) + (i == 0 ? 47f : 28f) * release,
                            sign * (8f + 17f * load) * (1f - release), 15f * shake * (1f - release));
                    }
                    else
                    {
                        // A suspended wrist follows gravity. Do not accumulate the
                        // shoulder, elbow and finger curl into an upside-down hand.
                        float reach = Smooth(Mathf.InverseLerp(12f,93f,lift));
                        float pitch = i == 1 ? 17f-24f*reach : 6f-23f*reach;
                        float wristRoll = sign*(6f+7f*gait)+3f*breath;
                        float yaw = sign*(11f-13f*reach)+.27f*turn;
                        arms[i].Claw.rotation = carriage.rotation *
                            Quaternion.Euler(pitch+2.5f*lagged,yaw,wristRoll);
                    }

                    if (i == 1)
                    {
                        ClawArm claw = arms[i];
                        for (int digit = 0; digit < claw.Hooks.Length; digit++)
                        {
                            float side = digit - 1f;
                            float lag = Mathf.Sin(time * (7.4f + digit * 1.53f)) * loose * (1f - grip);
                            if (deathTime <= 0f) lag *= .48f;
                            claw.Hooks[digit].localRotation = Quaternion.Euler(
                                (-11f * grip + 7f * flutter - 11f * lag) * (1f - release) - 16f * release,
                                -side * (19f * flutter - 13f * grip) * (1f - release),
                                side * (-18f * flutter + 9f * grip) * (1f - release) + side * 4f * release);
                            claw.HookJoints[digit].localRotation = Quaternion.Euler(
                                (-13f * grip + 8f * flutter + 12f * lag) * (1f - release) - (22f + 8f * digit) * release,
                                0f, 0f);
                        }
                    }

                    float foot = Mathf.Sin(cadence + i * Mathf.PI) * gait;
                    float thigh = foot * 29f + 7f * anticipation - tuck + sign * split;
                    legs[i].Thigh.localRotation = Quaternion.Euler(thigh * alive - 33f * death,
                        sign * (4f + 6f * shake), sign * (11f * alive + 29f * death));
                    legs[i].Shin.localRotation = Quaternion.Euler((Mathf.Max(0f, foot) * 29f + 8f * panic + kneeBend) * alive + 55f * death,
                        sign * 2f, sign * 4f * alive);
                    legs[i].Shoe.localRotation = Quaternion.Euler((-foot * 21f - .43f*kneeBend - sign*9f*lunge) * alive - 23f * death,
                        sign * 4f, 0f);
                }

                motion.Settle(Time.deltaTime, Mathf.Max(Mathf.Max(contact, secondBeat), grip));
                DrawThreads(time, billow, loose, deathTime, dropped);
            }

            private void DrawThreads(float time, float taut, float loose, float death, float dropped)
            {
                var form = cords.Begin();
                float glow = CombatVisuals.Flash(.19f);
                float dim = Mathf.Lerp(.66f, 1f, CombatVisuals.Density);
                for (int i = 0; i < lines.Length; i++)
                {
                    var item = lines[i];
                    float snap = Smooth((death - .14f - ((i * 3 + 7) % 8) * .082f) / .16f);
                    bool cut = i == 2 || i == 5 || i == 7;
                    Vector3 a = carriage.InverseTransformPoint(item.Peg.TransformPoint(item.Hook));
                    Vector3 far = carriage.InverseTransformPoint(item.Tie.position);
                    float broken = cut ? Mathf.Max(loose, snap) : snap;
                    float slack = Mathf.Lerp(.111f, .021f, taut) + .23f * dropped;
                    Vector3 droop = P(Mathf.Sin(time * (5f + i * .45f) + i) * (.04f + .22f * broken),
                        -.036f - slack * (1f + broken * 2f), -.4f * slack);
                    float remainder = i switch { 2 => .69f, 5 => .78f, 7 => .40f, _ => .39f + .045f * i };
                    Vector3 near = P(a.x + droop.x * 1.44f, a.y - remainder, a.z + .14f * Mathf.Sin(time * 4.7f + i));
                    Vector3 b = Vector3.Lerp(far, near, broken);
                    Color hue = Color.Lerp(Cord, HotCord, Mathf.Clamp01(taut * glow * .79f));
                    float radius = (i == 1 || i == 2 ? .011f : .0075f) * (1f + .38f * taut * (1f - broken));
                    for (int j = 0; j <= 10; j++)
                    {
                        float t = j / 10f;
                        Vector3 point = Vector3.Lerp(a, b, t) + 4f * t * (1f - t) * droop;
                        Vector3 tangent = b - a + 4f * (1f - 2f*t) * droop;
                        form.Ring(carriage.TransformPoint(point), carriage.TransformVector(tangent), radius,
                            Tone(hue, dim * (1f - .29f*t)), j == 0, j == 10);
                    }
                }
                if (loose > .001f || death > .001f)
                {
                    Vector3 pin = skull.TransformPoint(plateRest);
                    Vector3 flake = plate.position;
                    form.Arc(pin, (pin+flake)*.5f - Up*.085f, flake, .012f, Bronze, Cord);
                }
                cords.Upload();
            }

            private static float Contact(float at, float load, float hit, float hold, float settle) =>
                Smooth(Mathf.InverseLerp(load, hit, at)) * (1f - Smooth(Mathf.InverseLerp(hold, settle, at)));

            private static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        }

        private static void SculptHips(Transform hips)
        {
            var mesh = new Stage04BossSculpt();
            mesh.Orb(P(0,.034f,-.015f),P(.429f,.22f,.254f),Bridle,11,5,.36f);
            mesh.Plate(new[] { V(-.393f,.10f), V(.32f,.11f), V(.414f,-.042f), V(.25f,-.135f),
                V(-.12f,-.17f), V(-.423f,-.078f) },.238f,.083f,Walnut);
            for (int i = 0; i < 7; i++)
            {
                float x = -.312f + i*.098f, y = -.038f - (i%2)*.046f;
                mesh.Rod(P(x,y,.247f),P(x,y,.283f),.022f,.015f,Bronze,6);
                if (i%2 == 0)
                    mesh.Rod(P(x,.085f,.269f),P(x+.022f,-.11f,.28f),.013f,.009f,StaleGold,5);
            }
            mesh.Torus(P(.072f,.025f,.281f),Front,.088f,.024f,Tin,10,5);
            mesh.Rod(P(.018f,.024f,.282f),P(.132f,.041f,.292f),.010f,.014f,EdgeWood,5);
            mesh.Attach(hips,"Belt, holes and binding ring");
        }

        private static void SculptRibs(Transform ribs, Transform pennant, Transform ratchet)
        {
            var f = new Stage04BossSculpt();
            f.Orb(P(.032f,-.15f,-.143f),P(.26f,.50f,.236f),Soot,10,5,.47f);
            f.Orb(P(.012f,.28f,-.08f),P(.554f,.22f,.35f),Green,12,5,.31f);
            f.Rod(P(-.018f,-.39f,-.154f),P(-.025f,.49f,-.143f),.086f,.056f,Bridle,8);
            for (int i = 0; i < 6; i++)
            {
                float y = -.36f + i * .145f;
                f.Orb(P(-.007f,y,-.211f),P(.131f,.081f,.08f),i % 2 == 0 ? Tin : Walnut,9,4,.34f);
                f.Rod(P(-.087f,y,-.217f),P(-.093f,y,-.321f),.022f,.011f,Bronze,6);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float spill = side < 0 ? 1f : .91f;
                f.Plate(new[] { V(side*.55f,.362f),V(side*.30f,.537f),V(side*.178f,.43f),
                    V(side*.281f,.20f),V(side*.545f,.12f),V(side*.65f,.236f) },
                    .259f,.159f,side < 0 ? Tone(Green, 1.21f) : Red);
                f.Orb(P(side*.537f,.249f,.106f),P(.157f,.157f,.164f),Bridle,9,5,.21f);
                for (int rib = 0; rib < 4; rib++)
                {
                    float y = -.353f + rib*.156f, w = (.22f + rib*.078f) * spill;
                    Vector3 pin = P(side*.094f,y,-.139f), elbow = P(side*w,y+.128f,.042f);
                    Vector3 crotch = P(side*(w*.88f+.05f),y+.061f,.247f);
                    Vector3 broken = P(side*((rib%2 == 0?.188f:.138f)+rib*.011f),y-.003f,.293f);
                    f.Rod(pin,elbow,.048f,.047f,Tone(Walnut,1f + rib*.09f),7);
                    f.Rod(elbow,crotch,.048f,.039f,EdgeWood,6);
                    f.Rod(crotch,broken,.039f,.014f,side<0 ? Bone : StaleGold,6);
                    f.Rod(crotch + Front*.025f,crotch - Up*.024f + Front*.085f,.019f,.025f,Tin,5);
                    float r = .024f - rib*.002f;
                    f.Rod(broken,broken + P(-side*.087f,.028f,.025f),r,.001f,Walnut,5);
                }
                f.Rod(P(side*.166f,.515f,.119f),P(side*.113f,.562f,.160f),.022f,.029f,Bronze,7);
            }
            // Small copper cam visible between open ribs, silhouetted by dark felt.
            f.Orb(P(-.014f,-.038f,.064f),P(.131f,.158f,.085f),DullRed,9,5,.21f);
            f.Torus(P(-.014f,-.019f,.153f),Front,.085f,.017f,Bronze,11,4);
            f.Box(P(.035f,-.057f,.163f),P(.037f,.166f,.035f),Tin);
            f.Rod(P(-.096f,-.058f,.180f),P(.078f,.025f,.184f),.013f,.013f,BrassCord(),6);
            f.Rod(P(.000f,.366f,.014f),P(-.020f,.71f,.03f),.113f,.072f,Bridle,9);
            f.Torus(P(-.016f,.523f,.043f),Up,.106f,.021f,Tin,10,5);
            f.Rod(P(-.029f,.409f,-.284f),P(.105f,.471f,-.299f),.033f,.027f,Bronze,7);
            f.Attach(ribs,"Openwork ribs, patched collar and ratchet cradle");

            var wheel = new Stage04BossSculpt();
            wheel.Torus(Vector3.zero,Front,.112f,.013f,Bronze,12,4);
            wheel.Rod(P(0,0,-.045f),P(0,0,.033f),.032f,.037f,Tin,8);
            for (int i = 0; i < 7; i++)
            {
                float angle = i * (2f * Mathf.PI / 7f);
                Vector3 ray = P(Mathf.Cos(angle),Mathf.Sin(angle),0f);
                Vector3 side = Vector3.Cross(Front,ray);
                wheel.Rod(ray*.036f,ray*.114f,.016f,.019f,i%2==0?StaleGold:Walnut,5);
                wheel.Triangle(ray*.079f-side*.028f+Front*.014f,ray*.127f+Front*.011f,
                    ray*.107f+side*.031f+Front*.019f,Front,i%3==0?Bone:EdgeWood);
            }
            wheel.Attach(ratchet,"Toothed copper drive wheel");

            var scraps = new Stage04BossSculpt();
            scraps.Plate(new[] { V(-.139f,.077f),V(.204f,.063f),V(.112f,-.282f),
                V(.029f,-.236f),V(-.023f,-.346f),V(-.114f,-.217f) },.129f,.06f,DullRed);
            scraps.Rod(P(-.109f,.032f,.148f),P(.16f,.028f,.152f),.015f,.014f,Bronze,6);
            scraps.Rod(P(.113f,.013f,.147f),P(.076f,-.174f,.154f),.014f,.008f,Bone,5);
            scraps.Rod(P(-.013f,-.098f,.152f),P(-.051f,-.268f,.156f),.009f,.003f,Tin,5);
            scraps.Attach(pennant,"Shredded pinstripe");
        }

        private static Color BrassCord() => Color.Lerp(Bronze, StaleGold, .43f);

        private static void SculptSkull(Transform skull, Transform jaw, Transform plate)
        {
            var f = new Stage04BossSculpt();
            f.Orb(P(0,.047f,-.045f),P(.39f,.39f,.333f),Bridle,11,6,.42f);
            f.Plate(new[] { V(-.325f,.213f),V(-.281f,.347f),V(-.121f,.393f),V(.038f,.316f),V(.073f,.134f),
                V(.045f,.017f),V(-.102f,-.173f),V(-.253f,-.134f),V(-.352f,.060f) },.275f,.115f,Bone);
            f.Plate(new[] { V(-.004f,.307f),V(.091f,.396f),V(.262f,.314f),V(.359f,.171f),V(.27f,.095f),
                V(.065f,.125f) },.272f,.151f,StaleGold);
            f.Plate(new[] { V(-.122f,.193f),V(-.235f,.209f),V(-.314f,.101f),V(-.231f,.012f),V(-.109f,.058f) },
                .299f,.043f,Soot);
            f.Plate(new[] { V(-.127f,.147f),V(-.215f,.164f),V(-.282f,.101f),V(-.229f,.043f),V(-.141f,.077f) },
                .308f,.017f,DullRed);
            f.Orb(P(-.191f,.105f,.322f),P(.032f,.038f,.022f),Ivory,8,4,.32f);
            f.Rod(P(-.191f,.092f,.345f),P(-.198f,.119f,.344f),.008f,.009f,Soot,5);
            f.Plate(new[] { V(.106f,.185f),V(.229f,.188f),V(.317f,.109f),V(.263f,.019f),V(.132f,.053f) },
                .296f,.042f,Soot);
            f.Torus(P(.218f,.101f,.305f),Front,.058f,.011f,Tin,9,4);
            f.Rod(P(.185f,.074f,.315f),P(.250f,.145f,.325f),.013f,.011f,Bronze,6);
            f.Triangle(P(-.041f,.162f,.294f),P(.066f,.068f,.352f),P(-.065f,-.076f,.364f),Front,Ivory);
            f.Triangle(P(-.041f,.162f,.294f),P(-.091f,.006f,.309f),P(-.065f,-.076f,.364f),Front,Walnut);
            f.Plate(new[] { V(-.081f,-.181f),V(.05f,-.162f),V(.17f,-.072f),V(.09f,-.041f),
                V(-.117f,-.073f),V(-.245f,-.107f) },.313f,.062f,Soot);
            for (int tooth = 0; tooth < 4; tooth++)
            {
                float x = -.159f + tooth*.057f;
                f.Triangle(P(x,-.088f,.328f),P(x+.035f,-.081f,.328f),P(x+.012f,-.131f-tooth*.005f,.341f),Front,
                    tooth % 2 == 0 ? Ivory : Bone);
            }
            Vector3 a = P(-.124f,.385f,.279f), b = P(-.107f,.292f,.282f), c = P(-.143f,.244f,.285f);
            f.Rod(a,b,.011f,.014f,Soot,5); f.Rod(b,c,.014f,.008f,Soot,5);
            f.Rod(P(.129f,.373f,.284f),P(.096f,.263f,.284f),.011f,.009f,Walnut,5);
            f.Rod(P(-.363f,.17f,.024f),P(-.389f,.268f,.073f),.030f,.021f,Tin,7);
            f.Plate(new[] { V(.096f,-.023f),V(.174f,-.002f),V(.247f,-.064f),V(.204f,-.162f),
                V(.118f,-.137f) },.273f,.046f,DullRed);
            for (int clamp = 0; clamp < 3; clamp++)
            {
                float x=.137f+clamp*.035f, y=-.043f-clamp*.013f;
                f.Rod(P(x,y,.294f),P(x+.054f,y-.037f,.298f),.012f,.016f,StaleGold,6);
                f.Rod(P(x+.054f,y-.037f,.298f),P(x+.058f,y-.069f,.289f),.014f,.011f,Tin,6);
            }
            f.Rod(P(-.291f,.217f,.289f),P(-.229f,.237f,.296f),.020f,.017f,Walnut,6);
            f.Rod(P(-.229f,.237f,.296f),P(-.126f,.214f,.305f),.017f,.012f,Bridle,6);
            f.Rod(P(-.224f,-.081f,.322f),P(-.287f,-.058f,.298f),.009f,.013f,Tin,5);
            for (int h = 0; h < 4; h++)
            {
                float x=-.296f+h*.036f,y=.244f+.023f*(h%2);
                f.Rod(P(x,y,.289f),P(x+.015f,y+.038f,.291f),.008f,.006f,Bridle,5);
            }
            f.Torus(P(-.052f,.392f,-.051f),Front,.071f,.017f,Tin,9,5);
            f.Rod(P(-.052f,.289f,-.051f),P(-.052f,.35f,-.051f),.029f,.028f,Bronze,7);
            f.Attach(skull,"Asymmetric lacquer mask and needle-eye");

            var jawMesh = new Stage04BossSculpt();
            jawMesh.Orb(P(-.005f,-.047f,-.023f),P(.203f,.11f,.119f),Walnut,9,5,.34f);
            jawMesh.Plate(new[] { V(-.178f,.033f),V(.18f,.035f),V(.143f,-.096f),V(.075f,-.134f),
                V(-.085f,-.135f),V(-.179f,-.079f) },.119f,.062f,Bone);
            for (int i = 0; i < 6; i++)
            {
                float x=-.136f+i*.049f;
                jawMesh.Rod(P(x,-.058f,.127f),P(x+.003f,.016f,.136f),.008f,.013f,Soot,5);
            }
            for (int i = -1; i <= 1; i += 2)
                jawMesh.Rod(P(i*.179f,-.037f,.097f),P(i*.192f,-.034f,.121f),.016f,.022f,Bronze,6);
            jawMesh.Attach(jaw,"Hinged wooden teeth");

            var cheek = new Stage04BossSculpt();
            cheek.Plate(new[] { V(-.022f,.037f),V(.141f,.024f),V(.16f,-.076f),V(.057f,-.201f),
                V(-.062f,-.129f),V(.009f,-.061f) },.044f,.058f,StaleGold);
            cheek.Plate(new[] { V(.043f,-.009f),V(.115f,.014f),V(.134f,-.078f),V(.065f,-.126f),V(.021f,-.062f) },
                .057f,.032f,Red);
            cheek.Rod(P(.081f,-.023f,.069f),P(.069f,-.122f,.065f),.009f,.005f,Walnut,5);
            cheek.Attach(plate,"Cracked stand-off cheekplate");
        }

        private static void SculptBar(Transform bar, Transform leftYoke, Transform rightYoke)
        {
            var f = new Stage04BossSculpt();
            f.Box(P(.029f,.002f,-.118f),P(.156f,.101f,.760f),Bridle);
            f.Box(P(.055f,.077f,-.092f),P(.242f,.08f,.353f),Soot);
            f.Box(P(.051f,.115f,-.095f),P(.172f,.048f,.228f),Bronze);
            f.Box(P(0,.001f,.014f),P(.391f,.122f,.218f),Walnut);
            f.Rod(P(.028f,.07f,.164f),P(.021f,.078f,.311f),.048f,.03f,StaleGold,7);
            f.Torus(P(.045f,.111f,-.310f),Front,.065f,.012f,Tin,10,4);
            f.Torus(P(0,.086f,.021f),Up,.113f,.018f,Tin,12,4);
            f.Attach(bar,"Yoke fulcrum and iron crank");

            for (int side = -1; side <= 1; side += 2)
            {
                float form = side;
                Vector3 At(float x, float y, float z) => P(form*(x-Body.YokeHinge), y, z);
                var wing = new Stage04BossSculpt();
                wing.Box(At(.67f,.001f,0f),P(.955f,.117f,.224f),side<0 ? Walnut : Bridle);
                wing.Rod(At(1.015f,.012f,-.057f),At(1.248f,.054f,-.13f),.079f,.007f,EdgeWood,6);
                wing.Rod(At(.998f,-.029f,.069f),At(side<0?1.286f:1.168f,-.002f,.053f),.064f,.004f,StaleGold,5);
                wing.Rod(At(.21f,.026f,.124f),At(.44f,.039f,.125f),.031f,.019f,Tin,6);
                for (int i=0;i<4;i++)
                {
                    float x=.25f+i*.259f, z=(i%2==0?.045f:-.066f);
                    wing.Rod(At(x,.069f,z),At(x,.128f+(i%2)*.038f,z),.022f,.016f,Bronze,6);
                    wing.Torus(At(x,-.045f,z),Front,.037f,.009f,Tin,8,4);
                }
                if (side < 0)
                {
                    wing.Rod(At(.45f,.073f,.091f),At(.94f,.071f,.086f),.016f,.007f,EdgeWood,6);
                    wing.Torus(At(.69f,.104f,.008f),Up,.082f,.011f,StaleGold,9,4);
                }
                else
                {
                    Vector3 a=At(.52f,.065f,.111f), b=At(.63f,.021f,.118f), c=At(.725f,-.054f,.111f);
                    wing.Rod(a,b,.015f,.012f,Tin,5); wing.Rod(b,c,.015f,.022f,Soot,5);
                    wing.Rod(At(.87f,.034f,-.07f),At(.964f,-.099f,-.095f),.044f,.017f,Walnut,6);
                }
                wing.Attach(side<0?leftYoke:rightYoke,side<0?"Brass winding wing":"Splintered thread wing");
            }
        }

        private static Body.ClawArm MakeArm(Transform ribs, float side, PuppetShell shell)
        {
            float s = side;
            var arm = new Body.ClawArm();
            arm.Shoulder = Joint(ribs,s<0?"Spindled left shoulder":"Spindled right shoulder",P(s*.579f,.263f,.002f));
            arm.Elbow = Joint(arm.Shoulder,"Loose elbow clevis",P(s*.094f,-.613f,-.037f));
            arm.Claw = Joint(arm.Elbow,"Tethered hand",P(s*.019f,-.656f,.094f));
            arm.Tip = Joint(arm.Claw,"Wrist knot",P(-s*.007f,-.019f,-.039f));

            if (shell != null)
            {
                string key = s < 0 ? "L" : "R";
                shell.Mount("Arm"+key, arm.Shoulder);
                shell.Mount("Elbow"+key, arm.Elbow);
                shell.Mount("Palm"+key, arm.Claw);
                if (s > 0)
                    for (int i = 0; i < 3; i++)
                    {
                        float x = -.139f + i*.119f;
                        float reach = .47f + (i == 1 ? .091f : .041f);
                        Vector3 a = P(x, -.166f, .047f);
                        Vector3 b = P(x + (i-1)*.053f, -reach + .13f, .069f + (i%2)*.041f);
                        arm.Hooks[i] = Joint(arm.Claw, $"Hook {i + 1} · first hinge", a);
                        arm.HookJoints[i] = Joint(arm.Hooks[i], $"Hook {i + 1} · folding hinge", b-a);
                        shell.Mount("Knuckle"+i, arm.Hooks[i]);
                        shell.Mount("Hook"+i, arm.HookJoints[i]);
                    }
                return arm;
            }

            var upper = new Stage04BossSculpt();
            upper.Orb(P(-s*.014f,-.037f,0),P(.168f,.177f,.181f),s<0?Walnut:Green,10,5,.35f);
            upper.Rod(P(0,-.091f,-.017f),P(s*.089f,-.548f,-.031f),.111f,.047f,Walnut,8);
            upper.Rod(P(s*.045f,-.114f,.02f),P(s*.099f,-.508f,.027f),.071f,.033f,EdgeWood,7);
            upper.Rod(P(-s*.056f,-.122f,-.017f),P(s*.021f,-.579f,-.074f),.031f,.033f,Bridle,7);
            for(int i=0;i<3;i++)
            {
                float y=-.188f-i*.099f,x=s*(.023f+i*.031f);
                upper.Rod(P(x,y,.082f),P(x,y,-.099f),.019f,.014f,Bronze,6);
            }
            upper.Torus(P(s*.071f,-.518f,-.029f),Up,.067f,.018f,Tin,10,4);
            upper.Attach(arm.Shoulder,"Doubled lacquered arm spars");

            var fore = new Stage04BossSculpt();
            fore.Orb(P(0,-.027f,.01f),P(.124f,.106f,.116f),Bridle,9,5,.34f);
            fore.Rod(P(-.115f,-.015f,.005f),P(.112f,-.025f,.005f),.049f,.044f,Tin,7);
            fore.Rod(P(-s*.057f,-.074f,.087f),P(s*.016f,-.605f,.114f),.057f,.035f,s<0?Bone:EdgeWood,7);
            fore.Rod(P(s*.067f,-.073f,-.059f),P(s*.007f,-.579f,.032f),.067f,.036f,Walnut,7);
            fore.Rod(P(-s*.028f,-.183f,.126f),P(s*.023f,-.510f,.148f),.016f,.013f,Bronze,6);
            fore.Rod(P(s*.064f,-.227f,-.073f),P(-s*.025f,-.531f,.046f),.011f,.019f,Tin,6);
            fore.Torus(P(s*.011f,-.559f,.087f),Up,.076f,.020f,Tin,10,4);
            fore.Torus(P(s*.011f,-.608f,.092f),Up,.068f,.017f,Bronze,9,4);
            fore.Attach(arm.Elbow,"Hinged forearm, stays and wrist cuffs");

            var hand = new Stage04BossSculpt();
            hand.Orb(P(0,-.107f,.016f),P(s<0?.125f:.183f,.145f,.105f),s<0?Walnut:StaleGold,9,5,.41f);
            hand.Rod(P(-s*.019f,-.06f,-.055f),P(-s*.017f,-.08f,.114f),.031f,.043f,Tin,7);
            for (int i = 0; i < (s < 0f ? 4 : 3); i++)
            {
                float x = s < 0f ? -.097f + i*.062f : -.139f + i*.119f;
                float reach = s < 0f ? .31f + i*.019f : .47f + (i == 1 ? .091f : .041f);
                float spread = (i-1f) * (s < 0f ? .018f : .053f);
                Vector3 a = P(x,-.166f,.047f), b = P(x+spread,-reach+.13f,.069f+(i%2)*.041f);
                Vector3 c = P(x+spread+s*.018f,-reach,.150f+(i%2)*.034f);
                Vector3 tip = P(x+spread-s*.025f,-reach+.05f,s < 0f ? .212f : .340f);
                hand.Rod(P(x,-.18f,.08f),P(x,-.208f,.10f),.012f,.012f,Bronze,5);
                if (s < 0f)
                {
                    hand.Rod(a,b,.030f,.029f,i%2==0?Bone:EdgeWood,6);
                    hand.Rod(b,c,.032f,.018f,Tin,6);
                    hand.Rod(c,tip,.020f,.003f,Ivory,6);
                }
                else
                {
                    arm.Hooks[i] = Joint(arm.Claw,$"Hook {i + 1} · first hinge",a);
                    arm.HookJoints[i] = Joint(arm.Hooks[i],$"Hook {i + 1} · folding hinge",b-a);
                    var spar = new Stage04BossSculpt();
                    spar.Rod(Vector3.zero,b-a,.051f,.029f,i%2==0?Bone:EdgeWood,6);
                    spar.Rod(P(-.039f,-.020f,0f),P(.044f,-.020f,0f),.023f,.019f,Tin,6);
                    spar.Attach(arm.Hooks[i],"Spindle and exposed pin");
                    var hook = new Stage04BossSculpt();
                    hook.Rod(Vector3.zero,c-b,.032f,.018f,Tin,6);
                    hook.Rod(c-b,tip-b,.033f,.003f,Ivory,6);
                    hook.Rod(P(-.035f,.002f,.003f),P(.037f,.002f,.003f),.017f,.019f,Bronze,6);
                    hook.Face(Vector3.zero,Front*.053f,c-b+Front*.042f,c-b,Vector3.right,StaleGold);
                    hook.Attach(arm.HookJoints[i],"Jointed plate and pale claw");
                }
            }
            if (s < 0f)
            {
                // Dark cloth wraps the thinner hand twice, leaving the hooked claw as the
                // only bright metal silhouette across the sweeping attack.
                hand.Rod(P(-.136f,-.11f,.098f),P(.096f,-.156f,.119f),.026f,.021f,DullRed,7);
                hand.Rod(P(-.074f,-.052f,.092f),P(.105f,-.100f,.119f),.025f,.019f,Red,7);
            }
            else
                hand.Torus(P(.005f,-.119f,.116f),Front,.116f,.016f,EdgeWood,10,4);
            hand.Rod(P(-s*.085f,-.159f,.072f),P(-s*.231f,-.265f,.126f),.049f,.029f,Walnut,7);
            hand.Rod(P(-s*.231f,-.265f,.126f),P(-s*.202f,-.327f,.211f),.031f,.002f,Tin,6);
            hand.Torus(P(-s*.007f,.004f,-.039f),Front,.048f,.011f,StaleGold,8,4);
            hand.Attach(arm.Claw,"Hooked fingers and wrist knot");
            return arm;
        }

        private static Body.Stilt MakeLeg(Transform hips, float side, PuppetShell shell)
        {
            float s=side;
            var leg=new Body.Stilt();
            leg.Thigh=Joint(hips,s<0?"Left uneven stilt":"Right uneven stilt",P(s*.269f,-.037f,-.002f));
            leg.Shin=Joint(leg.Thigh,"Leg socket",P(s*.084f,-.535f,.031f));
            leg.Shoe=Joint(leg.Shin,"Split wooden heel",P(s*.022f,-.554f,.011f));
            if (shell != null)
            {
                string key = s < 0 ? "L" : "R";
                shell.Mount("Hip"+key, leg.Thigh);
                shell.Mount("Knee"+key, leg.Shin);
                shell.Mount("Boot"+key, leg.Shoe);
                return leg;
            }
            var mesh=new Stage04BossSculpt();
            mesh.Orb(P(0,-.088f,.004f),P(.134f,.192f,.136f),s<0?DullRed:Green,9,5,.37f);
            mesh.Rod(P(.018f,-.102f,.011f),P(s*.084f,-.492f,.032f),.111f,.065f,Walnut,7);
            mesh.Rod(P(s*.062f,-.118f,.081f),P(s*.117f,-.395f,.071f),.053f,.031f,EdgeWood,6);
            mesh.Rod(P(-s*.088f,-.142f,.072f),P(s*.015f,-.485f,.072f),.029f,.013f,Green,6);
            mesh.Torus(P(s*.07f,-.387f,.038f),Up,.095f,.020f,Bronze,9,4);
            mesh.Attach(leg.Thigh,"Scarred supporting knee spar");

            var shin=new Stage04BossSculpt();
            shin.Orb(P(0,-.048f,.013f),P(.103f,.123f,.113f),Bridle,9,5,.39f);
            shin.Rod(P(-.099f,-.029f,.028f),P(.104f,-.035f,.023f),.035f,.035f,Tin,7);
            shin.Rod(P(-s*.040f,-.102f,-.039f),P(s*.024f,-.51f,.012f),.064f,.037f,Walnut,7);
            shin.Rod(P(s*.053f,-.126f,.077f),P(s*.032f,-.527f,.062f),.069f,.033f,s<0?Bone:StaleGold,6);
            shin.Torus(P(s*.024f,-.470f,.027f),Up,.061f,.014f,Bronze,9,4);
            shin.Attach(leg.Shin,"Exposed lower stilt fasteners");

            var foot=new Stage04BossSculpt();
            foot.Orb(P(s*.016f,-.051f,.085f),P(.128f,.060f,.196f),Bridle,10,5,.49f);
            foot.Rod(P(-s*.046f,-.044f,-.052f),P(-s*.055f,-.062f,.259f),.046f,.024f,EdgeWood,7);
            foot.Rod(P(s*.067f,-.043f,-.052f),P(s*.078f,-.062f,.298f),.051f,.027f,Walnut,7);
            foot.Rod(P(-s*.106f,-.052f,.146f),P(s*.104f,-.062f,.154f),.017f,.016f,Tin,6);
            foot.Attach(leg.Shoe,"Cloven heel with toe patches");
            return leg;
        }
    }
}
