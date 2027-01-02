using System.Collections.Generic;
using System.Globalization;
using FamilyPortrait.Audio;
using FamilyPortrait.Childhood;
using FamilyPortrait.Environment;
using FamilyPortrait.Progression;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private const string RouteActionPrefix = "route.open.";
        private const string RouteDangerAction = "route.danger";
        private const string RouteTrialAction = "route.trial";
        private const string RouteEventAction = "route.event";
        private const int BrassLockPrice = 2;
        private int routeVersion;

        private enum RouteLock { Coins, Health, Shortcut, Epilogue }
        private sealed class RouteGate
        {
            public int Host, Other;
            public RouteLock Rule;
            public bool Open;
            public int OpenedAt = -1;
            public string Action => RouteActionPrefix + Host.ToString(CultureInfo.InvariantCulture) + "." +
                Other.ToString(CultureInfo.InvariantCulture);
            public bool StorableAt(int id) => id == Host || Rule == RouteLock.Shortcut && id == Other;
            public bool Between(int from, int to) => Host == from && Other == to || Other == from && Host == to;
        }

        private sealed class RouteFixture
        {
            public RouteGate Gate;
            public RoomOpening Opening;
            public GameObject Panel;
            public bool Heard;
        }

        private readonly List<RouteGate> routeGates = new(4);
        private int routeTrialRoom = -1;
        private bool routeTimedTrial;
        private float routeTrialStarted = -1f;

        private void PrepareRoutes()
        {
            if (routeVersion == 0 || Layout.UsedFallback)
                return;
            var routes = Layout.Routes;
            AddLeafGate(routes.GatedRoomId, RouteLock.Coins);
            AddLeafGate(routes.ConditionalRoomId, RouteLock.Health);
            AddLeafGate(routes.PostBossRoomId, RouteLock.Epilogue);
            if (routes.SecretShortcut is { } secret)
                routeGates.Add(new RouteGate { Host = secret.FirstRoomId, Other = secret.SecondRoomId, Rule = RouteLock.Shortcut });

            if (routes.DangerRoomId >= 0)
            {
                routeTrialRoom = routes.DangerRoomId;
                routeTimedTrial = (RouteRoll(Layout.Rooms[routeTrialRoom], 0x528A3EB9u) & 1u) != 0;
            }
        }

        private void AddLeafGate(int id, RouteLock kind)
        {
            if (id < 0)
                return;
            FloorRoom leaf = Layout.Rooms[id];
            if (SpecialKind(leaf) != ChildhoodIISpecialRoomKind.None)
                return;
            for (int i = 0; i < 4; i++)
                if (Layout.TryGetNeighbor(leaf, FloorGrid.Direction(i), out var parent))
                {
                    routeGates.Add(new RouteGate { Host = parent.Id, Other = id, Rule = kind });
                    return;
                }
        }

        private RouteGate GateBetween(FloorRoom from, FloorRoom to)
        {
            foreach (var gate in routeGates)
                if (gate.Between(from.Id, to.Id))
                    return gate;
            return null;
        }

        private static bool Concealed(RouteGate gate) => !gate.Open && gate.Rule is RouteLock.Shortcut or RouteLock.Epilogue;

        private bool HideRouteRoom(FloorRoom room)
        {
            foreach (var gate in routeGates)
                if (gate.Other == room.Id && gate.Rule == RouteLock.Epilogue && !gate.Open)
                    return true;
            return false;
        }

        internal RouteMapStyle RouteStyle(FloorRoom from, RoomExits side)
        {
            if (!Layout.TryGetNeighbor(from, side, out var to))
                return RouteMapStyle.None;
            if (IsHiddenWing(from) && !CanTraverse(from) || IsHiddenWing(to) && !CanTraverse(to))
                return RouteMapStyle.Hidden;
            RouteGate gate = GateBetween(from, to);
            if (gate != null)
                return Concealed(gate) ? RouteMapStyle.Hidden : gate.Open ? RouteMapStyle.Open : RouteMapStyle.Locked;
            int danger = Layout.Routes.DangerRoomId;
            return from.Id == danger || to.Id == danger ||
                Layout.Routes.AlternateLink is { } detour && detour.Includes(from.Id, to.Id)
                ? RouteMapStyle.Danger : RouteMapStyle.None;
        }

        private void AddRouteFixture(RoomInstance source, RoomOpening opening, RouteGate gate)
        {
            var fixture = new RouteFixture { Gate = gate, Opening = opening };
            source.RouteFixtures ??= new List<RouteFixture>(2);
            source.RouteFixtures.Add(fixture);
            if (gate.Rule is RouteLock.Shortcut or RouteLock.Epilogue &&
                Resources.Load<GameObject>("ChildhoodWallCrack") is GameObject prefab)
            {
                fixture.Panel = Instantiate(prefab, opening.transform, false);
                fixture.Panel.name = "Loose wallpaper";
                fixture.Panel.transform.localPosition = new Vector3(0f, 0f, opening.WallFrontLocalZ() - .03f);
                // The authored wall provides collision; the reused crack is a visual hint only.
                foreach (var collider in fixture.Panel.GetComponentsInChildren<Collider>(true))
                    collider.enabled = false;
            }
            RefreshRouteFixture(fixture, false);
        }

        private void RefreshRouteFixture(RouteFixture fixture, bool cue)
        {
            var gate = fixture.Gate;
            bool hidden = Concealed(gate);
            fixture.Opening.SetDoorEnabled(!hidden);
            fixture.Opening.Door.SetAccessLocked(!gate.Open && !hidden);
            if (fixture.Panel != null)
                fixture.Panel.SetActive(hidden && (gate.Rule != RouteLock.Epilogue || EpilogueAvailable()));
            if (cue && fixture.Opening.gameObject.activeInHierarchy)
            {
                if (fixture.Panel != null && !hidden)
                {
                    Vector3 threshold = fixture.Opening.transform.TransformPoint(new Vector3(0f, .06f,
                        fixture.Opening.WallFrontLocalZ() - .18f));
                    RoomInteractionAccent.Emit(fixture.Opening.transform, threshold, RoomInteractionAccent.Kind.Threshold);
                }
                Stage02Audio.Active?.PlayDoor(fixture.Opening.transform.position, false);
            }
        }

        private void RefreshRouteFixtures(bool cue = false, RouteGate only = null)
        {
            if (instances == null)
                return;
            foreach (var entry in instances)
                if (entry?.RouteFixtures != null)
                    foreach (var fixture in entry.RouteFixtures)
                        if (only == null || fixture.Gate == only)
                            RefreshRouteFixture(fixture, cue);
        }

        private bool EpilogueAvailable()
        {
            if (instances == null || Layout.Routes.DangerRoomId < 0 ||
                instances[Layout.Routes.DangerRoomId]?.RouteDangerCleared != true)
                return false;
            foreach (var room in Layout.Rooms)
                if (room.Kind == RoomKind.Boss && instances[room.Id]?.State == Visit.Cleared)
                    return true;
            return false;
        }

        private RouteFixture NearbyRouteFixture(float reach)
        {
            if (Current == null || !run.Player.CanControl || instances[Current.Id] is not RoomInstance entry ||
                entry.State == Visit.Active || entry.Combat.State == Stage02Room.Progress.Active || entry.RouteFixtures == null)
                return null;
            foreach (var fixture in entry.RouteFixtures)
            {
                if (fixture.Gate.Open || fixture.Gate.Rule == RouteLock.Epilogue && !EpilogueAvailable())
                    continue;
                var local = fixture.Opening.transform.InverseTransformPoint(motor.transform.position);
                if (Mathf.Abs(local.x) <= .96f && local.z >= -reach && local.z <= .4f)
                    return fixture;
            }
            return null;
        }

        internal string NearbyRouteAction => NearbyRouteFixture(1.7f)?.Gate.Rule switch
        {
            RouteLock.Coins => "Открыть · 2 мон.",
            RouteLock.Health => "Толкнуть дверь",
            RouteLock.Shortcut or RouteLock.Epilogue => "Проверить стену",
            _ => null
        };

        internal bool TryRouteInteraction(out string response)
        {
            response = null;
            var fixture = NearbyRouteFixture(1.7f);
            if (fixture == null)
                return false;
            RouteGate gate = fixture.Gate;
            if (gate.Rule == RouteLock.Coins && !run.Player.TryPayRouteToll(BrassLockPrice))
            {
                response = "Нужно 2 монеты";
                return true;
            }
            if (gate.Rule == RouteLock.Health && run.Player.Health.Current < 3f)
            {
                response = "Не хватает сил";
                return true;
            }

            gate.Open = true;
            gate.OpenedAt = Current.Id;
            RefreshRouteFixtures(true, gate);
            if (gate.Rule == RouteLock.Shortcut)
            {
                ProfileProgress.SecretFound("childhood-shortcut");
                run.RecordRunSecret("childhood-shortcut");
            }
            run.MarkCheckpointDirty();
            Changed?.Invoke();
            return true;
        }

        private void TickRouteCue()
        {
            var fixture = NearbyRouteFixture(3.1f);
            if (fixture == null || fixture.Heard || fixture.Gate.Rule is not (RouteLock.Shortcut or RouteLock.Epilogue))
                return;
            fixture.Heard = true;
            Stage02Audio.Active?.PlayCassetteLatch(fixture.Opening.transform.position);
        }

        private uint RouteRoll(FloorRoom room, uint salt) =>
            FloorRoutePlan.RollForRoom(Layout.Seed, room.ContentSeed, salt);

        private void ConfigureRouteReward(FloorRoom room, RoomInstance entry)
        {
            bool danger = room.Id == Layout.Routes.DangerRoomId;
            bool sideReward = room.Id == Layout.Routes.GatedRoomId || room.Id == Layout.Routes.ConditionalRoomId ||
                room.Id == Layout.Routes.PostBossRoomId;
            if (!danger && !sideReward || room.Kind == RoomKind.Challenge || entry.Reward != null || catalog?.Ready != true)
                return;
            if (UseBuildRecipe && (entry.Bonus != null || activeOffers.ContainsKey(room.Id) ||
                RouteRoll(room, 0xA1343BC5u) % 100u >= (danger ? 25u : 12u))) return;
            int rareChance = (danger ? 62 + Mathf.Min(18, difficulty.DemandingRewardChance / 3) : 34) + (HasModifier(FloorModifier.LuckyChildhood) ? 20 : 0) +
                (HasModifier(FloorModifier.EmptyPockets) ? 12 : 0) + (HasModifier(FloorModifier.FamilyPressure) && danger ? 8 : 0);
            int seed = unchecked((int)RouteRoll(room, 0xA1343BC4u));
            var owner = UseCampaignRewardPolicy ? run.Player : null;
            CatalogPickup prize = null;
            bool rare = RouteRoll(room, 0x387ECCB5u) % 100u < (uint)Mathf.Min(88, rareChance);
            if (UseBuildRecipe)
                prize = DrawBuildPassive(room, 0x9CC86211u, room.Kind == RoomKind.Secret ? BuildPool.Secret : BuildPool.Challenge, rare);
            else
            {
                if (rare) prize = catalog.PickRareBonus(seed, false, owner);
                if (prize == null) prize = catalog.PickChallenge(seed, owner);
                if (prize == null && owner != null) prize = catalog.PickAvailableCommon(seed, room.ContentSeed, false, owner);
            }
            prize = ChallengePickup(room, prize, 0x9CC86211u);
            if (prize == null)
                return;
            entry.Reward = Instantiate(prize, entry.Root.transform);
            entry.Reward.transform.localPosition = RoomPoint(room, room.Template.RewardPoint);
            entry.Reward.gameObject.SetActive(!danger || entry.Combat.State == Stage02Room.Progress.Cleared);
        }

        internal void StartRouteTrial(Stage02Room current)
        {
            routeTrialStarted = -1;
            if (Current == null || Current.Id != routeTrialRoom || current.State != Stage02Room.Progress.Active)
                return;
            routeTrialStarted = Time.time;
            run.ShowRouteTrial(routeTimedTrial ? "Победи за 24 сек." : "Победи без урона");
        }

        internal void ResolveRouteClear(bool tookHit)
        {
            if (Current == null)
                return;
            RoomInstance entry = instances[Current.Id];
            if (Current.Id == Layout.Routes.DangerRoomId && routeTrialStarted >= 0f)
            {
                entry.RouteDangerCleared = true;
                ProfileProgress.DangerousRouteCleared();
                if (entry.Reward != null)
                    entry.Reward.gameObject.SetActive(true);
                if (routeTimedTrial ? Time.time - routeTrialStarted <= 24f : !tookHit)
                {
                    entry.RouteTrialWon = true;
                    ProfileProgress.RouteTrialWon();
                    int added = run.Player.AddCoins(ModifyOptionalCoins(3));
                    run.ShowRouteTrial(added > 0 ? $"Испытание пройдено · +{added} мон." : "Испытание пройдено");
                }
            }
            routeTrialStarted = -1;
            RefreshRouteFixtures();
            Changed?.Invoke();
        }

        internal string ApplyRouteEvent()
        {
            if (Current == null || Current.Id != Layout.Routes.RareEventRoomId ||
                instances[Current.Id] is not RoomInstance entry || entry.RouteEventUsed)
                return null;
            entry.RouteEventUsed = true;
            int rareChance = 30 + (HasModifier(FloorModifier.LuckyChildhood) ? 25 : 0) +
                (HasModifier(FloorModifier.EmptyPockets) ? 20 : 0);
            if (catalog?.Ready == true && entry.Reward == null &&
                RouteRoll(Current, 0x7B9010A1u) % 100u < (uint)rareChance &&
                ChallengePickup(Current, UseBuildRecipe ? DrawBuildPassive(Current, 0xEA241853u, BuildPool.Special, true) :
                    catalog.PickRareBonus(unchecked((int)RouteRoll(Current, 0xEA241853u)), true,
                    UseCampaignRewardPolicy ? run.Player : null),
                    0x63AA0573u) is CatalogPickup prize)
            {
                entry.Reward = Instantiate(prize, entry.Root.transform);
                entry.Reward.transform.localPosition = VariantRoomPoint(Current, Current.Template.RewardPoint);
                entry.Reward.gameObject.SetActive(true);
                Changed?.Invoke();
                return "Из лотка проектора выпал предмет";
            }
            int amount = run.Player.AddCoins(ModifyOptionalCoins(2 +
                (HasModifier(FloorModifier.GoodMemories) ? 1 : 0)));
            return amount > 0 ? $"В ящике проектора: +{amount} мон." : "За проектором звякнул пустой ящик";
        }

        private void SaveRouteActions(FloorRoom room, RoomInstance entry, List<RoomActionSnapshot> actions)
        {
            foreach (var gate in routeGates)
                if (gate.OpenedAt == room.Id && gate.Open)
                    AddAction(actions, gate.Action, RoomActionFlags.EntranceOpened, true);
            AddAction(actions, RouteDangerAction, RoomActionFlags.ChallengeWon, entry.RouteDangerCleared);
            AddAction(actions, RouteTrialAction, RoomActionFlags.ChallengeWon, entry.RouteTrialWon);
            AddAction(actions, RouteEventAction, RoomActionFlags.Consumed, entry.RouteEventUsed);
        }

        private bool ValidRouteAction(FloorRoom room, RoomSnapshot state, RoomActionSnapshot action)
        {
            if (action.actionId is RouteDangerAction or RouteTrialAction)
                return room.Id == routeTrialRoom && state.status == SavedRoomStatus.Cleared &&
                    action.flags == RoomActionFlags.ChallengeWon && (action.actionId == RouteDangerAction ||
                    System.Array.Exists(state.actions, a => a.actionId == RouteDangerAction &&
                        a.flags == RoomActionFlags.ChallengeWon));
            if (action.actionId == RouteEventAction)
                return room.Id == Layout.Routes.RareEventRoomId && action.flags == RoomActionFlags.Consumed &&
                    System.Array.Exists(state.actions, a => a.actionId == QuietAction && a.flags == RoomActionFlags.Consumed);
            foreach (var gate in routeGates)
                if (gate.StorableAt(room.Id) && action.actionId == gate.Action)
                    return action.flags == RoomActionFlags.EntranceOpened;
            return false;
        }

        private bool ValidateRouteEnvelope(Dictionary<string, RoomSnapshot> saved, BossSnapshot boss,
            FloorRoom destination, int entryIndex)
        {
            foreach (var gate in routeGates)
            {
                RoomSnapshot owner = saved[CheckpointId(Layout.Rooms[gate.Host])];
                RoomSnapshot target = saved[CheckpointId(Layout.Rooms[gate.Other])];
                bool opened = System.Array.Exists(owner.actions, a => a.actionId == gate.Action &&
                    a.flags == RoomActionFlags.EntranceOpened);
                if (gate.Rule == RouteLock.Shortcut &&
                    System.Array.Exists(target.actions, a => a.actionId == gate.Action &&
                        a.flags == RoomActionFlags.EntranceOpened))
                {
                    if (opened) return false;
                    opened = true;
                }
                bool traversed = gate.Rule != RouteLock.Shortcut && target.status != SavedRoomStatus.Unvisited;
                if (entryIndex >= 0 && Layout.TryGetNeighbor(destination, FloorGrid.Direction(entryIndex), out var from))
                    traversed |= gate.Between(from.Id, destination.Id);
                if (traversed && !opened || opened && gate.Rule == RouteLock.Epilogue &&
                    (boss.status != SavedBossStatus.Defeated || Layout.Routes.DangerRoomId < 0 ||
                    !System.Array.Exists(saved[CheckpointId(Layout.Rooms[Layout.Routes.DangerRoomId])].actions,
                        a => a.actionId == RouteDangerAction && a.flags == RoomActionFlags.ChallengeWon)))
                    return false;
            }
            return true;
        }

        private void RestoreRouteActions(FloorRoom room, RoomInstance entry, RoomSnapshot state)
        {
            foreach (var action in state.actions)
            {
                if (action.actionId == RouteDangerAction)
                    entry.RouteDangerCleared = true;
                else if (action.actionId == RouteTrialAction)
                    entry.RouteTrialWon = true;
                else if (action.actionId == RouteEventAction)
                    entry.RouteEventUsed = true;
                else
                    foreach (var gate in routeGates)
                        if (gate.Host == room.Id && gate.Action == action.actionId)
                        {
                            gate.Open = true;
                            gate.OpenedAt = room.Id;
                        }
            }
        }
    }
}
