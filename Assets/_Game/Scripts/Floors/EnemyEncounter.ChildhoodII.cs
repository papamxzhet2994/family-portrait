using System;
using System.Collections.Generic;
using FamilyPortrait.Difficulty;
using FamilyPortrait.Enemies;
using UnityEngine;
using Kind = FamilyPortrait.Enemies.Stage02Enemy.Archetype;

namespace FamilyPortrait.Floors
{
    internal static partial class EnemyEncounter
    {
        private static readonly Kind[] ChildhoodIISingles =
            { Kind.Puppet, Kind.Hollow, Kind.Grudge, Kind.Reflection, Kind.BrokenDoll };

        // Ordered pools per theme; distinct body roles make furniture and sight lines matter.
        private static readonly Kind[][] ChildhoodIIGroups =
        {
            new[] { Kind.Puppet, Kind.Hollow }, new[] { Kind.Puppet, Kind.Grudge },
            new[] { Kind.Grudge, Kind.BrokenDoll }, new[] { Kind.Grudge, Kind.Reflection },
            new[] { Kind.BrokenDoll, Kind.Hollow }, new[] { Kind.Puppet, Kind.Reflection },
            new[] { Kind.Twins, Kind.Twins }, new[] { Kind.BrokenDoll, Kind.Puppet }
        };

        internal static Plan[] PlanSecondFloor(FloorLayout floor, EncounterTuning tuning, FloorModifier modifiers,
            int pressure, Func<FloorRoom, Vector2> effectiveSize, DifficultyDefinition difficulty = null)
            => PlanSecondFloorWithEnvironment(floor, tuning, modifiers, pressure, effectiveSize, difficulty, false);

        internal static Plan[] PlanSecondFloorWithEnvironment(FloorLayout floor, EncounterTuning tuning,
            FloorModifier modifiers, int pressure, Func<FloorRoom, Vector2> effectiveSize,
            DifficultyDefinition difficulty, bool environmentEncounters)
            => PlanSecondFloorCore(floor, tuning, modifiers, pressure, effectiveSize, difficulty, environmentEncounters, false);

        // Room hazard identities are recorded in checkpoints and must use the original encounter shapes.
        internal static Plan[] PlanSecondFloorLegacyLayout(FloorLayout floor, EncounterTuning tuning,
            FloorModifier modifiers, int pressure, Func<FloorRoom, Vector2> effectiveSize,
            DifficultyDefinition difficulty, bool environmentEncounters)
            => PlanSecondFloorCore(floor, tuning, modifiers, pressure, effectiveSize, difficulty, environmentEncounters, true);

