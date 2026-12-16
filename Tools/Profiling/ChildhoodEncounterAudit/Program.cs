using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using FamilyPortrait.Floors;
using FamilyPortrait.Enemies;
using FamilyPortrait.Difficulty;
using UnityEngine;
using K=FamilyPortrait.Enemies.Stage02Enemy.Archetype;
const BindingFlags Fields=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
var json=JsonDocument.Parse(File.ReadAllText("assets.json")).RootElement;
object Parse(Type t,JsonElement el) {
 if (t==typeof(string)) return el.GetString();
 if (t==typeof(int)) return el.GetInt32();
 if (t==typeof(float)) return el.GetSingle();
 if (t==typeof(bool)) return el.GetInt32()!=0;
 if (t.IsEnum) return Enum.ToObject(t,el.GetInt32());
 if (t==typeof(GameObject)) return el.GetProperty("fileID").GetInt64()==0?null:new GameObject();
 if (t==typeof(Vector2)) return new Vector2(el.GetProperty("x").GetSingle(),el.GetProperty("y").GetSingle());
 if (t==typeof(Vector2Int)) return new Vector2Int(el.GetProperty("x").GetInt32(),el.GetProperty("y").GetInt32());
 if (t.IsArray) {
 var a=Array.CreateInstance(t.GetElementType(),el.GetArrayLength());
 int n=0;foreach(var e in el.EnumerateArray())a.SetValue(Parse(t.GetElementType(),e),n++);
 return a;
 }
 var obj=Activator.CreateInstance(t);
 foreach(var f in t.GetFields(Fields)) if(el.TryGetProperty(f.Name,out var v))f.SetValue(obj,Parse(f.FieldType,v));
 return obj;
}
var cfg=(FloorConfiguration)Parse(typeof(FloorConfiguration),json.GetProperty("cfg"));
var prefabs=Enumerable.Range(0,6).Select(i=>new Stage02Enemy{EnemyType=(K)i}).ToArray();
void Assert(bool c,string what){if(!c)throw new Exception(what);}
if (json.GetProperty("second").GetBoolean())
{
    AuditSecondFloor();
    return;
}

