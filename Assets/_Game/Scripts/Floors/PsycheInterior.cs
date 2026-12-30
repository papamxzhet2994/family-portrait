using FamilyPortrait.Audio;
using FamilyPortrait.Childhood;
using UnityEngine;
using static FamilyPortrait.Childhood.Stage04BossSculpt;

namespace FamilyPortrait.Floors
{
    internal sealed class PsycheInterior : MonoBehaviour
    {
        internal const float Reach = 1.48f;

        internal sealed class Offer
        {
            internal readonly CatalogPickup Item;
            internal readonly int Health, Coins;
            internal readonly string Prompt;
            private readonly string maskedPrompt;

            internal string PreviewPrompt(FloorSession floor) =>
                FloorModifierIcons.Conceal(floor, Item.ItemId) ? maskedPrompt : Prompt;

            internal Offer(CatalogPickup item, bool paid, int index)
            {
                Item = item;
                Health = paid && index == 0 ? 1 : 0;
                Coins = paid && index == 1 ? 4 : 0;
                string price = Health > 0 ? $"−{Health} макс. ОЗ" : $"−{Coins} мон.";
                maskedPrompt = paid ? $"Неизвестный предмет · {price}" : "Взять неизвестный предмет";
                Prompt = paid ? $"{item.ItemName} · {price}" : $"Взять «{item.ItemName}»";
            }
        }

        private sealed class Station
        {
            internal Transform Anchor, Moving, Model, Tape;
            internal Offer Offer;
            internal Light Lamp;
        }

        private readonly Station[] stations = new Station[2];
        private bool warm,polishSecondFloor,preciseBodies;
        internal bool UsesPreciseBodies => preciseBodies;
        private float age = 2f, acceptedAt = -1f;
        private Station chosen;
        private AudioClip arrival;

        internal bool HasOffer => stations[0]?.Offer != null || stations[1]?.Offer != null;

        internal static PsycheInterior Build(Transform parent, ChildhoodIISpecialRoomKind kind,
            Vector3? first, Vector3? second, bool solid, Vector2 size, bool polishSecondFloor, bool preciseBodies)
        {
            var root = Joint(parent, "Childhood recollection", Vector3.zero);
            root.gameObject.AddComponent<Stage04BossMeshLease>();
            var art = root.gameObject.AddComponent<PsycheInterior>();
            art.warm = kind == ChildhoodIISpecialRoomKind.Consolation;
            art.polishSecondFloor = polishSecondFloor;
            art.preciseBodies = solid && polishSecondFloor && preciseBodies;
            art.DressRoom(size);
            if (first.HasValue) art.MakeStation(0, first.Value, solid);
            if (second.HasValue) art.MakeStation(1, second.Value, solid);
            if (first.HasValue && second.HasValue)
                art.Connect(first.Value, second.Value);
            return art;
        }

        internal void Present(CatalogPickup first, CatalogPickup second, bool firstVisit)
        {
            age = firstVisit ? 0f : Mathf.Max(age, 2f);
            for (int i = 0; i < stations.Length; i++)
            {
                var station = stations[i];
                var item = i == 0 ? first : second;
                if (station == null || station.Offer?.Item == item)
                    continue;
                if (station.Model != null) Destroy(station.Model.gameObject);
                station.Offer = item == null ? null : new Offer(item, !warm, i);
                if (item == null) continue;
                var pivot = station.Model = Joint(station.Anchor, item.ItemId, Vector3.up);
                if (ExpansionItemCatalog.IsExpansion(item.ItemId))
                    ExpansionItemArt.Model(item.ItemId, pivot);
                else
                    RewardModelArt.TryInstall(item.ItemId, pivot);
            }
            if (firstVisit)
            {
                arrival = PsycheSound.Arrival(warm);
                Stage02Audio.Active?.TryPlayItemAccent(arrival, transform.position, warm ? .76f : .65f);
            }
            Pose();
        }

        internal Offer Nearby(Transform actor)
        {
            foreach (var station in stations)
                if (station?.Offer != null && RunPickup.Within(actor, station.Anchor.position, Reach))
                    return station.Offer;
            return null;
        }

        internal void Accept(Offer offer)
        {
            foreach (var station in stations)
            {
                if (station == null) continue;
                if (station.Offer == offer) chosen = station;
                station.Offer = null;
            }
            acceptedAt = age;
            if (!warm) Stage02Audio.Active?.PlayCassetteLatch(chosen.Anchor.position);
        }

        private void Update()
        {
            age += Time.deltaTime;
            Pose();
        }