        private static Plan[] PlanSecondFloorCore(FloorLayout floor, EncounterTuning tuning,
            FloorModifier modifiers, int pressure, Func<FloorRoom, Vector2> effectiveSize,
            DifficultyDefinition difficulty, bool environmentEncounters, bool legacyLayout)
        {
            var result = new Plan[floor.Rooms.Count];
            int bossDepth = 5, eliteRooms = 0, specialRooms = 0;
            var order = new List<FloorRoom>();
            var seen = new Dictionary<int, int>();
            foreach(var room in floor.Rooms)
            {
                if(room.Kind==RoomKind.Combat)order.Add(room);
                if(room.Kind==RoomKind.Boss)bossDepth=room.Depth;
            }
            order.Sort((a,b)=>a.Depth==b.Depth?a.Id.CompareTo(b.Id):a.Depth.CompareTo(b.Depth));
            bool quiet=(modifiers & FloorModifier.QuietDay)!=0;
            bool strange=(modifiers & FloorModifier.BrokenReality)!=0;
            if((modifiers & FloorModifier.FamilyPressure)==0)pressure=0;
            // The one inherited cameo is chosen per floor, not once per room.
            int cameo=order.Count>3 && Mix((uint)floor.Seed ^ 0x75E6D012u)%100u<44u ?
                (int)(Mix((uint)floor.Seed ^ 0x103CB009u)%(uint)(order.Count-3))+3 : -1;
            for(int index=0;index<order.Count;index++)
            {
                var room=order[index];
                var dimensions=effectiveSize?.Invoke(room) ?? room.Template.RoomSize;
                float area=dimensions.x*dimensions.y;
                float shortSide=Mathf.Min(dimensions.x,dimensions.y);
                bool confined=area<147f || shortSide<9.5f ||
                    room.Template.Identifier is "ch2-linen-canyon" or "ch2-stretched-hall";
                bool danger=room.Id==floor.Routes.DangerRoomId;
                bool early=room.Depth<=1;
                uint seed=Mix(unchecked((uint)floor.Seed) ^ unchecked((uint)room.ContentSeed) ^ 0xA29EDB06u);
                float progression=Mathf.InverseLerp(2f,Mathf.Max(4f,bossDepth),room.Depth);
                // Hard may field two different roles earlier, but never in the entry fight or a tight corridor.
                bool earlyMixed = difficulty?.EarlierMixedGroups == true;
                bool earlyBudgetRoll = room.Depth is 2 or 3 && earlyMixed &&
                    Mix(seed ^ 0x7d119a5du) % 100u < 60u;
                bool bonusBudgetAllowed = legacyLayout ? room.Depth >= 4 :
                    !confined && (room.Depth >= 4 || earlyBudgetRoll);
                int difficultyBudget = bonusBudgetAllowed ? difficulty?.EncounterBudgetBonus ?? 0 : 0;
                int specialChance = legacyLayout ? tuning.SpecialChance : tuning.SpecialChance * 4 / 5;
                int specialBonus = difficulty?.SpecialChanceBonus ?? 0;
                if (!legacyLayout)
                    specialBonus = specialBonus * 2 / 3;
                int eliteBaseChance = legacyLayout ? tuning.EliteChance : tuning.EliteChance * 4 / 5;
                int budget=early ? 3 : Mathf.Clamp(
                    Mathf.RoundToInt(Mathf.Lerp(tuning.EarlyBudget,tuning.LateBudget,progression))+
                    (danger ? 1:0)+(room.Depth>=4 ? Mathf.Clamp(pressure,0,2):0) + difficultyBudget,
                    3,confined?Mathf.Max(3,tuning.CrampedBudget):8);
                var fav=Featured(room.Template.Identifier);
                var single=ChooseSecondSingle(seed,fav,budget,confined,seen);
                Kind[] actors={single};
                EncounterStyle style=EncounterStyle.Group;
                bool canGroup=!early && !quiet && room.Depth>= (earlyMixed?2:3) &&
                    room.Template.EnemySpawns.Length>=2;
                if(canGroup)
                {
                    if(index==cameo && !confined)
                    {
                        var old = fav is Kind.BrokenDoll or Kind.Puppet ? Kind.Whisper : Kind.Watcher;
                        if(SecondCost(single)+SecondCost(old)<=budget && (!Ranged(single)||!Ranged(old)))
                            actors=new[]{single,old};
                    }
                    if(actors.Length==1 && (danger || seed%100u<(confined?47u:83u)))
                        actors=ChooseSecondGroup(seed,fav,budget,confined,seen) ?? actors;
                }

                bool special=!early && !quiet && !confined && room.Depth>=3 &&
                    specialRooms<tuning.MaxSpecialRooms+(strange?1:0);
                if (environmentEncounters && special)
                {
                    bool pair = actors.Length >= 2 && actors[0] != Kind.Twins;
                    bool eliteEligible = !danger && actors[0] != Kind.Twins && room.Depth >= 4 &&
                        eliteRooms < (difficulty?.EliteRoomLimit ?? 1) && budget >= SecondCost(single) + 2;
                    uint eliteRoll = Mix(seed ^ 0xfa31u) % 100u;
                    int eliteChance = Mathf.Min(58, eliteBaseChance / 2 +
                        (difficulty?.EliteChanceBonus ?? 0) + (strange ? 14 : 0));
                    if (eliteEligible && eliteRoll < eliteChance)
                    {
                        actors = new[] { single };
                        style = EncounterStyle.Elite;
                        eliteRooms++;
                    }
                    else if (pair)
                    {
                        uint scenarioRoll = Mix(seed ^ 0xc13au) % 100u;
                        int waveThreshold = Mathf.Clamp(specialChance / 2 +
                            specialBonus, 0, 68);
                        int ambushThreshold = Mathf.Min(93, waveThreshold + specialChance / 3);
                        if (danger || scenarioRoll < waveThreshold)
                        {
                            style = EncounterStyle.Waves;
                            // Sometimes the second wave has two roles. Never grow the room's threat
                            // budget or split the authored Twins pair.
                            if (room.Template.EnemySpawns.Length >= 3 && area >= 172f && shortSide >= 10f &&
                                Mix(seed ^ 0x64c31u) % 100u < 53u)
                                actors = AddSecondWaveActor(actors, budget);
                        }
                        else if (scenarioRoll < ambushThreshold)
                            style = EncounterStyle.Ambush;
                    }
                }
                else if(special && actors.Length==1 && eliteRooms<(difficulty?.EliteRoomLimit ?? 1) &&
                    budget>=SecondCost(actors[0])+2 && room.Depth>=4 &&
                    Mix(seed ^ 0xfa31u)%100u<Mathf.Min(72,eliteBaseChance+(difficulty?.EliteChanceBonus ?? 0)+(strange?18:0)))
                {
                    style=EncounterStyle.Elite;
                    eliteRooms++;
                }
                else if(special && actors.Length>=2 && actors[0]!=Kind.Twins)
                {
                    if(danger || Mix(seed ^ 0xc13au)%100u<Mathf.Min(65,specialChance/2+specialBonus))
                        style=EncounterStyle.Waves;
                    else if(Mix(seed ^ 0xcc37u)%100u<18u)style=EncounterStyle.Ambush;
                }
                if(style!=EncounterStyle.Group)specialRooms++;
                var variants=new EnemyVariant[actors.Length];
                if(style==EncounterStyle.Elite)
                    variants[0]=EnemyVariant.Elite;
                else if(!early&&!quiet&&room.Depth>=3 &&
                    Mix(seed ^ 0x7f31u)%100u<(strange?47u:19u))
                {
                    int slot=actors.Length==2&&actors[0]==Kind.Twins?0:(int)(Mix(seed ^ 0x67a2u)%(uint)actors.Length);
                    int cost=0;
                    foreach(var actor in actors)cost+=SecondCost(actor);
                    if(actors[slot]>=Kind.Puppet && budget>=cost+1)
                        variants[slot]=actors[slot] is Kind.Grudge or Kind.Hollow ? EnemyVariant.Armored : EnemyVariant.Aggressive;
                }
                int key=SecondKey(actors[0],actors.Length>1?(Kind?)actors[1]:null);
                seen.TryGetValue(key,out int count);
                seen[key]=count+1;
                result[room.Id]=new Plan{Style=style,Budget=budget,Roster=actors,Variants=variants};
            }
            return result;
        }