void AuditSecondFloor()
{
    bool Small(K k) => k is K.ButtonEye or K.JackSpring or K.TinSkate or K.Viewfinder or K.SeamDoll or K.PullCord;
    var weights = cfg.ProceduralEncounters.actors.ToDictionary(a=>Enum.Parse<K>(a.id),a=>a.threat);
    foreach(var mode in new[]{"Normal","Hard"})
    {
        var difficulty = (DifficultyDefinition)Parse(typeof(DifficultyDefinition), json.GetProperty(mode));
        var seen = new HashSet<K>();
        var compositions = new HashSet<string>();
        var examples = new Dictionary<K,string>();
        int regular = 0, withSmall = 0, mixed = 0, largest = 0;
        for(int seed=0;seed<256;seed++)
        {
            var floor = FloorGenerator.Generate(cfg,seed,null,FloorModifier.None,true);
            var formats = RoomFormatPlan.Select(floor,RoomFormatPlan.CurrentVersion);
            Vector2 Size(FloorRoom r) => RoomFormatPlan.Size(formats[r.Id],r.Template.RoomSize);
            var baseline = EnemyEncounter.PlanSecondFloorWithEnvironment(floor,cfg.Encounters,FloorModifier.None,0,Size,difficulty,true);
            var previous = EnemyEncounter.PlanProceduralWithVersion(floor,baseline,cfg.Encounters,cfg.ProceduralEncounters,FloorModifier.None,Size,difficulty,true,_=>true,6);
            var plan = EnemyEncounter.PlanProceduralWithVersion(floor,baseline,cfg.Encounters,cfg.ProceduralEncounters,FloorModifier.None,Size,difficulty,true,_=>true,7);
            var repeat = EnemyEncounter.PlanProceduralWithVersion(floor,baseline,cfg.Encounters,cfg.ProceduralEncounters,FloorModifier.None,Size,difficulty,true,_=>true,7);
            foreach(var room in floor.Rooms.Where(r=>r.Kind==RoomKind.Combat && plan[r.Id]!=null))
            {
                var old=previous[room.Id]; var p=plan[room.Id]; var same=repeat[room.Id];
                Assert(!old.Roster.Any(Small),"Legacy save drew a new actor");
                Assert(p.Roster.SequenceEqual(same.Roster) && p.Variants.SequenceEqual(same.Variants) && p.FirstWaveSize==same.FirstWaveSize,"Deterministic second-floor plan");
                Assert(!p.Roster.Contains(K.SeamScrap),"Split child entered pool");
                if(room.Depth<=1 || old.Roster.All(k=>k==K.Twins))
                    Assert(p.Roster.SequenceEqual(old.Roster),"Opening or authored Twins changed");
                if(p.FirstWaveSize>0)
                {
                    Assert(!p.Roster.Any(Small),"Invasion used new actors");
                    continue;
                }
                regular++;
                int small=p.Roster.Count(Small), splits=p.Roster.Count(k=>k==K.SeamDoll);
                if(small==0) continue;
                withSmall++;
                if(small<p.Roster.Length) mixed++;
                largest=Math.Max(largest,p.Roster.Length+splits);
                seen.UnionWith(p.Roster.Where(Small));
                if (p.Roster.Length > 1)
                    foreach (var k in p.Roster.Where(Small))
                        examples.TryAdd(k, $"seed {seed}, room {room.Id} ({room.Template.Identifier}), {string.Join(",",p.Roster)}");
                compositions.Add(string.Join(",",p.Roster.OrderBy(x=>x)));
                Assert(p.Roster.Sum(k=>weights[k])+p.Variants.Sum(a=>a==EnemyVariant.Elite?2:a==EnemyVariant.None?0:1)<=p.Budget,"Second-floor budget");
                var dim=Size(room);
                bool restricted=Math.Min(dim.x,dim.y)<cfg.ProceduralEncounters.confinedWidth ||
                    dim.x*dim.y<cfg.ProceduralEncounters.confinedArea || room.Template.EnemySpawns.Length<3;
                Assert(p.Roster.Length+splits<=(restricted?3:5) && small+splits<=(restricted?2:3) && splits<=1,"Second-floor live caps");
                Assert(p.Roster.Count(k=>k==K.PullCord)<=1 && (p.Roster[0]!=K.PullCord || p.Roster.Length>1),"Support without ally");
            }
        }
        Assert(seen.Count==6,"All six new kinds reached");
        Assert(mixed>0 && withSmall<regular,"Mixed and old-only fights both present");
        foreach(var example in examples.OrderBy(x=>x.Key))
            Console.WriteLine($"{mode} sample {example.Key}: {example.Value}");
        Console.WriteLine($"{mode} 7: 256 seeds; {regular} non-invasion fights, {withSmall} with new minors, {mixed} mixed old/new; {compositions.Count} new rosters; peak {largest} including split.");
    }
}

