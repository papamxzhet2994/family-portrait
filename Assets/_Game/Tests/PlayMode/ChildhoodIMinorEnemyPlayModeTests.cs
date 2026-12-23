#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace FamilyPortrait.Tests
{
    public sealed class ChildhoodIMinorEnemyPlayModeTests
    {
        private const BindingFlags Members=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
        private static readonly Type Enemy=Game("Enemies.Stage02Enemy"), Health=Game("Combat.Health");
        private GameObject world, adam;
        private Component health;

        private int capturedTime;
        [SetUp]
        public void StepPhysicsAtSixty()
        {
            capturedTime=Time.captureFramerate;
            Time.captureFramerate=60;
        }

        [TearDown]
        public void Clear()
        {
            Time.captureFramerate=capturedTime;
            if(world!=null)Object.DestroyImmediate(world);
        }

        [Test]
        public void AllFourHaveNativeModelsTextureMapsFoleyAnimationAndBestiaryPages()
        {
            var entries = (Array)Game("Progression.ProfileAlbumEntries").GetField("Enemies",Members).GetValue(null);
            foreach(string name in new[]{"Mite","Fly","Dustling","WindUp"})
            {
                var prefab=Load(name);
                var actor=prefab.GetComponent(Enemy);
                Assert.That(actor,Is.Not.Null);
                var id=(string)Prop(actor,"BaseBestiaryId");
                var entry=entries.Cast<object>().Single(e=>(string)e.GetType().GetField("Id",Members).GetValue(e)==id);
                var image=(string)entry.GetType().GetField("ImageResource",Members).GetValue(entry);
                Assert.That(Resources.Load<Texture2D>(image),Is.Not.Null);
                var rig=prefab.GetComponentInChildren<Animation>();
                foreach(string state in new[] {"Chase","Telegraph","Attack","Hurt","Death"})
                    Assert.That(rig.GetClip(state).length,Is.GreaterThan(.1f));
                var skin=CheckSkin(prefab,name);
                var mesh=new Mesh();
                try
                {
                    skin.BakeMesh(mesh,true);
                    var vertices=mesh.vertices.Select(v=>skin.transform.position+skin.transform.rotation*v).ToArray();
                    Assert.That(vertices.Max(v=>v.y),Is.InRange(.33f,1.08f),name+" must stand upright");
                    Assert.That(vertices.Min(v=>v.y),Is.GreaterThan(-.10f),name+" must not sink into the floor");
                }
                finally { Object.DestroyImmediate(mesh); }
                if(name=="WindUp")
                {
                    Assert.That(skin.bones.Single(b=>b.name=="Key").position.y,Is.GreaterThan(.49f));
                    Assert.That(skin.bones.Any(b=>b.name=="Head"),Is.True);
                }
                var sound=Enemy.GetField("sound",Members).GetValue(actor);
                var clips=new[]{"spawn","movement","tell","strike","hurt","death"}.Select(field=>
                    (AudioClip)sound.GetType().GetField(field,Members).GetValue(sound)).ToArray();
                Assert.That(clips.All(clip=>clip!=null&&clip.length>=.14f),Is.True);
                Assert.That(clips.Distinct().Count(),Is.EqualTo(6));
            }
        }

        private static SkinnedMeshRenderer CheckSkin(GameObject prefab,string name)
        {
            var skin=prefab.GetComponentsInChildren<SkinnedMeshRenderer>().Single();
            Assert.That(skin.sharedMesh.vertexCount,Is.InRange(1000,30000),name);
            Assert.That(skin.sharedMesh.GetIndexCount(0)/3,Is.InRange(4000,10500),name);
            Assert.That(skin.bones.Length,Is.GreaterThanOrEqualTo(5),name);
            Assert.That(skin.bones.All(b=>b!=null),Is.True,name);
            Assert.That(skin.sharedMaterials.Length,Is.EqualTo(1));
            Assert.That(skin.sharedMaterial.GetTexture("_BaseMap"),Is.Not.Null);
            Assert.That(skin.sharedMaterial.GetTexture("_BumpMap"),Is.Not.Null);
            return skin;
        }

        [Test]
        public void SkinnedActorsRetainTheirStrikesAndMoveAboveTheFloor()
        {
            var mesh = new Mesh();
            var vertices = new System.Collections.Generic.List<Vector3>();
            try
            {
                foreach (string name in new[] { "Mite", "Fly", "Dustling", "WindUp", "Tick",
                    "Spitter", "Popper", "Splitter", "SplitterWhelp" })
                {
                    var actor = Object.Instantiate(Load(name));
                    try
                    {
                        var skin = CheckSkin(actor,name);
                        var behaviour = actor.GetComponent(Enemy);
                        var strike = (Mesh)Enemy.GetField("strikeMesh",Members).GetValue(behaviour);
                        Assert.That(strike.name,Is.EqualTo(name));
                        Assert.That(Enemy.GetField("strikeMaterial",Members).GetValue(behaviour),Is.Not.Null);
                        var animation = actor.GetComponentInChildren<Animation>();
                        var pose = animation.transform.Find("ActingRoot");
                        var start = skin.bones.Select(b=>b.localRotation).ToArray();
                        float maxAngle=0f;
                        foreach (string state in new[] { "Idle", "Chase", "Attack", "Death" })
                        {
                            var clip = animation.GetClip(state);
                            for(int frame=0;frame<=12;frame++)
                            {
                                clip.SampleAnimation(animation.gameObject,clip.length*frame/12f);
                                var stretch=pose.localScale;
                                pose.localScale=Vector3.one;
                                skin.BakeMesh(mesh);
                                pose.localScale=stretch;
                                mesh.GetVertices(vertices);
                                var matrix = skin.transform.localToWorldMatrix;
                                float low = float.MaxValue;
                                foreach (var v in vertices)
                                    low = Mathf.Min(low,matrix.MultiplyPoint3x4(v).y);
                                Assert.That(low,Is.InRange(-.015f,name=="Fly" ? .48f : .07f),$"{name} {state} {frame}");
                                if(state!="Chase") continue;
                                var bones=skin.bones;
                                for(int i=0;i<bones.Length;i++)
                                    maxAngle=Mathf.Max(maxAngle,Quaternion.Angle(start[i],bones[i].localRotation));
                            }
                        }
                        Assert.That(maxAngle,Is.GreaterThan(3f),name+" needs limb motion");
                    }
                    finally { Object.DestroyImmediate(actor); }
                }
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        private static Transform Joint(Transform pose,string key) =>
            pose.GetComponentInChildren<SkinnedMeshRenderer>().bones.Single(b=>b.name==key);

        [Test]
        public void SecondWaveAnticipationReadsOnTheImportedRig()
        {
            void Check(string name, Action<Transform, Animation> assertions)
            {
                GameObject actor = Object.Instantiate(Load(name));
                try
                {
                    var rig = actor.GetComponentInChildren<Animation>();
                    rig.Stop();
                    assertions(rig.transform.Find("ActingRoot"), rig);
                }
                finally { Object.DestroyImmediate(actor); }
            }

            void Sample(Animation rig, string state, float fraction)
            {
                var clip = rig.GetClip(state);
                // Don't sample exactly at Loop clip length; Unity wraps it.
                clip.SampleAnimation(rig.gameObject, clip.length * fraction);
            }

            Check("Tick", (pose, rig) =>
            {
                Sample(rig, "Telegraph", .97f);
                Assert.That(pose.localScale.y, Is.LessThan(.82f));
                Assert.That(pose.localPosition.y, Is.LessThan(-.045f));
                Sample(rig, "Attack", .86f);
                Assert.That(Vector3.Dot(pose.forward, Vector3.up), Is.LessThan(-.33f),
                    "The body must point down on the damage-capable part of the jump.");
            });
            Check("Spitter", (pose, rig) =>
            {
                var upper = Joint(pose,"JawUpper");
                var lower = Joint(pose,"JawLower");
                Sample(rig, "Telegraph", 0f);
                var upperProbe = upper.InverseTransformPoint(upper.position + pose.forward * .15f);
                var lowerProbe = lower.InverseTransformPoint(lower.position + pose.forward * .15f);
                float Gap() => Vector3.Dot(upper.TransformPoint(upperProbe) - lower.TransformPoint(lowerProbe), pose.up);
                float closed = Gap();
                Sample(rig, "Telegraph", .97f);
                Assert.That(Gap()-closed, Is.GreaterThan(.13f), "Upper and lower jaw must open apart in upright space.");
                Sample(rig, "Attack", .98f);
                Assert.That(Gap(), Is.EqualTo(closed).Within(.02f));
            });
            Check("Popper", (pose, rig) =>
            {
                var sack = Joint(pose,"Sack");
                Sample(rig, "Telegraph", 0f);
                float rest = sack.lossyScale.magnitude;
                float MaxIn(float start, float end)
                {
                    float best = 0f;
                    for (int i = 0; i <= 16; ++i)
                    {
                        Sample(rig, "Telegraph", Mathf.Lerp(start, end, i/16f));
                        best = Mathf.Max(best, sack.lossyScale.magnitude / rest);
                    }
                    return best;
                }
                Assert.That(MaxIn(.70f, .98f), Is.GreaterThan(MaxIn(0f, .40f) + .11f));
            });
            Check("Splitter", (pose, rig) =>
            {
                var left = Joint(pose,"BudL");
                var right = Joint(pose,"BudR");
                Sample(rig, "Death", 0f);
                float joined = Vector3.Distance(left.position, right.position);
                Sample(rig, "Death", .94f);
                Assert.That(Vector3.Distance(left.position, right.position), Is.GreaterThan(joined + .15f));
            });
            Check("SplitterWhelp", (pose, rig) =>
            {
                var left = Joint(pose,"BudL");
                Sample(rig, "Death", 0f);
                Vector3 rest = left.localPosition;
                Sample(rig, "Death", .94f);
                Assert.That(left.localPosition, Is.EqualTo(rest), "A whelp collapses without a second parting gesture.");
                Assert.That(pose.GetComponentInChildren<SkinnedMeshRenderer>().bones.Any(b=>b.name=="BudR"), Is.False);
            });
        }

        [Test]
        public void RecordedFoleyHasCleanEdgesAndTellsFitTheirWindups()
        {
            float[] warning = { .22f, .29f, .21f, .54f };
            string[] names = { "Mite", "Fly", "Dustling", "WindUp" };
            for (int i = 0; i < names.Length; i++)
            {
                var actor = Load(names[i]).GetComponent(Enemy);
                var sound = Enemy.GetField("sound", Members).GetValue(actor);
                AudioClip Clip(string key) => (AudioClip)sound.GetType().GetField(key, Members).GetValue(sound);
                float Analyze(AudioClip clip)
                {
                    Assert.That(clip.channels, Is.EqualTo(1), clip.name);
                    if (clip.loadState == AudioDataLoadState.Unloaded)
                        clip.LoadAudioData();
                    var pcm = new float[clip.samples];
                    Assert.That(clip.GetData(pcm, 0), Is.True, clip.name);
                    float maximum = pcm.Max(x => Mathf.Abs(x));
                    Assert.That(maximum, Is.InRange(.12f, .92f), clip.name);
                    Assert.That(Mathf.Abs(pcm[0]), Is.LessThan(.04f), clip.name);
                    Assert.That(Mathf.Abs(pcm[pcm.Length - 1]), Is.LessThan(.04f), clip.name);
                    int onset = Array.FindIndex(pcm, x => Mathf.Abs(x) >= .06f * maximum);
                    Assert.That(onset / (float)clip.frequency, Is.InRange(0, .075f), clip.name);
                    return Mathf.Sqrt(pcm.Sum(x => x*x) / pcm.Length);
                }
                var tell = Clip("tell");
                Assert.That(tell.length, Is.LessThanOrEqualTo(warning[i] + .003f));
                Assert.That(Analyze(tell) * .79f, Is.GreaterThan(Analyze(Clip("movement")) * .45f));
                foreach (string cue in new[] { "spawn", "strike", "hurt", "death" }) Analyze(Clip(cue));
            }
        }

        [UnityTest]
        public IEnumerator MinorMovementDoesNotStackOrStealTheAttackTell()
        {
            Create(new Vector3(3.35f, 0f, 0f));
            var audioPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Audio/Stage02/Stage02Audio.prefab");
            var audio = Object.Instantiate(audioPrefab, world.transform).GetComponent(Game("Audio.Stage02Audio"));
            Invoke(audio, "Begin", 0f);
            var actor = Load("Mite").GetComponent(Enemy);
            var sound = Enemy.GetField("sound", Members).GetValue(actor);
            AudioClip Clip(string key) => (AudioClip)sound.GetType().GetField(key, Members).GetValue(sound);
            var move = Clip("movement");
            var tell = Clip("tell");
            yield return null;
            var at = new Vector3(.3f, 0f, 1.1f);
            Assert.That((bool)Invoke(audio, "PlayMinorTexture", move, at, .3f, false), Is.True);
            for (int i = 0; i < 6; i++)
                Assert.That((bool)Invoke(audio, "PlayMinorTexture", move, at, .3f, false), Is.False);
            Invoke(audio, "PlayMinorAttackTell", tell, at);
            var voices = (AudioSource[])audio.GetType().GetField("voices", Members).GetValue(audio);
            var warning = voices.Single(source => source.clip == tell);
            Assert.That(warning.transform.position, Is.EqualTo(at));
            Assert.That(warning.volume, Is.EqualTo(.79f));
            Assert.That(warning.pitch, Is.EqualTo(1f));
            // Expire the general cadence test without expiring the warning's quiet window.
            audio.GetType().GetField("nextMinorTextureCue", Members).SetValue(audio, 0d);
            Assert.That((bool)Invoke(audio, "PlayMinorTexture", move, at, .3f, false), Is.False);
            Assert.That(warning.clip, Is.SameAs(tell));
        }

        [UnityTest]
        public IEnumerator FlyClearsALowBlockerAndReturnsToScreamHeight()
        {
            Create(new Vector3(3.35f,0f,0f));
            Solid("Low side table",new Vector3(0f,.26f,0f),new Vector3(.68f,.52f,2.4f));
            var actor=Spawn("Fly",new Vector3(-1.23f,0f,0f));
            var body=Enemy.GetField("body",Members).GetValue(actor);
            float probe=(float)body.GetType().GetMethod("DashClearance",Members).Invoke(body,new object[]{Vector3.right,1.28f});
            bool route=(bool)body.GetType().GetMethod("FindFlyCrossing",Members).Invoke(body,new object[]{Vector3.right,2.42f,.90f});
            bool ground=(bool)body.GetType().GetMethod("HasGround",Members).Invoke(body,new object[]{new Vector3(1.19f,0f,0f)});
            float raised=(float)body.GetType().GetMethod("Clearance",Members)
                .Invoke(body,new object[]{new Vector3(-1.23f,.90f,0f),Vector3.right,2.42f,.20f,true});
            TestContext.WriteLine($"Fly initial probe={probe:F2}, raised route={route}, raised={raised:F2}, floor={ground}.");
            yield return Until(()=>(bool)Prop(actor,"IsFlyingOverFurniture"),
                ()=> $"Fly did not launch: {actor.transform.position} in {Prop(actor,"CurrentState")}, probe={probe:F2}, route={route}");
            float maxY=0f;
            while((bool)Prop(actor,"IsFlyingOverFurniture"))
            {
                maxY=Mathf.Max(maxY,actor.transform.position.y);
                Assert.That(Prop(actor,"CurrentState").ToString(),Is.Not.EqualTo("Attack"));
                yield return null;
            }
            Assert.That(maxY,Is.GreaterThan(.67f));
            Assert.That(actor.transform.position.x,Is.GreaterThan(.55f));
            yield return Until(()=>actor.transform.position.y<.16f);
            Assert.That((float)Prop(health,"Current"),Is.EqualTo(30f));
        }

        [UnityTest]
        public IEnumerator FlyKeepsBeatingItsWingsWhileBlocked()
        {
            Create(new Vector3(3.45f,0f,0f));
            Solid("Wall",new Vector3(0f,1.3f,0f),new Vector3(.54f,2.6f,12f));
            var actor = Spawn("Fly",new Vector3(-1.32f,0f,0f),inRoom:true);
            yield return Until(() => Prop(actor,"CurrentState").ToString()=="Chase");
            var rig = actor.GetComponentInChildren<Animation>();
            var wing = Joint(rig.transform.Find("ActingRoot"),"WingL");
            // Hold the chase clip on a single frame to isolate the wing layer.
            var first = wing.localRotation;
            float excursion = 0f;
            for (int i=0; i<16; i++)
            {
                yield return null;
                rig["Chase"].normalizedTime = 0f;
                rig.Sample();
                excursion = Mathf.Max(excursion,Quaternion.Angle(first,wing.localRotation));
            }
            Assert.That(excursion,Is.GreaterThan(22f));
        }

        [Test]
        public void CloseAttacksArticulateTheContactJointsWithoutATell()
        {
            foreach (var (name, bone) in new[] {
                ("Mite","JawL"), ("Fly","Tail"), ("Dustling","ArmR"), ("WindUp","LegL0"),
                ("Tick","LegR1"), ("Spitter","JawLower"), ("Popper","Sack"),
                ("Splitter","BudR"), ("SplitterWhelp","BudL") })
            {
                var actor = Object.Instantiate(Load(name));
                try
                {
                    var rig = actor.GetComponentInChildren<Animation>();
                    var joint = Joint(rig.transform.Find("ActingRoot"),bone);
                    var attack = rig.GetClip("Attack");
                    attack.SampleAnimation(rig.gameObject,0f);
                    var rest = joint.localRotation;
                    float peak = 0f;
                    for (int i=1;i<=24;i++)
                    {
                        attack.SampleAnimation(rig.gameObject,attack.length*i/24f);
                        peak = Mathf.Max(peak, Quaternion.Angle(rest,joint.localRotation));
                    }
                    Assert.That(peak,Is.GreaterThan(9f),name+" "+bone);
                }
                finally { Object.DestroyImmediate(actor); }
            }
        }

        [UnityTest]
        public IEnumerator FlyCannotClearATallWall()
        {
            Create(new Vector3(3.45f,0,0));
            Solid("Full height wall",new Vector3(0f,1.3f,0f),new Vector3(.54f,2.6f,12f));
            var actor=Spawn("Fly",new Vector3(-1.32f,0f,0f));
            float end=Time.time+2.35f;
            while(Time.time<end)
            {
                Assert.That((bool)Prop(actor,"IsFlyingOverFurniture"),Is.False);
                Assert.That(actor.transform.position.x,Is.LessThan(-.25f));
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator DustlingHurtsAtContactButNotDuringItsApproach()
        {
            Create(Vector3.zero);
            var actor=Spawn("Dustling",new Vector3(-1.6f,0,0));
            bool close=false;
            float closest=100f;
            var trace=new System.Collections.Generic.HashSet<string>();
            yield return Until(()=>
            {
                if((float)Prop(health,"Current")<30f)return true;
                closest=Mathf.Min(closest,Vector3.Distance(adam.transform.position,actor.transform.position));
                close |= closest<.78f;
                trace.Add(Prop(actor,"CurrentState").ToString());
                return false;
            },()=> $"Dustling did not deal contact damage (closest {closest:F3}; {actor.transform.position}; states {string.Join(",",trace)}).");
            Assert.That(close,Is.True);
            Assert.That((float)Prop(health,"Current"),Is.EqualTo(29f));
            var position=actor.transform.position;
            Assert.That(Mathf.Abs(position.x),Is.LessThan(.72f));
        }

        [UnityTest]
        public IEnumerator WindUpMovesStraightWhenAdamDodges()
        {
            Create(Vector3.zero);
            var actor=Spawn("WindUp", new Vector3(-3.3f,0,0), inRoom: true);
            yield return Until(()=>Prop(actor,"CurrentState").ToString()=="Attack");
            Vector3 from=actor.transform.position;
            Vector3 aim=(Vector3)Enemy.GetField("lockedAim",Members).GetValue(actor);
            for (int i = 0; i < 36 && Prop(actor,"CurrentState").ToString() == "Attack"; ++i)
            {
                adam.GetComponent<CharacterController>().Move(Vector3.forward * (3.4f / 60f));
                yield return null;
            }
            Assert.That(Prop(actor,"CurrentState").ToString(), Is.EqualTo("Recovery"));
            Vector3 moved=actor.transform.position-from;moved.y=0f;
            Assert.That(Vector3.Dot(moved,aim),Is.GreaterThan(2.5f));
            Assert.That(Vector3.ProjectOnPlane(moved,aim).magnitude,Is.LessThan(.20f));
            Assert.That((float)Prop(health,"Current"),Is.EqualTo(30f));
        }

        [UnityTest]
        public IEnumerator TickCommitsToItsLandingAndCanBeDodged()
        {
            Create(Vector3.zero);
            var actor = Spawn("Tick", new Vector3(-2.85f, 0, 0), inRoom: true);
            yield return Until(() => Prop(actor, "CurrentState").ToString() == "Attack");
            var before = actor.transform.position;
            Vector3 direction = (Vector3)Enemy.GetField("lockedAim", Members).GetValue(actor);
            float committedTravel = (float)Enemy.GetField("plannedTravel", Members).GetValue(actor);
            var motor = adam.GetComponent<CharacterController>();
            float peak = actor.transform.position.y;
            while (Prop(actor, "CurrentState").ToString() == "Attack")
            {
                motor.Move(Vector3.forward * (3.4f / 60f));
                peak = Mathf.Max(peak, actor.transform.position.y);
                yield return null;
            }
            Vector3 step = Vector3.ProjectOnPlane(actor.transform.position - before, Vector3.up);
            Assert.That(peak - before.y, Is.GreaterThan(.33f));
            Assert.That(Vector3.Dot(step, direction), Is.EqualTo(committedTravel).Within(.22f));
            Assert.That(Vector3.ProjectOnPlane(step, direction).magnitude, Is.LessThan(.20f));
            Assert.That((float)Prop(health, "Current"), Is.EqualTo(30f));
        }

        [UnityTest]
        public IEnumerator PopperRunsThenBurstsOnlyWithinRadiusAndLineOfSight()
        {
            for (int variation = 0; variation < 3; variation++)
            {
                Create(Vector3.zero);
                var actor = Spawn("Popper", new Vector3(-2.25f, 0, 0), inRoom: true);
                var flesh = (Component)Prop(actor, "EnemyHealth");
                yield return Until(() => Prop(actor, "CurrentState").ToString() == "Attack");
                Vector3 start = actor.transform.position;
                yield return new WaitForSeconds(.24f);
                Assert.That(Vector3.Distance(start, actor.transform.position), Is.InRange(.28f, .65f));
                Assert.That((float)Prop(health, "Current"), Is.EqualTo(30f));
                if (variation == 1) adam.transform.position = new Vector3(0, 0, 3f);
                if (variation == 2)
                {
                    Vector3 between = Vector3.Lerp(adam.transform.position, actor.transform.position, .5f) + Vector3.up * .5f;
                    Solid("Cover introduced during fuse", between, new Vector3(.12f, 1f, 1.4f));
                }
                Physics.SyncTransforms();
                yield return Until(() => (bool)Prop(flesh, "IsDead"));
                Assert.That((float)Prop(health, "Current"), Is.EqualTo(variation == 0 ? 29f : 30f), $"Fuse variation {variation}");
                Object.DestroyImmediate(world);
                world = null;
                yield return null;
            }
        }

        [Test]
        public void SecondWaveHasDistinctArtMotionFoleyAndBestiary()
        {
            string root = "ChildhoodIMinor/";
            foreach (string name in new[] { "Tick", "Spitter", "Popper", "Splitter" })
            {
                var prefab = Load(name);
                var actor = prefab.GetComponent(Enemy);
                Assert.That(Resources.Load<Texture2D>(root + "Bestiary/" + name), Is.Not.Null);
                Assert.That(Prop(actor, "BaseBestiaryId"), Is.EqualTo(name.ToLowerInvariant()));
                var skin=CheckSkin(prefab,name);
                if (name=="Spitter")
                    Assert.That(Enemy.GetField("offenseOrigin",Members).GetValue(actor),
                        Is.EqualTo(skin.bones.Single(b=>b.name=="JawUpper").Find("Spit socket")));
                var animation = prefab.GetComponentInChildren<Animation>();
                foreach (string state in new[] { "Idle", "Chase", "Reposition", "Spawn", "Telegraph", "Attack", "Recovery", "Hurt", "Death" })
                    Assert.That(animation.GetClip(state)?.length ?? 0f, Is.GreaterThan(.15f), name + " " + state);
                var sound = Enemy.GetField("sound", Members).GetValue(actor);
                var clips = new[] { "spawn", "movement", "tell", "strike", "hurt", "death" }
                    .Select(k => (AudioClip)sound.GetType().GetField(k, Members).GetValue(sound)).ToArray();
                Assert.That(clips.All(c => c != null && c.channels == 1 && c.length >= .14f), Is.True);
                Assert.That(clips.Distinct().Count(), Is.EqualTo(6));
            }
        }

        [UnityTest]
        public IEnumerator AdultStingersFollowBothHeadsAndWhelpKeepsItsOwnPattern()
        {
            foreach (string name in new[] { "Splitter", "SplitterWhelp" })
            {
                Create(Vector3.zero);
                var actor = Spawn(name, Vector3.left * 1.48f, inRoom:true);
                yield return Until(() => Prop(actor,"CurrentState").ToString()=="Attack");
                yield return null; // StrikeView writes its property block in LateUpdate.
                var strike = actor.transform.Find("Physical strike");
                Assert.That(strike, Is.Not.Null, name);
                var block = new MaterialPropertyBlock();
                strike.GetComponent<MeshRenderer>().GetPropertyBlock(block);
                Vector4 span = block.GetVector("_BudOffset");
                if (name=="Splitter")
                {
                    Assert.That(span.w, Is.EqualTo(1f));
                    Assert.That(Mathf.Abs(span.x), Is.InRange(.12f,.62f), "One sting root per head");
                }
                else Assert.That(span, Is.EqualTo(Vector4.zero), "The whelp has only one head");
                Object.DestroyImmediate(world);
                world = null;
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator SplitterAndWhelpCanHitAtCapsuleContactOncePerSwing()
        {
            foreach (string name in new[] { "Splitter", "SplitterWhelp" })
            {
                Create(Vector3.zero);
                var actor = Spawn(name, Vector3.left * 1.48f, inRoom: true);
                yield return Until(() => Prop(actor, "CurrentState").ToString() == "Attack");
                Assert.That((float)Prop(health, "Current"), Is.EqualTo(30f), name);
                yield return Until(() => Prop(actor, "CurrentState").ToString() == "Recovery");
                Assert.That((float)Prop(health, "Current"), Is.EqualTo(29f), name);
                Object.DestroyImmediate(world);
                world = null;
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator CloseScreamHitsSplitterWhelpAtContactDistance()
        {
            Create(Vector3.zero);
            var foe = Spawn("SplitterWhelp", Vector3.forward * .50f);
            yield return null;
            Physics.SyncTransforms();
            var wave = new GameObject("Close scream", typeof(MeshFilter), typeof(MeshRenderer));
            wave.transform.SetParent(world.transform);
            var shot = wave.AddComponent(Game("Combat.CombatProjectile"));
            Invoke(shot, "Initialize", new object[] { null });
            var launch = shot.GetType().GetMethod("Launch", Members);
            var args = launch.GetParameters().Select(p => p.DefaultValue).ToArray();
            object[] settings = { adam.transform.position + new Vector3(0, 1.4f, .43f), Vector3.forward,
                adam, 4f, 10f, 8f, .33f, 2f, false, false, ~0 };
            Array.Copy(settings, args, settings.Length);
            launch.Invoke(shot, args);
            yield return new WaitForSeconds(.16f);
            Assert.That(Prop(foe, "IsDefeated"), Is.True, "The near end of the scream passed above the whelp.");
        }

        [UnityTest]
        public IEnumerator FallenMiteReturnsToFloorAndCancelsItsStrike()
        {
            Create(Vector3.zero);
            var foe = Spawn("Mite", Vector3.forward * .7f);
            yield return Until(() => Prop(foe, "CurrentState").ToString() == "Telegraph");
            var motor = foe.GetComponent<CharacterController>();
            motor.enabled = false;
            foe.transform.position += Vector3.down * 2f;
            motor.enabled = true;
            yield return new WaitForSeconds(.70f);
            Assert.That(Prop(health, "Current"), Is.EqualTo(30f));
            Assert.That(foe.transform.position.y, Is.InRange(-.08f, .15f));
            Assert.That(motor.enabled, Is.True);
            Assert.That(Prop(foe, "IsDefeated"), Is.False);
        }

        private void Create(Vector3 target)
        {
            world=new GameObject("Small enemy playback fixture");
            Solid("Walkable floor",new Vector3(0f,-.11f,0f),new Vector3(18f,.20f,14f));
            adam=new GameObject("Adam test target");
            adam.transform.SetParent(world.transform);
            adam.transform.position=target;
            var capsule=adam.AddComponent<CharacterController>();capsule.height=1.5f;capsule.radius=.30f;
            capsule.center=Vector3.up*.75f;
            health=adam.AddComponent(Health);
            Health.GetMethod("Configure",Members).Invoke(health,new object[]{30f,0f});
        }

        private void Solid(string name,Vector3 position,Vector3 size)
        {
            var block=new GameObject(name){layer=LayerMask.NameToLayer("EnvironmentSolid")};
            block.transform.SetParent(world.transform);
            block.transform.position=position;
            block.AddComponent<BoxCollider>().size=size;
        }

        private Component Spawn(string name,Vector3 at, bool inRoom = false)
        {
            var actor=Object.Instantiate(Load(name),at,Quaternion.identity,world.transform).GetComponent(Enemy);
            Physics.SyncTransforms();
            if (inRoom) Invoke(actor, "EnableFirstFloorBalance");
            Enemy.GetMethod(inRoom ? "ActivateInRoom" : "Activate",Members).Invoke(actor,new object[]{adam.transform});
            return actor;
        }

        private static IEnumerator Until(Func<bool> done, Func<string> error=null)
        {
            float end=Time.realtimeSinceStartup+9f;
            while(!done()&&Time.realtimeSinceStartup<end)yield return null;
            Assert.That(done(),Is.True,error?.Invoke() ?? "Expected enemy mechanic did not start or finish.");
        }

        private static GameObject Load(string name)
        {
            var asset=Resources.Load<GameObject>("ChildhoodIMinor/Actors/"+name);
            Assert.That(asset,Is.Not.Null,name);
            return asset;
        }
        private static object Invoke(Component component, string method, params object[] args) =>
            component.GetType().GetMethod(method, Members).Invoke(component, args);

        private static object Prop(object o,string name)=>o.GetType().GetProperty(name,Members).GetValue(o);
        private static Type Game(string name)=>Type.GetType("FamilyPortrait."+name+", Assembly-CSharp",true);
    }
}
#endif