        private static Kind[] AddSecondWaveActor(Kind[] actors, int budget)
        {
            Kind extra = actors[0] != Kind.Puppet && actors[1] != Kind.Puppet ? Kind.Puppet : Kind.BrokenDoll;
            if (extra == actors[0] || extra == actors[1] ||
                SecondCost(actors[0]) + SecondCost(actors[1]) + SecondCost(extra) > budget)
                return actors;
            return new[] { actors[0], actors[1], extra };
        }

        private static Kind Featured(string id) => id switch
        {
            "ch2-television-tide" or "ch2-crooked-clockwall" or "ch2-drawing-wall" => Kind.Reflection,
            "ch2-missing-water" or "ch2-disconnected-room" => Kind.Hollow,
            "ch2-nursery-after" or "ch2-unwound-toyroom" => Kind.BrokenDoll,
            "ch2-linen-canyon" or "ch2-turning-table" => Kind.Grudge,
            "ch2-overgrown-frames" => Kind.Twins,
            _ => Kind.Puppet
        };

        private static Kind ChooseSecondSingle(uint seed,Kind theme,int budget,bool confined,Dictionary<int,int> seen)
        {
            Kind pick=Kind.Puppet;int best=int.MinValue;
            foreach(var type in ChildhoodIISingles)
            {
                if(SecondCost(type)>budget || confined && type==Kind.Grudge)continue;
                int key=SecondKey(type,null);seen.TryGetValue(key,out int used);
                int weight=(int)(Mix(seed^(uint)(key*109))%90u)+(type==theme?37:0)-used*52;
                if(weight<=best)continue;
                pick=type;best=weight;
            }
            return pick;
        }

        private static Kind[] ChooseSecondGroup(uint seed,Kind theme,int budget,bool confined,Dictionary<int,int> seen)
        {
            Kind[] best=null;int score=int.MinValue;
            foreach(var group in ChildhoodIIGroups)
            {
                if(SecondCost(group[0])+SecondCost(group[1])>budget ||
                    confined && (group[0] is Kind.Grudge or Kind.Twins || group[1]==Kind.Grudge))
                    continue;
                int key=SecondKey(group[0],group[1]);seen.TryGetValue(key,out int used);
                int value=(int)(Mix(seed^(uint)(key*31))%100u)+
                    (group[0]==theme||group[1]==theme?46:0)-used*61;
                if(value<=score)continue;
                best=group;score=value;
            }
            return best;
        }

        private static int SecondKey(Kind first,Kind? second)=>second.HasValue?
            16+Math.Min((int)first,(int)second.Value)*16+Math.Max((int)first,(int)second.Value):(int)first;

        private static int SecondCost(Kind type)=>type switch
        {
            Kind.Whisper=>1,
            Kind.Puppet or Kind.Twins or Kind.Watcher=>2,
            Kind.Hollow or Kind.Reflection or Kind.BrokenDoll=>3,
            Kind.Grudge=>4,
            _=>3
        };
    }
}