        private void Pose()
        {
            float motion = AccessibilitySettings.EffectsIntensity;
            for (int i = 0; i < stations.Length; i++)
            {
                Station station = stations[i];
                if (station == null) continue;
                float t = Mathf.Max(0, age - i * .17f);
                float rise = Mathf.Lerp(1f, Mathf.SmoothStep(0f, 1f, t / .96f), motion);
                float breath = Mathf.Sin(2.15f * t) * motion;
                bool available = station.Offer != null;
                if (warm)
                {
                    station.Moving.localScale = new Vector3(1f, .18f + .82f * rise + .023f * breath, 1f);
                    station.Moving.localRotation = Quaternion.Euler(0, 0, breath * 1.9f);
                }
                else
                {
                    // Keep the accumulated reel angle on purchase and coast to a stop.
                    float reel = t;
                    if (acceptedAt >= 0f)
                    {
                        float elapsed = age - acceptedAt;
                        reel = Mathf.Max(0f, acceptedAt - i * .17f) + .12f * (1f - Mathf.Exp(-elapsed / .12f));
                    }
                    float wind = (i == 0 ? -1 : 1) * (480f * (1f - Mathf.Exp(-4f * reel)) +
                        32f * Mathf.Sin(19f * reel) * Mathf.Exp(-2f * reel) + (station.Model ? 18f * reel : 0f));
                    station.Moving.localRotation = Quaternion.Euler(0, motion * wind, 0);
                    station.Tape.localScale = new Vector3(1, .34f + .66f * rise + breath * .057f, 1);
                    station.Tape.localRotation = Quaternion.Euler(0, 0, 5f * breath);
                }
                station.Lamp.intensity = (.08f + .92f * rise) * (available ? 3f + breath * .32f : .52f);
                if (!station.Model || !station.Model.gameObject.activeSelf) continue;
                float gone = available ? 0f : Mathf.SmoothStep(0, 1, (age - acceptedAt) * 2.8f);
                float lift = chosen == station ? .56f : -.4f;
                station.Model.localPosition = Vector3.up * (.42f + rise * (warm ? .42f : .63f) + .043f * breath + gone * lift);
                station.Model.localScale = Vector3.one * ((1f - gone) * (1.24f + gone * .48f) * (.13f + rise * .87f));
                station.Model.localRotation = Quaternion.Euler(-14, 14f * breath, 0);
                if (gone >= 1f) station.Model.gameObject.SetActive(false);
            }
        }

        private void DressRoom(Vector2 size)
        {
            float scale = Mathf.Min(1f, (size.x - .9f) / 8.8f, (size.y - .9f) / 5.6f);
            if (scale > .5f)
            {
                var floorArt=PsycheProps.Place(transform, warm ? "Braid" : "Exposure", new(0,.006f,0), warm, 0, scale);
                if(polishSecondFloor&&warm)PsycheProps.SetStationShadows(floorArt,false);
            }
            if (size.x < 9f) return;
            for (int s = -1; s <= 1; s += 2)
                PsycheProps.Place(transform, warm ? "Garland" : "Darkroom",
                    new(s * size.x * .285f, s < 0 ? 2.45f : 2.25f, size.y * .5f - .29f), warm, 0,
                    s < 0 ? .98f : .89f);
        }

        // Actual rigid volumes measured from the authored FBX meshes. The cozy
        // quilt itself and the animated tape/film ribbon remain non-solid.
        internal static readonly Bounds RecorderBody=new(new Vector3(0,.25f,.0005f),new Vector3(2.18f,.49f,2.053f));
        private static readonly Bounds LegacyBody=new(new Vector3(0,.39f,.05f),new Vector3(1.76f,.78f,1.6f));
        internal static Bounds ChairSupport(int side)=>new(new Vector3(side*.9716f,.69f,.67f),new Vector3(.385f,1.38f,.65f));
        internal static Quaternion StationYaw(int index)=>Quaternion.Euler(0,index==0?-5f:6f,0);

        // Reserve the same exact oriented bodies the station will instantiate.
        // Legacy center bed block is preserved for consolation; only its
        // genuinely wooden side supports are added, never the floor quilt.
        internal static bool PreciseBodyBlocks(Vector3 delta,int index,ChildhoodIISpecialRoomKind kind)
        {
            bool warm=kind==ChildhoodIISpecialRoomKind.Consolation;
            if(warm&&Mathf.Abs(delta.x)<1.38f&&Mathf.Abs(delta.z)<1.36f)return true;
            Vector3 local=Quaternion.Inverse(StationYaw(index))*delta;
            const float clearance=.32f; // actual Adam radius .28 plus .04m margin
            return warm?Inside(ChairSupport(-1))||Inside(ChairSupport(1)):Inside(RecorderBody);
            bool Inside(Bounds shape)
            {
                Vector3 p=local-shape.center;
                float dx=Mathf.Max(0f,Mathf.Abs(p.x)-shape.extents.x);
                float dz=Mathf.Max(0f,Mathf.Abs(p.z)-shape.extents.z);
                return dx*dx+dz*dz<clearance*clearance;
            }
        }

