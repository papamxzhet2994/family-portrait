using System.Linq;
using Unity.Profiling;
using System;
using System.Collections.Generic;
using FamilyPortrait.Characters;
using FamilyPortrait.Childhood;
using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using FamilyPortrait.Environment;
using FamilyPortrait.Progression;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    [DisallowMultipleComponent]
    public sealed partial class FloorSession : MonoBehaviour
    {
        public enum Visit { Unvisited, Visited, Active, Cleared }

        private sealed class RoomInstance
        {
            public GameObject Root;
            public Stage02Room Combat;
            public EncounterSpace SpawnSpace;
            public List<HazardSite> PreparedHazardSites;
            public RunPickup Reward, Bonus;
            public Transform ClearResource;
            public Difficulty.DifficultyDefinition.ClearReward ClearResourceKind;
            public bool ClearResourceTaken;
            public ActiveItemPickup ActivePickup;
            public bool ParanoiaSeen;
            public int ActivePickupState;
            public string MemoryLossSlot;
            public CurseMirror Mirror;
            public QuietRoomProp QuietProp;
            public ChildhoodTelephone Telephone;
            public WardrobeStash Stash;
            public List<SecretPassage> SecretPassages;
            public List<RouteFixture> RouteFixtures;
            public bool RouteDangerCleared, RouteTrialWon, RouteEventUsed;
            public PsycheInterior Psyche;
            public bool SpecialUsed;
            public string SpecialTradedAway;
            public Vector3? SpecialActionPoint;
            public Vector3 SpecialOfferPoint;
            public ToyChest ToyChest;
            public OldPhotoAlbum Album;
            public CassetteAmplifier Amplifier;
            public ChildhoodTelevision[] Televisions = Array.Empty<ChildhoodTelevision>();
            public ChildhoodIIHazard[] Hazards = Array.Empty<ChildhoodIIHazard>();
            public ChildhoodIIHazard AmbushTrigger;
            public Func<Stage02Enemy[]> HazardEnemies;
            public int HazardStartEnemyCount;
            public bool ShiftingHazards;
            public readonly RoomOpening[] Openings = new RoomOpening[4];
            public Visit State;
            public int CheckpointEntry = -1;
            public readonly HashSet<string> TakenCheckpointSlots = new(StringComparer.Ordinal);
        }

        [SerializeField] private FloorConfiguration configuration;
        [SerializeField] private ApartmentLook apartmentLook;
        [SerializeField] private GameObject bedroom;
        [SerializeField] private Transform bedroomExit;
        [SerializeField] private Stage02Enemy[] enemyPrefabs;
        private Stage02Enemy[] secondEnemyPrefabs;

        private Vector2 CellSpacing => roomFormatVersion == 0 ? new Vector2(18f, 14f) : new Vector2(22f, 17.8f);
        private static readonly ProfilerMarker BeginSample = new("FP.Floor.Begin");
        private static readonly ProfilerMarker EnterSample = new("FP.Floor.EnterRoom");
        private static readonly ProfilerMarker CreateSample = new("FP.Floor.CreateRoom");
        private const float EntryCooldown = .24f;

        private RoomInstance[] instances;
        private EnemyEncounter.Plan[] encounterPlans;
        private RoomInstance retiring;
        private Stage02Run run;
        private GameplayHeroMotor motor;
        private ProjectilePool shots;
        private BrokenMicrophone rewardSource;
        private ItemRewardCatalog catalog;
        private int bonusCombatId = -1, stashRoomId = -1;
        private BreakableTarget crateSource;
        private Vector3 origin;
        private float enterAfter;

        public FloorLayout Layout { get; private set; }
        public FloorRoom Current { get; private set; }
        public bool IsComplete { get; private set; }
        internal Stage02Room CurrentRoomComponent => Current == null ? null : instances[Current.Id]?.Combat;
        internal bool IsSecondFloor { get; private set; }
        internal bool IsThirdFloor { get; private set; }
        private bool IsChildhoodStart => !IsSecondFloor && !IsThirdFloor;
        internal int OriginalSeed { get; private set; }
        public RunPickup CurrentReward
        {
            get
            {
                if (Current == null)
                    return null;
                RoomInstance room = instances[Current.Id];
                var first = room?.Reward;
                var second = room?.Bonus;
                if (first == null || !first.gameObject.activeInHierarchy)
                    return second != null && second.gameObject.activeInHierarchy ? second : null;
                if (second == null || !second.gameObject.activeInHierarchy)
                    return first;
                Vector3 thePlayer = motor.transform.position;
                float firstDistance = Vector3.ProjectOnPlane(first.transform.position - thePlayer, Vector3.up).sqrMagnitude;
                float secondDistance = Vector3.ProjectOnPlane(second.transform.position - thePlayer, Vector3.up).sqrMagnitude;
                return firstDistance <= secondDistance ? first : second;
            }
        }
        internal bool CanStartChallenge =>
            Current?.Kind == RoomKind.Challenge && instances[Current.Id]?.Combat.CanStartChallenge(motor.transform) == true;

        internal bool TryStartChallenge()
        {
            if (!CanStartChallenge)
                return false;
            RoomInstance entry = instances[Current.Id];
            if (!entry.Combat.StartChallenge(run.Player))
                return false;
            entry.State = Visit.Active;
            Changed?.Invoke();
            return true;
        }

        internal string NearbyBargain
        {
            get
            {
                if (Current?.Kind != RoomKind.Curse || instances[Current.Id] is not RoomInstance entry ||
                    entry.Bonus == null || entry.Mirror?.CanReach(run.Player.transform) != true)
                    return null;
                string title = entry.Bonus is CatalogPickup item && FloorModifierIcons.Conceal(this, item.ItemId)
                    ? "Неизвестный предмет" : null;
                var curse = MirrorCurse();
                string warning = curse != null ? $"\n+ {curse.Title}" : null;
                return entry.Mirror?.Offer(run.Player, entry.Bonus, title, warning);
            }
        }

        internal bool TryAcceptBargain()
        {
            if (Current?.Kind != RoomKind.Curse)
                return false;
            RoomInstance entry = instances[Current.Id];
            if (entry?.Mirror == null || entry.Bonus is not CatalogPickup prize ||
                run.Player.OwnsItem(prize.ItemId) || !entry.Mirror.TryPay(run.Player))
                return false;

            prize.gameObject.SetActive(true);
            Changed?.Invoke();
            return true;
        }

        internal string NearbyQuietAction
        {
            get
            {
                string action = Current != null ? instances[Current.Id]?.QuietProp?.NearbyAction(run.Player) : null;
                return action != null && Current.Kind == RoomKind.Event &&
                    FloorModifierRules.ActiveCurse(ActiveModifiers) != FloorModifier.None
                    ? action + " · снять проклятие" : action;
            }
        }

        internal bool CanAnswerTelephone
        {
            get
            {
                if (Current?.Kind != RoomKind.Sonya || instances[Current.Id] is not RoomInstance room ||
                    room.State == Visit.Active || room.Telephone?.IsNearby(run.Player) != true)
                    return false;

                return NearbyQuietAction == null ||
                    room.Telephone.DistanceSquared(motor.transform.position) <
                    room.QuietProp.DistanceSquared(motor.transform.position);
            }
        }

        internal bool TryAnswerTelephone() =>
            CanAnswerTelephone && instances[Current.Id].Telephone.Answer(run.Player);

        internal bool CanTakeWardrobeStash =>
            Current?.Id == stashRoomId && instances[Current.Id] is RoomInstance room &&
            room.State == Visit.Cleared && room.Stash?.IsNearby(run.Player) == true;

        internal float TakeWardrobeStash() =>
            CanTakeWardrobeStash ? instances[Current.Id].Stash.Take(run.Player) : 0f;

        internal string NearbyToyChest => Current?.Kind == RoomKind.Combat &&
            instances[Current.Id] is RoomInstance room && room.State == Visit.Cleared
                ? room.ToyChest?.NearbyAction(run.Player) : null;

        internal ToyChest.Outcome TryOpenToyChest(out float restored)
        {
            restored = 0f;
            return NearbyToyChest != null ?
                instances[Current.Id].ToyChest.Use(run.Player, out restored) : ToyChest.Outcome.None;
        }

        internal bool CanReadPhotoAlbum => Current != null &&
            instances[Current.Id] is RoomInstance room &&
            (room.State == Visit.Cleared || Current.Kind == RoomKind.Treasure && room.State != Visit.Active) &&
            room.Album?.IsNearby(run.Player) == true;

        internal bool TryReadPhotoAlbum() =>
            CanReadPhotoAlbum && instances[Current.Id].Album.Open(run.Player);

        internal bool CanPowerCassette =>
            Current?.Kind == RoomKind.Combat && instances[Current.Id] is RoomInstance room &&
            room.State == Visit.Active && room.Amplifier?.IsNearby(run.Player) == true;

        internal bool TryPowerCassette(out Vector3 position)
        {
            position = default;
            if (!CanPowerCassette)
                return false;
            CassetteAmplifier amplifier = instances[Current.Id].Amplifier;
            amplifier.SetPowered(true);
            run.Player.RoomAmplifierOn = true;
            position = amplifier.Position;
            return true;
        }

        internal bool CanHearCassette =>
            Current?.Kind == RoomKind.Combat && instances[Current.Id] is RoomInstance room &&
            room.State == Visit.Cleared && room.Amplifier?.CanHearMemory(run.Player) == true;

        internal bool TryHearCassette(out Vector3 position)
        {
            position = default;
            if (!CanHearCassette)
                return false;
            CassetteAmplifier amplifier = instances[Current.Id].Amplifier;
            amplifier.MarkMemoryHeard();
            position = amplifier.Position;
            return true;
        }

        internal void SilenceCassette()
        {
            if (Current != null)
                instances[Current.Id]?.Amplifier?.SetPowered(false);
            run.Player.RoomAmplifierOn = false;
        }

        internal bool TryUseQuietProp(out string title, out string body)
        {
            title = body = string.Empty;
            return Current != null && instances[Current.Id]?.QuietProp is QuietRoomProp prop &&
                prop.Use(run.Player, out title, out body);
        }

        internal bool IsRareRoomReward(CatalogPickup pickup) => catalog?.IsRarePassive(pickup) == true;

        internal void TookRoomReward(RunPickup pickup)
        {
            if (Current?.Kind == RoomKind.Choice && instances[Current.Id] is RoomInstance entry)
            {
                if (pickup == entry.Reward && entry.Bonus != null)
                    entry.Bonus.gameObject.SetActive(false);
                else if (pickup == entry.Bonus && entry.Reward != null)
                    entry.Reward.gameObject.SetActive(false);
                entry.State = Visit.Cleared;
            }
            if (Current != null)
                RememberCheckpointReward(instances[Current.Id], pickup);
            Changed?.Invoke();
        }

        internal ChildhoodTelevision NearbyTelevision(Vector3 position)
        {
            if (Current == null || instances[Current.Id] is not RoomInstance room || room.State == Visit.Active)
                return null;

            float nearest = float.PositiveInfinity;
            ChildhoodTelevision best = null;
            foreach (var television in room.Televisions)
            {
                if (television == null || !television.InRange(position, out float distance) || distance >= nearest)
                    continue;
                best = television;
                nearest = distance;
            }
            return best;
        }

        public event Action Changed;

        public Visit Status(FloorRoom room) => instances[room.Id]?.State ?? Visit.Unvisited;

        public bool HasUnclaimedReward(FloorRoom room)
        {
            if (room == null || instances == null)
                return false;
            RoomInstance entry = instances[room.Id];
            if (entry == null)
                return SpecialKind(room) == ChildhoodIISpecialRoomKind.None &&
                    (room.Kind == RoomKind.Treasure || room.Kind == RoomKind.Choice) && IsVisible(room) &&
                    (rewardSource != null || catalog != null && catalog.Ready);
            return entry.ActivePickup != null && entry.ActivePickup.gameObject.activeSelf ||
                IsUntaken(entry.Reward) || IsUntaken(entry.Bonus) ||
                !entry.SpecialUsed && entry.SpecialActionPoint.HasValue &&
                    (entry.Psyche != null && entry.Psyche.HasOffer || HasSpecialCombatReserve(entry, SpecialKind(room))) ||
                entry.Combat.Boss?.Cleared == true && IsUntaken(entry.Combat.Boss.Reward);
        }

        // activeSelf remains true for an untaken pickup while its room root is unloaded from view.
        private static bool IsUntaken(RunPickup pickup) => pickup != null && pickup.gameObject.activeSelf;

        private ChildhoodBossUnlocks bossUnlocks;

        private bool AvailableBoss(RoomTemplate template) => challenge != null
            ? challenge.AllowsBoss(template.Identifier) : bossUnlocks.Allows(template);

        internal ChildhoodIISpecialRoomKind CurrentSpecialRoom => SpecialKind(Current);

        public bool IsVisible(FloorRoom room)
        {
            if (HideRouteRoom(room))
                return false;
            if (IsHiddenWing(room))
                return revealedSecrets.Contains(room.Id);
            if (Status(room) != Visit.Unvisited)
                return true;
            for (int i = 0; i < 4; i++)
                if (Layout.TryGetNeighbor(room, FloorGrid.Direction(i), out var adjacent) &&
                    RouteStyle(room, FloorGrid.Direction(i)) != RouteMapStyle.Hidden && Status(adjacent) != Visit.Unvisited)
                    return true;
            return false;
        }

        internal bool Begin(Stage02Run owner, Stage02Room start, GameplayHeroMotor hero,
            ProjectilePool pool, BrokenMicrophone reward, GameObject extension, RunSnapshot handoff = null,
            FloorConfiguration campaignConfiguration = null, int campaignFloor = 0)
        {
            using var sample = BeginSample.Auto();
            IsSecondFloor = campaignFloor == 1;
            IsThirdFloor = campaignFloor == 2;
            if (!IsChildhoodStart)
            {
                if (campaignConfiguration == null)
                    return false;
                configuration = campaignConfiguration;
            }
            if (configuration == null || bedroom == null || bedroomExit == null ||
                enemyPrefabs == null || enemyPrefabs.Length == 0 || hero == null)
                return false;

            if (IsSecondFloor)
            {
                var stageTwo=Resources.Load<ChildhoodIIEnemyRoster>(ChildhoodIIEnemyRoster.ResourcePath);
                secondEnemyPrefabs=stageTwo?.Prefabs;
                if (secondEnemyPrefabs == null || secondEnemyPrefabs.Length != 6)
                    return false;
                var identities=new HashSet<Stage02Enemy.Archetype>();
                foreach(var template in secondEnemyPrefabs)
                    if(template==null || template.EnemyType<Stage02Enemy.Archetype.Puppet ||
                        template.EnemyType>Stage02Enemy.Archetype.BrokenDoll || !identities.Add(template.EnemyType))
                        return false;
            }

            if (!PrepareChallengeFloor(owner.Challenge))
                return false;
            difficulty = owner.DifficultyRules;
            replayRecipe = owner.ReplayRecipe;
            int seed = handoff != null
                ? IsThirdFloor ? ChildhoodCampaign.ThirdSeed(handoff.RootSeed) : ChildhoodCampaign.SecondSeed(handoff.RootSeed)
                :
                replayRecipe?.seed ?? pendingCheckpoint?.seed ??
                (challenge != null ? owner.ChallengeSeed : FloorGenerator.NewSeed());
            bossUnlocks = ChildhoodBossPool.FromProgress(ProfileProgress.Awarded("big_mouth"),
                ProfileProgress.Awarded("trial"));
#if UNITY_EDITOR
            if (gameObject.scene.name == ChildhoodBossPool.PreviewSceneName)
            {
                int previewRoll = UnityEditor.SessionState.GetInt(ChildhoodBossPool.PreviewOverrideKey, -1);
                UnityEditor.SessionState.EraseInt(ChildhoodBossPool.PreviewOverrideKey);
                if (previewRoll >= 0)
                    bossUnlocks = (ChildhoodBossUnlocks)previewRoll;
            }

            if ((IsChildhoodStart || gameObject.scene.name == ChildhoodBossPool.PreviewSceneName) &&
                replayRecipe == null && challenge == null && pendingCheckpoint == null &&
                UnityEditor.SessionState.GetBool("FamilyPortrait.FloorPreview.HasSeed", false))
            {
                seed = UnityEditor.SessionState.GetInt("FamilyPortrait.FloorPreview.Seed", seed);
                UnityEditor.SessionState.EraseBool("FamilyPortrait.FloorPreview.HasSeed");
            }
#endif
            PrepareModifiers(seed, handoff);
            routeVersion = replayRecipe?.routeVersion ?? pendingCheckpoint?.routeVersion ?? FloorRoutePlan.CurrentVersion;
#if UNITY_EDITOR
            if (IsChildhoodStart && replayRecipe == null && challenge == null && pendingCheckpoint == null &&
                UnityEditor.SessionState.GetBool(RoomFormatPlan.PreviewLegacyKey, false))
                routeVersion = 0;
#endif
            try
            {
                Layout = replayRecipe != null ? GenerateReplayLayout(configuration, seed) :
                    GenerateCheckedLayout(configuration, seed, handoff?.boss?.templateId);
                if (Layout == null)
                    return false;
                specialRoomVersion = IsSecondFloor
                    ? pendingCheckpoint?.specialRoomVersion ?? ChildhoodIISpecialRoomPlan.CurrentVersion : 0;
                Layout = Layout.WithChildhoodIISpecialRooms(specialRoomVersion);
                if (replayRecipe != null && !string.IsNullOrEmpty(replayRecipe.layoutSignature))
                {
                    EnsureLayoutIdentity();
                    if (!string.Equals(replayRecipe.layoutSignature, checkpointSignature, StringComparison.Ordinal))
                    {
                        Layout = null;
                        return false;
                    }
                }
            }
            catch (FloorGenerationException exception)
            {
                Debug.LogError(exception.Message, this);
                return false;
            }

            run = owner;
            roomFormatVersion = replayRecipe?.roomFormatVersion ??
                pendingCheckpoint?.roomFormatVersion ?? RoomFormatPlan.CampaignVersion(IsThirdFloor,
                    challenge != null, handoff?.roomFormatVersion);
#if UNITY_EDITOR
            if (IsChildhoodStart && replayRecipe == null && challenge == null && pendingCheckpoint == null &&
                UnityEditor.SessionState.GetBool(RoomFormatPlan.PreviewLegacyKey, false))
            {
                UnityEditor.SessionState.EraseBool(RoomFormatPlan.PreviewLegacyKey);
                roomFormatVersion = 0;
            }
#endif
            roomFormats = RoomFormatPlan.Select(Layout, roomFormatVersion);
            hazardVersion = IsSecondFloor ? pendingCheckpoint?.hazardVersion ?? CurrentHazardVersion : 0;
            encounterVersion = IsThirdFloor || challenge != null || roomFormatVersion == 0 ? 0 :
                IsSecondFloor
                    ? pendingCheckpoint?.encounterVersion ??
                        (replayRecipe != null ? SecondFloorReplayVersion(replayRecipe.encounterVersion) :
                            SecondFloorHandoffVersion(handoff?.encounterVersion))
                    : replayRecipe?.encounterVersion ?? pendingCheckpoint?.encounterVersion ??
                        handoff?.encounterVersion ?? EnemyEncounter.CurrentProceduralVersion;
#if UNITY_EDITOR
            if (gameObject.scene.name == ChildhoodBossPool.PreviewSceneName)
            {
                const string key = "FamilyPortrait.FloorPreview.EncounterVersion";
                int previewVersion = UnityEditor.SessionState.GetInt(key, -1);
                UnityEditor.SessionState.EraseInt(key);
                if (IsChildhoodStart && replayRecipe == null && challenge == null && pendingCheckpoint == null &&
                    roomFormatVersion != 0 && previewVersion >= 0 && previewVersion <= EnemyEncounter.CurrentProceduralVersion)
                    encounterVersion = previewVersion;
            }
#endif
            if (IsSecondFloor && encounterVersion >= EnemyEncounter.ChildhoodIIProceduralVersion)
                LoadSecondMinorEnemies();
            if (IsChildhoodStart && encounterVersion >= 2)
                LoadMinorEnemies();
            // Model/strike assets are independent of the encounter recipe. Keep the
            // saved/challenge roster and all pressure/balance gates below unchanged.
            refreshedFirstFloorArt = IsSecondFloor || IsChildhoodStart
                ? Resources.LoadAll<GameObject>("ChildhoodIClassic")
                    .Select(prefab => prefab.GetComponent<Stage02Enemy>()).Where(enemy => enemy != null).ToArray()
                : null;
            // School borrows only the refreshed mesh/rig; its combat recipe stays legacy.
            schoolMockeryArt = IsThirdFloor
                ? Resources.Load<GameObject>("SchoolI/Enemies/Mockery")?.GetComponent<Stage02Enemy>()
                : null;
            encounterPlans = MakeEncounterPlans(FloorModifier.None, 0);
#if UNITY_EDITOR
            // The editor lazily resolves imported material and animation references
            // on first use. Resolve only the planned roster while the floor is loading.
            var preparedArt = new HashSet<Stage02Enemy>();
            foreach (var room in Layout.Rooms)
            {
                var encounter = encounterPlans[room.Id];
                if (encounter == null) continue;
                foreach (var kind in encounter.Roster)
                {
                    var prefab = FindRoomEnemy(room.Template.Identifier, kind);
                    if (prefab && preparedArt.Add(prefab))
                        prefab.ResolvePreviewArt();
                }
            }
#endif
            if (IsChildhoodStart || IsSecondFloor)
                foreach (var encounter in encounterPlans)
                    if (encounter != null)
                        foreach (var kind in encounter.Roster)
                            if (IsChildhoodStart || Stage02Enemy.IsSecondFloorGuest(kind))
                                Stage02Enemy.PrepareLegacyFoley(kind);
            PrepareStableHazardLayout();
            OriginalSeed = handoff?.RootSeed ?? pendingCheckpoint?.RootSeed ?? seed;
            run.Player.SetRunSeed(OriginalSeed);
            motor = hero;
            shots = pool;
            rewardSource = reward;
            stashRoomId = SelectStashRoom();
            if (stashRoomId >= 0 && RouteRoll(Layout.Rooms[stashRoomId], 0xD60E42DBu) % 100u >= (TacticalEncounter ? difficulty.TacticalWardrobeChance : difficulty.WardrobeChance))
                stashRoomId = -1;
            catalog = Resources.Load<ItemRewardCatalog>(ItemRewardCatalog.ResourcePath);
            if (catalog != null && catalog.Ready)
            {
                // Pick the first combat node by depth, then by stable room ID.
                FloorRoom earliest = null;
                foreach (FloorRoom candidate in Layout.Rooms)
                    if (candidate.Kind == RoomKind.Combat && (earliest == null || candidate.Depth < earliest.Depth ||
                        candidate.Depth == earliest.Depth && candidate.Id < earliest.Id))
                        earliest = candidate;
                bonusCombatId = earliest?.Id ?? -1;
            }
            PreparePsycheRoom();
            PrepareBuildRewards(pendingCheckpoint, handoff);
            if (UseBuildRecipe) bonusCombatId = -1; // Ordinary fights are resource rooms, not guaranteed pedestals.
            PlanActiveOffers();
            PlanFixedBuildRewards();
            RefreshModifierCombat();
            if (IsChildhoodStart && extension.transform.Find("Tutorial") is Transform tutorial)
            {
                tutorial.SetParent(bedroom.transform, true);
                tutorial.gameObject.SetActive(true);
                crateSource = tutorial.GetComponentInChildren<BreakableTarget>(true);
                if (gameObject.scene.path == PendingRunCheckpoint.ChildhoodScene)
                    BedroomChalk.Install(bedroom.transform, tutorial, owner.Challenge?.SuppressScream == true,
                        owner.Challenge?.NoCoinEarnings == true);
            }

            origin = start.transform.position + Vector3.right * 5.5f;
            origin.y = 0f;
            instances = new RoomInstance[Layout.Rooms.Count];
            PrepareRoutes();
            Current = Layout.Rooms[0];
            if (!IsChildhoodStart)
            {
                var landing = CreateRoom(Current, FirstOpenSide(Current));
                landing.State = Visit.Visited;
                landing.Root.SetActive(true);
                bedroom.SetActive(false);
                motor.PlaceInRoom(landing.Root.transform.position + new Vector3(0f, .03f, 0f),
                    Quaternion.LookRotation(Vector3.left));
                enterAfter = Time.time + EntryCooldown;
                return true;
            }
            // The film extends the doorway into a dark corridor. Gameplay joins
            // the next room at the visible sill, preserving the film's own scene.
            Transform passage = bedroom.transform.Find("Unknown passage");
            Transform sill = passage ? passage.Find("Weathered threshold") : null;
            if (sill)
            {
                bedroomExit = sill;
                // The high camera sees through the ceiling. Continue that cutaway
                // over the door so its header cannot cover Adam's head.
                HideFilmPart("Entrance overdoor");
                HideFilmPart("Door frame lintel");
                // The adjoining room supplies the working door. The film's
                // open leaf would mask Adam on the way back into the bedroom.
                Transform leaf = bedroom.transform.Find("Bedroom door hinge · animation/Bedroom door hinge");
                if (leaf)
                {
                    // Keep the shared album objects alive through the handoff.
                    foreach (var renderer in leaf.GetComponentsInChildren<Renderer>(true))
                        renderer.forceRenderingOff = true;
                    foreach (var collider in leaf.GetComponentsInChildren<Collider>(true))
                        collider.enabled = false;
                }

                void HideFilmPart(string path)
                {
                    Transform part = bedroom.transform.Find(path);
                    if (part)
                        foreach (var renderer in part.GetComponentsInChildren<Renderer>(true))
                            renderer.enabled = false;
                }

                foreach (Renderer part in passage.GetComponentsInChildren<Renderer>(true))
                    if (part.transform != sill) part.enabled = false;
            }
            instances[Current.Id] = new RoomInstance
            {
                Root = bedroom, Combat = start, State = Visit.Visited,
                Televisions = bedroom.GetComponentsInChildren<ChildhoodTelevision>(true)
            };
            if (apartmentLook)
                apartmentLook.Apply(bedroom.transform, "bedroom", Current.Template.RoomSize, null, motor.transform);
            AttachCheckpointBreakables(bedroom);
            if (Layout.UsedFallback)
                Debug.LogWarning($"{CheckpointFloorId}: reserve layout for seed {Layout.Seed}.", this);
            return true;
        }

        internal void Tick()
        {
            if (retiring != null && !run.CrossingDoor)
            {
                retiring.Root.SetActive(false);
                retiring = null;
            }

            RoomInstance current = instances[Current.Id];
            RefreshHazards(current);
            if (current.ToyChest?.TickActive() == true)
                run.MarkCheckpointDirty();
            if (current.State == Visit.Active)
            {
                KeepPlayerInsideCombat(current);
                return;
            }
            if (Time.time < enterAfter || run.CrossingDoor)
                return;

            TickTacticalClearResource(current);
            TickRouteCue();
            TickSpecialEntranceCue(current);
            Vector3 position = motor.transform.position;
            FloorRoom warmCandidate = null;
            float warmDistance = float.PositiveInfinity;
            for (int i = 0; i < 4; i++)
            {
                RoomExits side = FloorGrid.Direction(i);
                if (!Layout.TryGetNeighbor(Current, side, out var neighbor) || !CanTraverse(neighbor) ||
                    GateBetween(Current, neighbor) is { Open: false })
                    continue;

                bool reached;
                if (IsChildhoodStart && Current.Kind == RoomKind.Start)
                {
                    Vector3 local = position - bedroomExit.position;
                    reached = local.x <= .35f && Mathf.Abs(local.z) < .57f;
                    if (neighbor.Kind == RoomKind.Combat && instances[neighbor.Id] == null &&
                        local.x < 5f && Mathf.Abs(local.z) < 2.25f)
                        warmCandidate = neighbor;
                }
                else
                {
                    RoomOpening opening = current.Openings[i];
                    if (opening == null || !opening.HasDoor)
                        continue;
                    Transform gate = opening.transform;
                    Vector3 local = gate.InverseTransformPoint(position);
                    bool passable = opening.Door.Passable;
                    float sideways = Mathf.Abs(local.x);
                    reached = passable && local.z >= -.59f && sideways < .57f;
                    if (passable && neighbor.Kind == RoomKind.Combat &&
                        instances[neighbor.Id] == null && local.z >= -5f && local.z < 0f && sideways < 2.25f)
                    {
                        float distance = local.x * local.x + local.z * local.z;
                        if (distance < warmDistance)
                        {
                            warmCandidate = neighbor;
                            warmDistance = distance;
                        }
                    }
                }
                if (!reached)
                    continue;
                Enter(neighbor, side);
                return;
            }
            WarmEnvironment(warmCandidate);
        }

        internal bool Cleared(Stage02Room room)
        {
            if (Current == null)
                return false;
            RoomInstance active = instances[Current.Id];
            if (room != active.Combat || active.State != Visit.Active)
                return false;
            active.State = Visit.Cleared;
            ResolveSpecialCombat(Current, active);
            StopHazards(active);
            ArmSecretPassages(room);
            SilenceCassette();
            if (active.Bonus != null)
                active.Bonus.gameObject.SetActive(true);
            if (active.ActivePickup != null && active.ActivePickupState == 0)
                active.ActivePickup.gameObject.SetActive(true);
            SpawnTacticalClearResource(Current, active);
            Changed?.Invoke();
            return true;
        }

        internal int CountRegularClears()
        {
            int count = 0;
            foreach (var room in Layout.Rooms)
                if (room.Kind == RoomKind.Combat && instances[room.Id]?.State == Visit.Cleared)
                    count++;
            return count;
        }

        internal bool CompleteCurrentFloor()
        {
            if (IsComplete || Current?.Kind != RoomKind.Boss ||
                instances[Current.Id]?.Combat.Boss?.NearExit != true)
                return false;
            IsComplete = true;
            Changed?.Invoke();
            return true;
        }

        private void Enter(FloorRoom destination, RoomExits heading)
        {
            using var sample = EnterSample.Auto();
            RoomInstance previous = instances[Current.Id];
            int sideIndex = IndexOf(FloorGrid.Opposite(heading));
            RoomInstance next = instances[destination.Id];
            if (next != null)
                DiscardEnvironmentWarmup();
            else
                next = CreateRoom(destination, sideIndex);
            if (retiring != null && retiring != next)
                retiring.Root.SetActive(false);
            retiring = previous != next ? previous : null;
            Transform exit = previous.Openings[IndexOf(heading)]?.transform;
            Transform entrance = next.Openings[sideIndex]?.transform;
            if (IsChildhoodStart && Current.Kind == RoomKind.Start) exit = bedroomExit;
            if (IsChildhoodStart && destination.Kind == RoomKind.Start) entrance = bedroomExit;
            bool adjacent = Layout.TryGetNeighbor(Current, heading, out var neighbor) && neighbor == destination;
            Vector3 join = exit && entrance ? entrance.position - exit.position : Vector3.zero;
            join.y = 0f;
            Vector3 departure = motor.transform.position;
            enterAfter = Time.time + EntryCooldown;

            previous.ToyChest?.CancelTrap();
            StopHazards(previous);
            SilenceCassette();
            Current = destination;
            RefreshModifierCombat();
            next.CheckpointEntry = sideIndex;
            run.MarkCheckpointDirty();
            Vector2Int side = FloorGrid.Offset(heading);
            Vector3 position = ArrivalPosition(destination, next, sideIndex);
            run.Player.CancelPendingShot();
            shots?.Clear();
            next.Root.SetActive(true);
            motor.CrossDoorway(position, new Vector3(side.x, 0f, side.y));
            bool returningCleared = next.State == Visit.Cleared;
            run.BeginDoorTravel(adjacent && exit && entrance ? previous.Root.transform : null, join, departure);
            run.EnterRoom(next.Combat);
            PresentPsycheRoom(next, next.State == Visit.Unvisited);
            if (next.State == Visit.Unvisited)
                next.State = next.Combat.State == Stage02Room.Progress.Active ? Visit.Active :
                    destination.Kind == RoomKind.Combat && next.Combat.State == Stage02Room.Progress.Cleared
                        ? Visit.Cleared : Visit.Visited;
            RefreshHazards(next);
            if (destination.Id == Layout.Routes.PostBossRoomId)
            {
                ProfileProgress.RouteEpilogueFound();
                run.RecordRunSecret("route_epilogue");
            }
            if (returningCleared)
                TryPlayParanoia(destination, next, position);
            Changed?.Invoke();
        }

        private void KeepPlayerInsideCombat(RoomInstance entry)
        {
            // A yielding leaf is non-solid but the active room still owns Adam.
            // If knockback or a full reversal already took him past the frame,
            // use the same safe entry point rather than let him fall out of the floor.
            for (int i = 0; i < entry.Openings.Length; i++)
            {
                RoomOpening opening = entry.Openings[i];
                if (opening == null || !opening.HasDoor || opening.Door.Passable)
                    continue;
                Vector3 local = opening.transform.InverseTransformPoint(motor.transform.position);
                if (local.z <= .18f || Mathf.Abs(local.x) > .84f)
                    continue;
                Vector3 inward = -opening.transform.forward;
                motor.PlaceInRoom(ArrivalPosition(Current, entry, i), Quaternion.LookRotation(inward));
                return;
            }
        }

        internal float BedroomThreshold => bedroomExit.position.x;

        private Vector3 ArrivalPosition(FloorRoom room, RoomInstance entry, int side)
        {
            if (IsChildhoodStart && room.Kind == RoomKind.Start)
                return new Vector3(BedroomThreshold + 1.06f, .03f, bedroomExit.position.z);
            Vector3 anchor = (room.Kind == RoomKind.Start ? entry.Combat.transform :
                entry.Root.transform).position;
            anchor.y = 0f;
            if (entry.SpawnSpace != null)
                return anchor + entry.SpawnSpace.PlayerEntry(side);
            Vector3[] authored = EntryPointsFor(room);
            Vector3 position = anchor + authored[side];
            RoomDoor door = entry.Openings?[side]?.Door;
            if (door == null || door.ClearsArrival(position))
                return position;

            // Calm and shop rooms don't need an enemy grid. Build one only for an
            // authored arrival that is inside the actual moving leaf's footprint.
            var clearSpace = new EncounterSpace(entry.Root.transform, room, RoomDimensions(room), authored);
            clearSpace.ExcludeCutouts(RoomCutouts(room));
            clearSpace.SetArrivalOpenings(entry.Openings);
            return anchor + clearSpace.PlayerEntry(side);
        }

        private int SelectStashRoom()
        {
            int bestRank = 0, selected = -1;
            foreach (var room in Layout.Rooms)
            {
                if (room.Kind != RoomKind.Combat)
                    continue;
                int rank = room.Template.Identifier switch
                {
                    "wardrobes" => 3,
                    "storage-stacks" => 2,
                    "hall-clock" => 1,
                    _ => 0
                };
                if (rank <= bestRank)
                    continue;
                selected = room.Id;
                bestRank = rank;
            }
            return selected;
        }

        private (RoomInstance instance, GameObject environment, List<RoomDoor> doors, string title)
            BuildRoomShell(FloorRoom room)
        {
            var result = new RoomInstance();
            var special = SpecialKind(room);
            bool original = special == ChildhoodIISpecialRoomKind.None;
            string title = original ? room.Template.Title : ChildhoodIISpecialRoomPlan.Title(special);
            var root = new GameObject($"{room.Id:00} · {title}");
            root.SetActive(false);
            root.transform.SetParent(transform, false);
            root.transform.position = origin + new Vector3(room.Cell.x * CellSpacing.x, 0f, room.Cell.y * CellSpacing.y);
            result.Root = root;
            var environment = InstantiateRoomEnvironment(room, root.transform);
            var dressing = environment.GetComponentInChildren<RoomDressing>(true);
            if (dressing != null)
                dressing.Apply(room.ContentSeed, room.Kind == RoomKind.Sonya ? ChildhoodTelephone.PropName :
                    IsAlbumRoom(room) ? OldPhotoAlbum.PropName : null);
            ApplyRoomFormat(room, environment.transform);
            if (IsSecondFloor)
                ChildhoodIILegacyFurnitureArt.Install(environment.transform, room.Template.Identifier);
            if (IsSecondFloor)
                ChildhoodIILegacyPropsArt.Install(environment.transform, room.Template.Identifier);
            if (IsSecondFloor && room.Template.Identifier == ChildhoodIIFadedProjectorArt.RoomId)
            {
                if (original) ChildhoodIIFadedProjectorArt.Install(environment.transform, room.Template.Identifier);
                else ChildhoodIIFadedProjectorArt.InstallUnlit(environment.transform, room.Template.Identifier);
            }
            if (IsChildhoodStart && original && room.Kind != RoomKind.Start && dressing != null)
                dressing.InstallChildhoodITelevisions();
            if (IsChildhoodStart && original && room.Kind != RoomKind.Start &&
                room.Kind != RoomKind.Boss && dressing != null)
                dressing.InstallChildhoodIFurniture();
            // Only the confirmed narrow north/south format. Standard rooms, widened
            // rooms and authored cutout shapes retain their existing placement.
            if (IsChildhoodStart && original && room.Kind == RoomKind.Combat && dressing != null &&
                !UsesShape(room) && roomFormats != null && roomFormats[room.Id] == RoomFormat.CorridorNorthSouth)
                dressing.FitChildhoodICorridorFurniture(root.transform, RoomDimensions(room).x,
                    () => new EncounterSpace(root.transform, room, RoomDimensions(room), EntryPointsFor(room))
                        .HasUsableDoorRoutes());

            if (IsChildhoodStart && original && dressing != null)
                dressing.InstallOrdinaryChildhoodISconces();
            if (IsChildhoodStart && original && room.Template.Identifier == "photo-event")
                FamilySlideProjectorLight.Install(environment.transform);
            if (IsSecondFloor && ChildhoodCampaign.IsNewSecondBoss(room.Template.Identifier))
                ChildhoodIIBossArenaArt.Dress(environment.transform, room.Template.Identifier,
                    RoomDimensions(room), room.Template.RewardPoint);
            if (IsSecondFloor) ChildhoodIIBossArenaArt.DressDrawing(environment.transform, room.Template.Identifier);
            result.Televisions = environment.GetComponentsInChildren<ChildhoodTelevision>(true);
            if (room.Id == stashRoomId)
                foreach (var prop in environment.GetComponentsInChildren<Transform>(true))
                    if (prop.name == WardrobeStash.PropName && EnabledUntil(prop, environment.transform))
                    {
                        result.Stash = new WardrobeStash(prop);
                        break;
                    }
            if (room.Kind == RoomKind.Combat && (room.Template.Identifier == "living-set" ||
                room.Template.Identifier == "living-after"))
                foreach (var prop in environment.GetComponentsInChildren<Transform>(true))
                    if (prop.name == CassetteAmplifier.PropName && EnabledUntil(prop, environment.transform))
                    {
                        result.Amplifier = new CassetteAmplifier(prop);
                        break;
                    }
            if (original)
                ConfigureFurnitureActions(room, result, root.transform, environment.transform);
            if (room.Kind == RoomKind.Combat && room.Template.Identifier is "storage-stacks" or "storage-paper")
                ConfigurePiggyBank(room, root.transform);
            var activeDoors = new List<RoomDoor>(4);
            foreach (RoomOpening opening in environment.GetComponentsInChildren<RoomOpening>(true))
            {
                if (!Enum.TryParse(opening.name, out RoomExits direction))
                    continue;
                result.Openings[IndexOf(direction)] = opening;
                opening.Door?.ProtectActor(motor.GetComponent<CharacterController>());
                bool connected = Layout.TryGetNeighbor(room, direction, out var neighbor);
                // Select the look from the actual graph edge, not the room
                // template's possible kinds. Closed/secret/route state still
                // belongs entirely to the existing RoomOpening and RoomDoor.
                bool hiddenSecret = connected && IsHiddenWing(neighbor);
                if (connected && opening.Door)
                {
                    var style = hiddenSecret || IsHiddenWing(room) ? ChildhoodIDoorStyle.Ordinary :
                        ChildhoodIDoorArt.ForConnection(room.Kind, neighbor.Kind);
                    ChildhoodIDoorArt.TryInstall(opening.Door, style);
                }
                RouteGate routeGate = connected ? GateBetween(room, neighbor) : null;
                opening.SetDoorEnabled(connected && !hiddenSecret);
                if (hiddenSecret)
                {
                    ConfigureSecretPassage(result, opening, neighbor);
                    if (CanTraverse(neighbor))
                        opening.SetDoorEnabled(true);
                }
                if (hiddenSecret && result.SecretPassages?.Exists(gate => gate.Opening == opening) == true)
                    activeDoors.Add(opening.Door);
                if (!connected || hiddenSecret)
                    continue;
                opening.Door.SetState(DoorState.Open, false);
                if (routeGate != null) AddRouteFixture(result, opening, routeGate);
                activeDoors.Add(opening.Door);
            }

            if (IsSecondFloor)
            {
                var protectedPoints = new List<Vector3>(EntryPointsFor(room))
                {
                    RoomPoint(room, room.Template.RewardPoint),
                    RoomPoint(room, CombatRewardPoint(room.Template))
                };
                ChildhoodIIPlacement.Apply(environment.transform, room.Template.Identifier,
                    RoomDimensions(room), RoomCutouts(room).ToArray(), protectedPoints.ToArray(),
                    () => BuildSpawnSpace(room, result).HasUsableDoorRoutes());
            }

            if (PsycheRoomPlan.IsPsyche(special))
                DressPsycheDoor(result, room, psychePlan.Host, false);
            else if (room == psychePlan?.Host && PsycheRoomPlan.IsPsyche(psycheKind))
                DressPsycheDoor(result, room, psychePlan.Site, false);

            // All generated floors share liquid remains and Adam's existing shoe prints.
            // Apartment-specific furniture must stay scoped to CHILDHOOD I.
            root.AddComponent<RoomFootprints>().Bind(motor, RoomDimensions(room));
            if (IsChildhoodStart)
            {
                var size = RoomDimensions(room);
                if (original && apartmentLook && apartmentLook.interior)
                {
                    var obstacles = UsesShape(room)
                        ? apartmentLook.interior.DressShaped(environment.transform, room, size, RoomCutouts(room))
                        : apartmentLook.interior.Dress(environment.transform, room, size);
                    if (obstacles)
                    {
                        var space = BuildSpawnSpace(room, result);
                        if (!space.HasUsableDoorRoutes()) obstacles.SetActive(false);
                        // Storage receives a solid crate at entry, after the shell is ready.
                        else if (!room.Template.Identifier.StartsWith("storage-", StringComparison.Ordinal))
                            result.SpawnSpace = space;
                    }
                }
            }
            if (IsChildhoodStart && original && room.Kind != RoomKind.Start)
            {
                bool bossArena = room.Kind == RoomKind.Boss;
                var physical = new List<GameObject>();
                if (!bossArena) RoomDressing.InstallChildhoodCurtainCollisions(environment.transform, physical);
                dressing?.InstallChildhoodICollisions(physical, bossArena);
                if (physical.Count > 0)
                {
                    var cutouts = RoomCutouts(room);
                    var reward = RoomPoint(room, room.Template.RewardPoint);
                    var bonus = RoomPoint(room, CombatRewardPoint(room.Template));
                    foreach (var group in physical)
                    {
                        foreach (var box in group.GetComponents<BoxCollider>())
                        {
                            Matrix4x4 m = root.transform.worldToLocalMatrix * group.transform.localToWorldMatrix;
                            var area = new Bounds(m.MultiplyPoint3x4(box.center), Vector3.zero);
                            for (int corner = 0; corner < 8; corner++)
                                area.Encapsulate(m.MultiplyPoint3x4(box.center + Vector3.Scale(box.size*.5f,
                                    new Vector3((corner&1)==0?-1:1, (corner&2)==0?-1:1, (corner&4)==0?-1:1))));
                            // Bosses keep the entire established central combat space. Only
                            // permit an arena CRT entirely outside that inset rectangle
                            // and away from every authored boss birth position.
                            bool arenaConflict = false;
                            if (bossArena)
                            {
                                Vector2 half = RoomDimensions(room) * .5f - Vector2.one * 1.8f;
                                arenaConflict = area.min.x < half.x && area.max.x > -half.x &&
                                    area.min.z < half.y && area.max.z > -half.y;
                                foreach (var spawn in room.Template.EnemySpawns)
                                {
                                    var at = RoomPoint(room, spawn);
                                    if (area.SqrDistance(new Vector3(at.x, area.center.y, at.z)) < 1.7f * 1.7f)
                                        arenaConflict = true;
                                }
                            }
                            if (arenaConflict || RoomShapeShell.Outside(area, cutouts) ||
                                area.SqrDistance(new Vector3(reward.x, area.center.y, reward.z)) < .42f*.42f ||
                                area.SqrDistance(new Vector3(bonus.x, area.center.y, bonus.z)) < .42f*.42f)
                            {
                                group.SetActive(false);
                                break;
                            }
                        }
                    }
                    var space = BuildSpawnSpace(room, result);
                    // The same solver used to place opponents guards every connected
                    // doorway. In an unusually constrained seed, drop optional props
                    // in reverse order instead of blocking a route.
                    for (int i = physical.Count - 1; i >= 0 && !space.HasUsableDoorRoutes(); i--)
                    {
                        if (!physical[i].activeSelf) continue;
                        physical[i].SetActive(false);
                        space = BuildSpawnSpace(room, result);
                    }
                    if (result.SpawnSpace != null)
                        result.SpawnSpace = space;
                }
            }
            var fill = new GameObject("Room fill").AddComponent<Light>();
            fill.transform.SetParent(root.transform, false);
            fill.transform.localPosition = new Vector3(.3f, 5.8f, -.6f);
            fill.type = LightType.Point;
            fill.range = 15f;
            fill.intensity = IsThirdFloor ? 11.8f : IsSecondFloor ? 7.1f : dressing != null ? 8.25f * dressing.Fill : 6.4f;
            fill.color = room.Kind == RoomKind.Secret && IsChildhoodStart
                ? new Color(.83f, .77f, .67f) : room.Template.FillColor;
            fill.shadows = LightShadows.None;
            var lightRig = environment.GetComponentInChildren<RoomLightRig>(true);
            if (lightRig)
            {
                if (IsChildhoodStart && original && room.Template.Identifier != "bedroom")
                    lightRig.AlignChildhoodWindow(environment.transform, RoomDimensions(room), room.Kind != RoomKind.Boss);
                lightRig.ConfigureFill(fill, motor.transform);
                lightRig.DressFloor(room.Template.Identifier, RoomDimensions(room), RoomCutouts(room));
            }
            else if (IsThirdFloor)
            {
                // The normal campaign/Continue path uses the same projected light rig as
                // CHILDHOOD I/II. Keep the point-only profile as a graceful missing-asset fallback.
                var dimensions = RoomDimensions(room);
                RoomLightRig schoolRig = null;
                if (apartmentLook)
                    schoolRig = UsesShape(room)
                        ? apartmentLook.ApplyShaped(environment.transform, room.Template.Identifier,
                            dimensions, fill, motor.transform, RoomCutouts(room))
                        : apartmentLook.Apply(environment.transform, room.Template.Identifier, dimensions, fill, motor.transform);
                if (!schoolRig)
                    SchoolInteriorLighting.Configure(environment.transform, fill, room.Template.Identifier, dimensions);
            }
            else if (apartmentLook)
            {
                if (UsesShape(room)) apartmentLook.ApplyShaped(environment.transform, room.Template.Identifier,
                    RoomDimensions(room), fill, motor.transform, RoomCutouts(room));
                else apartmentLook.Apply(environment.transform, room.Template.Identifier,
                    RoomDimensions(room), fill, motor.transform);
            }

            // Sconces follow the actual, finalized room lighting/geometry.
            // Only floor I receives the visible domestic practicals.
            if (IsChildhoodStart && original && dressing != null)
                dressing.InstallVisibleChildhoodISconces(environment.transform,
                    room.Template.Identifier, RoomDimensions(room));

            // The one pilot riser is authored by DressFloor, after the other room
            // furniture footprints. Guard it with the same cutout/reward/route checks.
            // If rejected, disable only its visual+colliders, never the light rig.
            if (IsChildhoodStart && original && room.Template.Identifier == "playroom-rabbit")
            {
                var riserRig = environment.GetComponentInChildren<RoomLightRig>(true);
                var riser = riserRig ? riserRig.PhysicalServiceRiser : null;
                if (riser && riser.activeSelf)
                {
                    var cutouts = RoomCutouts(room);
                    var reward = RoomPoint(room, room.Template.RewardPoint);
                    var bonus = RoomPoint(room, CombatRewardPoint(room.Template));
                    foreach (var box in riser.GetComponents<BoxCollider>())
                    {
                        Matrix4x4 m = root.transform.worldToLocalMatrix * riser.transform.localToWorldMatrix;
                        var area = new Bounds(m.MultiplyPoint3x4(box.center), Vector3.zero);
                        for (int corner = 0; corner < 8; corner++)
                            area.Encapsulate(m.MultiplyPoint3x4(box.center + Vector3.Scale(box.size*.5f,
                                new Vector3((corner&1)==0?-1:1, (corner&2)==0?-1:1, (corner&4)==0?-1:1))));
                        if (RoomShapeShell.Outside(area, cutouts) ||
                            area.SqrDistance(new Vector3(reward.x, area.center.y, reward.z)) < .42f*.42f ||
                            area.SqrDistance(new Vector3(bonus.x, area.center.y, bonus.z)) < .42f*.42f)
                        {
                            riser.SetActive(false);
                            break;
                        }
                    }
                    var space = BuildSpawnSpace(room, result);
                    if (riser.activeSelf && !space.HasUsableDoorRoutes())
                    {
                        riser.SetActive(false);
                        space = BuildSpawnSpace(room, result);
                    }
                    if (result.SpawnSpace != null)
                        result.SpawnSpace = space;
                }
            }

            return (result, environment, activeDoors, title);
        }

        private EncounterSpace BuildSpawnSpace(FloorRoom room, RoomInstance instance)
        {
            var space = new EncounterSpace(instance.Root.transform, room, RoomDimensions(room),
                EntryPointsFor(room), roomFormatVersion != 0 && roomFormatVersion != RoomFormatPlan.SchoolVersion &&
                    !(IsThirdFloor && roomFormatVersion == RoomFormatPlan.ShapeVersion));
            space.ExcludeCutouts(RoomCutouts(room));
            space.ProtectEnemyEntrances(instance.Openings);
            return space;
        }

        private RoomInstance CreateRoom(FloorRoom room, int entryIndex, string restoredBossReward = null)
        {
            using var sample = CreateSample.Auto();
            bool warmed = preparedRoom == room;
            var (result, environment, activeDoors, title) = warmed ? preparedShell : BuildRoomShell(room);
            // Locks may have changed while Adam was still in the previous room.
            if (warmed && result.RouteFixtures != null)
                foreach (var fixture in result.RouteFixtures)
                    RefreshRouteFixture(fixture, false);
            if (warmed && result.SecretPassages != null)
                foreach (var gate in result.SecretPassages)
                    if (CanTraverse(gate.Destination)) gate.Opening.SetDoorEnabled(true);
            preparedRoom = null;
            preparedShell = default;
            var root = result.Root;
            var special = SpecialKind(room);
            bool original = special == ChildhoodIISpecialRoomKind.None;
            if (room.Kind == RoomKind.Treasure && rewardSource != null && AllowsChallengeItem("broken_microphone") &&
                (!UseBuildRecipe || IsBuildTreasureMic(room)))
            {
                result.Reward = Instantiate(rewardSource, root.transform);
                result.Reward.transform.localPosition = VariantRoomPoint(room, room.Template.RewardPoint);
                result.Reward.gameObject.SetActive(true);
            }
            if (catalog != null && catalog.Ready && ((room.Kind == RoomKind.Treasure && IsBuildTreasurePassive(room)) || room.Id == bonusCombatId))
            {
                bool treasure = room.Kind == RoomKind.Treasure;
                Vector3 anchor = treasure
                    ? room.Template.RewardPoint + new Vector3(1.7f, 0f, .32f)
                    : CombatRewardPoint(room.Template);
                var offered = ChallengePickup(room, PickModifiedReward(room, treasure), 0x419A0F63u);
                if (offered != null)
                {
                    result.Bonus = Instantiate(offered, root.transform);
                    result.Bonus.transform.localPosition = RoomPoint(room, anchor);
                    result.Bonus.gameObject.SetActive(treasure);
                }
            }
            if (crateSource != null && room.Template.Identifier.StartsWith("storage-", StringComparison.Ordinal))
            {
                var crate = Instantiate(crateSource, root.transform);
                crate.transform.localPosition = RoomPoint(room, new Vector3(-.2f, 0f, -2.5f));
                crate.gameObject.SetActive(true);
            }

            var plan = PlanModifiedEncounter(room);
            if (plan != null || room.Kind == RoomKind.Challenge || !original)
                result.SpawnSpace ??= BuildSpawnSpace(room, result);
            if (plan != null && encounterVersion != 0 && hazardVersion != 0)
            {
                result.PreparedHazardSites = PlanRoomHazardSites(room, result, environment.transform);
                result.SpawnSpace.ReserveMovingProps(result.PreparedHazardSites);
            }
            Stage02Enemy[] enemies = SpawnEnemies(room, result, ref plan, entryIndex);
            if (enemies.Length > 0)
                AddDemandingCombatReward(room, result, plan);
            if (room.Kind == RoomKind.Combat && enemies.Length == 0 && result.Bonus != null)
                result.Bonus.gameObject.SetActive(true);

            result.Combat = root.AddComponent<Stage02Room>();
            var boss = room.Kind == RoomKind.Boss ? environment.GetComponentInChildren<BossEncounter>(true) : null;
            if (boss is Stage04BossEncounter secondBoss && catalog != null)
            {
                CatalogPickup prize = null;
                if (!string.IsNullOrEmpty(restoredBossReward))
                    prize = FindCheckpointPickup(restoredBossReward) as CatalogPickup;
                else if (UseBuildRecipe)
                    prize = DrawBuildPassive(room, 0xB055F00Du, BuildPool.Boss, true);
                else
                {
                    var all = catalog.Entries().Where(item => item != null && !run.Player.OwnsItem(item.ItemId)).ToArray();
                    foreach (string preferred in Stage04BossEncounter.RewardPreferences[secondBoss.Variant])
                    {
                        prize = all.FirstOrDefault(item => item.ItemId == preferred);
                        if (prize != null) break;
                    }
                    if (prize == null && all.Length > 0) prize = all[0];
                }
                if (prize != null)
                {
                    var pickup = Instantiate(prize, root.transform);
                    pickup.transform.localPosition = VariantRoomPoint(room, room.Template.RewardPoint);
                    secondBoss.SetBossReward(pickup);
                }
            }
            if (room.Kind == RoomKind.Boss && boss == null)
                Debug.LogError($"{CheckpointFloorId}: boss encounter is missing from {room.Template.Identifier}.", environment);
            result.Combat.ConfigureFloorRoom(title, RoomDimensions(room), activeDoors.ToArray(), enemies,
                boss, shots, room.ContentSeed);
            result.Combat.ConfigureReadingRoomEnemyLight(room.Template.Identifier);
            if (encounterVersion != 0)
                result.Combat.SetEnemyOpeningGate(() => run.RoomEnemiesMayAttack(result.Combat));
            if (plan != null)
            {
                ConfigureEnemyApproach(room, result, enemies);
                if (enemies.Any(enemy => enemy.LeavesSplitChildren))
                {
                    var child = FindEncounterEnemy(IsSecondFloor ? Stage02Enemy.Archetype.SeamScrap :
                        Stage02Enemy.Archetype.SplitterWhelp);
                    if (child != null)
                        result.Combat.ConfigureSplitter((parent, live) =>
                            SpawnSplitChildren(room, result, child, parent, live),
                            live => ConfigureEnemyApproach(room, result, live));
                }
                if (IsSecondFloor)
                {
                    foreach (var enemy in enemies)
                        enemy.EnableRoomRoles(); // Visiting first-floor archetypes keep their attack timings.
                }
                else if (room.Kind == RoomKind.Combat && room.Depth > 1)
                    result.Combat.ConfigureFirstFloorPressure(enemies);
                if (IsChildhoodStart && encounterVersion >= 5 && room.Kind == RoomKind.Combat && room.Depth > 1)
                    foreach (var enemy in enemies)
                        enemy.EnableLegacyRefresh();
                if (IsChildhoodStart && encounterVersion >= 6 && room.Kind == RoomKind.Combat && room.Depth > 1)
                    foreach (var enemy in enemies)
                        enemy.EnableFirstFloorBalance();
                Func<Vector3, bool> clearOfHazards = hazardVersion == 0 ? null :
                    point => SafeHazardReinforcement(result, point);
                result.Combat.ConfigureEncounterWaves(plan.Style, enemies, configuration.Encounters, (actors, target) =>
                    result.SpawnSpace.PlaceReinforcements(actors, target, configuration.Encounters.EntryClearance, clearOfHazards),
                    plan.FirstWaveSize);
                ConfigureRoomHazards(room, result, environment.transform, enemies.Length);
            }
            if (original && room.Kind == RoomKind.Challenge)
                ConfigureChallenge(room, result, root.transform, environment);
            if (original && room.Kind == RoomKind.Curse)
            {
                result.Mirror = environment.GetComponentInChildren<CurseMirror>(true);
                var prize = result.Mirror != null && catalog != null && catalog.Ready ?
                    ChallengePickup(room, UseBuildRecipe ? DrawBuildPassive(room, 0x1762D9CBu, BuildPool.Curse, true) : catalog.PickBargain(Layout.Seed, run.Player), 0x1762D9CBu) : null;
                if (prize != null)
                {
                    result.Bonus = Instantiate(prize, root.transform);
                    result.Bonus.transform.localPosition = VariantRoomPoint(room, room.Template.RewardPoint);
                    result.Bonus.gameObject.SetActive(false);
                }
            }
            if (original)
            {
                ConfigureQuietRoom(room, result, root.transform, environment);
                ConfigureRouteReward(room, result);
                ConfigureBuildPoolRoom(room, result, entryIndex);
                AddActiveOffer(room, result, entryIndex);
                if (UseBuildRecipe && room.Kind == RoomKind.Treasure && result.Reward == null && result.Bonus == null && result.ActivePickup == null)
                {
                    var fallback = PickModifiedReward(room, true);
                    if (fallback != null)
                    {
                        result.Bonus = Instantiate(fallback, root.transform);
                        result.Bonus.transform.localPosition = VariantRoomPoint(room, room.Template.RewardPoint);
                        result.Bonus.gameObject.SetActive(true);
                    }
                }
            }
            else
                ConfigureSpecialRoom(room, result, environment.transform, special);
            result.Combat.Cleared += run.OnFloorRoomCleared;
            instances[room.Id] = result;
            AttachCheckpointBreakables(root);
            return result;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool PreviewEnterBoss(bool repeat = false) => PreviewEnter(RoomKind.Boss, repeat);

        public bool PreviewEnterCombat() => PreviewEnter(RoomKind.Combat, false);

        private bool PreviewEnter(RoomKind kind, bool repeat)
        {
            if (Layout == null || run.Dead || run.Paused || IsComplete)
                return false;
            FloorRoom candidate = null;
            RoomExits heading = RoomExits.None;
            foreach (FloorRoom destination in Layout.Rooms)
            {
                if (destination.Kind != kind || destination == Current && !repeat ||
                    kind == RoomKind.Combat && Status(destination) != Visit.Unvisited ||
                    candidate != null && destination.Depth >= candidate.Depth)
                    continue;
                for (int i = 0; i < 4; i++)
                {
                    RoomExits side = FloorGrid.Direction(i);
                    if (!Layout.TryGetNeighbor(destination, side, out var adjacent) || adjacent.Kind == RoomKind.Secret)
                        continue;
                    candidate = destination;
                    heading = FloorGrid.Opposite(side);
                    break;
                }
            }

            if (candidate == null)
                return false;
#if UNITY_EDITOR
            if (Stage02Run.EditorCombatPreviewOpen)
                run.MarkDebugRun();
#elif DEVELOPMENT_BUILD
            run.MarkDebugRun();
#endif
            if (repeat && instances[candidate.Id] is RoomInstance old)
            {
                if (retiring == old)
                    retiring = null;
                old.Root.SetActive(false);
                Destroy(old.Root);
                instances[candidate.Id] = null;
            }
            Enter(candidate, heading);
            return true;
        }
#endif

        private void ConfigurePiggyBank(FloorRoom room, Transform root)
        {
            var wholePrefab = Resources.Load<GameObject>("ChildhoodPiggyBankArt/Intact");
            var shardsPrefab = Resources.Load<GameObject>("ChildhoodPiggyBankArt/Broken");
            int layer = LayerMask.NameToLayer("EnvironmentSolid");
            if (wholePrefab == null || shardsPrefab == null || layer < 0)
                return;

            var target = new GameObject("Ceramic piggy bank");
            target.layer = layer;
            target.transform.SetParent(root, false);
            target.transform.localPosition = RoomPoint(room, room.Template.Identifier == "storage-paper" ?
                new Vector3(2.90f, 0f, -2.35f) : new Vector3(-2.85f, 0f, 2.45f));
            var whole = Instantiate(wholePrefab, target.transform, false);
            var shards = Instantiate(shardsPrefab, target.transform, false);
            var collider = target.AddComponent<BoxCollider>();
            // The authored ceramic body spans x -0.316..0.296, y .470..805 and
            // z +/-.118. Keep only the intact bank as the breakable obstacle.
            collider.center = new Vector3(-.010f, .6375f, 0f);
            collider.size = new Vector3(.622f, .345f, .246f);
            collider.isTrigger = false;
            // Both the intact and broken FBXs retain the same wooden table.
            // Its visible tabletop is 0.490 x 0.410 at y .467; do not make
            // the surviving furniture intangible when the ceramic shell breaks.
            var support = new GameObject("Piggy bank table support");
            support.layer = layer;
            support.transform.SetParent(target.transform, false);
            var table = support.AddComponent<BoxCollider>();
            table.center = new Vector3(0f, .2335f, 0f);
            table.size = new Vector3(.490f, .467f, .410f);
            var breakable = target.AddComponent<BreakableTarget>();
            target.GetComponent<Health>().Configure(2f, 0f);
            breakable.ConfigureVisuals(whole, shards, collider);
            breakable.ConfigureRecordedBreak(Resources.Load<AudioClip>("ChildhoodPiggyBankBreak"));
            var fracture = Resources.Load<GameObject>("ChildhoodPiggyBankArt/Fracture");
            if (fracture != null) breakable.UseAuthoredDebris();
            uint key = unchecked((uint)room.ContentSeed * 0x846CA68Bu);
            uint roll = (key ^ (key >> 16)) % 6u;
            int reward = roll < 1u ? 0 : roll == 1u ? 1 : 2;
            breakable.BrokenForCheckpoint += () =>
            {
                int added = run.OnPiggyBankBroken(ModifyOptionalCoins(reward), target.transform.position);
                PiggyBankCeramicBurst.Emit(root, target.transform, fracture, motor.GetComponent<CharacterController>(), room.ContentSeed);
                PiggyBankCoinBurst.Emit(root, target.transform.position + Vector3.up * .65f, added, room.ContentSeed);
            };
        }

        private static bool IsAlbumRoom(FloorRoom room) =>
            room.Kind == RoomKind.Treasure && room.Template.Identifier == "keepsake-room" ||
            room.Kind == RoomKind.Combat && room.Template.Identifier == "photographs-wall";

        private void ConfigureFurnitureActions(FloorRoom room, RoomInstance result, Transform root, Transform environment)
        {
            bool toyRoom = room.Kind == RoomKind.Combat && room.Template.Identifier is
                "playroom-truck" or "playroom-rabbit" or "toys-corner";
            bool albumRoom = IsAlbumRoom(room);
            if (!toyRoom && !albumRoom)
                return;
            foreach (Transform prop in environment.GetComponentsInChildren<Transform>(true))
            {
                if (!EnabledUntil(prop, environment))
                    continue;
                if (toyRoom && prop.name == "ToyTrunk")
                {
                    uint key = unchecked((uint)room.ContentSeed * 0x7FEB352Du);
                    bool trap = difficulty.ChestTrapChance < 0
                        ? ((key ^ (key >> 16)) % 3u) == 0u
                        : RouteRoll(room, 0x75FB83E9u) % 100u < difficulty.ChestTrapChance;
                    var marker = new GameObject("Toy chest interaction");
                    marker.transform.SetParent(root, false);
                    result.ToyChest = marker.AddComponent<ToyChest>();
                    result.ToyChest.Configure(prop, trap);
                    break;
                }
                if (albumRoom && prop.name == OldPhotoAlbum.PropName)
                {
                    result.Album = new OldPhotoAlbum(prop);
                    break;
                }
            }
        }

        private void ConfigureQuietRoom(FloorRoom room, RoomInstance result, Transform root, GameObject environment)
        {
            if (room.Kind == RoomKind.Choice && catalog != null && catalog.Ready &&
                TryPickBuildChoice(room, out var first, out var second))
            {
                first = ChallengePickup(room, first, 0x63D5E109u);
                second = ChallengePickup(room, second, 0x3B4D71AFu, first?.ItemId);
                if (first != null)
                {
                    result.Reward = Instantiate(first, root);
                    result.Reward.transform.localPosition = new Vector3(-.96f, 0f, .52f);
                    result.Reward.gameObject.SetActive(true);
                }
                if (second != null)
                {
                    result.Bonus = Instantiate(second, root);
                    result.Bonus.transform.localPosition = new Vector3(.96f, 0f, .52f);
                    result.Bonus.gameObject.SetActive(true);
                }
            }

            string propName = room.Kind switch
            {
                RoomKind.Event => "SlideProjectorCart",
                RoomKind.Sonya => "IronChildBed",
                RoomKind.Shop => "KitchenRoundTable",
                RoomKind.Abandoned or RoomKind.Secret => "HardshellSuitcase",
                _ => null
            };
            if (propName == null)
                return;

            foreach (var candidate in environment.GetComponentsInChildren<Transform>(true))
            {
                if (candidate.name == propName && result.QuietProp == null && EnabledUntil(candidate, environment.transform))
                    result.QuietProp = new QuietRoomProp(room.Kind, candidate, ModifyOptionalCoins);
                if (room.Kind == RoomKind.Sonya && candidate.name == ChildhoodTelephone.PropName &&
                    result.Telephone == null && EnabledUntil(candidate, environment.transform))
                    result.Telephone = new ChildhoodTelephone(candidate);
            }
        }

        private static bool EnabledUntil(Transform node, Transform root)
        {
            for (; node != null; node = node.parent)
            {
                if (!node.gameObject.activeSelf)
                    return false;
                if (node == root)
                    return true;
            }
            return false;
        }

        private void ConfigureEnemyApproach(FloorRoom room, RoomInstance entry, Stage02Enemy[] actors)
        {
            if (encounterVersion == 0 || actors.Length == 0)
                return;
            var route = (Func<Vector3, Vector3, Vector3>)entry.SpawnSpace.NextPursuitDirection;
            var gate = (Func<bool>)entry.Combat.EnemyActionsReady;
            for (int i = 0; i < actors.Length; i++)
            {
                if (TacticalEncounter && room.Kind == RoomKind.Combat)
                    actors[i].EnableTacticalBalance(difficulty, configuration.ProceduralEncounters.actors
                        .FirstOrDefault(rule => rule != null && rule.id == actors[i].EnemyType.ToString()));
                actors[i].SetCrowdContext(actors, i, room.ContentSeed, route, gate);
            }
        }

        private void ConfigureChallenge(FloorRoom room, RoomInstance result, Transform root, GameObject environment)
        {
            var bell = environment.GetComponentInChildren<ChallengeBell>(true);
            var prize = catalog != null && catalog.Ready
                ? ChallengePickup(room, UseBuildRecipe ? DrawBuildPassive(room, 0xE94A3661u, BuildPool.Challenge, false) : catalog.PickChallenge(Layout.Seed, run.Player), 0xE94A3661u) : null;
            var first = FindRoomEnemy(room.Template.Identifier, IsSecondFloor ? Stage02Enemy.Archetype.Puppet :
                Stage02Enemy.Archetype.Whisper) ?? ChallengeRosterFallback(0);
            var toy = FindEncounterEnemy(IsSecondFloor ? Stage02Enemy.Archetype.BrokenDoll : Stage02Enemy.Archetype.Toy) ?? ChallengeRosterFallback(1);
            var watcher = FindEncounterEnemy(IsSecondFloor ? Stage02Enemy.Archetype.Hollow : Stage02Enemy.Archetype.Watcher) ?? ChallengeRosterFallback(2);
            if (bell == null || prize == null || first == null || toy == null || watcher == null ||
                room.Template.EnemySpawns.Length < 3)
                return; // Stay a safe room if a custom catalog is incomplete.

            var points = room.Template.EnemySpawns;
            var pressure = difficulty.ExtraChallengeEnemy
                ? FindEncounterEnemy(IsSecondFloor ? Stage02Enemy.Archetype.Grudge : Stage02Enemy.Archetype.Crawler) : null;
            Stage02Enemy opener = MakeDormant(first, root, points[0], .25f);
            var firstWave = pressure != null
                ? new[] { opener, MakeDormant(pressure, root, points[2], 1.3f) } : new[] { opener };
            var secondWave = new[] { MakeDormant(toy, root, points[1], .1f), MakeDormant(watcher, root, points[2], .84f) };
            ConfigureEnemyApproach(room, result, firstWave.Concat(secondWave).ToArray());
            result.Combat.ConfigureChallenge(bell, new[] { firstWave, secondWave });
            result.Combat.SetChallengeWavePlacement((actors, target) =>
                result.SpawnSpace.PlaceReinforcements(actors, target, configuration.Encounters.EntryClearance));
            result.Combat.ChallengeWaveStarted += run.OnChallengeWaveStarted;
            result.Bonus = Instantiate(prize, root);
            result.Bonus.transform.localPosition = VariantRoomPoint(room, room.Template.RewardPoint);
            result.Bonus.gameObject.SetActive(false);
        }

        private void LoadMinorEnemies()
        {
            var added = Resources.LoadAll<GameObject>("ChildhoodIMinor/Actors");
            if (added.Length == 0)
                return;
            enemyPrefabs = enemyPrefabs.Concat(added.Select(prefab => prefab.GetComponent<Stage02Enemy>())
                .Where(enemy => enemy != null && enemy.IsMinorEnemy)).ToArray();
        }

        internal static int SecondFloorReplayVersion(int previous) => previous == 0 ? 0 :
            previous >= EnemyEncounter.ChildhoodIIProceduralVersion ? previous : 1;

        internal static int SecondFloorHandoffVersion(int? previous) => previous switch
        {
            0 => 0,
            >= 1 and < 6 => 1,
            6 or 7 => EnemyEncounter.ChildhoodIIProceduralVersion,
            _ => EnemyEncounter.TacticalProceduralVersion
        };

        private void LoadSecondMinorEnemies()
        {
            var added = Resources.LoadAll<GameObject>("ChildhoodIIMinors/Actors")
                .Select(prefab => prefab.GetComponent<Stage02Enemy>())
                .Where(enemy => enemy != null && enemy.IsSecondFloorMinor && Resources.Load<GameObject>(
                    "ChildhoodIIMinors/Art/" + (enemy.IsSplitterWhelp ? "SeamDoll" : enemy.EnemyType.ToString())) != null);
            secondEnemyPrefabs = (secondEnemyPrefabs ?? Array.Empty<Stage02Enemy>()).Concat(added).ToArray();
        }

        private Stage02Enemy[] refreshedFirstFloorArt;
        private Stage02Enemy schoolMockeryArt;
        private Stage02Enemy schoolDutyPupilArt;

        // Keep the original roster for planning and checkpoints. Only the chosen
        // room's spawned actors (including its reserve wave) use the new art.
        private Stage02Enemy FindRoomEnemy(string templateId, Stage02Enemy.Archetype kind)
        {
            var original = FindEncounterEnemy(kind);
            if (!original || !IsThirdFloor || kind != Stage02Enemy.Archetype.Whisper ||
                !RoomLightRig.UsesSchoolPilotLook(templateId))
                return original;
            if (!schoolDutyPupilArt)
                schoolDutyPupilArt = Resources.Load<GameObject>("SchoolI/Enemies/DutyPupil")?.GetComponent<Stage02Enemy>();
            return schoolDutyPupilArt && schoolDutyPupilArt.EnemyType == kind ? schoolDutyPupilArt : original;
        }

        private Stage02Enemy FindEncounterEnemy(Stage02Enemy.Archetype kind)
        {
            if (IsThirdFloor && kind == Stage02Enemy.Archetype.Mockery && schoolMockeryArt != null &&
                schoolMockeryArt.EnemyType == kind)
                return schoolMockeryArt;
            if (refreshedFirstFloorArt != null)
            {
                Stage02Enemy refreshed = EnemyEncounter.Find(refreshedFirstFloorArt, kind);
                if (refreshed != null)
                    return refreshed;
            }
            if (IsSecondFloor && secondEnemyPrefabs != null)
            {
                Stage02Enemy prefab=EnemyEncounter.Find(secondEnemyPrefabs,kind);
                if(prefab!=null)return prefab;
            }
            return FindEnemy(kind);
        }

        private Stage02Enemy FindEnemy(Stage02Enemy.Archetype kind)
        {
            foreach (var prefab in enemyPrefabs)
                if (prefab != null && prefab.EnemyType == kind)
                    return prefab;
            return null;
        }

        private void BindChildhoodEnemyFoley(Stage02Enemy actor)
        {
            if (IsChildhoodStart) actor.BindFirstFloorLegacyFoley();
            else if (IsSecondFloor) actor.BindSecondFloorGuestFoley();
        }

        private Stage02Enemy MakeDormant(Stage02Enemy prefab, Transform root, Vector3 position, float attackDelay)
        {
            var actor = Instantiate(prefab, root);
            BindChildhoodEnemyFoley(actor);
            actor.transform.localPosition = position;
            actor.SetProjectilePool(shots);
            actor.SetOpeningAttackDelay(attackDelay);
            ScaleChallengeEnemy(actor);
            actor.gameObject.SetActive(false);
            return actor;
        }

        private Stage02Enemy[] SpawnSplitChildren(FloorRoom room, RoomInstance entry, Stage02Enemy prefab,
            Stage02Enemy parent, Stage02Enemy[] live)
        {
            var positions = entry.SpawnSpace.SplitChildren(parent.transform.position, run.Player.transform.position, live,
                hazardVersion == 0 ? null : point => SafeHazardReinforcement(entry, point));
            var children = new Stage02Enemy[positions.Count];
            for (int i = 0; i < children.Length; i++)
            {
                children[i] = MakeDormant(prefab, entry.Root.transform, positions[i], .17f + .27f * i);
                if (children[i].IsSecondFloorMinor) children[i].DistinguishSeamScrap(i);
                if (parent.UsesFirstFloorBalance)
                    children[i].EnableFirstFloorBalance();
            }
            return children;
        }

        private static Vector3 CombatRewardPoint(RoomTemplate template)
        {
            // Enemy anchors are authored in the room's navigable area. Prefer the one furthest from doors.
            Vector3 point = Vector3.zero;
            float best = float.PositiveInfinity;
            foreach (Vector3 candidate in template.EnemySpawns)
            {
                Vector3 horizontal = new(candidate.x, 0f, candidate.z);
                if (horizontal.sqrMagnitude >= best)
                    continue;
                best = horizontal.sqrMagnitude;
                point = horizontal;
            }
            return point;
        }

        private Stage02Enemy[] SpawnEnemies(FloorRoom room, RoomInstance entry, ref EnemyEncounter.Plan plan, int entryIndex)
        {
            if (plan == null)
                return Array.Empty<Stage02Enemy>();
            float clearance = configuration.Encounters.EntryClearance;
            var space = entry.SpawnSpace;
            List<Vector3> positions = null;
            if (plan.FirstWaveSize > 0)
            {
                var first = plan.Slice(0, plan.FirstWaveSize);
                var second = plan.Slice(plan.FirstWaveSize, plan.Roster.Length - plan.FirstWaveSize);
                // Both waves must fit from every entrance, using actual obstacle and door
                // geometry. If not, use the same smaller fight regardless of entry side.
                for (int side = 0; side < 4; side++)
                {
                    if (side != entryIndex && (room.Exits & FloorGrid.Direction(side)) == 0)
                        continue;
                    var a = space.Select(first, side, clearance);
                    var b = space.Select(second, side, clearance, 0xB34EAU);
                    if (a.Count != first.Roster.Length || b.Count != second.Roster.Length)
                    {
                        positions = null;
                        break;
                    }
                    if (side == entryIndex)
                    {
                        positions = a;
                        positions.AddRange(b);
                    }
                }
                if (positions == null)
                    plan = plan.SpaceFallback;
            }
            if (plan.IsMinorPack)
            {
                // Commit the pack only if every entrance supports the same full roster.
                positions = space.Select(plan, entryIndex, clearance);
                bool fits = positions.Count == plan.Roster.Length;
                for (int side = 0; side < 4 && fits; side++)
                    if (side != entryIndex && (room.Exits & FloorGrid.Direction(side)) != 0)
                        fits = space.Select(plan, side, clearance).Count == plan.Roster.Length;
                if (!fits)
                {
                    plan = plan.SpaceFallback;
                    positions = null;
                }
            }
            positions ??= space.Select(plan, entryIndex, clearance);
            if (encounterVersion != 0 && !plan.IsMinorPack && plan.FirstWaveSize == 0 && plan.Roster.Length > 1)
            {
                int count = positions.Count;
                for (int side = 0; side < 4 && count > 0; side++)
                    if (side != entryIndex && (room.Exits & FloorGrid.Direction(side)) != 0)
                        count = Mathf.Min(count, space.Select(plan, side, clearance).Count);
                // Do not unpair Twins or force a compromised position. A room with no safe
                // points at any one entrance still uses the safe points on the actual side.
                if (count > 0 && count < positions.Count)
                    positions.RemoveRange(count, positions.Count - count);
                if (plan.Roster[0] == Stage02Enemy.Archetype.Twins && positions.Count < 2)
                {
                    var substitute = FindEncounterEnemy(Stage02Enemy.Archetype.Puppet);
                    if (substitute != null)
                    {
                        plan = new EnemyEncounter.Plan { Budget = plan.Budget, Style = EncounterStyle.Group,
                            Roster = new[] { substitute.EnemyType }, Variants = new EnemyVariant[1] };
                        positions = space.Select(plan, entryIndex, clearance);
                    }
                }
            }
            var result = new Stage02Enemy[positions.Count];
            for (int i = 0; i < result.Length; i++)
            {
                var enemy = Instantiate(FindRoomEnemy(room.Template.Identifier, plan.Roster[i]), entry.Root.transform);
                BindChildhoodEnemyFoley(enemy);
                enemy.SetVariant(plan.Variants[i]);
                ScaleChallengeEnemy(enemy);
                if (plan.HealthScale < 1f)
                    enemy.SetChallengeHealthMultiplier(plan.HealthScale);
                if (plan.IsMinorPack)
                    enemy.EnableMinorPackApproach(IsChildhoodStart && encounterVersion >= 6);
                enemy.transform.localPosition = positions[i];
                enemy.SetProjectilePool(shots);
                int waveIndex = plan.FirstWaveSize > 0 && i >= plan.FirstWaveSize ? i - plan.FirstWaveSize : i;
                enemy.SetOpeningAttackDelay(TacticalEncounter ? .70f + .26f * waveIndex : plan.IsMinorPack ? .12f + .26f * waveIndex :
                    waveIndex == 0 ? .08f : .52f + .30f * waveIndex);
                result[i] = enemy;
            }
            if (result.Length == 2 && result[0].EnemyType == Stage02Enemy.Archetype.Twins &&
                result[1].EnemyType == Stage02Enemy.Archetype.Twins)
            {
                result[0].LinkTwin(result[1], false);
                result[1].LinkTwin(result[0], true);
            }
            return result;
        }

        private static int IndexOf(RoomExits side) => side switch
        {
            RoomExits.North => 0,
            RoomExits.East => 1,
            RoomExits.South => 2,
            RoomExits.West => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "Expected a cardinal side.")
        };
    }
}
