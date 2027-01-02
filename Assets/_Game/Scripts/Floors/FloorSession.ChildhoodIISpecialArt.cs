using System;
using System.Collections.Generic;
using FamilyPortrait.Childhood;
using FamilyPortrait.Environment;
using FamilyPortrait.Enemies;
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
            art.Navigation = result.SpawnSpace;
            foreach (var actor in result.Root.GetComponentsInChildren<Stage02Enemy>(true))
                art.ProtectedActors.Add(result.Root.transform.InverseTransformPoint(actor.transform.position));
            art.Build(kind);
        }

        // Hand-authored scenic motifs against existing room models. Selected substantial furniture
        // uses bounded collision, while small details remain walkable. No new triggers, lights,
        // receptacles, audio, reward emitters, or changes to shared materials/prefabs.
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
            internal EncounterSpace Navigation { get; set; }
            internal readonly List<Vector3> ProtectedActors = new();
            // Bounds are derived from the approved native body material submeshes, not the
            // combined art envelope (which includes scales, reels, cushions and the rug).
            private static readonly Bounds BargainBody = new(P(0,.383f,0),P(2.01f,.766f,.903f));
            private static readonly Bounds RewindBody = new(P(0,.4195f,0),P(1.935f,.839f,.723f));
            private static readonly Bounds QuietBenchBody = new(P(0,.299f,.18f),P(1.60f,.598f,.69f));
            private static readonly Bounds RegisterBody = new(P(0,.6306f,-.003f),P(1.88f,1.2612f,.746f));
            private static readonly Bounds CollectorBody = new(P(0,.8682f,-.00325f),P(2.01f,1.7364f,.7065f));
            private static readonly Bounds ParcelFootprint = new(P(0,.68f,-.0225f),P(1.02f,1.36f,.755f));
            private static readonly Bounds PaperWallBody = new(P(0,.648f,.11f),P(2f,1.296f,.64f));
            private static readonly Bounds TwinStandBody = new(P(0,.6111f,0),P(1.31f,1.2222f,.82f));
            private static readonly Bounds WindowStandBody = new(P(0,.7125f,.1375f),P(1.31f,1.425f,.408f));
            private static readonly Bounds ReversedSlabBody = new(P(0,.7718f,-.02625f),P(1.7f,1.5436f,.6165f));
            private static readonly Bounds NumberBoardBody = new(P(0,.5574f,.204f),P(.955f,1.1148f,.134f));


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
                        if (Place(far, .98f, .47f, solidBody: RegisterBody) is Vector3 records) { LostRegister(records); InstallScenicBody(records, "Lost and found scenic register", RegisterBody); }
                        // Prefer a visible interior corner for the solid cabinet, without weakening any
                        // placement/interaction clearance rules or changing the fallback decoration.
                        bool cabinet = Resources.Load<Mesh>("ChildhoodIISpecialArt/LostFoundScenery/PigeonholeParcelsNative") != null;
                        Vector3 parcelIdeal = cabinet ? P(-side * half.x * .44f, 0f, half.y * .40f) : corner;
                        if (Place(parcelIdeal, .62f, .46f, preferReadable: cabinet, solidBody: cabinet ? ParcelFootprint : (Bounds?)null) is Vector3 parcels) PigeonholeParcels(parcels);
                        if (Place(near, .61f, .30f) is Vector3 stubs) ClaimStubs(stubs, false);
                        break;
                    case ChildhoodIISpecialRoomKind.TheBargain:
                        if (Place(far, 1.05f, .58f, solidBody: BargainBody) is Vector3 scales) BargainDesk(scales);
                        if (Place(near, .62f, .48f) is Vector3 weights) PaymentTray(weights);
                        break;
                    case ChildhoodIISpecialRoomKind.WrongDoor:
                        if (Place(far, .93f, .41f, preferReadable: Resources.Load<GameObject>("ChildhoodIISpecialArt/ReversedDoor/Model") != null, solidBody: ReversedSlabBody) is Vector3 door) { ReversedDoor(door); InstallScenicBody(door, "Wrong Door scenic slab", ReversedSlabBody); }
                        if (Place(near, .57f, .40f, solidBody: NumberBoardBody) is Vector3 meter) { WrongNumbers(meter); InstallScenicBody(meter, "Wrong Door scenic marks", NumberBoardBody); }
                        break;
                    case ChildhoodIISpecialRoomKind.TheCollector:
                        Vector3 displayIdeal = P(side * half.x * .44f, 0f, half.y * .45f);
                        if (Place(displayIdeal, 1.06f, .43f, preferReadable: Resources.Load<GameObject>("ChildhoodIISpecialArt/CollectorShelf/Model") != null, solidBody: CollectorBody) is Vector3 shelf) { CollectorShelf(shelf); InstallScenicBody(shelf, "Collector scenic display cabinet", CollectorBody); }
                        if (Place(corner, .68f, .40f) is Vector3 mount) MountCases(mount);
                        if (Place(near, .51f, .35f) is Vector3 tags) ClaimStubs(tags, true);
                        break;
                    case ChildhoodIISpecialRoomKind.BehindTheWall:
                        if (Place(far, 1.09f, .43f, solidBody: PaperWallBody) is Vector3 wall) { PaperLayers(wall); InstallScenicBody(wall, "PaperLayers", PaperWallBody); }
                        if (Place(near, .62f, .38f) is Vector3 envelope) FoldedEnvelope(envelope);
                        break;
                    case ChildhoodIISpecialRoomKind.DoubleTrouble:
                        if (Place(far, .74f, .56f, solidBody: TwinStandBody) is Vector3 endFirst) { TwinStand(endFirst, -1); InstallScenicBody(endFirst, "TwinStandLeft", TwinStandBody); }
                        if (Place(corner, .74f, .56f, solidBody: TwinStandBody) is Vector3 endSecond) { TwinStand(endSecond, 1); InstallScenicBody(endSecond, "TwinStandRight", TwinStandBody); }
                        if (Place(near, .55f, .50f) is Vector3 marks) TapePractice(marks);
                        break;
                    case ChildhoodIISpecialRoomKind.SecondChance:
                        if (Place(far, 1.04f, .48f, solidBody: RewindBody) is Vector3 bench) RewindBench(bench);
                        if (Place(near, .69f, .44f) is Vector3 film) LooseTape(film);
                        break;
                    case ChildhoodIISpecialRoomKind.QuietRoom:
                        if (Place(far, 1.05f, .61f, solidBody: QuietBenchBody) is Vector3 nook) QuietNook(nook);
                        if (Place(corner, .69f, .46f, solidBody: WindowStandBody) is Vector3 windows) { QuietWindowsill(windows); InstallScenicBody(windows, "QuietWindowsill", WindowStandBody); }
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

            private Vector3? Place(Vector3 ideal, float ex, float ez, bool preferReadable = false, Bounds? solidBody = null)
            {
                // Both cardinal paths always remain open, even if a future template reuses this
                // dressing with different doors. Unavailable corners gracefully lose a setpiece.
                float best = float.PositiveInfinity;
                Vector3? winner = null;
                Vector3? clearWinner = null;
                float bestClear = float.PositiveInfinity;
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
                    // Large scenic stations belong by the actual perimeter rather than
                    // in the playing field. Preserve existing readable/route-safe fallbacks.
                    if (solidBody.HasValue)
                    {
                        float wallGap = Mathf.Min(half.x - Mathf.Abs(x) - ex, half.y - Mathf.Abs(z) - ez);
                        score += Mathf.Max(0f, wallGap - .35f) * 5f;
                    }
                    if (solidBody.HasValue && Navigation != null)
                    {
                        if (score >= best && (!preferReadable || score >= bestClear)) continue;
                        var candidate = solidBody.Value;
                        candidate.center += p;
                        if (!Navigation.TryReserveScenicBody(candidate, reward, interaction, false, ProtectedActors))
                            continue;
                    }
                    if (preferReadable && score < bestClear && !ForegroundBlocksReadability(p, ex, ez))
                    {
                        bestClear = score;
                        clearWinner = p;
                    }
                    if (score >= best)
                        continue;
                    best = score;
                    winner = p;
                }
                // The original nearest safe placement remains the deterministic fallback.
                if (clearWinner.HasValue) winner = clearWinner;
                if (winner is Vector3 point)
                {
                    if (solidBody.HasValue && Navigation != null)
                    {
                        var candidate = solidBody.Value;
                        candidate.center += point;
                        if (!Navigation.TryReserveScenicBody(candidate, reward, interaction, true, ProtectedActors))
                            return null;
                    }
                    used.Add(new Rect(point.x - ex - .15f, point.z - ez - .15f, (ex + .15f) * 2f, (ez + .15f) * 2f));
                }
                return winner;
            }

            // Collector's shelves need to be seen from the approved south-facing 52-degree
            // gameplay camera. Only prefer already-valid candidates whose lower shelves are
            // not behind tall authored furniture; never loosen footprint/safety checks.
            private bool ForegroundBlocksReadability(Vector3 p, float ex, float ez)
            {
                const float rise = 1.27994f; // tan(52 degrees)
                foreach (Bounds b in articles)
                {
                    float gap = p.z - ez - b.max.z;
                    if (gap < 0f || gap > 2.8f || b.max.y < .28f + gap * rise) continue;
                    float overlap = Mathf.Min(p.x + ex, b.max.x) - Mathf.Max(p.x - ex, b.min.x);
                    if (overlap > ex * .28f) return true;
                }
                return false;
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
                if (TryInstallLostRegister(p))
                {
                    TryCopySmallProp(p + P(.43f, 1.27f, .032f), .31f, "Rail and keys", "Stack of school notebooks", "Letter remnants");
                    return;
                }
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

            // Use existing shared models rather than baking ten duplicate meshes into the cabinet.
            // Create only inactive scenic art until every slot has a valid fit; fall back as a unit.
            private bool TryInstallLostRegister(Vector3 p)
            {
                var prefab = Resources.Load<GameObject>("ChildhoodIISpecialArt/LostRegister/Model");
                if (!prefab) return false;
                var cabinet = UnityEngine.Object.Instantiate(prefab, host, false);
                cabinet.SetActive(false);
                cabinet.name = "Lost and found scenic register";
                cabinet.transform.localPosition = p;
                cabinet.transform.localRotation = Quaternion.identity;
                cabinet.transform.localScale = Vector3.one;
                bool complete = false;
                try
                {
                    if (cabinet.GetComponentsInChildren<MeshFilter>(true).Length != 4 ||
                        cabinet.GetComponentsInChildren<Collider>(true).Length != 0 ||
                        cabinet.GetComponentsInChildren<MonoBehaviour>(true).Length != 0)
                        return false;
                    foreach (var filter in cabinet.GetComponentsInChildren<MeshFilter>(true))
                        if (!filter.sharedMesh || !filter.TryGetComponent<MeshRenderer>(out var renderer) ||
                            renderer.sharedMaterials.Length != filter.sharedMesh.subMeshCount ||
                            Array.Exists(renderer.sharedMaterials, m => !m))
                            return false;
                    for (int row = 0; row < 3; row++)
                    for (int k = 0; k < 4; k++)
                    {
                        if (row == 1 && k == 2 || row == 2 && k == 0) continue;
                        bool suitcase = k % 2 == 0;
                        var parcelBase = P(-.60f + .40f * k, .133f + .36f * row, row == 1 && k == 1 ? -.228f : -.035f);
                        if (!TryFitRegisterVisual(cabinet.transform, suitcase ? "HardshellSuitcase" : "KenneyClosedBox",
                            parcelBase, P(.332f, .217f + (k % 2) * .025f, .39f),
                            suitcase ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.identity))
                            return false;
                    }
                    if (!TryFitRegisterVisual(cabinet.transform, "OpenDiary", P(-.32f, 1.2612f, -.04f),
                            P(.46f, .056f, .245f), Quaternion.identity) ||
                        !TryFitRegisterVisual(cabinet.transform, "AddressBook", P(.51f, 1.2612f, -.17f),
                            P(.165f, .035f, .107f), Quaternion.Euler(0f, 90f, 0f)))
                        return false;
                    cabinet.SetActive(true);
                    complete = true;
                    return true;
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Lost register visual unavailable; using original art. " + exception.Message);
                    return false;
                }
                finally
                {
                    if (!complete)
                    {
                        cabinet.SetActive(false);
                        UnityEngine.Object.Destroy(cabinet);
                    }
                }
            }

            private static bool TryFitRegisterVisual(Transform parent, string modelName, Vector3 contact,
                Vector3 dimensions, Quaternion rotation)
            {
                var path = ChildhoodIFurnitureArt.ModelPath(modelName);
                var asset = path == null ? null : Resources.Load<GameObject>(path);
                if (!asset) return false;
                var holder = new GameObject("Scenic display contents").transform;
                holder.SetParent(parent, false);
                var basis = new GameObject("Fitted visual basis").transform;
                basis.SetParent(holder, false);
                basis.localRotation = rotation;
                var model = UnityEngine.Object.Instantiate(asset, basis, false);
                if (model.GetComponentsInChildren<Collider>(true).Length != 0 ||
                    model.GetComponentsInChildren<MonoBehaviour>(true).Length != 0 ||
                    model.GetComponentsInChildren<Rigidbody>(true).Length != 0 ||
                    model.GetComponentsInChildren<Light>(true).Length != 0 ||
                    model.GetComponentsInChildren<Animator>(true).Length != 0)
                    return false;
                foreach (var node in model.GetComponentsInChildren<Transform>(true))
                    node.name = "Scenic visual";
                Bounds? oriented = null;
                foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!filter.sharedMesh || !filter.TryGetComponent<MeshRenderer>(out var renderer) ||
                        renderer.sharedMaterials.Length != filter.sharedMesh.subMeshCount ||
                        Array.Exists(renderer.sharedMaterials, m => !m))
                        return false;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    var projection = holder.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                    Bounds source = filter.sharedMesh.bounds;
                    Vector3 r = source.extents;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 corner = projection.MultiplyPoint3x4(source.center + P(
                            (i & 1) == 0 ? -r.x : r.x, (i & 2) == 0 ? -r.y : r.y, (i & 4) == 0 ? -r.z : r.z));
                        if (!oriented.HasValue) oriented = new Bounds(corner, Vector3.zero);
                        else { Bounds current = oriented.Value; current.Encapsulate(corner); oriented = current; }
                    }
                }
                if (!oriented.HasValue) return false;
                Bounds fit = oriented.Value;
                Vector3 size = fit.size;
                if (size.x <= .001f || size.y <= .001f || size.z <= .001f) return false;
                Vector3 scale = new(dimensions.x / size.x, dimensions.y / size.y, dimensions.z / size.z);
                if (!float.IsFinite(scale.x) || !float.IsFinite(scale.y) || !float.IsFinite(scale.z)) return false;
                holder.localScale = scale;
                holder.localPosition = contact - Vector3.Scale(new Vector3(fit.center.x, fit.min.y, fit.center.z), scale);
                return true;
            }

            private void PigeonholeParcels(Vector3 p)
            {
                if (TryNativeScenicProp(p, "PigeonholeParcels", "ChildhoodIISpecialArt/LostFoundScenery/PigeonholeParcelsNative",
                    "ChildhoodIISpecialArt/LostFoundScenery/PigeonholeParcels00",
                    "ChildhoodIISpecialArt/LostFoundScenery/PigeonholeParcels01",
                    "ChildhoodIISpecialArt/LostFoundScenery/PigeonholeParcels02",
                    "ChildhoodIISpecialArt/LostFoundScenery/PigeonholeParcels03",
                    "ChildhoodIISpecialArt/LostFoundScenery/PigeonholeParcels04",
                    "ChildhoodIISpecialArt/LostFoundScenery/PigeonholeParcels05",
                    "ChildhoodIISpecialArt/LostFoundScenery/PigeonholeParcels06",
                    "ChildhoodIISpecialArt/LostFoundScenery/PigeonholeParcels07"))
                {
                    // The station occupies only the existing safe scenic placement envelope.
                    // Solid boxes cover the cabinet and two parcels, leaving the nearby slips walkable.
                    var solid = host.Find("PigeonholeParcels").gameObject;
                    solid.layer = LayerMask.NameToLayer("EnvironmentSolid");
                    AddBody(new Vector3(0f,.68f,.20f), new Vector3(1.02f,1.36f,.31f));
                    AddBody(new Vector3(-.29f,.124f,-.19f), new Vector3(.43f,.248f,.42f));
                    AddBody(new Vector3(.235f,.096f,-.18f), new Vector3(.345f,.192f,.35f));
                    return;
                    void AddBody(Vector3 center, Vector3 size)
                    {
                        var body = solid.AddComponent<BoxCollider>();
                        body.center = center; body.size = size;
                    }
                }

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
                if (TryNativeScenicProp(p, collection ? "CollectionStubs" : "ClaimStubs",
                    "ChildhoodIISpecialArt/LostFoundScenery/ClaimStubsNative",
                    "ChildhoodIISpecialArt/LostFoundScenery/ClaimStubs00",
                    "ChildhoodIISpecialArt/LostFoundScenery/ClaimStubs01",
                    "ChildhoodIISpecialArt/LostFoundScenery/ClaimStubs02",
                    "ChildhoodIISpecialArt/LostFoundScenery/ClaimStubs03",
                    "ChildhoodIISpecialArt/LostFoundScenery/ClaimStubs04",
                    "ChildhoodIISpecialArt/LostFoundScenery/ClaimStubs05",
                    "ChildhoodIISpecialArt/LostFoundScenery/ClaimStubs06"))
                    return;

                for (int i = 0; i < 7; i++)
                    PaperSheet(p + P(-.39f + i * .134f, .025f + i % 3 * .014f, -.1f + i % 3 * .061f),
                        .223f, .216f, collection && i % 3 == 0 ? tone : Paper, i);
            }

            // Static scenic replacement only. Resolve every asset before creating a view so
            // a missing native mesh or any material leaves the original procedural fallback intact.
            // These meshes are shared Resources assets, not owned procedural meshes; never lease/destroy them.
            private bool TryNativeScenicProp(Vector3 p, string name, string resource, params string[] materials)
            {
                Mesh model = Resources.Load<Mesh>(resource);
                if (model == null || materials == null || model.subMeshCount != materials.Length)
                    return false;
                var surfaces = new Material[materials.Length];
                for (int i = 0; i < surfaces.Length; i++)
                {
                    surfaces[i] = Resources.Load<Material>(materials[i]);
                    if (surfaces[i] == null) return false;
                }
                var visual = new GameObject(name);
                visual.transform.SetParent(host, false);
                visual.transform.localPosition = p;
                visual.AddComponent<MeshFilter>().sharedMesh = model;
                var renderer = visual.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = surfaces;
                // Preserve the procedural scenery's established no-shadow-map policy.
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                return true;
            }

            private void InstallScenicBody(Vector3 p, string name, Bounds body)
            {
                var visual = host.Find(name);
                if (visual == null)
                {
                    // Same reserved body for the original procedural fallback. Do not depend
                    // on imported render meshes or give floor details a collision volume.
                    visual = Stage04BossSculpt.Joint(host, name + " · solid body", p);
                }
                int layer = LayerMask.NameToLayer("EnvironmentSolid");
                if (layer < 0) return;
                visual.gameObject.layer = layer;
                var box = visual.gameObject.AddComponent<BoxCollider>();
                box.center = body.center;
                box.size = body.size;
            }

            private void BargainDesk(Vector3 p)
            {
                if (TryNativeScenicProp(p, "BargainDesk", "ChildhoodIISpecialArt/BargainDeskPaymentTray/BargainDeskNative",
                    "ChildhoodIFurniture/WritingDesk/FPR_WritingDesk",
                    "ChildhoodIISpecialArt/BargainDeskPaymentTray/FP_BargainDesk_DarkWood",
                    "ChildhoodIISpecialArt/BargainDeskPaymentTray/FP_BargainDesk_OldWalnut",
                    "ChildhoodIISpecialArt/BargainDeskPaymentTray/FP_BargainDesk_WornOxblood",
                    "ChildhoodIISpecialArt/BargainDeskPaymentTray/FP_BargainDesk_CastIron",
                    "ChildhoodIISpecialArt/BargainDeskPaymentTray/FP_BargainDesk_TarnishedBrass",
                    "ChildhoodIISpecialArt/BargainDeskPaymentTray/FP_BargainDesk_FadedPaper",
                    "ChildhoodIISpecialArt/BargainDeskPaymentTray/FP_BargainDesk_FadedInk"))
                {
                    InstallScenicBody(p, "BargainDesk", BargainBody);
                    return;
                }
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
                InstallScenicBody(p, "BargainDesk", BargainBody);
            }

            private void PaymentTray(Vector3 p)
            {
                if (TryNativeScenicProp(p, "PaymentTray", "ChildhoodIISpecialArt/BargainDeskPaymentTray/PaymentTrayNative",
                    "ChildhoodIISpecialArt/BargainDeskPaymentTray/FP_BargainDesk_DarkWood",
                    "ChildhoodIISpecialArt/BargainDeskPaymentTray/FP_BargainDesk_WornOxblood",
                    "ChildhoodIISpecialArt/BargainDeskPaymentTray/FP_BargainDesk_OldWalnut",
                    "ChildhoodIISpecialArt/BargainDeskPaymentTray/FP_BargainDesk_WornFelt",
                    "ChildhoodIISpecialArt/BargainDeskPaymentTray/FP_BargainDesk_TarnishedBrass",
                    "ChildhoodIISpecialArt/BargainDeskPaymentTray/FP_BargainDesk_CastIron",
                    "ChildhoodIISpecialArt/BargainDeskPaymentTray/FP_BargainDesk_FadedPaper",
                    "ChildhoodIISpecialArt/BargainDeskPaymentTray/FP_BargainDesk_FadedInk"))
                    return;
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
                // Decorative slab only; reuse the existing scenic prefab validator/fallback.
                if (TryInstallCollectorAssembly(p, "ReversedDoor", "Wrong Door scenic slab", 3, _ => true))
                {
                    TryCopySmallProp(p + P(.56f, .188f, -.15f), .20f, "Hall sequence meter", "Rail and keys", "Clock with no numbers");
                    return;
                }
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
                if (TryInstallCollectorAssembly(p, "WrongNumbers", "Wrong Door scenic marks", 3, _ => true))
                {
                    PaperSheet(p + P(.10f, .024f, -.095f), .47f, .38f, Paper, 9);
                    return;
                }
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
                if (TryInstallCollectorShelf(p))
                {
                    TryCopySmallProp(p + P(.48f, 1.756f, -.01f), .35f, "Reel shelves", "Mirror repair stall", "Spool railway");
                    return;
                }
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
                if (TryInstallCollectorMountCases(p)) return;
                Case(p + P(-.28f, 0f, .046f), .48f, .41f, .49f, tone, 3);
                Case(p + P(.234f, .007f, -.065f), .49f, .24f, .42f, Wood, 2);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 q = p + P(-.30f+i*.218f,.47f - (i==2?.20f:0f),-.060f);
                    Ring(q, Vector3.up, .074f + i*.027f, .018f, i%2==0?Bone:Iron);
                }
            }

            // The cabinet contains nine fitted, previously approved scenic models; three stands stay empty.
            // The rings are the original turned toy profiles cut from the same existing StackingRings model.
            // Keep the entire static assembly inactive until every mesh/material/fit is validated.
            private bool TryInstallCollectorShelf(Vector3 p) =>
                TryInstallCollectorAssembly(p, "CollectorShelf", "Collector scenic display cabinet", 3, group =>
                    TryFitRegisterVisual(group, "StackingRings", P(-0.66f, 0.2495f, -0.1857329f), P(0.218f, 0.2133944f, 0.2125343f), Quaternion.identity) &&
                    TryFitRegisterVisual(group, "PocketRadio", P(-0.22f, 0.2495f, -0.2437843f), P(0.2258285f, 0.29f, 0.0964315f), Quaternion.identity) &&
                    TryFitRegisterVisual(group, "FilmCamera", P(0.66f, 0.2495f, -0.220726f), P(0.242f, 0.1873014f, 0.1425479f), Quaternion.identity) &&
                    TryFitRegisterVisual(group, "Satchel", P(-0.66f, 0.7395f, -0.2260166f), P(0.242f, 0.234865f, 0.1319668f), Quaternion.identity) &&
                    TryFitRegisterVisual(group, "WoodToyTrain", P(0.22f, 0.7395f, -0.1595f), P(0.1713563f, 0.2051613f, 0.265f), Quaternion.identity) &&
                    TryFitRegisterVisual(group, "TinToyRobot", P(0.66f, 0.7395f, -0.2531165f), P(0.218f, 0.22443f, 0.0777669f), Quaternion.identity) &&
                    TryFitRegisterVisual(group, "RecordSleeve", P(-0.22f, 1.2295f, -0.2835f), P(0.242f, 0.1998165f, 0.0120525f), Quaternion.Euler(-90f, 0f, 0f)) &&
                    TryFitRegisterVisual(group, "ToyDrum", P(0.22f, 1.2295f, -0.184f), P(0.216f, 0.1381105f, 0.216f), Quaternion.identity) &&
                    TryFitRegisterVisual(group, "KenneyClosedBox", P(0.66f, 1.2295f, -0.182347f), P(0.219306f, 0.29f, 0.2193061f), Quaternion.identity));

            private bool TryInstallCollectorMountCases(Vector3 p) =>
                TryInstallCollectorAssembly(p, "MountCases", "Collector scenic mount cases", 1, group =>
                    TryFitRegisterVisual(group, "ToyTrunk", P(-0.28f, 0f, 0.046f), P(0.48f, 0.41f, 0.49f), Quaternion.identity) &&
                    TryFitRegisterVisual(group, "HardshellSuitcase", P(0.234f, 0.007f, -0.065f), P(0.49f, 0.24f, 0.42f), Quaternion.Euler(-90f, 0f, 0f)));

            private bool TryInstallCollectorAssembly(Vector3 p, string key, string displayName, int layerCount,
                Func<Transform, bool> fill)
            {
                var prefab = Resources.Load<GameObject>("ChildhoodIISpecialArt/" + key + "/Model");
                if (!prefab) return false;
                var group = UnityEngine.Object.Instantiate(prefab, host, false);
                group.SetActive(false);
                group.name = displayName;
                group.transform.localPosition = p;
                group.transform.localRotation = Quaternion.identity;
                group.transform.localScale = Vector3.one;
                bool complete = false;
                try
                {
                    var layers = group.GetComponentsInChildren<MeshFilter>(true);
                    if (layers.Length != layerCount || group.GetComponentsInChildren<Collider>(true).Length != 0 ||
                        group.GetComponentsInChildren<MonoBehaviour>(true).Length != 0 ||
                        group.GetComponentsInChildren<Rigidbody>(true).Length != 0 ||
                        group.GetComponentsInChildren<Animator>(true).Length != 0 ||
                        group.GetComponentsInChildren<Light>(true).Length != 0)
                        return false;
                    foreach (var filter in layers)
                        if (!filter.sharedMesh || !filter.TryGetComponent<MeshRenderer>(out var renderer) ||
                            renderer.sharedMaterials.Length != filter.sharedMesh.subMeshCount ||
                            Array.Exists(renderer.sharedMaterials, m => !m))
                            return false;
                    if (!fill(group.transform)) return false;
                    group.SetActive(true);
                    complete = true;
                    return true;
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Collector scenic art unavailable; using original art. " + exception.Message);
                    return false;
                }
                finally
                {
                    if (!complete)
                    {
                        group.SetActive(false);
                        UnityEngine.Object.Destroy(group);
                    }
                }
            }

            private void PaperLayers(Vector3 p)
            {
                if (TryNativeScenicProp(p, "PaperLayers", "ChildhoodIISpecialArt/PaperLayersFoldedEnvelope/PaperLayersNative",
                    "ChildhoodIISpecialArt/PaperLayersFoldedEnvelope/FP_PaperLayers_DarkCradle",
                    "ChildhoodIISpecialArt/PaperLayersFoldedEnvelope/FP_PaperLayers_OldLathWood",
                    "ChildhoodIISpecialArt/PaperLayersFoldedEnvelope/FP_PaperLayers_CrumbledPlaster",
                    "ChildhoodIISpecialArt/PaperLayersFoldedEnvelope/FP_PaperLayers_OldUnderpaper",
                    "ChildhoodIISpecialArt/PaperLayersFoldedEnvelope/FP_PaperLayers_FadedRustFloral",
                    "ChildhoodIISpecialArt/PaperLayersFoldedEnvelope/FP_PaperLayers_MutedSageStripe",
                    "ChildhoodIISpecialArt/PaperLayersFoldedEnvelope/FP_PaperLayers_OldNail",
                    "ChildhoodIISpecialArt/PaperLayersFoldedEnvelope/FP_PaperLayers_OchreDiamond",
                    "ChildhoodIISpecialArt/PaperLayersFoldedEnvelope/FP_PaperLayers_SlateLeaf"))
                    return;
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
                if (TryNativeScenicProp(p, "FoldedEnvelope", "ChildhoodIISpecialArt/PaperLayersFoldedEnvelope/FoldedEnvelopeNative",
                    "ChildhoodIISpecialArt/PaperLayersFoldedEnvelope/FP_PaperLayers_FadedCreamPaper",
                    "ChildhoodIISpecialArt/PaperLayersFoldedEnvelope/FP_PaperLayers_OldInk",
                    "ChildhoodIISpecialArt/PaperLayersFoldedEnvelope/FP_PaperLayers_AgedLetterPaper",
                    "ChildhoodIISpecialArt/PaperLayersFoldedEnvelope/FP_PaperLayers_OldUnderpaper",
                    "ChildhoodIISpecialArt/PaperLayersFoldedEnvelope/FP_PaperLayers_DriedWax",
                    "ChildhoodIISpecialArt/PaperLayersFoldedEnvelope/FP_PaperLayers_FadedThread"))
                    return;
                for (int i = 0; i < 5; i++)
                    PaperSheet(p + P(-.27f + i * .132f, .025f + i * .014f, -.076f + i % 2 * .12f),
                        .387f, .263f, i % 3 == 0 ? tone : Paper, i);
                Line(p + P(-.37f,.071f,-.21f), p + P(.42f,.071f,.17f), .013f, Rust);
                Ring(p + P(.09f,.099f,.028f),Vector3.up,.031f,.013f,Ochre);
            }

            private void TwinStand(Vector3 p, int twin)
            {
                if (twin < 0
                    ? TryNativeScenicProp(p, "TwinStandLeft", "ChildhoodIISpecialArt/TwinStandTapePractice/TwinStandLeftNative",
                        "ChildhoodIFurniture/PuppetBooth/FPR_PuppetBooth",
                        "ChildhoodIISpecialArt/TwinStandTapePractice/FP_TwinStand_AgedIron",
                        "ChildhoodIISpecialArt/TwinStandTapePractice/FP_TwinStand_OldCord",
                        "ChildhoodIISpecialArt/TwinStandTapePractice/FP_TwinStand_FadedPracticeCream")
                    : TryNativeScenicProp(p, "TwinStandRight", "ChildhoodIISpecialArt/TwinStandTapePractice/TwinStandRightNative",
                        "ChildhoodIFurniture/PuppetBooth/FPR_PuppetBooth",
                        "ChildhoodIISpecialArt/TwinStandTapePractice/FP_TwinStand_AgedIron",
                        "ChildhoodIISpecialArt/TwinStandTapePractice/FP_TwinStand_WornSlateCloth",
                        "ChildhoodIISpecialArt/TwinStandTapePractice/FP_TwinStand_OldCord",
                        "ChildhoodIISpecialArt/TwinStandTapePractice/FP_TwinStand_FadedPracticeCream"))
                    return;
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
                if (TryNativeScenicProp(p, "TapePractice", "ChildhoodIISpecialArt/TwinStandTapePractice/TapePracticeNative",
                    "ChildhoodIISpecialArt/TwinStandTapePractice/FP_TwinStand_FadedTapeBlue",
                    "ChildhoodIISpecialArt/TwinStandTapePractice/FP_TwinStand_FadedTapeRust"))
                    return;
                for (int i = 0; i < 5; i++)
                {
                    float z = -.33f + i * .164f;
                    Line(p + P(-.407f,.032f,z),p + P(-.139f+.014f*i,.031f,z+.038f),.016f,tone);
                    Line(p + P(.409f,.034f,z),p + P(.123f+.013f*i,.032f,z+.021f),.016f,Rust);
                }
            }

            private void RewindBench(Vector3 p)
            {
                if (TryNativeScenicProp(p, "RewindBench", "ChildhoodIISpecialArt/RewindBenchLooseTape/RewindBenchNative",
                    "ChildhoodIFurniture/TapeEditingConsole/FP_TapeEditingConsole",
                    "ChildhoodIISpecialArt/RewindBenchLooseTape/FP_RewindBench_WornWalnut",
                    "ChildhoodIISpecialArt/RewindBenchLooseTape/FP_RewindBench_PaintedMetal",
                    "ChildhoodIISpecialArt/RewindBenchLooseTape/FP_RewindBench_BrushedAlloy",
                    "ChildhoodIISpecialArt/RewindBenchLooseTape/FP_RewindBench_OxideRed",
                    "ChildhoodIISpecialArt/RewindBenchLooseTape/FP_RewindBench_FadedInk",
                    "ChildhoodIISpecialArt/RewindBenchLooseTape/FP_RewindBench_OldIvory",
                    "ChildhoodIISpecialArt/RewindBenchLooseTape/FP_RewindBench_Bakelite",
                    "ChildhoodIISpecialArt/RewindBenchLooseTape/FP_RewindBench_OldMagneticTape"))
                {
                    InstallScenicBody(p, "RewindBench", RewindBody);
                    return;
                }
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
                InstallScenicBody(p, "RewindBench", RewindBody);
            }

            private void LooseTape(Vector3 p)
            {
                if (TryNativeScenicProp(p, "LooseTape", "ChildhoodIISpecialArt/RewindBenchLooseTape/LooseTapeNative",
                    "ChildhoodIISpecialArt/RewindBenchLooseTape/FP_RewindBench_OldMagneticTape",
                    "ChildhoodIISpecialArt/RewindBenchLooseTape/FP_RewindBench_BrushedAlloy",
                    "ChildhoodIISpecialArt/RewindBenchLooseTape/FP_RewindBench_Bakelite",
                    "ChildhoodIISpecialArt/RewindBenchLooseTape/FP_RewindBench_OldIvory",
                    "ChildhoodIISpecialArt/RewindBenchLooseTape/FP_RewindBench_FadedInk"))
                    return;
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
                if (TryNativeScenicProp(p, "QuietNook", "ChildhoodIISpecialArt/QuietNookWindowsill/QuietNookNative",
                    "ChildhoodIFurniture/LivingRoomRug/FPR_LivingRoomRug",
                    "ChildhoodIFurniture/KenneyLowBench/FPR_KenneyLowBench",
                    "ChildhoodIISpecialArt/QuietNookWindowsill/FP_QuietRoom_OatCloth",
                    "ChildhoodIISpecialArt/QuietNookWindowsill/FP_QuietRoom_OldSeam",
                    "ChildhoodIISpecialArt/QuietNookWindowsill/FP_QuietRoom_SageCloth",
                    "ChildhoodIFurniture/FoldedBlankets/FPR_FoldedBlankets",
                    "ChildhoodIFurniture/SockRabbit/FPR_SockRabbit"))
                {
                    InstallScenicBody(p, "QuietNook", QuietBenchBody);
                    return;
                }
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
                InstallScenicBody(p, "QuietNook", QuietBenchBody);
            }

            private void QuietWindowsill(Vector3 p)
            {
                if (TryNativeScenicProp(p, "QuietWindowsill", "ChildhoodIISpecialArt/QuietNookWindowsill/QuietWindowsillNative",
                    "ChildhoodIISpecialArt/QuietNookWindowsill/FP_QuietRoom_DeepTimber",
                    "ChildhoodIISpecialArt/QuietNookWindowsill/FP_QuietRoom_WornAsh",
                    "ChildhoodIISpecialArt/QuietNookWindowsill/FP_QuietRoom_DarkWindowBack",
                    "ChildhoodIISpecialArt/QuietNookWindowsill/FP_QuietRoom_FrostedGlass",
                    "ChildhoodIISpecialArt/QuietNookWindowsill/FP_QuietRoom_DullCeramic",
                    "ChildhoodIISpecialArt/QuietNookWindowsill/FP_QuietRoom_OldPaper",
                    "ChildhoodIISpecialArt/QuietNookWindowsill/FP_QuietRoom_FadedInk"))
                    return;
                Board(p+P(0,1.01f,.27f),1.24f,.83f,Ink);
                Block(p+P(-.007f,1.014f,.201f),.94f,.626f,.012f,Glass);
                Block(p+P(0f,1.007f,.186f),.040f,.65f,.015f,Ash);
                Block(p+P(.009f,1.006f,.181f),.94f,.029f,.015f,Ash);
                Block(p+P(0f,.586f,.104f),1.31f,.085f,.341f,Wood);
                Ring(p+P(.335f,.666f,.003f),Vector3.up,.078f,.021f,Bone);
                PaperSheet(p+P(-.29f,.63f,.061f),.48f,.208f,Paper,9);
            }

            private static Material floorWearMaterial;

            private void Footmark(Vector3 at, int pattern)
            {
                // These are contact-wear marks, never rods, pickups, or navigational cues.
                // Keep the old reserved positions and use a floor-multiplying material
                // which naturally follows the room's existing light and surface colours.
                var shader = Resources.Load<Shader>("ChildhoodIISpecialArt/FloorWear");
                if (!shader) return; // cosmetic only; no fallback to bright raised strips.
                if (!floorWearMaterial)
                    floorWearMaterial = new Material(shader) { name = "Childhood II floor wear", hideFlags = HideFlags.DontSave };

                var vertices = new List<Vector3>();
                var colors = new List<Color>();
                var indices = new List<int>();
                int count = 4 + pattern % 4;
                for (int i = 0; i < count; i++)
                {
                    float x = -.21f + i * .062f;
                    float z = -.16f + Mathf.Sin(i * 1.54f + tilt) * .052f;
                    Vector3 start = P(x, 0f, z);
                    float length = .08f + .036f * ((i + pattern) % 4);
                    Vector3 direction = new Vector3(.35f + .10f * Mathf.Sin(i * 2.91f + tilt), 0f, 1f).normalized;
                    Vector3 side = Vector3.Cross(Vector3.up,direction);
                    // Uneven split scratches, a feathered dark core and transparent edges.
                    Ribbon(start,direction,side,length,.009f + (i % 3) * .003f,.28f);
                    if (i % 2 == 0)
                        Ribbon(start + side*.016f + direction*.015f,direction,side,length*.58f,.005f,.17f);
                }
                var surface = new Mesh { name = "Floor wear mesh", hideFlags = HideFlags.DontSave };
                surface.SetVertices(vertices);surface.SetColors(colors);surface.SetTriangles(indices,0,true);
                var view = Stage04BossSculpt.Joint(host, "Floor wear · scuffed surface", at + P(0f,.008f,0f));
                view.gameObject.AddComponent<MeshFilter>().sharedMesh = surface;
                var renderer = view.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = floorWearMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                host.GetComponent<Stage04BossMeshLease>().Own(surface);

                void Ribbon(Vector3 start, Vector3 forward, Vector3 lateral,float length,float width,float strength)
                {
                    int first=vertices.Count;
                    // Three cross-sections with a ragged middle; feathered edges and ends.
                    float[] t={0f,.29f,.68f,1f};
                    float[] w={.20f,1f,.64f,.12f};
                    float[] a={0f,strength,strength*.76f,0f};
                    for(int j=0;j<t.Length;j++)
                    {
                        Vector3 p=start+forward*(length*t[j])+lateral*(j==2?width*.27f:0f);
                        for(int k=-1;k<=1;k++)
                        {
                            vertices.Add(p+lateral*(width*w[j]*k));
                            colors.Add(new Color(.35f,.31f,.27f,k==0?a[j]:0f));
                        }
                    }
                    for(int j=0;j<3;j++)
                    for(int k=0;k<2;k++)
                    {
                        int n=first+j*3+k;
                        indices.Add(n);indices.Add(n+3);indices.Add(n+1);
                        indices.Add(n+1);indices.Add(n+3);indices.Add(n+4);
                    }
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