        private static void AddStationBody(Transform parent,string name,Vector3 position,Bounds shape)
        {
            var body=Joint(parent,name,position);
            body.gameObject.layer=LayerMask.NameToLayer("EnvironmentSolid");
            var collider=body.gameObject.AddComponent<BoxCollider>();
            collider.center=shape.center;collider.size=shape.size;
        }

        private void MakeStation(int index, Vector3 point, bool solid)
        {
            var station = stations[index] = new Station();
            if (solid&&(!preciseBodies||warm))
                AddStationBody(transform,"Furniture",point,LegacyBody);
            var root = station.Anchor = Joint(transform, warm ? "Blanket" : "Tape spindle", point);
            bool left = index == 0;
            root.localRotation = StationYaw(index);
            if(solid&&preciseBodies)
            {
                if(warm)
                {
                    AddStationBody(root,"Rigid chair support L",Vector3.zero,ChairSupport(-1));
                    AddStationBody(root,"Rigid chair support R",Vector3.zero,ChairSupport(1));
                }
                else AddStationBody(root,"Furniture",Vector3.zero,RecorderBody);
            }
            Color tint = PsycheProps.Lamp(warm, left);
            station.Lamp = Joint(root, "Pool of light", new(0, 1.46f, .15f)).gameObject.AddComponent<Light>();
            station.Lamp.type = LightType.Point;
            station.Lamp.range = 4.7f;
            station.Lamp.color = tint;
            PsycheProps.Spill(root, new(0, .029f, .025f), new(6.52f, 5.86f), tint, .95f);
            if (warm)
            {
                var rest=PsycheProps.Place(root, "QuiltRest", Vector3.zero, true);
                station.Moving = PsycheProps.Place(root, "QuiltCanopy", Vector3.zero, true);
                if(polishSecondFloor)
                {
                    PsycheProps.SetStationShadows(rest,true);
                    PsycheProps.SetStationShadows(station.Moving,true);
                }
            }
            else
            {
                var deck=PsycheProps.Place(root, "TapeDeck", Vector3.zero, false);
                station.Moving = PsycheProps.Place(root, "TapeWheel", new(0, .543f, .061f), false);
                station.Tape = PsycheProps.Place(root, "Snarl", Vector3.zero, false, left ? -14f : 20f);
                if(polishSecondFloor)
                {
                    PsycheProps.SetStationShadows(deck,true);
                    PsycheProps.SetStationShadows(station.Moving,true);
                }
            }
            var detail = warm ? left ? "Rabbit" : "ToyTrain" : left ? "Unwound" : "Cassette";
            Vector3 at = left ? new(-.91f, .05f, -.96f) : new(.51f, .036f, -1.17f);
            var detailPart=PsycheProps.Place(root, detail, at, warm, left ? -17 : 22, left ? .83f : .78f);
            if(polishSecondFloor)
            {
                if(warm)
                {
                    if(!PsycheProps.FitApprovedConsolationToy(detailPart,root,transform))
                        Debug.LogWarning("Psyche: original toy retained at "+detail,detailPart);
                }
                // The unwound cassette includes intentionally suspended film;
                // do not cast an extra silhouette across its moving ribbons.
                else if(detail=="Cassette")PsycheProps.SetStationShadows(detailPart,true);
            }
            PsycheProps.Spill(root, new(at.x, .041f, at.z), new(left ? 2 : 2.67f, 1.48f), Color.clear, .86f);
        }

        private void Connect(Vector3 a, Vector3 b)
        {
            var mesh = new Stage04BossSculpt();
            var previous = a;
            Color dark = new(.027f, .016f, .019f);
            for (int i = 0; i <= 42; i++)
            {
                float t = i / 42f;
                var point = Vector3.Lerp(a, b, t);
                point.y = .056f;
                point.z += warm ? .38f * Mathf.Sin(t * 9f) : .39f * Mathf.Sin(t * 15f);
                if (i > 0) mesh.Rod(previous, point, .021f, .021f, dark, 6);
                if (warm && i % 3 == 1)
                    mesh.Orb(point, new(.052f,.05f,.052f), new Color(1f, .57f, .16f), 8, 5);
                previous = point;
            }
            mesh.Attach(transform, warm ? "Night lights" : "Loose cable");
        }

        private void OnDestroy()
        {
            if (arrival != null) Destroy(arrival);
        }
    }
}
