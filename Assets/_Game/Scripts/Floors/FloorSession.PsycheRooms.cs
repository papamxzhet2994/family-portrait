using FamilyPortrait.Childhood;
using FamilyPortrait.Combat;
using FamilyPortrait.Saving;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private PsycheRoomPlan psychePlan;
        private SavedPsyche psycheState;
        private ChildhoodIISpecialRoomKind psycheKind;
        internal FloorRoom RevealedPsycheRoom => PsycheRoomPlan.IsPsyche(psycheKind) ? psychePlan.Site : null;

        private void PreparePsycheRoom()
        {
            if (IsThirdFloor || !UseCampaignRewardPolicy || routeVersion == 0 ||
                pendingCheckpoint?.psyche == SavedPsyche.Legacy)
                return;
            psychePlan = PsycheRoomPlan.Find(Layout);
            if (psychePlan == null)
                return;
            psycheState = SavedPsyche.Eligible;
            if (pendingCheckpoint?.psyche is SavedPsyche.Consolation or SavedPsyche.Breakdown)
                SetPsycheOutcome(pendingCheckpoint.psyche == SavedPsyche.Breakdown);
        }

        private void SetPsycheOutcome(bool hurt)
        {
            psycheKind = psychePlan.Resolve(hurt);
            if (PsycheRoomPlan.IsPsyche(psycheKind))
                psycheState = hurt ? SavedPsyche.Breakdown : SavedPsyche.Consolation;
        }

        internal bool ResolvePsycheRoom(bool hurt)
        {
            if (psycheState != SavedPsyche.Eligible || Current != psychePlan.Host ||
                Status(Current) != Visit.Cleared || instances[psychePlan.Site.Id] != null)
                return false;
            SetPsycheOutcome(hurt);
            if (!PsycheRoomPlan.IsPsyche(psycheKind))
                return false;
            // A completed collection keeps the original dead end instead of an empty shop.
            var offers = SelectPsycheOffers();
            if (offers.first == null && offers.second == null)
            {
                psycheKind = ChildhoodIISpecialRoomKind.None;
                psycheState = SavedPsyche.Eligible;
                return false;
            }
            DressPsycheDoor(instances[Current.Id], Current, psychePlan.Site, true);
            Changed?.Invoke();
            return true;
        }

        private void DressPsycheDoor(RoomInstance entry, FloorRoom room, FloorRoom destination, bool reveal)
        {
            for (int i = 0; i < entry.Openings.Length; i++)
                if (entry.Openings[i] != null && Layout.TryGetNeighbor(room, FloorGrid.Direction(i), out var neighbor)
                    && neighbor == destination)
                {
                    PsycheDoor.Install(entry.Openings[i], psycheKind, reveal);
                    return;
                }
        }

        private sealed partial class EncounterSpace
        {
            // Reserve both footprints together. The same grid that protects the entry must
            // still reach both offers. A narrow custom layout keeps decoration only.
            internal bool TryPsycheApproaches(int side, Vector3? first, Vector3? second,
                out Vector3 left, out Vector3 right)
            {
                left = right = default;
                if (!first.HasValue || !second.HasValue)
                    return false;
                Vector3 start = PlayerEntry(side);
                var old = (bool[])free.Clone();
                for (int i = 0; i < free.Length; i++)
                    if (Inside(Point(i) - first.Value) || Inside(Point(i) - second.Value))
                        free[i] = false;
                var reachable = ReachableFrom(start);
                old.CopyTo(free, 0);
                return Approach(first.Value, Vector3.right, out left) && Approach(second.Value, Vector3.left, out right);

                static bool Inside(Vector3 delta) => Mathf.Abs(delta.x) < 1.38f && Mathf.Abs(delta.z) < 1.36f;

                bool Approach(Vector3 center, Vector3 toward, out Vector3 point)
                {
                    point = default;
                    float best = float.PositiveInfinity;
                    for (int i = 0; i < free.Length; i++)
                    {
                        if (!reachable[i]) continue;
                        Vector3 offset = Point(i) - center;
                        if (offset.sqrMagnitude > PsycheInterior.Reach * PsycheInterior.Reach) continue;
                        float rank = (offset - toward).sqrMagnitude + .1f * offset.z;
                        if (rank >= best) continue;
                        point = Point(i);
                        best = rank;
                    }
                    return !float.IsPositiveInfinity(best);
                }
            }

            // Use exact shape/capsule clearances for the additional second-floor
            // bodies. Never make one offer unreachable or relocate its authored
            // station. If a pair cannot fit, keep the old already reachable pair.
            internal bool TryPsychePreciseApproaches(int side,Vector3? first,Vector3? second,
                ChildhoodIISpecialRoomKind kind,out Vector3 left,out Vector3 right)
            {
                left=right=default;
                if(!first.HasValue||!second.HasValue||!PsycheRoomPlan.IsPsyche(kind))return false;
                Vector3 a=first.Value,b=second.Value,start=PlayerEntry(side);
                if(Blocked(start))return false;
                var original=(bool[])free.Clone();
                try
                {
                    for(int i=0;i<free.Length;i++)
                        if(free[i]&&Blocked(Point(i)))free[i]=false;
                    int begin=NearestFree(start);
                    if(begin<0||Vector3.ProjectOnPlane(start-Point(begin),Vector3.up).sqrMagnitude>.25f*.25f)
                        return false;
                    var reached=new bool[free.Length];
                    var pending=new System.Collections.Generic.Queue<int>();
                    pending.Enqueue(begin);reached[begin]=true;
                    while(pending.Count>0)
                    {
                        int i=pending.Dequeue();
                        if(i%width>0)Visit(i,i-1);
                        if(i%width+1<width)Visit(i,i+1);
                        if(i>=width)Visit(i,i-width);
                        if(i+width<free.Length)Visit(i,i+width);
                    }
                    return Approach(a,Vector3.right,out left)&&Approach(b,Vector3.left,out right);

                    // A four-connected edge must also remain clear between its
                    // cells, not merely have endpoints outside a rotated body.
                    void Visit(int from,int to)
                    {
                        if(!free[to]||reached[to])return;
                        Vector3 p=Point(from),q=Point(to);
                        for(int sample=1;sample<4;sample++)
                            if(Blocked(Vector3.Lerp(p,q,sample*.25f)))return;
                        reached[to]=true;pending.Enqueue(to);
                    }

                    bool Approach(Vector3 center,Vector3 toward,out Vector3 point)
                    {
                        point=default;float best=float.PositiveInfinity;
                        for(int i=0;i<reached.Length;i++)
                        {
                            if(!reached[i])continue;
                            Vector3 offset=Point(i)-center;
                            if(offset.sqrMagnitude>PsycheInterior.Reach*PsycheInterior.Reach)continue;
                            float rank=(offset-toward).sqrMagnitude+.1f*offset.z;
                            if(rank>=best)continue;
                            best=rank;point=Point(i);
                        }
                        return !float.IsPositiveInfinity(best);
                    }
                }
                finally{original.CopyTo(free,0);}

                bool Blocked(Vector3 point)=>PsycheInterior.PreciseBodyBlocks(point-a,0,kind)||
                    PsycheInterior.PreciseBodyBlocks(point-b,1,kind);
            }

        }

        // Separate memories and costs. Array order is part of the seeded offer recipe.
        private static readonly string[] Shelter =
            { RunItemLoadout.MothersSweater, RunItemLoadout.SisterGift };
        private static readonly string[] Care =
            { RunItemLoadout.OldBackpack, RunItemLoadout.LastCookie };
        private static readonly string[] Mutations =
            { RunItemLoadout.BrokenJaw, RunItemLoadout.Fuzz, RunItemLoadout.Mute, "damaged_eardrum" };
        private static readonly string[] Outbursts =
            { "nervous_system", RunItemLoadout.Overdrive, "uncontrolled_anger", RunItemLoadout.ScreamingInside };

        private void PresentPsycheRoom(RoomInstance entry, bool firstVisit)
        {
            if (entry.Psyche == null || entry.SpecialUsed)
                return;
            var offers = SelectPsycheOffers();
            entry.Psyche.Present(offers.first, offers.second, firstVisit);
        }

        private (CatalogPickup first, CatalogPickup second) SelectPsycheOffers()
        {
            bool paid = psycheKind == ChildhoodIISpecialRoomKind.Breakdown;
            string[] left = paid ? Mutations : Shelter, right = paid ? Outbursts : Care;
            // Reserve each price's own item before borrowing a spare for the opposite side.
            CatalogPickup first = Pick(left, 0x411CA838u, null);
            CatalogPickup second = Pick(right, 0x481590B5u, null);
            first ??= Pick(right, 0x411CA838u, second);
            second ??= Pick(left, 0x481590B5u, first);
            return (first, second);

            CatalogPickup Pick(string[] pool, uint salt, CatalogPickup skip)
            {
                if (UseBuildRecipe)
                    return DrawBuildPassive(psychePlan.Site, salt, BuildPool.Special, null,
                        id => id != skip?.ItemId && System.Array.IndexOf(pool, id) >= 0);
                int start = (int)(RouteRoll(psychePlan.Site, salt) % pool.Length);
                for (int i = 0; i < pool.Length; i++)
                {
                    string id = pool[(start + i) % pool.Length];
                    if (id != skip?.ItemId && !run.Player.OwnsItem(id) && ExpansionItemCatalog.Available(id, ExpansionRewardTier)
                        && FindCheckpointPickup(id) is CatalogPickup pickup)
                        return pickup;
                }
                return null;
            }
        }

        internal bool PsycheChoiceMade => RevealedPsycheRoom is FloorRoom room && instances[room.Id]?.SpecialUsed == true;

        internal CatalogPickup NearbyPsycheItem
        {
            get
            {
                if (Current == null || instances[Current.Id] is not RoomInstance entry || entry.Psyche == null ||
                    !SpecialRoomReach(entry)) return null;
                var item = entry.Psyche.Nearby(run.Player.transform)?.Item;
                return item != null && !FloorModifierIcons.Conceal(this, item.ItemId) ? item : null;
            }
        }
    }
}