foreach(var mode in new[]{"Normal","Hard"})
foreach(int v in new[]{5,6}) {
 var difficulty=(DifficultyDefinition)Parse(typeof(DifficultyDefinition),json.GetProperty(mode));
 var seen=new HashSet<K>();var combinations=new HashSet<string>();
 var counts=new int[16];int early=0,late=0,et=0,lt=0,total=0,mixed=0,edges=0,repeated=0,spend=0;
 var weights=cfg.ProceduralEncounters.actors.ToDictionary(a=>Enum.Parse<K>(a.id),a=>v==6?a.balancedThreat:a.threat);
 for(int seed=-128;seed<128;seed++)
 {
 var floor=FloorGenerator.Generate(cfg,seed,null,FloorModifier.None,true);
 var formats=RoomFormatPlan.Select(floor,RoomFormatPlan.CurrentVersion);
 Vector2 Size(FloorRoom r)=>RoomFormatPlan.Size(formats[r.Id],r.Template.RoomSize);
 var baseline=EnemyEncounter.PlanFloorForGeometry(floor,prefabs,cfg.Encounters,FloorModifier.None,0,Size,difficulty);
 var plan=EnemyEncounter.PlanProceduralWithVersion(floor,baseline,cfg.Encounters,cfg.ProceduralEncounters,FloorModifier.None,Size,difficulty,false,_=>true,v);
 var repeat=EnemyEncounter.PlanProceduralWithVersion(floor,baseline,cfg.Encounters,cfg.ProceduralEncounters,FloorModifier.None,Size,difficulty,false,_=>true,v);
 foreach(var room in floor.Rooms.Where(r=>r.Kind==RoomKind.Combat)) {
 var p=plan[room.Id];Assert(p.Roster.SequenceEqual(repeat[room.Id].Roster)&&p.Variants.SequenceEqual(repeat[room.Id].Variants),"determinism");
 if(room.Depth==1){Assert(p.Roster.SequenceEqual(baseline[room.Id].Roster),"tutorial");continue;}
 total++;counts[p.Roster.Length]++;
 int threat=p.Roster.Sum(k=>(int)Math.Ceiling(weights[k]*p.HealthScale))+p.Variants.Sum(a=>a==EnemyVariant.Elite?2:a==EnemyVariant.None?0:1);
 Assert(threat<=p.Budget,$"Budget {mode}, recipe {v}, {seed}, {room.Id} ({threat}/{p.Budget})");
 spend+=threat;
 if(p.FirstWaveSize!=0)continue;
 if(p.Roster.Any(k=>k<K.Mite)&&p.Roster.Any(k=>k>=K.Mite))mixed++;
 for(int side=0;side<4;side++)
   if(floor.TryGetNeighbor(room,FloorGrid.Direction(side),out var n)&&n.Id<room.Id&&n.Depth>1&&n.Kind==RoomKind.Combat&&plan[n.Id].FirstWaveSize==0)
   {edges++; if(p.Roster.OrderBy(x=>x).SequenceEqual(plan[n.Id].Roster.OrderBy(x=>x)))repeated++;}
 seen.UnionWith(p.Roster);combinations.Add(string.Join(",",p.Roster.OrderBy(x=>x)));
 var size=Size(room);int seats=Math.Clamp(room.Template.EnemySpawns.Length+1,2,5);
 bool restricted=size.x*size.y<cfg.ProceduralEncounters.confinedArea||Math.Min(size.x,size.y)<cfg.ProceduralEncounters.confinedWidth||seats<4;
 if(v==6)Assert(p.Roster.Length<=seats&&p.Roster.Length+p.Roster.Count(k=>k==K.Splitter)<=(restricted?3:5),$"Cap {seed} {room.Id}");
 Assert(p.Roster.Count(a=>a is K.Watcher or K.Mockery or K.Spitter)<=1,"ranged");
 if(room.Depth==2&&room.Id!=floor.Routes.DangerRoomId){early++;et+=threat;}
 if(room.Depth>=4&&!restricted){late++;lt+=threat;}
 }}
 Assert(seen.Count==14,"coverage");
 if(v==6){Assert(repeated*100<Math.Max(1,edges)*2,"adjacent repetition");Assert(mixed>total/3,"mixed coverage");Assert(counts.Skip(6).Sum()<total/25,"rare invasions");}
 Assert(lt/(float)late>et/(float)early,"progression");
 Console.WriteLine($"{mode} {v}: {total} fights; {mixed} mixed; {repeated}/{edges} identical adjacent pairs; avg threat {spend/(float)total:F2}; {seen.Count} kinds; {combinations.Count} ordinary compositions; by count {string.Join(",",counts.Skip(1).Take(12))}; budget used {(float)et/early:F2} early, {(float)lt/late:F2} late");
}
