using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FamilyPortrait.Environment
{
    // One instance per authored room, without changes to the scene's ambient light.
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class RoomLightRig : MonoBehaviour
    {
        [SerializeField] private Light window;
        [SerializeField] private MeshRenderer air;
        [SerializeField] private MeshRenderer motes;
        [SerializeField] private Material notebook;
        [SerializeField] private Material timber, fittings;
        [SerializeField, Range(0,1)] private float shadowDepth = .76f;
        private Mesh relief;
        private GameObject serviceRiser;
        internal GameObject PhysicalServiceRiser => serviceRiser;
        internal static bool UsesServiceRiserPilot(string id) => id == "playroom-rabbit";
        private RoomOpening[] openings;
        private Vector4 staging;
        private static readonly int Staging = Shader.PropertyToID("_Staging");
        private static readonly int Thresholds = Shader.PropertyToID("_Thresholds");
        private static readonly int DampFinish = Shader.PropertyToID("_DampFinish");
        private static readonly int PracticalA = Shader.PropertyToID("_PracticalA");
        private static readonly int PracticalB = Shader.PropertyToID("_PracticalB");
        private static readonly int PracticalAxisA = Shader.PropertyToID("_PracticalAxisA");
        private static readonly int PracticalAxisB = Shader.PropertyToID("_PracticalAxisB");
        [SerializeField, Range(0, 1)] private float airVariation = .42f;
        private Mesh pages;

        internal void DressFloor(string id, Vector2 size, System.ReadOnlySpan<Vector4> cutouts = default)
        {
            pages = LoosePages.Build(transform,pages,notebook,id,size,cutouts);
            if (!timber || !fittings || !transform.parent) return;
            if (!relief)
            {
                var node = new GameObject("Wall returns and service lines",typeof(MeshFilter),typeof(MeshRenderer));
                node.transform.SetParent(transform,false);
                relief = new Mesh { name = "Room relief" };
                node.GetComponent<MeshFilter>().sharedMesh = relief;
                node.GetComponent<MeshRenderer>().sharedMaterials = new[] { timber, fittings };
                openings = transform.parent.GetComponentsInChildren<RoomOpening>(true);
            }
            int seed = 17;
            unchecked { foreach (char c in id) seed = seed*31+c; }
            int floor = id.StartsWith("school1-",System.StringComparison.Ordinal) ? 3 :
                id.StartsWith("ch2-",System.StringComparison.Ordinal) ? 2 : 1;
            staging = new Vector4(size.x,size.y,(seed & 255)/255f,floor);
            var serviceAsset = UsesServiceRiserPilot(id)
                ? Resources.Load<GameObject>("ChildhoodIServiceRiser/Model") : null;
            var architecture = new RoomRelief { ReplaceChildhoodServiceRiser = serviceAsset != null };
            architecture.Build(relief,size,cutouts,seed,floor);
            if (serviceAsset && architecture.ServiceRiserPosition is Vector3 position)
            {
                if (!serviceRiser)
                    serviceRiser = CreateServiceRiser(transform, serviceAsset, position);
                else
                    serviceRiser.transform.localPosition = position;
            }
            else if (serviceRiser)
                serviceRiser.SetActive(false);
            RoomFloorHistory.Build(transform,id,size,cutouts);
            RoomWallHistory.Build(transform,id,size,cutouts);
            RoomObjectHistory.Build(transform,id,size,cutouts);
            RoomFurnitureWear.Build(transform,id,size,cutouts);
            DressCinematicSurfaces(id);
            Refresh();
        }

        // Keep visual and collision proxies in a single optional group: route validation
        // can drop this prop without switching off the room's shared optical rig.
        internal static GameObject CreateServiceRiser(Transform parent, GameObject asset, Vector3 position)
        {
            var group = new GameObject("Physical service riser");
            group.layer = LayerMask.NameToLayer("EnvironmentSolid");
            group.transform.SetParent(parent,false);
            group.transform.localPosition = position;
            Instantiate(asset,group.transform,false);
            void Footprint(Vector3 center, Vector3 size)
            {
                var box = group.AddComponent<BoxCollider>();
                box.center = center;
                box.size = size;
            }
            Footprint(new Vector3(0,.1875f,.0275f),new Vector3(.56f,.375f,.47f)); // plinth
            Footprint(new Vector3(0,1.385f,.0775f),new Vector3(.44f,2.77f,.36f)); // shaft
            Footprint(new Vector3(0,1.455f,-.187f),new Vector3(.40f,.747f,.150f)); // vent front
            return group;
        }

        // Only rooms with an actual tile/wet finish receive a restrained specular
        // echo. Do not make carpets, gym boards, other arenas or dry classrooms wet.
        internal static float DampFinishFor(string id) => id switch
        {
            "ch2-missing-water" or "school1-toilets" => .90f,
            "ch2-sideways-kitchen" or "school1-medical" => .62f,
            "school1-chemistry" or "school1-canteen" or "school1-counter" => .44f,
            _ => 0f
        };

        // Authored metre positions from SchoolICompositions.py: the north pair
        // of CRTs' convex front glass, and the staff-room lamp's lower opening.
        // Both room layouts are rectangular; do not attach a ghost glow to generic
        // desk locations elsewhere. W encodes gain; axis.w selects warm tint.
        internal static void PracticalFor(string id, int index, out Vector4 point, out Vector4 axis)
        {
            point = axis = Vector4.zero;
            if (id == "school1-computer-lab")
            {
                if (index == 0)
                {
                    point = new Vector4(3.504f,1.097f,4.150f,.82f);
                    axis = new Vector4(-.156f,-.28f,-.988f,0f);
                }
                else if (index == 1)
                {
                    point = new Vector4(5.648f,1.097f,4.048f,.70f);
                    axis = new Vector4(.174f,-.28f,-.985f,0f);
                }
            }
            else if (id == "school1-staff-room" && index == 0)
            {
                point = new Vector4(-5.906f,1.125f,3.320f,.95f);
                axis = new Vector4(-.075f,-.93f,-.25f,1f);
            }
        }

        private void DressCinematicSurfaces(string id)
        {
            block ??= new MaterialPropertyBlock();
            block.SetFloat(DampFinish,DampFinishFor(id));
            PracticalFor(id,0,out var a,out var axisA);
            PracticalFor(id,1,out var b,out var axisB);
            block.SetVector(PracticalA,a);
            block.SetVector(PracticalB,b);
            block.SetVector(PracticalAxisA,axisA);
            block.SetVector(PracticalAxisB,axisB);
        }

        private Vector4 DoorLight()
        {
            Vector4 spill = default;
            if (openings == null) return spill;
            foreach (var opening in openings)
            {
                if (!opening || !opening.HasDoor || !opening.Door || !opening.Door.isActiveAndEnabled) continue;
                var p = transform.InverseTransformPoint(opening.transform.position);
                int index = Mathf.Abs(p.x)>Mathf.Abs(p.z) ? (p.x>0 ? 0 : 1) : (p.z>0 ? 2 : 3);
                spill[index] = opening.Door.LightOpening;
            }
            return spill;
        }
        [SerializeField, Range(0, 1)] private float haze = .65f;
        [SerializeField, Range(0, 1)] private float dust = .85f;
        [SerializeField] private Color bounce = new(.53f,.66f,.81f);
        [SerializeField, Min(0)] private float bouncePower = 5.5f;
        [SerializeField] private VolumeProfile childhoodIIGrade;
        [SerializeField] private VolumeProfile schoolGrade;
        private VolumeProfile originalGrade;
        private MaterialPropertyBlock block;
        private Matrix4x4 lastWindowTransform;
        private float lastWindowCone;
        private Texture lastCookie;
        // At most four immutable optical profiles, shared by room instances.
        // A prewarmed inactive room may never receive OnDestroy; avoid per-room textures.
        private static readonly Dictionary<string, Texture2D> childhoodIIDiffuseCookies = new();
        private bool projectorSet, cookieSet, childhoodWindowAligned, childhoodWindowSuppressed;
        private Vector4 windowDepth;
        private static readonly int Projector = Shader.PropertyToID("_Projector");
        private static readonly int Air = Shader.PropertyToID("_Air");
        private static readonly int AirFlow = Shader.PropertyToID("_AirFlow");
        private static readonly int WindowDepth = Shader.PropertyToID("_WindowDepth");
        private static readonly int Opening = Shader.PropertyToID("_Window");

        private static readonly int Player = Shader.PropertyToID("_PlayerFoot");
        private static readonly int Monster = Shader.PropertyToID("_MonsterFoot");
        private static readonly int Arms = Shader.PropertyToID("_Arms");
        private Mesh footprints;
        private bool schoolContactInstalled;
        private bool gameplayShadowsConfigured, stagedProjection;
        private Transform player;
        private Transform monster;
        // School reuses the already allocated Room fill as a compact, shadowless
        // safety net around Adam. Static keys continue to define the room mood.
        private bool schoolReadability;
        private Vector2 schoolReadabilitySize;
        private Light schoolReadabilityFill;
        private const float SchoolFillHeight = 3.15f;
        private const float SchoolFillRange = 7.25f;
        // A tired fluorescent circuit affects only the existing non-shadowed
        // rear rim. Gameplay keys, door lighting and the fill never fluctuate.
        private Light breathingRim;
        private float breathingBase, breathingClock;
        private uint breathingSeed;

        // Positions are authored in the standard 16 x 12 m shell. Light ranges stay in world units.
        internal void Arrange(ApartmentLook.Scheme look, Vector2 size, bool bedroom,
            ApartmentLook.NightLighting night, Light[] fixtures, bool distortedInterior = false,
            bool schoolInterior = false)
        {
            ClearAmbientBreath();
            gameplayShadowsConfigured = stagedProjection = false;
            schoolReadability = schoolInterior;
            schoolReadabilitySize = size;
            schoolReadabilityFill = null;
            Light peripheral = null;
            // School fixtures were authored as a temporary point-light substitute.
            // Do not boost them or the boss's existing reward cues before retiring
            // only the two replacement spills in ApartmentLook.ApplySchool.
            if (!schoolInterior) ArrangeFixtures(fixtures, bedroom, night);
            if (distortedInterior && !schoolInterior) SeparateInteriorFixtures(fixtures);
            Vector3 scale = new(size.x / 16, 1, size.y / 12);
            air.transform.localScale = new Vector3(size.x + .4f, 5.1f, size.y + .4f);
            motes.transform.localScale = scale;
            foreach (var source in GetComponentsInChildren<Light>(true))
            {
                if (source == window) continue;
                if (bedroom)
                {
                    source.enabled = false;
                    continue;
                }
                source.transform.localPosition = Vector3.Scale(source.transform.localPosition, scale);
                source.intensity *= look.exposure;
                source.color = Color.Lerp(source.color, look.lamp, .42f);
                if (night != null)
                    ArrangeNightLight(source, scale, look, night);
                else if (schoolInterior)
                    ArrangeSchoolLight(source, scale, look);
                else if (distortedInterior)
                    ArrangeDistortedLight(source, scale, look, false);
                else if (source.name == "Landing spill")
                {
                    source.transform.localPosition = Vector3.Scale(new Vector3(0,4.7f,-1.7f),scale);
                    source.intensity *= 1.84f;
                    source.spotAngle = 107;
                }
                else if (source.name == "Light under nursery door" || source.name == "Light across chairs")
                {
                    source.spotAngle = 104;
                    source.range = 6;
                    source.intensity *= 1.6f;
                }
                if (source.name == "Cold rim" && source.shadows == LightShadows.None && source.enabled)
                    peripheral = source;
            }
            if (!bedroom && night == null && (distortedInterior || schoolInterior) && peripheral)
            {
                breathingSeed = AmbientBreathSeed(look.room);
                if (breathingSeed != 0)
                {
                    breathingRim = peripheral;
                    breathingBase = peripheral.intensity;
                }
            }
            ArrangeWindow(look, scale, bedroom, night, distortedInterior || schoolInterior, schoolInterior);
            // Bedroom lighting also serves the album film. It switches to the gameplay
            // budget when the actual room fill is attached, never while staging a shot.
            if (!bedroom) ConfigureGameplayShadows();
            // CHII boss arenas retain their deliberately staged keys and colours,
            // but share the late-floor contrast rather than the very desaturated default.
            ArrangeGrade(schoolInterior || look.room != null && look.room.StartsWith("ch2-", System.StringComparison.Ordinal),
                schoolInterior);
        }

        private void ArrangeGrade(bool later, bool schoolInterior)
        {
            // Two immutable imported profiles are reused by every late room, so
            // no VolumeProfile/component is allocated during the run. The Volume
            // belongs to this instantiated room and is disabled/destroyed with it.
            if (!later && !originalGrade) return;
            var volume = GetComponent<Volume>();
            // Respect a custom/externally-instantiated volume instead of replacing it.
            if (!volume || volume.HasInstantiatedProfile() || !volume.sharedProfile) return;
            if (!originalGrade)
            {
                if (volume.sharedProfile.name != "Blue Hour") return;
                originalGrade = volume.sharedProfile;
            }
            if (volume.sharedProfile != originalGrade && volume.sharedProfile != childhoodIIGrade &&
                volume.sharedProfile != schoolGrade) return;
            var selected = later ? (schoolInterior ? schoolGrade : childhoodIIGrade) : originalGrade;
            if (selected) volume.sharedProfile = selected;
        }

        private void ArrangeFixtures(Light[] fixtures, bool bedroom, ApartmentLook.NightLighting night)
        {
            int lamps = 0;
            foreach (Light point in fixtures)
            {
                if (point.type != LightType.Point || point.intensity > 4f) continue;
                if (!bedroom) point.intensity *= point.range < 6f ? 1.65f : 1.12f;
                if (night == null || !point.enabled) continue;
                bool desk = bedroom && point.name == "Desk lamp · tungsten";
                if (!desk && !point.name.EndsWith(" · свет", System.StringComparison.Ordinal)) continue;
                point.intensity *= night.lamps;
                if (point.color.r > point.color.b)
                    point.color = Color.Lerp(point.color, new Color(1f, .55f, .24f), .55f);
                if (lamps < 2) SetLamp(point, lamps++, desk);
            }
        }

        private static void SeparateInteriorFixtures(Light[] fixtures)
        {
            // Some room authors placed both a reading light and the old bluish
            // reflection at virtually the same position. Keep the deliberate reading
            // accent, but do not double-light the same furnishing or consume another
            // per-object light slot. Distinct local fixtures remain intact.
            foreach (Light reflection in fixtures)
            {
                if (!reflection.enabled || reflection.type != LightType.Point ||
                    reflection.name != "Local bluish reflection") continue;
                foreach (Light reading in fixtures)
                {
                    if (!reading.enabled || reading.type != LightType.Point ||
                        reading.name != "Local reading light") continue;
                    if ((reflection.transform.position - reading.transform.position).sqrMagnitude > 1.65f * 1.65f)
                        continue;
                    reflection.enabled = false;
                    break;
                }
            }
        }

        // Preserve the authored hue families, but stop the white fill and the
        // common desaturating grade from turning blue/green/red rooms into the
        // same pale grey. Saturation is bounded, especially on the school floor.
        private static Color RicherColor(Color source, float multiplier, float extra, float ceiling)
        {
            Color.RGBToHSV(source, out float hue, out float saturation, out float value);
            return Color.HSVToRGB(hue, Mathf.Min(ceiling, saturation * multiplier + extra), value);
        }

        // A richer hue can have much lower luminance at the same numerical
        // light intensity (especially the red darkroom). Compensate in the
        // project's linear colour space, bounded to avoid overexposing any key.
        private static float BalanceColorPower(Color before, Color after)
        {
            float Luminance(Color color)
            {
                Color linear = color.linear;
                return .2126f * linear.r + .7152f * linear.g + .0722f * linear.b;
            }
            return Mathf.Clamp(Luminance(before) / Mathf.Max(.001f, Luminance(after)), .85f, 1.30f);
        }

        private static Color LateKey(ApartmentLook.Scheme look, bool schoolInterior) =>
            RicherColor(look.daylight, schoolInterior ? 1.18f : 1.22f, schoolInterior ? .045f : .07f,
                schoolInterior ? .65f : .88f);

        private static Color LateAccent(ApartmentLook.Scheme look, bool schoolInterior)
        {
            if (schoolInterior)
            {
                // Paper, food and stage rooms get a worn warm accent. Laboratories,
                // halls and washrooms retain a colder institutional fluorescent feel.
                bool warm = look.room is "school1-reading-room" or "school1-locked-library" or "school1-yearbook" or
                    "school1-principal" or "school1-canteen" or "school1-counter" or "school1-staff-room" or
                    "school1-assembly-hall";
                return RicherColor(Color.Lerp(look.lamp, new Color(1f,.70f,.42f), warm ? .42f : .18f),
                    1.12f, .035f, .65f);
            }
            // The darkroom's red window is deliberate, so give it a cool counter-key
            // rather than colouring every distorted memory with orange tungsten.
            Color opposite = look.daylight.r > look.daylight.b + .12f
                ? Color.Lerp(look.lamp, new Color(.43f,.64f,.86f), .70f)
                : Color.Lerp(look.lamp, new Color(1f,.58f,.29f), .43f);
            return RicherColor(opposite, 1.20f, .055f, .84f);
        }

        // Exact template identifiers only; the two pilot rooms share the approved
        // reading-hall direction without affecting the rest of the floor.
        internal static bool UsesSchoolPilotLook(string id) =>
            id is "school1-reading-room" or "school1-computer-lab" or "school1-gym";

        private static void ArrangeSchoolLight(Light source, Vector3 scale, ApartmentLook.Scheme look)
        {
            // The broad apartment fill used to flatten whole classrooms. Use
            // pools of light instead: separate the rear wall, the doorways and
            // the playing area. Retain all seven lights, with only the key casting shadows.
            var mood = SchoolInteriorLighting.MoodFor(look.room);
            bool passage = mood == SchoolInteriorLighting.Mood.Passage;
            bool lab = mood == SchoolInteriorLighting.Mood.Laboratory;
            bool archive = mood == SchoolInteriorLighting.Mood.Archive;
            bool hall = mood == SchoolInteriorLighting.Mood.Hall;
            bool stage = mood == SchoolInteriorLighting.Mood.Stage;
            Color key = LateKey(look, true);
            Color accent = LateAccent(look, true);
            float side = Mathf.Sign(look.source.x);

            void Pool(Vector3 from, Vector3 to, float angle, float inner, float power, float range, Color color)
            {
                Vector3 ray = Vector3.Scale(to - from, scale);
                float distance = ray.magnitude;
                float ratio = distance / Mathf.Max(.1f, (to - from).magnitude);
                source.transform.SetLocalPositionAndRotation(Vector3.Scale(from, scale), Quaternion.LookRotation(ray));
                source.spotAngle = angle;
                source.innerSpotAngle = inner;
                source.color = color;
                source.intensity = power * look.exposure * ratio * ratio;
                source.range = Mathf.Max(range, distance + 3.6f);
            }

            switch (source.name)
            {
                case "Landing spill":
                    // Rear fluorescent pool; keep the end door legible even in a long hall.
                    Pool(new(0,4.85f,1.25f), new(0,.55f,4.65f),
                        passage ? 91f : 97f, 54f, lab ? 54f : hall ? 53f : 46f,
                        11f, Color.Lerp(key, Color.white, .38f));
                    break;
                case "Floor bounce":
                    // A distinct entrance pool instead of the full-room wash.
                    Pool(new(0,4.45f,-1.45f), new(0,.45f,-4.65f), 96f, 48f,
                        passage ? 42f : hall ? 41f : 36f, 11f, Color.Lerp(accent, Color.white, .52f));
                    break;
                case "Cold rim":
                    // Graze the back wall and the tops of desks; the cool rim
                    // is still the only electrical dip, never a gameplay key.
                    Pool(new(side*2.7f,4.0f,1.85f), new(side*3.9f,1.35f,5.25f),
                        hall || stage ? 99f : 90f, 49f, stage ? 55f : lab ? 49f : 46f,
                        11f, Color.Lerp(key, Color.white, .12f));
                    break;
                case "Tungsten from hallway":
                    if (UsesSchoolPilotLook(look.room))
                    {
                        // Reuse the broad warm counter-key as one compact practical.
                        // Use the actual authored desk or visible wall luminaire (the
                        // gym format has its own metre-sized furniture and fixture).
                        Vector3 above = new(4.83f,2.38f,4.18f);
                        Vector3 desk = new(4.42f,.77f,4.05f);
                        float practicalPower = 10f;
                        if (look.room == "school1-computer-lab")
                        {
                            above = new(6.00f,2.38f,4.28f);
                            desk = new(5.85f,.77f,4.34f);
                            practicalPower = 3.2f;
                        }
                        else if (look.room == "school1-gym")
                        {
                            if (scale.x > 1.1f && scale.z > 1.1f)
                            {
                                // SchoolIRoomFormats: northern tube at (-8.25, 2.19, 7.47),
                                // the adjacent vault horse and crash mat below it.
                                above = new(-8.25f / 1.25f,2.19f,7.44f / (15.2f / 12f));
                                desk = new(-7.15f / 1.25f,.42f,5.10f / (15.2f / 12f));
                                practicalPower = 20f;
                            }
                            else
                            {
                                // Standard gym: west-wall tube and balance bench.
                                above = new(-7.65f,2.06f,-3.23f);
                                desk = new(-6.15f,.48f,-3.42f);
                                practicalPower = 13f;
                            }
                        }
                        Vector3 ray = Vector3.Scale(desk - above, scale);
                        float ratio = ray.magnitude / (desk - above).magnitude;
                        source.transform.SetLocalPositionAndRotation(Vector3.Scale(above, scale), Quaternion.LookRotation(ray));
                        source.spotAngle = 55f;
                        source.innerSpotAngle = 35f;
                        source.range = ray.magnitude + 1.35f;
                        source.color = look.room == "school1-computer-lab"
                            ? new Color(.37f,.89f,.68f)
                            : new Color(1f,.68f,.36f);
                        source.intensity = practicalPower * look.exposure * ratio * ratio;
                        source.shadows = LightShadows.None;
                        break;
                    }
                    // Warm reflected door/reading lamp; in the laboratory use
                    // the colder, slightly green practical instead.
                    Pool(new(-side*6.2f,3.65f,-4.75f),
                        new(-side*(archive ? 3.3f : 2.0f),.65f,stage ? 1.15f : -.6f),
                        stage ? 57f : archive ? 61f : 67f, archive ? 39f : 43f,
                        stage ? 118f : archive ? 112f : lab ? 86f : passage ? 78f : 99f,
                        15f, accent);
                    source.shadowStrength = .80f;
                    break;
                case "Light under nursery door":
                case "Light across chairs":
                    float edge = source.name == "Light under nursery door" ? -1f : 1f;
                    // Offset the source towards the camera to light desk fronts.
                    Pool(new(edge*5.35f,4.15f,-1.28f), new(edge*6.1f,.68f,.84f),
                        113f, 68f, passage ? 40f : 38f, 10.5f,
                        Color.Lerp(edge == side ? key : accent, Color.white, .45f));
                    break;
            }
        }

        private static void ArrangeDistortedLight(Light source, Vector3 scale, ApartmentLook.Scheme look, bool schoolInterior)
        {
            // Reuse the seven authored lights: two shadow-casting keys, broad
            // readable floor fill and low-power accents at all four entrances.
            // Aim both ends after scaling so corridor variants retain the same intent.
            void Aim(Vector3 from, Vector3 to, float angle, float inner)
            {
                source.transform.SetLocalPositionAndRotation(Vector3.Scale(from, scale),
                    Quaternion.LookRotation(Vector3.Scale(to-from, scale)));
                source.spotAngle = angle;
                source.innerSpotAngle = inner;
            }

            float side = Mathf.Sign(look.source.x);
            Color key = LateKey(look, schoolInterior);
            Color accent = LateAccent(look, schoolInterior);
            switch (source.name)
            {
                case "Landing spill":
                    Aim(new(0,4.8f,.2f), new(0,.15f,1.8f), 110, 67);
                    source.color = Color.Lerp(look.lamp, Color.white, schoolInterior ? .40f : .34f);
                    source.intensity *= .90f * BalanceColorPower(Color.Lerp(look.lamp, Color.white, .56f), source.color);
                    break;
                case "Floor bounce":
                    Aim(new(0,4.2f,-.8f), new(0,.15f,-2.5f), 100, 60);
                    Color previousBounce = schoolInterior ? Color.Lerp(look.lamp, Color.white, .44f) : source.color;
                    source.color = Color.Lerp(look.lamp, Color.white, .32f);
                    source.intensity *= .82f * BalanceColorPower(previousBounce, source.color);
                    break;
                case "Cold rim":
                    // Graze the visible rear wall and front faces of furniture,
                    // rather than spending this rim entirely on the arena floor.
                    Aim(new(side*1.5f,4.3f,3.0f), new(side*3.3f,1.0f,4.4f), 103, 59);
                    source.color = Color.Lerp(key, Color.white, .18f);
                    source.intensity *= .92f * BalanceColorPower(Color.Lerp(look.daylight, Color.white, .22f), source.color);
                    break;
                case "Tungsten from hallway":
                    Aim(new(-side*6.4f,4f,-5.15f), new(-side*2.7f,.45f,-1.15f), 74, 36);
                    Color previousAccent = schoolInterior
                        ? Color.Lerp(look.lamp, new Color(.86f,.91f,.80f), .20f)
                        : Color.Lerp(look.lamp, new Color(1f,.70f,.45f), .38f);
                    source.color = accent;
                    source.intensity *= (schoolInterior ? .96f : .98f) * BalanceColorPower(previousAccent, accent);
                    source.shadowStrength = schoolInterior ? .88f : .91f;
                    break;
                case "Light under nursery door":
                case "Light across chairs":
                    float edge = source.name == "Light under nursery door" ? -1f : 1f;
                    Aim(new(edge*7.4f,3.8f,-.4f), new(edge*5.5f,.3f,.2f), 100, 58);
                    source.color = Color.Lerp(edge == side ? key : accent, Color.white, .33f);
                    source.range = 8f;
                    source.intensity = (schoolInterior ? 27f : 27.5f) * look.exposure *
                        BalanceColorPower(Color.Lerp(edge == side ? look.daylight : look.lamp, Color.white, .42f), source.color);
                    break;
            }
        }

        private static void ArrangeNightLight(Light source, Vector3 scale, ApartmentLook.Scheme look,
            ApartmentLook.NightLighting night)
        {
            void Aim(Vector3 from, Vector3 to, float angle, float inner)
            {
                source.transform.SetLocalPositionAndRotation(Vector3.Scale(from, scale),
                    Quaternion.LookRotation(Vector3.Scale(to-from, scale)));
                source.spotAngle = angle;
                source.innerSpotAngle = inner;
            }

            float side = Mathf.Sign(look.source.x);
            switch (source.name)
            {
                case "Landing spill":
                    Aim(new(0,4.3f,.6f), new(0,1.2f,5.8f), 91, 24);
                    source.intensity *= 1.8f * night.ceilingFill;
                    break;
                case "Floor bounce":
                    source.intensity *= night.ceilingFill;
                    break;
                case "Cold rim":
                    source.color = Color.Lerp(look.daylight, new Color(.35f,.7f,1f), .6f);
                    Aim(new(1.7f*side,4.2f,5.6f), new(0,1.3f,1.9f), 105, 35);
                    source.intensity *= .77f;
                    break;
                case "Tungsten from hallway":
                    // A low cross-light keeps the warm side legible without a second shadow map.
                    Aim(new(-6.1f*side,3.5f,-5.5f), new(-2.7f*side,.6f,-.8f), 64, 29);
                    source.color = Color.Lerp(look.lamp, new Color(1f,.51f,.21f), .68f);
                    source.shadowStrength = .92f;
                    source.intensity *= 1.1f;
                    break;
                case "Light under nursery door":
                case "Light across chairs":
                    // Graze both side entrances, where the main cone falls off.
                    float edge = Mathf.Sign(source.transform.localPosition.x);
                    Aim(new(edge*8.6f,3.15f,-1.3f), new(edge*5.2f,.75f,.5f), 112, 47);
                    source.color = edge == side ? look.daylight : look.lamp;
                    source.range = 9;
                    source.intensity = 27 * look.exposure;
                    break;
            }
        }

        private void ArrangeWindow(ApartmentLook.Scheme look, Vector3 scale, bool bedroom,
            ApartmentLook.NightLighting night, bool distortedInterior, bool schoolInterior)
        {
            Vector3 origin = Vector3.Scale(look.source, scale);
            Vector3 focus = Vector3.Scale(new Vector3(look.focus.x,.24f,look.focus.y), scale);
            if (night != null && !bedroom)
            {
                origin.y *= .88f;
                origin.z += 1.3f * scale.z;
                focus.x *= .55f;
                focus.z += .75f * scale.z;
            }
            window.transform.SetLocalPositionAndRotation(origin,Quaternion.LookRotation(focus-origin));
            window.cookie = look.window;
            if (distortedInterior && !schoolInterior &&
                CreateChildhoodIIDiffuseCookie(look.room, look.window) is Texture2D diffuse && diffuse)
                window.cookie = diffuse;
            float distance = (origin-focus).magnitude;
            window.range = bedroom ? 7 : Mathf.Max(20, distance + 9);
            bounce = Color.Lerp(look.daylight, Color.white, .18f);
            bouncePower *= look.exposure;
            if (schoolInterior)
            {
                // Correct the original projected irradiance for stretched rooms,
                // but use focused school-specific shafts and a restrained fill.
                var mood = SchoolInteriorLighting.MoodFor(look.room);
                var (power, angle, fill, atmosphere) = mood switch
                {
                    SchoolInteriorLighting.Mood.Passage => (420f, 54f, 4.65f, .86f),
                    SchoolInteriorLighting.Mood.Classroom => (435f, 57f, 5.0f, .84f),
                    SchoolInteriorLighting.Mood.Laboratory => (400f, 55f, 4.9f, .73f),
                    SchoolInteriorLighting.Mood.Archive => (405f, 52f, 4.55f, .91f),
                    SchoolInteriorLighting.Mood.Hall => (455f, 59f, 5.3f, .82f),
                    SchoolInteriorLighting.Mood.Stage => (460f, 52f, 4.75f, .98f),
                    _ => (395f, 54f, 4.65f, .81f)
                };
                // The three approved pilot rooms dim the real spot and projector
                // together. Keep the gym's wider beam and lab's different mood;
                // adjust the relative cone rather than forcing identical windows.
                if (UsesSchoolPilotLook(look.room))
                {
                    power *= .70f;
                    angle -= 8f;
                    // Relative to the existing pilot. RefreshProjector follows this
                    // same intensity and cookie for the shafts above the floor.
                    if (look.room is "school1-computer-lab" or "school1-gym")
                        power *= .78f * .80f;
                }
                float referenceDistance = (look.source - new Vector3(look.focus.x,.24f,look.focus.y)).magnitude;
                float ratio = distance / Mathf.Max(.1f, referenceDistance);
                window.color = LateKey(look, true);
                window.intensity = power * look.exposure * ratio * ratio *
                    BalanceColorPower(look.daylight, window.color);
                window.spotAngle = angle;
                window.innerSpotAngle = angle * .67f;
                window.shadowStrength = .86f;
                shadeStrength = .49f;
                haze *= atmosphere * look.exposure * .83f;
                dust *= .55f;
                shaftScale = 1f / Mathf.Max(.01f, ratio * ratio);
                bounce = Color.Lerp(window.color, Color.white, .50f);
                bouncePower = fill;
                block ??= new MaterialPropertyBlock();
                block.SetColor(Shaft, window.color.linear);
                block.SetVector("_NightTint", window.color.linear);
                windowDepth = new Vector4(.72f,
                    1f / Mathf.Max(1f, distance), Mathf.Sign(origin.x), 0);
                return;
            }
            if (distortedInterior)
            {
                // The old fixed 318 power made the same motif far brighter in
                // narrow corridors than in great rooms. Preserve the authored
                // standard-room irradiance at the actual focus, for every format.
                Vector3 referenceFocus = new(look.focus.x,.24f,look.focus.y);
                float referenceDistance = (look.source-referenceFocus).magnitude;
                float ratio = distance / Mathf.Max(.1f, referenceDistance);
                window.color = LateKey(look, schoolInterior);
                window.intensity = (schoolInterior ? 350f : 355f) * look.exposure * ratio * ratio *
                    BalanceColorPower(look.daylight, window.color);
                window.spotAngle = 62f;
                window.innerSpotAngle = 42f;
                window.shadowStrength = schoolInterior ? .93f : .95f;
                // Keep the volumetric key visible without flattening the textured
                // models, and retain the neutral component of gameplay floor fill.
                haze *= (schoolInterior ? .78f : .86f) * look.exposure;
                dust *= schoolInterior ? .68f : .72f;
                shaftScale = 1f / Mathf.Max(.01f, ratio * ratio);
                bounce = Color.Lerp(window.color, Color.white, schoolInterior ? .34f : .30f);
                bouncePower *= (schoolInterior ? 1.12f : 1f) *
                    BalanceColorPower(Color.Lerp(look.daylight, Color.white, .42f), bounce);
                // Both later floors need a correctly-tinted volume rather than
                // DustInLight's fixed apartment-corner orange glow.
                block ??= new MaterialPropertyBlock();
                block.SetColor(Shaft, window.color.linear);
                block.SetVector("_NightTint", window.color.linear);
                windowDepth = new Vector4(schoolInterior ? .58f : .68f,
                    1f / Mathf.Max(1f, distance), Mathf.Sign(origin.x), 0);
                return;
            }
            if (night == null)
            {
                window.color = look.daylight;
                window.intensity = (bedroom ? 28f : 318f) * look.exposure;
                haze *= bedroom ? .24f : look.exposure;
                dust *= bedroom ? .12f : .78f;
                return;
            }
            // Compensate inverse-square falloff when the shell is stretched or narrowed.
            window.intensity = distance * distance * (bedroom ? 4.4f : 3.55f) * look.exposure * night.moonlight;
            window.color = Color.Lerp(look.daylight, new Color(.27f,.72f,1f), .58f);
            window.shadowStrength = .96f;
            window.spotAngle = bedroom ? 69 : 57;
            window.innerSpotAngle = .64f * window.spotAngle;
            haze *= night.scattering * (bedroom ? 1f : 1.12f);
            dust *= bedroom ? .21f : .72f;
            shaftScale = (bedroom ? 53f : 48f) / Mathf.Max(1f,distance * distance);
            block ??= new MaterialPropertyBlock();
            block.SetColor(Shaft, window.color.linear);
            block.SetVector("_NightTint", window.color.linear);
            windowDepth = new Vector4(night.windowDepth * (bedroom ? .44f : 1f),
                1f / Mathf.Max(1f, distance), Mathf.Sign(origin.x), 0);
        }

        // Scoped, unstructured optical wash: no fake muntins or shutter bars.
        // Match the source linear RGB/alpha mean, measured from the original
        // 512x512 import sources, instead of replacing their transmission with
        // white light or changing the authored spotlight power and colour.
        private static Texture2D CreateChildhoodIIDiffuseCookie(string roomId, Texture2D source)
        {
            if (!source) return null;
            (float mean, float xRadius, float yRadius, float xOffset, float yOffset, string original) profile =
                roomId switch
                {
                    "ch2-linen-canyon" => (.1878757f, .60f, .56f, -.075f, .055f, "Landing grille"),
                    "ch2-static-archive" => (.1187594f, .50f, .44f, .065f, -.035f, "Broken shutters"),
                    "ch2-faded-projection" => (.0484957f, .56f, .48f, .045f, .02f, "Light through door"),
                    "ch2-negative-darkroom" => (.0484957f, .56f, .48f, -.045f, -.02f, "Light through door"),
                    _ => default
                };
            // If a later art pass swaps the scheme's authored source, do not
            // silently override that choice with an outdated calibration.
            if (profile.mean <= 0f || source.name != profile.original)
                return null;

            if (childhoodIIDiffuseCookies.TryGetValue(roomId, out var cached) && cached)
                return cached;

            const int size = 96;
            var weights = new float[size * size];
            float total = 0f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) * 2f / size - 1f;
                float v = (y + .5f) * 2f / size - 1f;
                float p = (u - profile.xOffset) / profile.xRadius;
                float q = (v - profile.yOffset) / profile.yRadius;
                float radiusSquared = p * p + q * q;
                float weight = Mathf.Exp(-radiusSquared * radiusSquared) * (1f + .12f*u - .06f*v);
                weights[y * size + x] = weight;
                total += weight;
            }
            float amplitude = profile.mean * weights.Length / total;
            var pixels = new Color32[weights.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte c = (byte)Mathf.RoundToInt(Mathf.Clamp01(weights[i] * amplitude) * 255f);
                pixels[i] = new Color32(c,c,c,c);
            }
            var cookie = new Texture2D(size,size,TextureFormat.RGBA32,true,true)
            {
                name = "Childhood II diffuse key · " + roomId,
                hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector | HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            cookie.SetPixels32(pixels);
            cookie.Apply(true,false);
            childhoodIIDiffuseCookies[roomId] = cookie;
            return cookie;
        }

        private void SetLamp(Light point, int index, bool desk)
        {
            // The authored point sits in front of the shade to avoid self-shadowing.
            Vector3 bulb = point.transform.position + point.transform.forward * (desk ? 0f : .26f);
            block ??= new MaterialPropertyBlock();
            block.SetVector(index == 0 ? "_LampA" : "_LampB",
                new Vector4(bulb.x, bulb.y, bulb.z, point.intensity * .18f));
            block.SetColor(index == 0 ? "_LampColorA" : "_LampColorB", point.color.linear);
        }

        // One batch of soft footprints. Only static, grounded furniture contributes.
        internal void GroundFurniture(Transform room, MeshRenderer[] surfaces, Material shade, bool compactToys = false) =>
            GroundFurnitureCore(room, surfaces, shade, default, compactToys);

        internal void GroundShapedFurniture(Transform room, MeshRenderer[] surfaces, Material shade,
            System.ReadOnlySpan<Vector4> cutouts, bool compactToys = false) =>
            GroundFurnitureCore(room, surfaces, shade, cutouts, compactToys);

        private void GroundFurnitureCore(Transform room, MeshRenderer[] surfaces, Material shade,
            System.ReadOnlySpan<Vector4> cutouts, bool compactToys)
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            foreach (var surface in surfaces)
            {
                if (!surface.enabled || surface.name.StartsWith("Door", System.StringComparison.Ordinal)) continue;
                Transform part = surface.transform;
                while (part != room && part.gameObject.activeSelf) part = part.parent;
                if (part != room) continue;
                Bounds b = surface.bounds;
                Vector3 worldCenter = b.center;
                Vector3 p = transform.InverseTransformPoint(worldCenter);
                Vector3 size = b.size;
                Vector2? toyHalf = null;
                if (compactToys && IsSmallToy(surface.transform, room))
                {
                    // Fit small toys to actual near-floor vertices, not padded furniture bounds.
                    // Tabletop/pinned/suspended toys cannot paint unrelated spots on the floor.
                    if (!TrySmallToyGround(surface, room, out worldCenter, out Vector2 half)) continue;
                    p = transform.InverseTransformPoint(worldCenter);
                    toyHalf = half;
                }
                else if (p.y-size.y*.5f > .15f || p.y < .13f || size.y < .28f ||
                    size.x < .32f || size.z < .30f || Mathf.Max(size.x,size.z) > 4.3f) continue;
                if (!cutouts.IsEmpty)
                {
                    AppendShapedContact(room, worldCenter, size, cutouts, vertices, uv, triangles, toyHalf);
                    continue;
                }
                p.y = .008f;
                Vector3 x = Vector3.right*(toyHalf?.x ?? (.55f*size.x+.16f));
                Vector3 z = Vector3.forward*(toyHalf?.y ?? (.55f*size.z+.16f));
                int start = vertices.Count;
                vertices.Add(p-x-z); vertices.Add(p+x-z); vertices.Add(p-x+z); vertices.Add(p+x+z);
                uv.Add(new(-1,-1)); uv.Add(new(1,-1)); uv.Add(new(-1,1)); uv.Add(new(1,1));
                triangles.Add(start); triangles.Add(start+2); triangles.Add(start+1);
                triangles.Add(start+1); triangles.Add(start+2); triangles.Add(start+3);
            }
            if (vertices.Count == 0) return;
            footprints = new Mesh { name = "Furniture footprints" };
            footprints.SetVertices(vertices);
            footprints.SetUVs(0,uv);
            footprints.SetTriangles(triangles,0);
            var plane = new GameObject("Furniture contact", typeof(MeshFilter),typeof(MeshRenderer));
            plane.transform.SetParent(transform,false);
            plane.GetComponent<MeshFilter>().sharedMesh = footprints;
            var renderer = plane.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = shade;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static bool IsSmallToy(Transform part, Transform room)
        {
            for (Transform current = part; current && current != room; current = current.parent)
                if (current.name is "Split toy block" or "One toy left on the landing" or
                    "Rag rabbit fallen over" or "Truck whose wheels don't touch" or
                    "Left behind at the rug" or "Face to the wall" or
                    "Toy on the high table" or "Birthday toy under the frame") return true;
            return false;
        }

        private static bool TrySmallToyGround(MeshRenderer surface, Transform room,
            out Vector3 worldCenter, out Vector2 half)
        {
            worldCenter = default;
            half = default;
            MeshFilter filter = surface.GetComponent<MeshFilter>();
            // An unreadable inherited toy keeps real lighting rather than a guessed floor pad.
            if (!filter || !filter.sharedMesh || !filter.sharedMesh.isReadable) return false;
            Vector3[] source = filter.sharedMesh.vertices;
            if (source.Length == 0) return false;
            Matrix4x4 toRoom = room.worldToLocalMatrix * surface.transform.localToWorldMatrix;
            float bottom = float.PositiveInfinity;
            foreach (Vector3 v in source) bottom = Mathf.Min(bottom, toRoom.MultiplyPoint3x4(v).y);
            if (bottom < -.025f || bottom > .045f) return false;
            Vector2 min = new(float.PositiveInfinity,float.PositiveInfinity);
            Vector2 max = new(float.NegativeInfinity,float.NegativeInfinity);
            foreach (Vector3 v in source)
            {
                Vector3 q = toRoom.MultiplyPoint3x4(v);
                if (q.y > bottom + .035f) continue;
                Vector2 contact = new(q.x,q.z);
                min = Vector2.Min(min,contact);
                max = Vector2.Max(max,contact);
            }
            Vector2 midpoint = (min+max)*.5f;
            Vector2 extent = (max-min)*.5f;
            half = new(Mathf.Clamp(extent.x+.035f,.055f,.24f),Mathf.Clamp(extent.y+.035f,.055f,.24f));
            worldCenter = room.TransformPoint(new(midpoint.x,.008f,midpoint.y));
            return true;
        }

        // Preserve the original footprint UV gradient but remove the pieces
        // over corner voids. The standard apartment path is byte-for-byte the
        // same as before; only the four opted-in shape variants use clipping.
        private void AppendShapedContact(Transform room, Vector3 worldCenter, Vector3 size,
            System.ReadOnlySpan<Vector4> cutouts, List<Vector3> vertices, List<Vector2> uv, List<int> triangles, Vector2? halfSize = null)
        {
            Vector3 p = room.InverseTransformPoint(worldCenter);
            float hx = halfSize?.x ?? (.55f * size.x + .16f), hz = halfSize?.y ?? (.55f * size.z + .16f);
            float loX = Mathf.Max(p.x-hx, -8f), hiX = Mathf.Min(p.x+hx, 8f);
            float loZ = Mathf.Max(p.z-hz, -6f), hiZ = Mathf.Min(p.z+hz, 6f);
            if (hiX <= loX || hiZ <= loZ) return;
            var xs = new List<float> { loX, hiX };
            var zs = new List<float> { loZ, hiZ };
            foreach (Vector4 cut in cutouts)
            {
                AddBoundary(xs, cut.x, loX, hiX);
                AddBoundary(xs, cut.z, loX, hiX);
                AddBoundary(zs, cut.y, loZ, hiZ);
                AddBoundary(zs, cut.w, loZ, hiZ);
            }
            xs.Sort(); zs.Sort();
            Matrix4x4 toRig = transform.worldToLocalMatrix * room.localToWorldMatrix;
            for (int i=1; i<xs.Count; i++)
            for (int j=1; j<zs.Count; j++)
            {
                float a=xs[i-1], b=xs[i], c=zs[j-1], d=zs[j];
                if (FamilyPortrait.Floors.RoomTemplate.IsShapeVoid(new Vector3((a+b)*.5f,0f,(c+d)*.5f), cutouts))
                    continue;
                int start=vertices.Count;
                Add(a,c); Add(b,c); Add(a,d); Add(b,d);
                triangles.Add(start); triangles.Add(start+2); triangles.Add(start+1);
                triangles.Add(start+1); triangles.Add(start+2); triangles.Add(start+3);
            }
            static void AddBoundary(List<float> positions, float value, float lo, float hi)
            {
                if (value > lo && value < hi && !positions.Contains(value)) positions.Add(value);
            }
            void Add(float x,float z)
            {
                vertices.Add(toRig.MultiplyPoint3x4(new Vector3(x,.008f,z)));
                uv.Add(new Vector2((x-p.x)/hx,(z-p.z)/hz));
            }
        }

        internal void GroundSchoolFurniture(Transform room, Material shade)
        {
            // Warmup builds the same room rig as immediate entry. Reapplying
            // its fill or grade must not duplicate the mesh or material.
            if (schoolContactInstalled || !shade) return;
            Mesh authored = SchoolContactGrounding.Find(room);
            if (!authored) return; // A missing cosmetic asset never blocks gameplay.
            schoolContactInstalled = true;
            var plane = new GameObject("School furniture contact", typeof(MeshFilter), typeof(MeshRenderer));
            // Vertices are in room-local coordinates. Keep that world pose
            // even if a future optical rig is offset from the room origin.
            plane.transform.SetParent(room, false);
            plane.transform.SetParent(transform, true);
            plane.GetComponent<MeshFilter>().sharedMesh = authored;
            var renderer = plane.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = shade;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var contact = new MaterialPropertyBlock();
            contact.SetFloat("_ContactOpacity", .60f);
            renderer.SetPropertyBlock(contact);
        }

        private void OnDestroy()
        {
            Release(footprints);
            Release(pages);
            Release(relief);

            static void Release(Mesh mesh)
            {
                if (!mesh) return;
                if (Application.isPlaying) Destroy(mesh);
                else DestroyImmediate(mesh);
            }
        }

        // Gameplay owns only one additional-light shadow map. Keep the existing
        // window beam as the dominant key and leave its warm counter-key, practicals,
        // rear rim and actor fill unshadowed. This avoids stacking hard occlusion on
        // combat paths. PC already supports soft additional-light shadows; Mobile
        // keeps its separate shadowless additional-light pipeline. No quality asset is
        // mutated here, and the original cinematic projection/prefab is untouched.
        private void ConfigureGameplayShadows()
        {
            if (gameplayShadowsConfigured || stagedProjection || !window || !window.enabled || window.type != LightType.Spot)
                return;
            foreach (var source in GetComponentsInChildren<Light>(true))
                if (source != window) source.shadows = LightShadows.None;
            window.shadows = LightShadows.Soft;
            window.shadowStrength = Mathf.Clamp(window.shadowStrength, .78f, .90f);
            // The PC pipeline defaults (.1/.5) detach the shadow from small feet
            // and desk legs. A modest local bias reduction anchors the key without
            // changing the shadow settings of any other room light or cinematic.
            window.shadowBias = .075f;
            window.shadowNormalBias = .30f;
            window.GetUniversalAdditionalLightData().usePipelineSettings = false;
            gameplayShadowsConfigured = true;
        }

        public void ConfigureFill(Light fill, Transform hero)
        {
            player = hero;
            var boss = transform.parent ? transform.parent.GetComponentInChildren<Enemies.BigMouth>(true) : null;
            monster = boss ? boss.transform : null;
            if (!fill) return;
            ConfigureGameplayShadows();
            fill.color = bounce;
            fill.intensity = bouncePower;
            schoolReadabilityFill = null;
            if (!schoolReadability || fill.type != LightType.Point || fill.shadows != LightShadows.None) return;
            schoolReadabilityFill = fill;
            // Reuse an existing light within the mobile per-object budget.
            // A lower, smaller point provides a
            // usable value floor close to actors, not a higher ambient exposure.
            fill.range = SchoolFillRange;
            fill.transform.localPosition = new Vector3(.3f, SchoolFillHeight, -.6f);
            UpdateSchoolReadabilityFill();
        }

        private void UpdateSchoolReadabilityFill()
        {
            if (!schoolReadabilityFill || !schoolReadabilityFill.enabled ||
                schoolReadabilityFill.shadows != LightShadows.None || !player ||
                !player.gameObject.activeInHierarchy) return;
            // The fill is parented to the actual room root, not to the moving
            // hero. A prewarmed or retiring room must not chase Adam into the
            // next room. The local X/Z bounds also support enlarged school formats.
            var anchor = schoolReadabilityFill.transform.parent;
            if (!anchor) return;
            Vector3 local = anchor.InverseTransformPoint(player.position);
            Vector2 half = schoolReadabilitySize * .5f;
            if (Mathf.Abs(local.x) > half.x || Mathf.Abs(local.z) > half.y ||
                local.y < -1f || local.y > 4f) return;
            Vector3 target = new Vector3(local.x, SchoolFillHeight, local.z);
            if ((schoolReadabilityFill.transform.localPosition - target).sqrMagnitude > .0004f)
                schoolReadabilityFill.transform.localPosition = target;
        }

        // The film reuses the room projector on smaller sets. Its clock also drives dust while scrubbing.
        private float filmClock = -1;
        private float shaftScale = 1;
        private float shadeStrength = .78f;
        private static readonly int Shade = Shader.PropertyToID("_Shade");
        private static readonly int Shaft = Shader.PropertyToID("_Shaft");

        internal void StageProjection(Vector3 size, Vector3 source, Vector3 target, Color key,
            Texture2D mask, float power, float cone)
        {
            ClearAmbientBreath();
            stagedProjection = true;
            gameplayShadowsConfigured = false;
            schoolReadability = false;
            schoolReadabilityFill = null;
            foreach (var light in GetComponentsInChildren<Light>(true))
                if (light != window) light.enabled = false;
            window.shadows = LightShadows.None;
            window.transform.SetLocalPositionAndRotation(source,Quaternion.LookRotation(target-source));
            window.range = (source-target).magnitude+3;
            window.intensity = power;
            window.color = key;
            window.spotAngle = cone;
            window.innerSpotAngle = .48f * cone;
            window.cookie = mask;
            air.transform.localPosition = Vector3.up*(.5f*size.y-.1f);
            air.transform.localScale = size;
            motes.transform.localScale = new Vector3(size.x/16f,size.y/5f,size.z/12f);
            haze = .52f;
            dust = .15f;
            shaftScale = 1080f / power;
            block ??= new MaterialPropertyBlock();
            block.SetColor(Shaft, key * .78f);
            block.SetVector("_NightTint", new Vector4(key.r,key.g,key.b,1));
            // These sets have their own proportions, walls and camera paths.
            pages = LoosePages.Build(transform,pages,notebook,mask ? mask.name : "Film",
                new Vector2(size.x,size.z),default);
            shadeStrength = .45f;
        }

        private static readonly int FirstWick = Shader.PropertyToID("_FirstWick");
        private static readonly int SecondWick = Shader.PropertyToID("_SecondWick");

        internal void Candlelight(Vector3 a, Vector3 b, float power)
        {
            block ??= new MaterialPropertyBlock();
            block.SetVector(FirstWick, new Vector4(a.x,a.y,a.z,power));
            block.SetVector(SecondWick, new Vector4(b.x,b.y,b.z,power));
        }

        internal void FilmTime(float clock)
        {
            filmClock = clock;
            if (clock >= 0f) RestoreAmbientBreath();
            if (isActiveAndEnabled) Refresh();
        }

        private void OnEnable()
        {
            block ??= new MaterialPropertyBlock();
            Refresh();
        }

        private void LateUpdate()
        {
            if (filmClock < 0)
            {
                Refresh();
                UpdateAmbientBreath();
                if (Application.IsPlaying(gameObject)) UpdateSchoolReadabilityFill();
            }
        }

        // Stable art-only allowlist: unusual electrical/memory interiors, not
        // every room and never a boss arena. No seed or gameplay RNG is consumed.
        internal static uint AmbientBreathSeed(string id)
        {
            if (id is not ("ch2-television-tide" or "ch2-stretched-hall" or "ch2-negative-darkroom" or
                "school1-long-corridor" or "school1-returning-corridor" or
                "school1-computer-lab" or "school1-chemistry")) return 0;
            uint seed = 2166136261u;
            unchecked { foreach (char c in id) seed = (seed ^ c) * 16777619u; }
            return seed == 0 ? 1u : seed;
        }

        private static float BreathUnit(uint seed)
        {
            unchecked
            {
                seed ^= seed >> 16;
                seed *= 0x7feb352du;
                seed ^= seed >> 15;
                seed *= 0x846ca68bu;
                seed ^= seed >> 16;
            }
            return (seed >> 8) * (1f / 16777216f);
        }

        // One broad, smooth sag in a long interval, with varying depth and
        // duration. Zero slope at both ends, no flashing, no rise above baseline.
        internal static float AmbientBreathMultiplier(uint seed, float elapsed, float effects)
        {
            if (seed == 0 || effects <= 0f) return 1f;
            float period = 14f + 6f * BreathUnit(seed);
            float start = 6f + 5f * BreathUnit(seed ^ 0x5ca7a1edu);
            float time = elapsed - start;
            if (time < 0f) return 1f;
            int cycle = Mathf.FloorToInt(time / period);
            float phase = time - cycle * period;
            uint variation = unchecked(seed + (uint)cycle * 0x9e3779b9u);
            float duration = .8f + .6f * BreathUnit(variation ^ 0x68b332b9u);
            if (phase >= duration) return 1f;
            float dip = Mathf.Sin(Mathf.PI * phase / duration);
            float depth = .06f + .06f * BreathUnit(variation ^ 0xb5e1b995u);
            return 1f - depth * dip * dip * Mathf.Clamp01(effects);
        }

        private void UpdateAmbientBreath()
        {
            if (!breathingRim || breathingSeed == 0 || !Application.IsPlaying(gameObject)) return;
            float effects = AccessibilitySettings.EffectsIntensity;
            if (breathingRim.shadows != LightShadows.None)
            {
                // A custom rig that enables shadow casting opts out entirely.
                // Never write to its now-shadowed light.
                ClearAmbientBreath();
                return;
            }
            if (!breathingRim.enabled || Time.timeScale <= 0f || effects <= 0f)
            {
                RestoreAmbientBreath();
                return;
            }
            breathingClock += Mathf.Min(Time.deltaTime, .05f);
            float power = breathingBase * AmbientBreathMultiplier(breathingSeed, breathingClock, effects);
            // During the long rests there are no Light updates at all. The
            // sole writes during a dip affect only this shadowless source.
            if (Mathf.Abs(breathingRim.intensity - power) > .0001f)
                breathingRim.intensity = power;
        }

        private void RestoreAmbientBreath()
        {
            breathingClock = 0f;
            if (breathingRim && breathingRim.shadows == LightShadows.None &&
                Mathf.Abs(breathingRim.intensity - breathingBase) > .0001f)
                breathingRim.intensity = breathingBase;
        }

        private void ClearAmbientBreath()
        {
            RestoreAmbientBreath();
            breathingRim = null;
            breathingSeed = 0;
        }

        private void OnDisable()
        {
            // An unvisited/prewarmed/paused or revisited room starts stable.
            RestoreAmbientBreath();
        }

        private static Vector4 Foot(Transform actor)
        {
            if (!actor || !actor.gameObject.activeInHierarchy) return Vector4.zero;
            Vector3 position = actor.position;
            return new Vector4(position.x, position.y, position.z, 1);
        }

        // A room's window usually does not move after dressing. Snapshot actual
        // engine values rather than using Transform.hasChanged (other components may
        // also read it, and editor scrubbing can change a parent, angle or cookie).
        // The procedural decor has real glazed openings, but the original
        // lighting recipe was authored before the actual placement of those
        // sets. Its side-wall key could therefore cast light through a bookcase.
        // Use the nearest visible sash, not the old guessed position. Both the
        // Unity spot and the optical projector follow the same transform.
        internal void AlignChildhoodWindow(Transform room, Vector2 size, bool requirePhysicalAperture = true)
        {
            if (!window || childhoodWindowAligned || !room) return;
            Transform chosen = null;
            bool smallSash = false;
            float best = float.PositiveInfinity;
            // Keep the established courtyard alignment when a real pane is installed.
            foreach (Transform candidate in room.GetComponentsInChildren<Transform>(true))
            {
                if (candidate.name != ChildhoodWindowView.PaneName ||
                    !VisibleAperture(candidate, room)) continue;
                float distance = (candidate.parent.TransformPoint(new Vector3(0, ChildhoodWindowView.CenterY, ChildhoodWindowView.FaceZ))
                    - window.transform.position).sqrMagnitude;
                if (distance < best) { best = distance; chosen = candidate.parent; }
            }
            // Even if optional courtyard glass cannot be installed, an authored
            // Port/Teal sash is still a real window. Sonya also has a smaller
            // original Stage04 glazed sash; use its actual fitted anchor.
            if (!chosen)
            {
                foreach (Transform candidate in room.GetComponentsInChildren<Transform>(true))
                {
                    bool legacySash = candidate.name == "SashWindow";
                    bool frame = candidate.name is "Port velvet" or "Port velvet(Clone)" or
                        "Teal velvet" or "Teal velvet(Clone)";
                    if ((!legacySash && !frame) || !VisibleAperture(candidate, room)) continue;
                    Transform anchor = legacySash ? candidate.parent : candidate;
                    Vector3 center = legacySash ? new Vector3(0,.62f,-.058f) :
                        new Vector3(0, ChildhoodWindowView.CenterY, ChildhoodWindowView.FaceZ);
                    float distance = (anchor.TransformPoint(center) - window.transform.position).sqrMagnitude;
                    // Prefer a broad real window when both are available; the
                    // small legacy sash is a fallback, not an additional key.
                    if (chosen && !smallSash && legacySash) continue;
                    if ((chosen && smallSash && !legacySash) || distance < best)
                    {
                        best = distance;
                        smallSash = legacySash;
                        chosen = anchor;
                    }
                }
            }
            if (!chosen)
            {
                // Deliberately staged boss keys are not a claim about a domestic
                // window. Ordinary first-floor rooms require an actual opening.
                if (!requirePhysicalAperture) return;
                childhoodWindowAligned = childhoodWindowSuppressed = true;
                window.enabled = false;
                Refresh();
                return;
            }
            childhoodWindowAligned = true;
            Vector3 old = room.InverseTransformPoint(window.transform.position);
            Vector3 oldDirection = room.InverseTransformDirection(window.transform.forward);
            float oldDistance = Mathf.Max(1f, (old.y - .24f) / Mathf.Max(.12f, -oldDirection.y));
            // The light starts on the inside of the actual upper pane, not
            // outside a side wall or somewhere above the ceiling.
            Vector3 source = chosen.TransformPoint(smallSash ? new Vector3(0,.92f,-.168f) :
                new Vector3(0, ChildhoodWindowView.CenterY + .47f, ChildhoodWindowView.FaceZ - .11f));
            Vector3 local = room.InverseTransformPoint(source);
            Vector3 focus = room.TransformPoint(new Vector3(local.x * .60f, .24f,
                size.y * .5f - Mathf.Min(5.1f, size.y * .42f)));
            float newDistance = Mathf.Max(1f, Vector3.Distance(source, focus));
            float ratio = newDistance / oldDistance;
            window.transform.SetPositionAndRotation(source, Quaternion.LookRotation(focus - source));
            window.intensity *= ratio * ratio;
            shaftScale /= Mathf.Max(.01f, ratio * ratio);
            window.range = newDistance + 5.2f;
            window.spotAngle = smallSash ? 42f : 65f;
            window.innerSpotAngle = smallSash ? 27f : 43f;
            block ??= new MaterialPropertyBlock();
            Vector4 depth = windowDepth;
            depth.y = 1f / newDistance;
            depth.z = Mathf.Sign(local.x);
            // The real glass opening has finite width. In the optical volume
            // allow scattering immediately inside it rather than fading in
            // metres away from the aperture like the old imaginary key.
            block.SetVector("_PhysicalWindow", new Vector4(smallSash ? .34f : 1.12f, .65f, 0, 0));
            windowDepth = depth;
            projectorSet = false;
            Refresh();
        }

        private static bool VisibleAperture(Transform candidate, Transform room)
        {
            foreach (var renderer in candidate.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.enabled || renderer.forceRenderingOff ||
                    !renderer.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) continue;
                Transform ancestor = renderer.transform;
                while (ancestor && ancestor != room && ancestor.gameObject.activeSelf)
                    ancestor = ancestor.parent;
                if (ancestor == room) return true;
            }
            return false;
        }

        private void RefreshProjector()
        {
            Matrix4x4 current = window.transform.worldToLocalMatrix;
            float cone = window.spotAngle;
            if (!projectorSet || !current.Equals(lastWindowTransform) || cone != lastWindowCone)
            {
                float lens = .5f / Mathf.Tan(cone * Mathf.Deg2Rad * .5f);
                block.SetMatrix(Projector, Matrix4x4.Scale(new Vector3(lens,lens,1)) * current);
                lastWindowTransform = current;
                lastWindowCone = cone;
                projectorSet = true;
            }

            Texture cookie = window.cookie;
            if (!cookie) cookie = null;
            if (!cookieSet || !ReferenceEquals(lastCookie, cookie))
            {
                block.SetTexture(Opening, cookie ? cookie : Texture2D.whiteTexture);
                lastCookie = cookie;
                cookieSet = true;
            }
        }

        private void Refresh()
        {
            if (!air || !motes || !window) return;
            // Inactive rooms can be dressed without OnEnable ever running
            // (including the EditMode authoring/collision checks).
            block ??= new MaterialPropertyBlock();
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            float density = Application.IsPlaying(gameObject) ? AccessibilitySettings.EffectsIntensity : 1f;
            air.enabled = pipeline && pipeline.supportsCameraDepthTexture;
            motes.enabled = density * dust > .001f;
            RefreshProjector();
            float clock = filmClock < 0 ? Time.time : filmClock;
            // Suppress only the unsupported window projection (including its
            // independent blue wall haze). Retain ambient fog, contact shadows,
            // lamp pools, doorway spill and dust driven by the real practicals.
            block.SetVector(WindowDepth, childhoodWindowSuppressed ? Vector4.zero : windowDepth);
            block.SetVector(AirFlow, new Vector4(airVariation,window.range,
                air.enabled ? 1f : 0f, !childhoodWindowSuppressed && window.isActiveAndEnabled ? 1f : 0f));
            block.SetVector(Air, new Vector4(clock, density * haze, density * dust,
                childhoodWindowSuppressed ? 0f : window.intensity * shaftScale / 390f));
            block.SetFloat(Shade, shadeStrength);
            if (air.enabled)
            {
                block.SetVector(Staging,staging);
                block.SetVector(Thresholds,DoorLight());
                block.SetFloat("_ShadowDepth",shadowDepth*density);
                block.SetVector(Player, Foot(player));
                block.SetVector(Monster, Foot(monster));
                if (monster)
                {
                    // The model has shoulder bones only. Project the base of its stance onto the rug.
                    Vector3 front = monster.position + monster.forward * 1.24f;
                    Vector3 reach = monster.right * 1.32f;
                    Vector3 left = front - reach, right = front + reach;
                    block.SetVector(Arms, new Vector4(left.x, left.z, right.x, right.z));
                }
                air.SetPropertyBlock(block);
            }
            if (motes.enabled) motes.SetPropertyBlock(block);
        }
    }
}
