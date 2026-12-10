using System;
using System.Collections.Generic;
using FamilyPortrait.Childhood;
using FamilyPortrait.Environment;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private void DressChildhoodIISpecial(FloorRoom room, RoomInstance result, Transform environment,
            ChildhoodIISpecialRoomKind kind, Vector3? localInteraction = null)
        {
            if (!IsSecondFloor || kind == ChildhoodIISpecialRoomKind.None || result.Root == null ||
                environment == null || result.Root.transform.Find("Childhood II · special interiors") != null)
                return;
            Vector2 size = RoomDimensions(room);
            if (size.x < 6f || size.y < 5f)
                return;
            var host = Stage04BossSculpt.Joint(result.Root.transform, "Childhood II · special interiors", Vector3.zero);
            host.gameObject.AddComponent<Stage04BossMeshLease>();
            var reward = result.SpecialOfferPoint;
            var art = new SpecialInterior(host, environment, size * .5f, room.ContentSeed, EntryPointsFor(room),
                reward, localInteraction, kind);
            art.Build(kind);
        }

        // Hand-authored scenic motifs against existing room models. No colliders, triggers,
        // lights, receptacles, audio, reward emitters, or changes to shared materials/prefabs.
        private sealed class SpecialInterior
        {
            private static readonly Color Ink = new(.16f, .13f, .146f);
            private static readonly Color Bone = new(.64f, .59f, .49f);
            private static readonly Color Iron = new(.29f, .32f, .34f);
            private static readonly Color Ash = new(.40f, .36f, .32f);
            private static readonly Color Ochre = new(.66f, .51f, .32f);
            private static readonly Color Wood = new(.39f, .27f, .207f);
            private static readonly Color Rust = new(.49f, .28f, .24f);
            private static readonly Color Chalk = new(.75f, .69f, .59f);
            private static readonly Color Paper = new(.65f, .61f, .53f);
            private static readonly Color Glass = new(.34f, .53f, .54f);
            private static readonly Color Cloth = new(.31f, .41f, .388f);
            private readonly Transform host, authored;
            private readonly Vector2 half;
            private readonly Vector3 reward;
            private readonly Vector3? interaction;
            private readonly Vector3[] entries;
            private readonly List<Bounds> articles = new();
            private readonly List<Rect> used = new();
            private readonly Stage04BossSculpt mesh = new();
            private readonly float tilt;
            private readonly Color tone;
            private readonly int side;

            internal SpecialInterior(Transform host, Transform authored, Vector2 half, int seed,
                Vector3[] entries, Vector3 reward, Vector3? interaction, ChildhoodIISpecialRoomKind kind)
            {
                this.host = host;
                this.authored = authored;
                this.half = half;
                this.entries = entries;
                this.reward = reward;
                this.interaction = interaction;
                uint salt = unchecked((uint)seed * 2654435761u + 12345u);
                side = (salt & 1u) == 0 ? 1 : -1;
                tilt = ((salt >> 8) & 7u) * 1.17f - 3.5f;
                tone = kind switch
                {
                    ChildhoodIISpecialRoomKind.LostAndFound => new Color(.40f, .47f, .52f),
                    ChildhoodIISpecialRoomKind.TheBargain => new Color(.48f, .32f, .28f),
                    ChildhoodIISpecialRoomKind.WrongDoor => new Color(.38f, .40f, .33f),
                    ChildhoodIISpecialRoomKind.TheCollector => new Color(.40f, .34f, .46f),
                    ChildhoodIISpecialRoomKind.BehindTheWall => new Color(.47f, .36f, .31f),
                    ChildhoodIISpecialRoomKind.DoubleTrouble => new Color(.40f, .46f, .53f),
                    ChildhoodIISpecialRoomKind.SecondChance => new Color(.49f, .44f, .34f),
                    _ => new Color(.42f, .49f, .43f)
                };
                ReadAuthoredBounds();
            }

            internal void Build(ChildhoodIISpecialRoomKind kind)
            {
                Vector3 far = P(side * half.x * .64f, 0f, half.y * .69f);
                Vector3 corner = P(-side * half.x * .64f, 0f, half.y * .70f);
                Vector3 near = P(-side * half.x * .66f, 0f, -half.y * .67f);
                switch (kind)
                {
                    case ChildhoodIISpecialRoomKind.LostAndFound:
                        if (Place(far, .98f, .47f) is Vector3 records) LostRegister(records);
                        if (Place(corner, .62f, .46f) is Vector3 parcels) PigeonholeParcels(parcels);
                        if (Place(near, .61f, .30f) is Vector3 stubs) ClaimStubs(stubs, false);
                        break;
                    case ChildhoodIISpecialRoomKind.TheBargain:
                        if (Place(far, 1.05f, .58f) is Vector3 scales) BargainDesk(scales);
                        if (Place(near, .62f, .48f) is Vector3 weights) PaymentTray(weights);
                        break;
                    case ChildhoodIISpecialRoomKind.WrongDoor:
                        if (Place(far, .93f, .41f) is Vector3 door) ReversedDoor(door);
                        if (Place(near, .57f, .40f) is Vector3 meter) WrongNumbers(meter);
                        break;
                    case ChildhoodIISpecialRoomKind.TheCollector:
                        if (Place(far, 1.06f, .43f) is Vector3 shelf) CollectorShelf(shelf);
                        if (Place(corner, .68f, .40f) is Vector3 mount) MountCases(mount);
                        if (Place(near, .51f, .35f) is Vector3 tags) ClaimStubs(tags, true);
                        break;
                    case ChildhoodIISpecialRoomKind.BehindTheWall:
                        if (Place(far, 1.09f, .43f) is Vector3 wall) PaperLayers(wall);
                        if (Place(near, .62f, .38f) is Vector3 envelope) FoldedEnvelope(envelope);
                        break;
                    case ChildhoodIISpecialRoomKind.DoubleTrouble:
                        if (Place(far, .74f, .56f) is Vector3 endFirst) TwinStand(endFirst, -1);
                        if (Place(corner, .74f, .56f) is Vector3 endSecond) TwinStand(endSecond, 1);
                        if (Place(near, .55f, .50f) is Vector3 marks) TapePractice(marks);
                        break;
                    case ChildhoodIISpecialRoomKind.SecondChance:
                        if (Place(far, 1.04f, .48f) is Vector3 bench) RewindBench(bench);
                        if (Place(near, .69f, .44f) is Vector3 film) LooseTape(film);
                        break;
                    case ChildhoodIISpecialRoomKind.QuietRoom:
                        if (Place(far, 1.05f, .61f) is Vector3 nook) QuietNook(nook);
                        if (Place(corner, .69f, .46f) is Vector3 windows) QuietWindowsill(windows);
                        break;
                }
                // A flat instrument-specific wear pattern gives the interior its signature even
                // where existing furnishings leave too little room for a full-height station.
                var quirk = (int)kind;
                if (Place(near + P(side * .48f, 0f, .22f), .37f, .27f) is Vector3 stamp)
                    Footmark(stamp, quirk);
                if (interaction.HasValue && kind != ChildhoodIISpecialRoomKind.WrongDoor)
                    MarkRealSite(interaction.Value, quirk);

                mesh.Attach(host, "Dedicated scenic artwork · " + kind);
            }

            private Vector3? Place(Vector3 ideal, float ex, float ez)
            {
                // Both cardinal paths always remain open, even if a future template reuses this
                // dressing with different doors. Unavailable corners gracefully lose a setpiece.
                float best = float.PositiveInfinity;
                Vector3? winner = null;
                for (int i = 0; i < 13; i++)
                for (int j = 0; j < 11; j++)
                {
                    float x = Mathf.Lerp(-half.x + ex + .28f, half.x - ex - .28f, i / 12f);
                    float z = Mathf.Lerp(-half.y + ez + .34f, half.y - ez - .34f, j / 10f);
                    if (Mathf.Abs(x) - ex < 1.22f || Mathf.Abs(z) - ez < 1.11f)
                        continue;
                    var p = P(x, 0f, z);
                    var foot = new Rect(x - ex - .15f, z - ez - .15f, (ex + .15f) * 2f, (ez + .15f) * 2f);
                    if (!DefersToActivePoints(foot) || OccursInAuthoredArt(foot))
                        continue;
                    float score = (p - ideal).sqrMagnitude;
                    if (score >= best)
                        continue;
                    best = score;
                    winner = p;
                }
                if (winner is Vector3 point)
                    used.Add(new Rect(point.x - ex - .15f, point.z - ez - .15f, (ex + .15f) * 2f, (ez + .15f) * 2f));
                return winner;
            }

            private bool DefersToActivePoints(Rect foot)
            {
                if (NearFoot(foot, reward, 1.07f) || interaction is Vector3 place && NearFoot(foot, place, 1.12f))
                    return false;
                for (int i = 0; i < entries.Length; i++)
                    if (NearFoot(foot, entries[i], 1.0f))
                        return false;
                foreach (var other in used)
                    if (other.Overlaps(foot))
                        return false;
                return true;
            }

            private static bool NearFoot(Rect rect, Vector3 point, float gap)
            {
                float dx = Mathf.Max(0f, Mathf.Max(rect.xMin - point.x, point.x - rect.xMax));
                float dz = Mathf.Max(0f, Mathf.Max(rect.yMin - point.z, point.z - rect.yMax));
                return dx * dx + dz * dz < gap * gap;
            }

            private bool OccursInAuthoredArt(Rect foot)
            {
                foreach (Bounds b in articles)
                    if (foot.xMin < b.max.x && foot.xMax > b.min.x &&
                        foot.yMin < b.max.z && foot.yMax > b.min.z)
                        return true;
                return false;
            }

            private void ReadAuthoredBounds()
            {
                foreach (MeshFilter f in authored.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (f.sharedMesh == null || !ArtActive(f.transform) || f.GetComponent<MeshRenderer>() == null)
                        continue;
                    Bounds bounds = ToHost(f.sharedMesh.bounds, f.transform);
                    // Ignore paper scraps, large flat floor surfaces and mesh bounds of full
                    // wall shells; wall clearance is already ensured in local room coordinates.
                    if (bounds.max.y < .13f || bounds.min.y > 1.81f ||
                        bounds.size.x > half.x * 1.45f || bounds.size.z > half.y * 1.45f ||
                        bounds.size.x < .10f || bounds.size.z < .09f)
                        continue;
                    bounds.Expand(new Vector3(.10f, 0f, .10f));
                    articles.Add(bounds);
                }
                foreach (Collider c in authored.GetComponentsInChildren<Collider>(true))
                {
                    if (!c.enabled || c.isTrigger || !ArtActive(c.transform))
                        continue;
                    Bounds? local = c switch
                    {
                        BoxCollider cb => new Bounds(cb.center, cb.size),
                        SphereCollider cs => new Bounds(cs.center, Vector3.one * (cs.radius * 2f)),
                        MeshCollider cm when cm.sharedMesh != null => cm.sharedMesh.bounds,
                        _ => null
                    };
                    if (!local.HasValue) continue;
                    Bounds b = ToHost(local.Value, c.transform);
                    if (b.max.y < .13f || b.min.y > 1.81f ||
                        b.size.x > half.x * 1.45f || b.size.z > half.y * 1.45f)
                        continue;
                    articles.Add(b);
                }
            }

            private bool ArtActive(Transform node)
            {
                for (; node != null && node != authored; node = node.parent)
                    if (!node.gameObject.activeSelf)
                        return false;
                return true;
            }

            private Bounds ToHost(Bounds local, Transform node)
            {
                Matrix4x4 projection = host.worldToLocalMatrix * node.localToWorldMatrix;
                Bounds b = new(projection.MultiplyPoint3x4(local.center), Vector3.zero);
                Vector3 r = local.extents;
                for (int i = 0; i < 8; i++)
                    b.Encapsulate(projection.MultiplyPoint3x4(local.center + P(
                        (i & 1) == 0 ? -r.x : r.x, (i & 2) == 0 ? -r.y : r.y, (i & 4) == 0 ? -r.z : r.z)));
                return b;
            }

            private static Vector3 P(float x, float y, float z) => new(x, y, z);
            private void Block(Vector3 p, float x, float y, float z, Color ink) => mesh.Box(p, P(x, y, z), ink);
            private void Line(Vector3 a, Vector3 b, float width, Color ink) =>
                mesh.Rod(a, b, width, width * .81f, ink, 5);
            private void Dot(Vector3 p, float r, float d, Color ink) => mesh.Rod(p, p + P(0f, 0f, d), r, r, ink, 8);
            private void Ring(Vector3 p, Vector3 normal, float r, float width, Color ink) =>
                mesh.Torus(p, normal, r, width, ink, 14, 4);

            private void TrimmedShelf(Vector3 p, float wide, float height, float deep)
            {
                Block(p + P(0, .055f, 0), wide + .10f, .11f, deep + .05f, Ink);
                Block(p + P(0, height * .48f, deep * .38f), wide, height * .91f, .072f, Wood);
                for (int i = -1; i <= 1; i += 2)
                    Block(p + P(i * (wide * .48f), height * .49f, 0), .072f, height * .92f, deep, Wood);
                Block(p + P(0, height * .99f, .01f), wide + .055f, .087f, deep + .043f, Ash);
                Block(p + P(0, height * .99f, -deep * .5f), wide + .055f, .028f, .029f, Bone);
            }

            private void Board(Vector3 p, float width, float height, Color back)
            {
                Block(p, width, height, .09f, Ink);
                Block(p + P(-.025f, .006f, -.051f), width - .075f, height - .077f, .023f, back);
                for (int i = -1; i <= 1; i += 2)
                {
                    Block(p + P(i * (width * .5f), .002f, -.009f), .045f, height, .117f, Wood);
                    Dot(p + P(i * (width * .5f - .066f), height * .41f, -.074f), .021f, -.022f, Iron);
                }
            }

            private void PaperSheet(Vector3 p, float w, float d, Color ink, int salt)
            {
                float x = w * .5f, z = d * .5f, wobble = (salt % 3 - 1) * .075f;
                Vector3 a = p + P(-x, .005f, -z), b = p + P(x, .004f, -z + wobble);
                Vector3 c = p + P(x - .014f, .038f, z), d1 = p + P(-x + .048f, 0f, z - .04f);
                mesh.Face(a, b, c, d1, Vector3.up, ink);
                mesh.Triangle(c, c + P(-.086f, -.017f, -.038f), b + P(-.051f, .024f, .028f),
                    Vector3.up, Stage04BossSculpt.Tone(ink, .76f));
                for (int i = 0; i < (salt % 2 == 0 ? 3 : 2); i++)
                    Line(p + P(-x * .66f, .013f, -.07f + i * .05f),
                        p + P(x * (.65f - i * .09f), .014f, -.063f + i * .051f), .005f, Iron);
            }

            private void Case(Vector3 p, float w, float h, float d, Color paint, int salt)
            {
                Block(p + P(0, h * .49f, 0), w, h * .96f, d, paint);
                Block(p + P(0, h * .86f, -d * .5f), w + .018f, .024f, .032f, Wood);
                Block(p + P(0, h * .53f, -d * .52f), w * .32f, h * .29f, .016f, salt % 2 == 0 ? Paper : Ochre);
                Dot(p + P(w * .35f, h * .56f, -d * .52f), .018f, -.017f, Iron);
            }

            private void LostRegister(Vector3 p)
            {
                TrimmedShelf(p, 1.78f, 1.23f, .69f);
                for (int row = 0; row < 3; row++)
                {
                    float y = .11f + row * .36f;
                    Block(p + P(0, y, -.01f), 1.67f, .046f, .64f, Ash);
                    for (int k = 0; k < 4; k++)
                    {
                        float x = -.60f + .40f * k;
                        bool empty = row == 1 && k == 2 || row == 2 && k == 0;
                        if (!empty)
                            Case(p + P(x, y + .021f, row == 1 && k == 1 ? -.228f : -.035f),
                                .332f, .217f + (k % 2) * .025f, .39f, k % 2 == 0 ? tone : Ash, k + row);
                        else
                            Block(p + P(x, y + .028f, -.174f), .22f, .012f, .14f, Cloth);
                    }
                }
                PaperSheet(p + P(-.32f, 1.282f, -.04f), .46f, .245f, Paper, 8);
                Block(p + P(.51f, 1.301f, -.17f), .165f, .035f, .107f, Rust);
                TryCopySmallProp(p + P(.43f, 1.27f, .032f), .31f, "Rail and keys", "Stack of school notebooks", "Letter remnants");
            }

            private void PigeonholeParcels(Vector3 p)
            {
                Board(p + P(.12f, .89f, .314f), .94f, .9f, tone);
                for (int i = 0; i < 6; i++)
                {
                    float x = -.24f + (i % 3) * .34f, y = .67f + i / 3 * .32f;
                    Block(p + P(x, y, .244f), .17f, .11f, .024f, i % 2 == 0 ? Paper : Bone);
                    Line(p + P(x - .044f, y + .067f, .231f), p + P(x + .018f, y - .073f, .237f), .007f, Ochre);
                }
                Case(p + P(-.28f, 0, -.12f), .44f, .26f, .45f, Cloth, 3);
                Case(p + P(.214f, 0f, .014f), .36f, .2f, .42f, Ash, 2);
            }

            private void ClaimStubs(Vector3 p, bool collection)
            {
                for (int i = 0; i < 7; i++)
                    PaperSheet(p + P(-.39f + i * .134f, .025f + i % 3 * .014f, -.1f + i % 3 * .061f),
                        .223f, .216f, collection && i % 3 == 0 ? tone : Paper, i);
            }

            private void BargainDesk(Vector3 p)
            {
                TrimmedShelf(p, 1.91f, .73f, .86f);
                Block(p + P(0, .34f, -.34f), 1.75f, .48f, .10f, tone);
                for (int i = 0; i < 6; i++)
                    Block(p + P(-.75f + .30f * i, .35f, -.41f), .052f, .40f, .025f, Iron);
                // Old kitchen scale, not a clickable object. Its beam hangs noticeably off level.
                Ring(p + P(.09f, .794f, 0), Vector3.up, .236f, .033f, Iron);
                Line(p + P(.09f, .77f, 0), p + P(.11f, 1.41f, -.022f), .043f, Wood);
                Line(p + P(-.53f, 1.30f, .001f), p + P(.78f, 1.43f, -.068f), .034f, Ochre);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 pin = p + P(.11f + sign * .55f, 1.37f + sign * .055f, -.032f);
                    Vector3 cup = pin - Vector3.up * .32f;
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 2f * Mathf.PI / 3f, r = .157f;
                        Line(pin, cup + P(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), .008f, Ochre);
                    }
                    Ring(cup, Vector3.up, .185f, .025f, Bone);
                    mesh.Rod(cup + P(0, -.035f, 0), cup, .137f, .180f, tone, 10);
                    if (sign < 0)
                        Block(cup + P(.03f, .07f, -.033f), .14f, .132f, .145f, Iron);
                }
                PaperSheet(p + P(.60f, .789f, -.27f), .53f, .418f, Paper, 8);
                TryCopySmallProp(p + P(-.60f, .79f, .24f), .24f, "Clockmaker bench", "Supply workshop", "Long tuning receiver");
            }

            private void PaymentTray(Vector3 p)
            {
                Case(p, .94f, .23f, .68f, tone, 2);
                for (int i=0;i<5;i++)
                {
                    Vector3 at=p+P(-.37f+.176f*i,.255f, -.04f + .072f*(i%2));
                    Ring(at,Vector3.up,.054f+i*.006f,.009f, i%2==0?Ochre:Iron);
                    if (i%2==0)
                        Ring(at+P(.013f,.024f,-.024f),Vector3.up,.049f,.008f,Bone);
                }
                PaperSheet(p + P(.13f, .244f, -.22f), .54f, .23f, Paper, 4);
            }

            private void ReversedDoor(Vector3 p)
            {
                // A shortened discarded door slab turned to the wall; obvious no threshold.
                Board(p + P(0, .78f, .237f), 1.36f, 1.53f, tone);
                for (int i = 0; i < 4; i++)
                    Block(p + P(-.44f + i * .285f, .78f, .171f), .232f, 1.46f, .028f, i == 2 ? Wood : Ash);
                Line(p + P(-.64f,.19f,.15f),p + P(.56f,1.31f,.164f),.048f,Iron);
                Line(p + P(.52f,.29f,.159f),p + P(-.53f,1.2f,.151f),.035f,Wood);
                for (int i = 0; i < 3; i++)
                {
                    float y = .37f + .31f * i;
                    Dot(p+P(.53f,y,.129f), .061f,-.049f, i==1?Rust:Iron);
                    Block(p+P(-.51f,y,.141f),.157f,.066f,.024f,Bone);
                }
                Block(p + P(0, .09f, -.04f), 1.70f, .14f, .54f, Ink);
                Block(p + P(-.11f, .19f, -.27f), 1.17f, .052f, .129f, Wood);
                TryCopySmallProp(p + P(.56f, .188f, -.15f), .20f, "Hall sequence meter", "Rail and keys", "Clock with no numbers");
            }

            private void WrongNumbers(Vector3 p)
            {
                Board(p + P(0f, .565f, .22f), .91f, 1.1f, Ink);
                for (int i = 0; i < 5; i++)
                {
                    float x = -.29f + .145f * i;
                    Block(p + P(x, .685f - i % 2 * .12f, .15f), .085f, .274f, .023f, i % 2 == 0 ? Bone : tone);
                    Line(p + P(x - .03f, .70f, .126f), p + P(x + .04f, .56f, .128f), .011f, Rust);
                }
                PaperSheet(p + P(.10f, .024f, -.095f), .47f, .38f, Paper, 9);
            }

            private void CollectorShelf(Vector3 p)
            {
                TrimmedShelf(p, 1.91f, 1.71f, .65f);
                for (int row = 0; row < 3; row++)
                {
                    float y = .12f + row * .49f;
                    Block(p + P(0f, y, -.012f), 1.82f, .049f, .61f, Ash);
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 spot = p + P(-.66f + k * .44f, y + .079f, -.011f);
                        Block(spot, .277f, .101f, .335f, Wood);
                        Block(spot + P(0, .009f, -.176f), .143f, .043f, .014f, Paper);
                        if ((k + row) % 4 == 2) continue;
                        if ((k + row) % 2 == 0)
                            mesh.Orb(spot + P(0, .179f, -.007f), P(.109f, .127f, .108f),
                                row % 2 == 0 ? Bone : tone, 8, 4, .26f);
                        else
                        {
                            Line(spot + P(0, .06f, 0), spot + P(.0f, .28f, -.023f), .02f, Ochre);
                            Ring(spot + P(0, .24f, -.04f), Vector3.forward, .098f, .013f, Iron);
                        }
                    }
                }
                TryCopySmallProp(p + P(.48f, 1.756f, -.01f), .35f, "Reel shelves", "Mirror repair stall", "Spool railway");
            }

            private void MountCases(Vector3 p)
            {
                Case(p + P(-.28f, 0f, .046f), .48f, .41f, .49f, tone, 3);
                Case(p + P(.234f, .007f, -.065f), .49f, .24f, .42f, Wood, 2);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 q = p + P(-.30f+i*.218f,.47f - (i==2?.20f:0f),-.060f);
                    Ring(q, Vector3.up, .074f + i*.027f, .018f, i%2==0?Bone:Iron);
                }
            }

            private void PaperLayers(Vector3 p)
            {
                // Torn, angled samples lean against the *inside* of the cache, not a new secret exit.
                Block(p + P(0f, .086f, .11f), 2.0f, .159f, .64f, Ink);
                for (int i = 0; i < 5; i++)
                {
                    Vector3 a = p + P(-.881f + i * .39f, .16f, .208f + i % 3 * .041f);
                    Vector3 b = a + P(.34f, .013f, -.032f);
                    Vector3 c = b + P(-.041f, 1.15f - i * .072f, .117f);
                    Vector3 d = a + P(.026f, .96f + i % 2 * .17f, .093f);
                    Color hue = i % 2 == 0 ? tone : Rust;
                    mesh.Face(a,b,c,d,Vector3.back,hue);
                    mesh.Face(d,c,b,a,Vector3.forward,Wood);
                    Line(a,d,.029f,Ochre); Line(b,c,.023f,Iron);
                    mesh.Triangle(d + P(.016f,-.057f,-.023f), c + P(-.057f,-.14f,-.042f),
                        a + P(.103f,.41f,-.03f), Vector3.back, Paper);
                    Line(a + P(.09f,.23f,-.02f), b + P(-.08f,.52f,-.019f), .014f, Bone);
                }
                TryCopySmallProp(p + P(.71f,.168f,-.13f),.31f,"Torn insulation","Loose cabinet fronts","Pressing boards");
            }

            private void FoldedEnvelope(Vector3 p)
            {
                for (int i = 0; i < 5; i++)
                    PaperSheet(p + P(-.27f + i * .132f, .025f + i * .014f, -.076f + i % 2 * .12f),
                        .387f, .263f, i % 3 == 0 ? tone : Paper, i);
                Line(p + P(-.37f,.071f,-.21f), p + P(.42f,.071f,.17f), .013f, Rust);
                Ring(p + P(.09f,.099f,.028f),Vector3.up,.031f,.013f,Ochre);
            }

            private void TwinStand(Vector3 p, int twin)
            {
                Color cloth = twin < 0 ? Rust : tone;
                Block(p + P(0,.063f,0),1.31f,.123f,.82f,Ink);
                Block(p + P(0,.142f,.028f),1.18f,.035f,.64f,Wood);
                for(int sign=-1;sign<=1;sign+=2)
                    Line(p+P(sign*.419f,.161f,.255f),p+P(sign*.383f,1.15f,.276f),.044f,Iron);
                Line(p+P(-.456f,1.13f,.256f),p+P(.429f,1.19f,.214f),.063f,Wood);
                Ring(p+P(0,.89f,.19f),Vector3.forward,.206f,.023f,cloth);
                for (int i = 0; i < 5; i++)
                {
                    float x=-.279f+i*.144f,y=.473f+i%2*.086f;
                    Line(p+P(x,1.10f,.203f),p+P(x+twin*.075f,y,.074f),.010f,Bone);
                    mesh.Triangle(p+P(x+twin*.04f,y+.015f,.074f),p+P(x+twin*.189f,y-.01f,.018f),
                        p+P(x+twin*.106f,y-.2f,.049f),Vector3.back,cloth);
                }
                for (int i = 0; i < 8; i++)
                {
                    float x = -.43f+.125f*i;
                    Block(p+P(x,.16f,-.26f),.085f,.014f,.039f,i%2==0?Bone:cloth);
                }
            }

            private void TapePractice(Vector3 p)
            {
                for (int i = 0; i < 5; i++)
                {
                    float z = -.33f + i * .164f;
                    Line(p + P(-.407f,.032f,z),p + P(-.139f+.014f*i,.031f,z+.038f),.016f,tone);
                    Line(p + P(.409f,.034f,z),p + P(.123f+.013f*i,.032f,z+.021f),.016f,Rust);
                }
            }

            private void RewindBench(Vector3 p)
            {
                TrimmedShelf(p, 1.88f, .70f, .68f);
                Block(p + P(0, .744f, .02f), 1.13f, .073f, .507f, tone);
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector3 w = p + P(i*.39f,.875f,.033f);
                    mesh.Rod(w, w+P(0,.063f,0),.212f,.209f,i==-1?Iron:Ochre,12);
                    Ring(w+P(0,.068f,0),Vector3.up,.127f,.015f,Ink);
                    Ring(w+P(0,.071f,0),Vector3.up,.180f,.011f,Bone);
                    for (int a=0;a<5;a++)
                    {
                        float yaw=(a*72f+i*8f)*Mathf.Deg2Rad;
                        Line(w+P(0,.076f,0),w+P(Mathf.Cos(yaw)*.173f,.078f,Mathf.Sin(yaw)*.173f),.013f,Wood);
                    }
                }
                Line(p+P(-.48f,.915f,.112f),p+P(.49f,.912f,.113f),.012f,Rust);
                PaperSheet(p+P(-.22f,.796f,-.241f),.614f,.215f,Paper,7);
                TryCopySmallProp(p+P(.72f,.751f,-.073f),.27f,"Rounded CRT with mute dial","Long tuning receiver","Reel shelves");
            }

            private void LooseTape(Vector3 p)
            {
                Vector3 a = p + P(-.52f,.033f,-.15f);
                for(int i=1;i<=11;i++)
                {
                    float f=i/11f;
                    Vector3 b=p+P(-.52f+1.02f*f,.034f,.19f*Mathf.Sin(f*7.7f)-.15f+.21f*f);
                    Line(a,b,.016f,Rust);a=b;
                }
                Ring(p+P(-.45f,.047f,-.12f),Vector3.up,.114f,.021f,Ochre);
                PaperSheet(p+P(.313f,.028f,.124f),.373f,.286f,Paper,5);
            }

            private void QuietNook(Vector3 p)
            {
                // Slumped cushions, hem, little bench, all set against the room edge.
                Block(p+P(0,.052f,-.064f),1.97f,.080f,1.04f,tone);
                for(int i=0;i<13;i++)
                {
                    float x=-.89f+i*.145f, z=-.639f+(i%3)*.035f;
                    Line(p+P(x,.085f,z+.14f),p+P(x+.026f,.064f,z),.010f,i%3==0?Bone:Cloth);
                }
                Block(p+P(0,.254f,.202f),1.53f,.34f,.66f,Ink);
                Block(p+P(0,.433f,.180f),1.60f,.093f,.69f,Wood);
                for (int i = 0; i < 3; i++)
                {
                    float x=-.53f+.53f*i;
                    mesh.Orb(p+P(x,.5f,-.028f+(i%2)*.08f),P(.286f,.112f,.309f),
                        i%2==0?Cloth:tone,10,5,.23f);
                    for(int j=0;j<4;j++)
                        Line(p+P(x-.18f+j*.106f,.538f,-.292f),p+P(x-.16f+j*.106f,.55f,-.255f),.008f,Paper);
                }
                TryCopySmallProp(p+P(-.57f,.599f,.15f),.26f,"Soft toy loop","Folded floorcloth","Spool railway");
            }

            private void QuietWindowsill(Vector3 p)
            {
                Board(p+P(0,1.01f,.27f),1.24f,.83f,Ink);
                Block(p+P(-.007f,1.014f,.201f),.94f,.626f,.012f,Glass);
                Block(p+P(0f,1.007f,.186f),.040f,.65f,.015f,Ash);
                Block(p+P(.009f,1.006f,.181f),.94f,.029f,.015f,Ash);
                Block(p+P(0f,.586f,.104f),1.31f,.085f,.341f,Wood);
                Ring(p+P(.335f,.666f,.003f),Vector3.up,.078f,.021f,Bone);
                PaperSheet(p+P(-.29f,.63f,.061f),.48f,.208f,Paper,9);
            }

            private void Footmark(Vector3 at, int pattern)
            {
                // Dim floor grain, not a waypoint, hazard or interaction outline.
                int count = 4 + pattern % 4;
                for (int i = 0; i < count; i++)
                {
                    float x = -.20f + i * .061f, z = -.15f + Mathf.Sin(i * 1.54f + tilt) * .043f;
                    Line(at + P(x,.023f,z), at + P(x + .037f + (i % 3) * .029f,.024f,z + .111f),
                        .008f + (i % 2) * .004f, i == 1 ? tone : Ash);
                }
            }

            private void MarkRealSite(Vector3 at, int id)
            {
                Vector3 mark = P(at.x + .64f, 0f, at.z + .42f);
                if (Mathf.Abs(mark.x) > half.x - .38f || Mathf.Abs(mark.z) > half.y - .38f)
                    return;
                // Fallback when no peripheral dressing fits. Model remains under 4 cm tall
                // and can't obscure or mislead about the actual interactable.
                var patch = new Rect(mark.x - .29f, mark.z - .23f, .58f, .46f);
                foreach (var other in entries)
                    if (NearFoot(patch, other, 1.0f))
                        return;
                Footmark(mark, id);
            }

            private void TryCopySmallProp(Vector3 at, float maximum, params string[] names)
            {
                // Borrow a handful of existing static renderers where that model is already
                // authored in the room. No components, colliders, scripts or prefab duplication.
                foreach (var origin in authored.GetComponentsInChildren<Transform>(true))
                {
                    bool match = false;
                    foreach (string modelName in names)
                        if (origin.name.StartsWith(modelName, StringComparison.Ordinal))
                        {
                            match = true;
                            break;
                        }
                    if (!match || !ArtActive(origin))
                        continue;
                    var picked = new List<MeshFilter>(6);
                    Bounds? model = null;
                    bool exceedsReplicaBudget = false;
                    foreach (var filter in origin.GetComponentsInChildren<MeshFilter>(true))
                    {
                        var renderer = filter.GetComponent<MeshRenderer>();
                        if (filter.sharedMesh == null || renderer == null || !renderer.enabled ||
                            !ArtActive(filter.transform) || renderer.sharedMaterials.Length == 0)
                            continue;
                        if (picked.Count == 6)
                        {
                            exceedsReplicaBudget = true;
                            break;
                        }
                        var b = ToHost(filter.sharedMesh.bounds, filter.transform);
                        Bounds v = model ?? b;
                        v.Encapsulate(b);
                        model = v;
                        picked.Add(filter);
                    }
                    if (!model.HasValue || exceedsReplicaBudget)
                        continue; // Do not display incomplete models with missing parts/materials.

                    var old = model.Value;
                    float big = Mathf.Max(old.size.x, Mathf.Max(old.size.y, old.size.z));
                    if (big < .03f)
                        continue;
                    float scale = Mathf.Min(.66f, maximum / big);
                    Transform replica = Stage04BossSculpt.Joint(host, "Reused model · " + origin.name, at);
                    Vector3 reference = new(old.center.x, old.min.y, old.center.z);
                    foreach (var filter in picked)
                    {
                        var source = filter.GetComponent<MeshRenderer>();
                        Vector3 relative = host.InverseTransformPoint(filter.transform.position) - reference;
                        var view = Stage04BossSculpt.Joint(replica, filter.gameObject.name, relative * scale);
                        Matrix4x4 toHost = host.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                        Vector3 x = toHost.MultiplyVector(Vector3.right), y = toHost.MultiplyVector(Vector3.up),
                            z = toHost.MultiplyVector(Vector3.forward);
                        if (y.sqrMagnitude < 1E-8f || z.sqrMagnitude < 1E-8f)
                            continue;
                        view.localRotation = Quaternion.LookRotation(z, y);
                        float parity = Vector3.Dot(Vector3.Cross(y, z), x) < 0f ? -1f : 1f;
                        view.localScale = P(parity * x.magnitude, y.magnitude, z.magnitude) * scale;
                        view.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                        var draw = view.gameObject.AddComponent<MeshRenderer>();
                        draw.sharedMaterials = source.sharedMaterials;
                        draw.shadowCastingMode = ShadowCastingMode.Off;
                        draw.receiveShadows = source.receiveShadows;
                    }
                    return;
                }
            }
        }
    }
}
