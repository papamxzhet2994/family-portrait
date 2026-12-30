using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIIGenerationTests
    {
        [Test]
        public void SeparateResourceHasAnAuthoredStartAndStableConnectedLayouts()
        {
            var floor = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            Assert.That(floor, Is.Not.Null);
            Assert.That(floor.RareRewardChance, Is.GreaterThan(0));
            Assert.That(floor.Templates.Any(room => room.Identifier == "ch2-landing"), Is.True);
            Assert.That(floor.Templates.Count(room => room.Identifier.StartsWith("ch2-", StringComparison.Ordinal)
                && (room.RoomKinds & RoomKind.Combat) != 0), Is.GreaterThanOrEqualTo(4));
            var first = UnityEditor.AssetDatabase.LoadAssetAtPath<FloorConfiguration>(
                "Assets/_Game/Settings/Childhood I Floor.asset");
            Assert.That(first.RareRewardChance, Is.Zero);
            Func<RoomTemplate, bool> baseBoss = item => NewBossTemplates.Contains(item.Identifier);
            var layouts = new System.Collections.Generic.HashSet<string>();
            for (int seed = -64; seed < 64; seed++)
            {
                int nextSeed = unchecked((int)FloorRoutePlan.RollForRoom(seed, 0, 0xC8192A6Du));
                var next = FloorGenerator.Generate(floor, nextSeed, template => baseBoss(template), FloorModifier.None, true);
                var repeat = FloorGenerator.Generate(floor, nextSeed, template => baseBoss(template), FloorModifier.None, true);
                string shape = Identity(next);
                Assert.That(shape, Is.EqualTo(Identity(repeat)));
                Assert.That(next.Rooms[0].Template.Identifier, Is.EqualTo("ch2-landing"));
                Assert.That(next.Rooms[0].Exits, Is.EqualTo(RoomExits.West));
                Assert.That(next.Rooms[0].Template.Environment.GetComponentsInChildren<Transform>(true)
                    .Any(part => part.name == "Cold apartment shell"), Is.True);
                Assert.That(next.Rooms.Count(room => room.Kind == RoomKind.Boss), Is.EqualTo(1));
                Assert.That(next.Rooms.All(room => room.Template.Environment != null), Is.True);
                layouts.Add(shape);
            }
            Assert.That(layouts.Count, Is.GreaterThan(100));
        }

        [Test]
        public void CurrentCampaignHasItsOwnRoomsAndDoesNotRepeatThePreviousBoss()
        {
            var second = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            var first = AssetDatabase.LoadAssetAtPath<FloorConfiguration>("Assets/_Game/Settings/Childhood I Floor.asset");
            var stageTwoPath = "Assets/_Game/Floors/ChildhoodII/Rooms/";
            Assert.That(second.Templates.All(t => t.Identifier.StartsWith("ch2-", StringComparison.Ordinal)), Is.True);
            foreach (var template in second.Templates)
            {
                string environment = AssetDatabase.GetAssetPath(template.Environment);
                Assert.That(environment, Does.StartWith(stageTwoPath), template.Identifier);
                Assert.That(first.Templates.Any(t => t.Environment == template.Environment), Is.False, template.Identifier);
                Assert.That(AssetDatabase.GetDependencies(environment).Where(p =>
                    p.StartsWith("Assets/_Game/Floors/ChildhoodI/Rooms/", StringComparison.Ordinal)), Is.Empty);
            }

            var campaign = Type.GetType("FamilyPortrait.Floors.ChildhoodCampaign, Assembly-CSharp", true);
            var allow = (Func<RoomTemplate, string, bool>)Delegate.CreateDelegate(
                typeof(Func<RoomTemplate, string, bool>), campaign.GetMethod("AllowsSecondBoss"));
            var roomsSeen = new HashSet<RoomKind>();
            var bossesSeen = new HashSet<string>();
            foreach (string previous in new[] { "dinner-arena", "no-signal-arena", "mr-cuddles-arena" })
            for (int seed = -128; seed < 128; seed++)
            {
                var layout = FloorGenerator.Generate(second, seed, t => allow(t, previous), FloorModifier.None, true);
                var boss = layout.Rooms.Single(r => r.Kind == RoomKind.Boss);
                Assert.That(layout.UsedFallback, Is.False, $"Seed {seed}, boss {previous}");
                Assert.That(NewBossTemplates, Does.Contain(boss.Template.Identifier));
                Assert.That(layout.Rooms.All(r => r.Template.Identifier.StartsWith("ch2-", StringComparison.Ordinal)), Is.True);
                bossesSeen.Add(boss.Template.Identifier);
                foreach(var room in layout.Rooms) roomsSeen.Add(room.Kind);
            }
            Assert.That(bossesSeen, Is.EquivalentTo(NewBossTemplates));
            CollectionAssert.IsSubsetOf(new[] { RoomKind.Shop, RoomKind.Secret, RoomKind.Event,
                RoomKind.Challenge, RoomKind.Curse, RoomKind.Sonya, RoomKind.Abandoned }, roomsSeen);
        }

        [Test]
        public void ExpandedCombatPoolActuallyVariesRoomsWithinAndAcrossRuns()
        {
            var floor = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            var bossPool = NewBossTemplates;
            var combatTemplates = new HashSet<string>();
            int distinctRuns = 0;
            for (int seed = -48; seed < 48; seed++)
            {
                var layout = FloorGenerator.Generate(floor, seed, t => bossPool.Contains(t.Identifier), FloorModifier.None, true);
                string[] combat = layout.Rooms.Where(room => room.Kind == RoomKind.Combat)
                    .Select(room => room.Template.Identifier).ToArray();
                combatTemplates.UnionWith(combat);
                if (combat.Distinct().Count() == combat.Length) distinctRuns++;
            }
            Assert.That(combatTemplates.Count, Is.GreaterThanOrEqualTo(12));
            Assert.That(distinctRuns, Is.GreaterThanOrEqualTo(86), "Room templates should rarely repeat in a single run.");
        }

        [Test]
        public void SecondFloorCombatUsesItsOwnDeterministicTeamsAndRespectsTightRooms()
        {
            var floor = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            const BindingFlags Hidden = BindingFlags.Static | BindingFlags.NonPublic;
            const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
            var planner = Type.GetType("FamilyPortrait.Floors.EnemyEncounter, Assembly-CSharp", true);
            var method = planner.GetMethod("PlanSecondFloor", Hidden);
            var seen = new HashSet<string>();
            var styles = new HashSet<string>();
            var seenVariations = new HashSet<string>();
            string[] roster = { "Puppet", "Hollow", "Twins", "Grudge", "Reflection", "BrokenDoll" };
            foreach (var factor in new[]{ FloorModifier.None, FloorModifier.BrokenReality, FloorModifier.QuietDay })
            for (int seed = -64; seed < 64; seed++)
            {
                var layout = FloorGenerator.Generate(floor, seed, t =>
                    NewBossTemplates.Contains(t.Identifier), factor, true);
                object[] args = {layout, floor.Encounters, factor, 0, null, null};
                var plans = (Array)method.Invoke(null, args);
                var repeated = (Array)method.Invoke(null, args);
                int oldEnemies = 0;
                foreach (var room in layout.Rooms.Where(room => room.Kind == RoomKind.Combat))
                {
                    var plan = plans.GetValue(room.Id);
                    var planType = plan.GetType();
                    string[] GetArray(string key, object item) => ((Array)planType.GetField(key, Fields)
                        .GetValue(item)).Cast<object>().Select(x => x.ToString()).ToArray();
                    var group = GetArray("Roster", plan);
                    var variants = GetArray("Variants", plan);
                    var style = planType.GetField("Style", Fields).GetValue(plan).ToString();
                    Assert.That(group, Is.EqualTo(GetArray("Roster", repeated.GetValue(room.Id))));
                    Assert.That(variants, Is.EqualTo(GetArray("Variants", repeated.GetValue(room.Id))));
                    Assert.That(style, Is.EqualTo(planType.GetField("Style", Fields)
                        .GetValue(repeated.GetValue(room.Id)).ToString()));
                    Assert.That(group.Any(roster.Contains), Is.True, room.Template.Identifier);
                    oldEnemies += group.Count(kind => !roster.Contains(kind));
                    seen.UnionWith(group.Where(roster.Contains));
                    styles.Add(style);
                    seenVariations.UnionWith(variants);
                    if (group.Contains("Twins"))
                    {
                        Assert.That(group, Is.EqualTo(new[]{ "Twins", "Twins" }));
                        Assert.That(style, Is.EqualTo("Group"));
                    }
                    if (room.Template.Identifier is "ch2-linen-canyon" or "ch2-stretched-hall")
                    {
                        Assert.That(group, Has.None.EqualTo("Twins"));
                        Assert.That(group, Has.None.EqualTo("Grudge"));
                    }
                    if (factor == FloorModifier.QuietDay || room.Depth <= 1)
                    {
                        Assert.That(group.Length, Is.EqualTo(1));
                        Assert.That(variants, Is.EqualTo(new[] { "None" }));
                    }
                }
                Assert.That(oldEnemies, Is.LessThanOrEqualTo(1));
            }
            Assert.That(seen, Is.EquivalentTo(roster));
            CollectionAssert.IsSubsetOf(new[] { "Group", "Waves", "Ambush", "Elite" }, styles);
            CollectionAssert.IsSubsetOf(new[] { "Armored", "Aggressive", "Elite" }, seenVariations);
            foreach (var name in roster)
                Assert.That(Resources.Load<Sprite>("ChildhoodII/Bestiary/" + name), Is.Not.Null, name);
        }

        [Test]
        public void SecondFloorRedesignMeshesKeepTheOriginalAnimationPivotsAndNoExtraColliders()
        {
            const string root = "Assets/_Game/Floors/ChildhoodII/";
            var models = new Dictionary<string, string>
            {
                ["Puppet"] = "PuppetHollowTwins", ["Hollow"] = "PuppetHollowTwins",
                ["TwinLeft"] = "PuppetHollowTwins", ["TwinRight"] = "PuppetHollowTwins",
                ["Grudge"] = "GrudgeReflectionDoll", ["Reflection"] = "GrudgeReflectionDoll",
                ["BrokenDoll"] = "GrudgeReflectionDoll",
            };
            foreach (var model in models)
            {
                var art = AssetDatabase.LoadAssetAtPath<GameObject>(root + "EnemyArt/" + model.Value + "/" + model.Key + ".prefab");
                Assert.That(art, Is.Not.Null, model.Key);
                Assert.That(art.GetComponentsInChildren<Collider>(true), Is.Empty, model.Key);
                foreach (string part in new[] { "Torso", "Head", "ArmL", "ArmR", "LegL", "LegR" })
                    Assert.That(art.transform.Find(part), Is.Not.Null, model.Key + " / " + part);
                var filters = art.GetComponentsInChildren<MeshFilter>(true);
                if (model.Key == "BrokenDoll")
                {
                    // The modern spring doll's meshes are batched by their real
                    // animation parent, with multiple textured material submeshes.
                    var pivots = new[] { "Head", "Torso", "ArmL", "ArmR", "Torso/Wind-up key" };
                    Assert.That(filters.Length, Is.EqualTo(pivots.Length), "BrokenDoll moving batches");
                    foreach (var pivot in pivots)
                    {
                        var joint = art.transform.Find(pivot);
                        Assert.That(joint, Is.Not.Null, pivot);
                        var filter = filters.Single(f => f.transform.parent == joint);
                        Assert.That(AssetDatabase.GetAssetPath(filter.sharedMesh),
                            Does.StartWith(root + "EnemyArt/ModernBrokenDoll/"), pivot);
                        var draw = filter.GetComponent<MeshRenderer>();
                        Assert.That(draw.enabled, Is.True, pivot);
                        Assert.That(draw.sharedMaterials.Length, Is.EqualTo(filter.sharedMesh.subMeshCount), pivot);
                        Assert.That(draw.sharedMaterials.All(m => m && m.mainTexture != null), Is.True, pivot);
                        Assert.That(filter.sharedMesh.vertexCount, Is.GreaterThan(16), pivot);
                        Assert.That(filter.sharedMesh.uv.Length, Is.EqualTo(filter.sharedMesh.vertexCount), pivot);
                    }
                }
                else
                {
                    var redesigned = filters.Where(filter => AssetDatabase.GetAssetPath(filter.sharedMesh).StartsWith(
                        root + "EnemyArt/Silhouette/" + model.Key + "/", StringComparison.Ordinal)).ToArray();
                    Assert.That(redesigned.Length, Is.InRange(4, 17), model.Key + " paint is batched per animated pivot");
                    Assert.That(redesigned.All(filter =>
                        filter.sharedMesh.vertexCount > 2 && filter.sharedMesh.uv.Length == filter.sharedMesh.vertexCount &&
                        filter.GetComponent<MeshRenderer>().sharedMaterial.mainTexture != null), Is.True, model.Key);
                }
            }
        }

        [Test]
        public void ActiveSecondFloorPrefabsSerializeAllNineNamedMotionClips()
        {
            string[] states = { "Idle", "Chase", "Reposition", "Spawn", "Telegraph", "Attack", "Recovery", "Hurt", "Death" };
            foreach (string model in new[] { "Puppet", "Hollow", "Twins", "Grudge", "Reflection", "BrokenDoll" })
            {
                string path = "Assets/_Game/Floors/ChildhoodII/EnemyActors/" + model + ".prefab";
                var loaded = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.That(loaded, Is.Not.Null, model);
                var actor = UnityEngine.Object.Instantiate(loaded);
                try
                {
                    var poses = actor.GetComponentInChildren<Animation>();
                    Assert.That(poses, Is.Not.Null, model);
                    foreach (string state in states)
                    {
                        var clip = poses.GetClip(state);
                        Assert.That(clip, Is.Not.Null, model + " / " + state);
                        Assert.That(clip.legacy && clip.length > .1f && AnimationUtility.GetCurveBindings(clip).Length >= 6,
                            Is.True, model + " / " + state);
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(actor); }
            }
        }

        [Test]
        public void SecondFloorSecondaryPivotsMoveAndKeepTheirOriginalClipDuration()
        {
            var bindings = new Dictionary<string, string[]>
            {
                ["Puppet"] = new[] { "Control bar", "Hinged jaw" },
                ["Hollow"] = new[] { "Inner glaze" },
                ["Twins"] = new[] { "Striker knuckles", "Receiver bell" },
                ["Grudge"] = new[] { "Coat fold" },
                ["Reflection"] = new[] { "Lagging shard 1", "Lagging shard 2", "Lagging shard 3", "Lagging shard 4" },
                ["BrokenDoll"] = new[] { "Wind-up key" },
            };
            foreach (var binding in bindings)
            {
                string path = "Assets/_Game/Floors/ChildhoodII/EnemyActors/" + binding.Key + ".prefab";
                var actor = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                try
                {
                    var poses=actor.GetComponentInChildren<Animation>();
                    var nodes=actor.GetComponentsInChildren<Transform>(true);
                    var tell=poses.GetClip("Telegraph");
                    var attack=poses.GetClip("Attack");
                    Assert.That(tell.length, Is.EqualTo(1.16f).Within(.0001f), binding.Key);
                    Assert.That(attack.length, Is.EqualTo(.63f).Within(.0001f), binding.Key);
                    foreach(var name in binding.Value)
                    {
                        var joint=nodes.Single(node=>node.name==name);
                        var curvePath=AnimationUtility.CalculateTransformPath(joint, poses.transform);
                        Assert.That(AnimationUtility.GetCurveBindings(attack).Any(curve=>curve.path==curvePath),
                            Is.True, binding.Key+" / "+name);
                        attack.SampleAnimation(poses.gameObject,attack.length*.12f);
                        var rotation=joint.localRotation;
                        var position=joint.localPosition;
                        attack.SampleAnimation(poses.gameObject,attack.length*.40f);
                        Assert.That(Quaternion.Angle(rotation,joint.localRotation)>.9f ||
                            Vector3.Distance(position,joint.localPosition)>.01f, Is.True, binding.Key+" / "+name);
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(actor); }
            }
        }

        [Test]
        public void PuppetStringsKeepBothAnimatedEndpointsAttached()
        {
            var art=AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodII/EnemyActors/Puppet.prefab");
            var actor=UnityEngine.Object.Instantiate(art);
            try
            {
                var rig=actor.GetComponentsInChildren<MonoBehaviour>(true).Single(x=>x.GetType().Name=="PuppetStrings");
                var refresh=rig.GetType().GetMethod("Refresh");
                var data=new SerializedObject(rig);
                var bar=(Transform)data.FindProperty("crossbar").objectReferenceValue;
                var anchors=data.FindProperty("anchors");
                var pegs=data.FindProperty("pegs");
                var threads=data.FindProperty("threads");
                var poses=actor.GetComponentInChildren<Animation>();
                var tell=poses.GetClip("Telegraph");
                var fall=poses.GetClip("Death");
                // FamilyFoeBuilder.StringUp attaches the imported marionette
                // to both hands, both knees and the head, not the old three-point rig.
                var expected = new[] { "HandL", "HandR", "KneeL", "KneeR", "Head" };
                Assert.That(bar, Is.Not.Null);
                Assert.That(bar.name, Is.EqualTo("Bar"));
                Assert.That(anchors.arraySize, Is.EqualTo(expected.Length));
                Assert.That(pegs.arraySize, Is.EqualTo(expected.Length));
                Assert.That(threads.arraySize, Is.EqualTo(expected.Length));
                for (int i = 0; i < expected.Length; i++)
                {
                    var anchor = anchors.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
                    var thread = threads.GetArrayElementAtIndex(i).objectReferenceValue as LineRenderer;
                    Assert.That(anchor, Is.Not.Null, expected[i]);
                    Assert.That(anchor.name, Is.EqualTo(expected[i] == "Head" ? "HeadFlex" : expected[i]));
                    Assert.That(thread, Is.Not.Null, expected[i]);
                    Assert.That(thread.name, Is.EqualTo("Thread " + expected[i]));
                }
                actor.transform.SetPositionAndRotation(new Vector3(7f,.34f,-8f),Quaternion.Euler(0,43f,0));
                foreach(var clip in new[]{tell,fall})
                foreach(float sample in new[]{.12f,.46f,.86f})
                {
                    clip.SampleAnimation(poses.gameObject,clip.length*sample);
                    refresh.Invoke(rig,null);
                    for(int i=0;i<anchors.arraySize;i++)
                    {
                        var anchor=(Transform)anchors.GetArrayElementAtIndex(i).objectReferenceValue;
                        var peg=pegs.GetArrayElementAtIndex(i).vector3Value;
                        var line=(LineRenderer)threads.GetArrayElementAtIndex(i).objectReferenceValue;
                        Assert.That(line.useWorldSpace,Is.False);
                        Assert.That(line.positionCount,Is.EqualTo(7));
                        Assert.That(Vector3.Distance(bar.TransformPoint(peg),line.transform.TransformPoint(line.GetPosition(0))),
                            Is.LessThan(.0005f));
                        Assert.That(Vector3.Distance(anchor.position,line.transform.TransformPoint(line.GetPosition(6))),
                            Is.LessThan(.0005f));
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(actor); }
        }

        [Test]
        public void SevenPerformersHaveDistinctPrimaryMotionAtGameplayScale()
        {
            string[] performers={"Puppet","Hollow","TwinLeft","TwinRight","Grudge","Reflection","BrokenDoll"};
            string[] parts={"Torso","Head","ArmL","ArmR","LegL","LegR"};
            var signatures=new Dictionary<string,List<Quaternion>>();
            foreach(string performer in performers)
            {
                string actorName=performer.StartsWith("Twin",StringComparison.Ordinal)?"Twins":performer;
                string path="Assets/_Game/Floors/ChildhoodII/EnemyActors/"+actorName+".prefab";
                var actor=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                try
                {
                    var poses=actor.GetComponentInChildren<Animation>();
                    var figure=poses.transform.Find("Acting root/"+performer);
                    Assert.That(figure,Is.Not.Null,performer);
                    figure.gameObject.SetActive(true);
                    var joints=new[]{figure}.Concat(parts.Select(name=>figure.Find(name))).ToArray();
                    var rest=joints.Select(j=>j.localRotation).ToArray();
                    var signature=new List<Quaternion>();
                    foreach(string name in new[]{"Chase","Telegraph","Attack","Recovery"})
                    {
                        var clip=poses.GetClip(name);
                        var rows=AnimationUtility.GetCurveBindings(clip);
                        foreach(var joint in joints)
                        {
                            string bindingPath=AnimationUtility.CalculateTransformPath(joint,poses.transform);
                            Assert.That(rows.Any(r=>r.path==bindingPath && r.propertyName.StartsWith("localEulerAngles",StringComparison.Ordinal)),
                                Is.True,performer+" / "+name+" / "+joint.name);
                        }
                        Assert.That(rows.All(r=>r.path.StartsWith("Acting root/",StringComparison.Ordinal)),
                            Is.True,"Animation must never move the combat root.");
                        foreach(float time in new[]{.19f,.43f,.78f})
                        {
                            clip.SampleAnimation(poses.gameObject,clip.length*time);
                            for(int j=0;j<joints.Length;j++)
                                signature.Add(Quaternion.Inverse(rest[j])*joints[j].localRotation);
                        }
                    }
                    signatures.Add(performer,signature);
                }
                finally{UnityEngine.Object.DestroyImmediate(actor);}
            }

            for(int i=0;i<performers.Length;i++)
                for(int j=i+1;j<performers.Length;j++)
                {
                    var a=signatures[performers[i]];
                    var b=signatures[performers[j]];
                    double mean=Enumerable.Range(0,a.Count)
                        .Select(k=>(double)Quaternion.Angle(a[k],b[k]))
                        .Average();
                    Assert.That(mean,Is.GreaterThan(11.0),performers[i]+" and "+performers[j]+" use too similar primary poses.");
                }
        }

        [Test]
        public void EveryAuthoredRoomHasClearRoutesBetweenItsSupportedDoors()
        {
            var floor = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
            var controller = Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp", true);
            var encounterSpace = controller.GetNestedType("EncounterSpace", BindingFlags.NonPublic);
            var canWalk = encounterSpace.GetMethod("HasUsableDoorRoutes", Instance);
            var roomType = typeof(FloorRoom).GetConstructors(Instance).Single();
            var spaceType = encounterSpace.GetConstructors(Instance).Single();
            var openingType = Type.GetType("FamilyPortrait.Environment.RoomOpening, Assembly-CSharp", true);
            var setDoor = openingType.GetMethod("SetDoorEnabled", BindingFlags.Public | Instance);
            foreach (var template in floor.Templates)
            {
                var stage = new GameObject("Clearance QA");
                try
                {
                    RoomKind kind = (template.RoomKinds & RoomKind.Combat) != 0
                        ? RoomKind.Combat : template.RoomKinds;
                    var env = UnityEngine.Object.Instantiate(template.Environment, stage.transform);
                    var room = roomType.Invoke(new object[] { 0, Vector2Int.zero, kind, template.SupportedExits,
                        3, template, 754 });
                    RoomExits found = 0;
                    foreach (Component opening in env.GetComponentsInChildren(openingType, true))
                    {
                        if (!Enum.TryParse(opening.name, out RoomExits side)) continue;
                        bool allowed = (template.SupportedExits & side) != 0;
                        if (allowed) found |= side;
                        setDoor.Invoke(opening, new object[] { allowed });
                    }
                    Assert.That(found, Is.EqualTo(template.SupportedExits), template.Identifier);
                    var space = spaceType.Invoke(new object[] { stage.transform, room, template.RoomSize,
                        null, true });
                    Assert.That(canWalk.Invoke(space, null), Is.True, template.Identifier);
                }
                finally { UnityEngine.Object.DestroyImmediate(stage); }
            }
        }

        [TestCase("dinner-arena")]
        [TestCase("no-signal-arena")]
        [TestCase("mr-cuddles-arena")]
        public void OldSecondFloorCheckpointsKeepTheOriginalCatalog(string savedBoss)
        {
            var campaign = Type.GetType("FamilyPortrait.Floors.ChildhoodCampaign, Assembly-CSharp", true);
            var getPath = campaign.GetMethod("SecondConfigurationForSavedBoss", BindingFlags.Public | BindingFlags.Static);
            var legacy = Resources.Load<FloorConfiguration>((string)getPath.Invoke(null, new object[] { savedBoss }));
            Assert.That(legacy.Templates.Any(t => t.Identifier == "exchange"), Is.True);
            var oldLayout = FloorGenerator.Generate(legacy, 2736, t => t.Identifier == savedBoss, FloorModifier.None, true);
            Assert.That(oldLayout.Rooms.Single(room => room.Kind == RoomKind.Boss).Template.Identifier, Is.EqualTo(savedBoss));
        }

        [Test]
        public void ExpandedCatalogRecognizesAnExistingSecondFloorByItsExactSignature()
        {
            var old = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloorBeforeArt");
            var expanded = Resources.Load<FloorConfiguration>("ChildhoodII/ChildhoodIIFloor");
            Assert.That(old.Templates.Count, Is.EqualTo(15));
            Assert.That(expanded.Templates.Count, Is.GreaterThan(old.Templates.Count));
            const BindingFlags RuntimeStatic = BindingFlags.Static | BindingFlags.NonPublic;
            var compute = Type.GetType("FamilyPortrait.Floors.FloorSession, Assembly-CSharp", true)
                .GetMethod("ComputeCheckpointSignature", RuntimeStatic);
            var match = Type.GetType("FamilyPortrait.Childhood.Stage02Run, Assembly-CSharp", true)
                .GetMethod("MatchesSavedCampaignLayout", RuntimeStatic);
            var snapshotType = Type.GetType("FamilyPortrait.Saving.RunSnapshot, FamilyPortrait.RunSaving", true);
            var saved = Activator.CreateInstance(snapshotType);
            var savedBoss = Activator.CreateInstance(snapshotType.GetField("boss").FieldType);
            string[] pool = { "ch2-static-archive", "ch2-nursery-stage" };
            savedBoss.GetType().GetField("eligibleTemplateIds").SetValue(savedBoss, pool);
            snapshotType.GetField("boss").SetValue(saved, savedBoss);
            snapshotType.GetField("routeVersion").SetValue(saved, 1);
            int changed = 0;
            for (int seed = 0; seed < 32; seed++)
            {
                snapshotType.GetField("seed").SetValue(saved, seed);
                var layout = FloorGenerator.Generate(old, seed, t => pool.Contains(t.Identifier), FloorModifier.None, true);
                snapshotType.GetField("layoutSignature").SetValue(saved, compute.Invoke(null,
                    new object[] { layout, "childhood-ii" }));
                Assert.That(match.Invoke(null, new[] { old, saved, "childhood-ii" }), Is.True, $"old seed {seed}");
                if (!(bool)match.Invoke(null, new[] { expanded, saved, "childhood-ii" })) changed++;
            }
            Assert.That(changed, Is.GreaterThan(0));
        }

        private static readonly string[] NewBossTemplates =
            { "ch2-puppet-master", "ch2-other-me", "ch2-uninvited" };

        private static string Identity(FloorLayout plan) => string.Join("|", plan.Rooms.Select(room =>
            $"{room.Id},{room.Cell.x},{room.Cell.y},{room.Kind},{room.Exits},{room.Template.Identifier},{room.ContentSeed}"));
    }
}
