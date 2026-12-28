using System;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Timeline;

namespace FamilyPortrait.Tests
{
    public sealed class PolishAssetTests
    {
        private const string Root = "Assets/_Game/";

        [Test]
        public void BlockedEnemyStopsCyclingItsWalkAndFastMotionRetainsABoundedCadence()
        {
            var presentation = Type.GetType("FamilyPortrait.Enemies.EnemyPresentation, Assembly-CSharp", true);
            var stride = presentation.GetMethod("StrideRate", System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Static);
            float Rate(float walked) => (float)stride.Invoke(null, new object[] { walked, 2.45f });
            Assert.That(Rate(0f), Is.Zero);
            Assert.That(Rate(.01f), Is.Zero);
            Assert.That(Rate(.32f), Is.GreaterThan(0f).And.LessThan(Rate(1f)));
            Assert.That(Rate(4f), Is.LessThanOrEqualTo(1.72f));
        }

        [Test]
        public void IntroV4HasContinuousShotsAndVoicedSubtitles()
        {
            var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(Root + "Cinematics/Intro/Opening.playable");
            Assert.That(timeline, Is.Not.Null);
            Assert.That(timeline.duration, Is.EqualTo(147.94d).Within(.01d));
            TrackAsset[] tracks = timeline.GetOutputTracks().ToArray();
            var shots = tracks.Single(track => track.GetType().Name == "IntroShotTrack")
                .GetClips().OrderBy(clip => clip.start).ToArray();
            var lines = tracks.Single(track => track.GetType().Name == "IntroDialogueTrack")
                .GetClips().OrderBy(clip => clip.start).ToArray();

            double cut = 0d;
            foreach (var shot in shots)
            {
                Assert.That(shot.start, Is.EqualTo(cut).Within(.002d), shot.displayName);
                cut = shot.end;
            }
            Assert.That(cut, Is.EqualTo(timeline.duration).Within(.002d));
            Assert.That(lines, Has.Length.EqualTo(21));
            foreach (var line in lines)
            {
                var data = new SerializedObject(line.asset);
                var clip = data.FindProperty("voice").objectReferenceValue as AudioClip;
                Assert.That(clip, Is.Not.Null, line.displayName);
                Assert.That(clip.length, Is.LessThanOrEqualTo(line.duration + .01d));
                Assert.That(data.FindProperty("russian").stringValue, Is.Not.Empty);
            }
        }

        [Serializable]
        private sealed class IntroPublishedDialogue
        {
            public IntroPublishedLine[] lines;
        }

        [Serializable]
        private sealed class IntroPublishedLine
        {
            public string id;
            public string speaker;
            public string words;
            public double from;
            public double duration;
            public float gain;
            public float lowPassHz;
        }

        [Test]
        public void IntroDialogueMatchesThePublishedRussianVoiceMap()
        {
            const string opening = Root + "Cinematics/Intro/";
            var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(opening + "Opening.playable");
            var document = AssetDatabase.LoadAssetAtPath<TextAsset>(opening + "Dialogue.ru-RU.json");
            Assert.That(timeline, Is.Not.Null);
            Assert.That(document, Is.Not.Null);
            var expected = JsonUtility.FromJson<IntroPublishedDialogue>(document.text).lines
                .ToDictionary(line => line.id, StringComparer.Ordinal);
            var clips = timeline.GetOutputTracks().Single(track => track.GetType().Name == "IntroDialogueTrack")
                .GetClips().OrderBy(clip => clip.start).ToArray();
            double previousEnd = 0;
            Assert.That(expected.Count, Is.EqualTo(clips.Length));
            var observed = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach (var clip in clips)
            {
                var asset = new SerializedObject(clip.asset);
                string id = asset.FindProperty("id").stringValue;
                Assert.That(observed.Add(id), Is.True, "Duplicate dialogue cue " + id);
                Assert.That(expected.ContainsKey(id), Is.True, "Unscripted dialogue cue " + id);
                IntroPublishedLine script = expected[id];
                var voice = (AudioClip)asset.FindProperty("voice").objectReferenceValue;
                Assert.That(voice, Is.Not.Null, id);
                Assert.That(voice.channels, Is.EqualTo(1), id);
                Assert.That(voice.length, Is.LessThanOrEqualTo(clip.duration + .001), id);
                Assert.That(clip.start, Is.GreaterThanOrEqualTo(previousEnd - .001), id);
                previousEnd = clip.end;
                bool original = id == "door.scream" || id == "room.child";
                Assert.That(AssetDatabase.GetAssetPath(voice),
                    Does.Contain(original ? "/VoiceV4/" : "/VoiceRestage/"), id);
                if (id == "room.echo_stop")
                    Assert.That(voice.name, Is.EqualTo(id), "Elena's remembered line has its own take.");
                Assert.That(clip.start, Is.EqualTo(script.from).Within(.002), id);
                Assert.That(clip.duration, Is.EqualTo(script.duration).Within(.002), id);
                Assert.That(asset.FindProperty("speaker").stringValue, Is.EqualTo(script.speaker), id);
                Assert.That(asset.FindProperty("russian").stringValue, Is.EqualTo(script.words), id);
                Assert.That(asset.FindProperty("voiceGain").floatValue, Is.EqualTo(script.gain).Within(.002), id);
                Assert.That(asset.FindProperty("lowPassHz").floatValue, Is.EqualTo(script.lowPassHz).Within(.02), id);
            }
        }

        [TestCase("Elena")]
        [TestCase("Sonya")]
        [TestCase("Viktor")]
        public void RelativesHaveDistinctMouthGeometryAndAJaw(string relative)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + $"Resources/FamilyV42/{relative}.fbx");
            Assert.That(model, Is.Not.Null);
            Assert.That(model.GetComponentsInChildren<Transform>(true).Any(bone => bone.name == "Jaw"),
                Is.True, relative);

            var mouths = model.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Where(renderer => renderer.sharedMesh != null)
                .SelectMany(renderer => Enumerable.Range(0, renderer.sharedMesh.blendShapeCount)
                    .Where(i =>
                    {
                        string shape = renderer.sharedMesh.GetBlendShapeName(i);
                        return shape == "MouthOpen" || shape.EndsWith(".MouthOpen", StringComparison.Ordinal);
                    })
                    .Select(i => (mesh: renderer.sharedMesh, index: i))).ToArray();
            Assert.That(mouths.Length, Is.GreaterThanOrEqualTo(3), relative + " lips, teeth and tongue");
            Assert.That(mouths.All(item => item.mesh.GetBlendShapeFrameCount(item.index) > 0),
                Is.True, relative);
        }

        [Test]
        public void WindowsRouteAndPauseSoundAreWired()
        {
            string[] scenes = EditorBuildSettings.globalScenes.Where(scene => scene.enabled)
                .Select(scene => scene.path).ToArray();
            Assert.That(scenes.Take(3), Is.EqualTo(new[]
            {
                Root + "Scenes/MainMenu.unity", Root + "Scenes/Intro.unity", Root + "Scenes/Childhood.unity"
            }));
            const string gallery = Root + "Scenes/Development/EnvironmentAssetShowcase.unity";
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(gallery), Is.Not.Null);
            Assert.That(scenes, Does.Not.Contain(gallery));
            Assert.That(scenes, Does.Not.Contain(Root + "Scenes/Development/ChildhoodFloorPreview.unity"));

            var audio = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Audio/Stage02/Stage02Audio.prefab");
            var provider = audio.GetComponents<Component>().Single(component => component.GetType().Name == "Stage02Audio");
            var fields = new SerializedObject(provider);
            var output = fields.FindProperty("uiOutput").objectReferenceValue as AudioMixerGroup;
            Assert.That(output, Is.Not.Null);
            Assert.That(output.name, Is.EqualTo("UI"));
            Assert.That(output.audioMixer.GetFloat("UiVolume", out _), Is.True);
            var contact = fields.FindProperty("uiContact").objectReferenceValue as AudioClip;
            Assert.That(contact, Is.Not.Null);
            Assert.That(contact.name, Is.EqualTo("UI Confirm"));
        }

        [Test]
        public void ApartmentLookCoversBothFloorsWithoutChangingCollisions()
        {
            var look = AssetDatabase.LoadMainAssetAtPath(Root + "Art/Environment/Apartment/Evening.asset");
            var settings = new SerializedObject(look);
            var schemes = settings.FindProperty("rooms");
            var ids = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < schemes.arraySize; i++)
            {
                var scheme = schemes.GetArrayElementAtIndex(i);
                string id = scheme.FindPropertyRelative("room").stringValue;
                Assert.That(ids.Add(id), Is.True, id);
                foreach (string key in new[] { "paper", "window", "hanging" })
                    Assert.That(scheme.FindPropertyRelative(key).objectReferenceValue, Is.Not.Null, id + " " + key);
            }
            Assert.That(ids.Contains("bedroom"), Is.True);
            var apply = look.GetType().GetMethod("Apply");
            foreach (string floor in new[] { "ChildhoodI", "ChildhoodII" })
            {
                string folder = Root + "Floors/" + floor;
                foreach (string path in System.IO.Directory.GetFiles(folder + "/Rooms", "*.prefab"))
                {
                    string id = System.IO.Path.GetFileNameWithoutExtension(path);
                    if (id == "dinner-arena" || !System.IO.File.Exists(folder + "/Layout/" + id + ".asset")) continue;
                    Assert.That(ids.Contains(id), Is.True, id);
                    var room = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                    try
                    {
                        room.SetActive(false);
                        var colliders = room.GetComponentsInChildren<Collider>(true);
                        var rig = (Component)apply.Invoke(look, new object[] {
                            room.transform, id, new Vector2(16, 12), null, null });
                        Assert.That(rig, Is.Not.Null, id);
                        var breathingRim = (Light)rig.GetType().GetField("breathingRim", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(rig);
                        if (id is "ch2-television-tide" or "ch2-stretched-hall" or "ch2-negative-darkroom")
                        {
                            Assert.That(breathingRim, Is.Not.Null, id);
                            Assert.That(breathingRim.name, Is.EqualTo("Cold rim"));
                            Assert.That(breathingRim.shadows, Is.EqualTo(LightShadows.None));
                        }
                        else Assert.That(breathingRim, Is.Null, id);
                        Assert.That(room.GetComponentsInChildren<Collider>(true), Is.EquivalentTo(colliders), id);
                        foreach (var mesh in rig.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            Assert.That(mesh.sharedMaterial, Is.Not.Null, id);
                            Assert.That(ShaderUtil.ShaderHasError(mesh.sharedMaterial.shader), Is.False, id);
                        }
                    }
                    finally { UnityEngine.Object.DestroyImmediate(room); }
                }
            }
        }

        [Test]
        public void NightWindowCompensatesForDistanceAcrossRoomFormats()
        {
            var look = AssetDatabase.LoadMainAssetAtPath(Root + "Art/Environment/Apartment/Evening.asset");
            var apply = look.GetType().GetMethod("Apply");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Floors/ChildhoodI/Rooms/playroom-rabbit.prefab");
            float reference = 0;
            foreach (RoomFormat format in Enum.GetValues(typeof(RoomFormat)))
            {
                Vector2 size = RoomFormatPlan.Size(format, new Vector2(16,12));
                var room = UnityEngine.Object.Instantiate(prefab);
                try
                {
                    room.SetActive(false);
                    var fixtures = room.GetComponentsInChildren<Light>(true)
                        .Where(l => l.name.StartsWith("PleatedFloorLamp")).ToArray();
                    Assert.That(fixtures.Length, Is.EqualTo(2));
                    var intensity = fixtures.Select(l => l.intensity).ToArray();
                    var rig = (Component)apply.Invoke(look, new object[] {
                        room.transform, "playroom-rabbit", size, null, null });
                    var window = (Light)new SerializedObject(rig).FindProperty("window").objectReferenceValue;
                    Assert.That(window.cookie, Is.Not.Null);
                    Assert.That(window.shadows, Is.EqualTo(LightShadows.Soft));
                    float distance = (window.transform.localPosition.y - .24f) / -window.transform.forward.y;
                    Assert.That(distance, Is.InRange(.1f, window.range));
                    float power = window.intensity / (distance * distance);
                    if (reference == 0) reference = power;
                    Assert.That(power, Is.Positive);
                    Assert.That(power, Is.EqualTo(reference).Within(.001f), format.ToString());
                    for (int i = 0; i < fixtures.Length; ++i)
                        Assert.That(fixtures[i].intensity, Is.GreaterThan(intensity[i]));
                }
                finally { UnityEngine.Object.DestroyImmediate(room); }
            }
        }

        [TestCase("ch2-double-bedroom")]
        [TestCase("ch2-television-tide")]
        [TestCase("ch2-overgrown-frames")]
        public void DistortedApartmentKeysRetainPowerAndDoorCoverageAcrossFormats(string id)
        {
            var look = AssetDatabase.LoadMainAssetAtPath(Root + "Art/Environment/Apartment/Evening.asset");
            var apply = look.GetType().GetMethod("Apply");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Floors/ChildhoodII/Rooms/" + id + ".prefab");
            float reference = 0f;
            foreach (RoomFormat format in Enum.GetValues(typeof(RoomFormat)))
            {
                Vector2 size = RoomFormatPlan.Size(format, new Vector2(16, 12));
                var room = UnityEngine.Object.Instantiate(prefab);
                try
                {
                    room.SetActive(false);
                    var originalColliders = room.GetComponentsInChildren<Collider>(true);
                    var rig = (Component)apply.Invoke(look, new object[] { room.transform, id, size, null, null });
                    var lights = rig.GetComponentsInChildren<Light>(true);
                    Assert.That(lights.Length, Is.EqualTo(7), id);
                    Assert.That(lights.Count(l => l.enabled && l.shadows != LightShadows.None), Is.EqualTo(2), id);
                    Assert.That(room.GetComponentsInChildren<Collider>(true), Is.EquivalentTo(originalColliders));
                    var window = (Light)new SerializedObject(rig).FindProperty("window").objectReferenceValue;
                    Assert.That(window.cookie, Is.Not.Null);
                    Assert.That(window.spotAngle, Is.EqualTo(62f));
                    var rim = lights.Single(l => l.name == "Cold rim");
                    Vector3 rear = new(Mathf.Sign(window.transform.localPosition.x) * size.x * 3.3f / 16f,
                        1.4f, size.y * .5f - .2f);
                    Assert.That(Vector3.Angle(rim.transform.localRotation * Vector3.forward,
                        rear - rim.transform.localPosition), Is.LessThan(rim.innerSpotAngle * .5f), format.ToString());
                    float distance = (window.transform.localPosition.y - .24f) / -window.transform.forward.y;
                    Assert.That(distance, Is.InRange(.1f, window.range));
                    float power = window.intensity / (distance * distance);
                    if (reference == 0f) reference = power;
                    Assert.That(power, Is.EqualTo(reference).Within(.001f), format.ToString());
                    foreach (var door in lights.Where(l => l.name is "Light under nursery door" or "Light across chairs"
                        or "Landing spill" or "Floor bounce"))
                    {
                        Vector3 target = door.name switch
                        {
                            "Light under nursery door" => new(-size.x * .5f + 1.35f, .5f, 0f),
                            "Light across chairs" => new(size.x * .5f - 1.35f, .5f, 0f),
                            "Landing spill" => new(0f, .5f, size.y * .5f - 1.35f),
                            _ => new(0f, .5f, -size.y * .5f + 1.35f)
                        };
                        Vector3 offset = target - door.transform.localPosition;
                        Assert.That(offset.magnitude, Is.LessThan(door.range));
                        Assert.That(Vector3.Angle(door.transform.localRotation * Vector3.forward, offset),
                            Is.LessThan(door.innerSpotAngle * .5f), format.ToString());
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(room); }
            }
        }

        [Test]
        public void LateFloorColorGradesAreImmutableAndLeaveChildhoodAndExternalVolumeAlone()
        {
            const string apartment = Root + "Art/Environment/Apartment/Evening light.prefab";
            const string directory = Root + "Art/Environment/AfterDinner/";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(apartment);
            var blue = AssetDatabase.LoadMainAssetAtPath(directory + "Blue Hour.asset");
            var childhoodII = AssetDatabase.LoadMainAssetAtPath(directory + "Blue Hour Childhood II.asset");
            var school = AssetDatabase.LoadMainAssetAtPath(directory + "Blue Hour School I.asset");
            Assert.That(new[] { blue, childhoodII, school }, Has.All.Not.Null);
            Assert.That(new[] { blue, childhoodII, school }, Is.Unique);
            // These are imported assets, not a per-room profile clone. Read values
            // without referencing the URP override types from the test assembly.
            float Read(UnityEngine.Object profile, string component, string parameter)
            {
                var components = new SerializedObject(profile).FindProperty("components");
                for (int i = 0; i < components.arraySize; i++)
                {
                    var effect = components.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (effect.name == component)
                        return new SerializedObject(effect).FindProperty(parameter + ".m_Value").floatValue;
                }
                Assert.Fail(component + " missing"); return 0f;
            }
            Assert.That(Read(blue, "ColorAdjustments", "contrast"), Is.EqualTo(12f));
            Assert.That(Read(blue, "ColorAdjustments", "saturation"), Is.EqualTo(-16f));
            Assert.That(Read(childhoodII, "ColorAdjustments", "contrast"), Is.EqualTo(17f));
            Assert.That(Read(childhoodII, "ColorAdjustments", "saturation"), Is.EqualTo(-6f));
            Assert.That(Read(school, "ColorAdjustments", "contrast"), Is.EqualTo(16f));
            Assert.That(Read(school, "ColorAdjustments", "saturation"), Is.EqualTo(-5f));
            // Reuse is defensive: normally ApartmentLook instantiates a rig per
            // room and FloorSession deactivates/destroys that room on transitions.
            var instance = UnityEngine.Object.Instantiate(prefab);
            instance.SetActive(false);
            var other = ScriptableObject.CreateInstance(blue.GetType());
            try
            {
                var rig = instance.GetComponents<Component>().Single(c => c && c.GetType().Name == "RoomLightRig");
                var volume = instance.GetComponents<Component>().Single(c => c && c.GetType().Name == "Volume");
                var field = volume.GetType().GetField("sharedProfile");
                var method = rig.GetType().GetMethod("ArrangeGrade", System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance);
                void Select(bool later, bool classroom) => method.Invoke(rig, new object[] { later, classroom });
                Select(false, false);
                Assert.That(field.GetValue(volume), Is.EqualTo(blue));
                Select(true, false);
                Assert.That(field.GetValue(volume), Is.EqualTo(childhoodII));
                Select(true, true);
                Assert.That(field.GetValue(volume), Is.EqualTo(school));
                Select(false, false);
                Assert.That(field.GetValue(volume), Is.EqualTo(blue));
                Assert.That(volume.GetType().GetMethod("HasInstantiatedProfile").Invoke(volume, null), Is.EqualTo(false));
                field.SetValue(volume, other);
                Select(true, true);
                Assert.That(field.GetValue(volume), Is.EqualTo(other));
                var prefabVolume = prefab.GetComponents<Component>().Single(c => c && c.GetType().Name == "Volume");
                Assert.That(field.GetValue(prefabVolume), Is.EqualTo(blue));
                Assert.That(Read(blue, "ColorAdjustments", "saturation"), Is.EqualTo(-16f));
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); UnityEngine.Object.DestroyImmediate(other); }
        }

        [TestCase("playroom-rabbit", "ChildhoodI", "Blue Hour")]
        [TestCase("challenge-rehearsal", "ChildhoodI", "Blue Hour")]
        [TestCase("ch2-double-bedroom", "ChildhoodII", "Blue Hour Childhood II")]
        [TestCase("ch2-overgrown-frames", "ChildhoodII", "Blue Hour Childhood II")]
        public void ActualApartmentRoomApplyKeepsFloorSpecificImportedGrade(string id, string floor, string expected)
        {
            var look = AssetDatabase.LoadMainAssetAtPath(Root + "Art/Environment/Apartment/Evening.asset");
            var room = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                Root + "Floors/" + floor + "/Rooms/" + id + ".prefab"));
            try
            {
                room.SetActive(false);
                var rig = (Component)look.GetType().GetMethod("Apply").Invoke(look,
                    new object[] { room.transform, id, new Vector2(16, 12), null, null });
                var volume = rig.GetComponents<Component>().Single(c => c && c.GetType().Name == "Volume");
                var grade = (UnityEngine.Object)volume.GetType().GetField("sharedProfile").GetValue(volume);
                Assert.That(grade.name, Is.EqualTo(expected));
                Assert.That(grade, Is.EqualTo(AssetDatabase.LoadMainAssetAtPath(
                    Root + "Art/Environment/AfterDinner/" + expected + ".asset")));
                Assert.That(volume.GetType().GetMethod("HasInstantiatedProfile").Invoke(volume, null), Is.EqualTo(false));
                // The separate original cinematic rig retains its pre-existing profile.
                var cinematic = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Art/Environment/AfterDinner/AfterDinner.prefab");
                var cinematicVolume = cinematic.GetComponentsInChildren<Component>(true).Single(c => c && c.GetType().Name == "Volume");
                Assert.That(((UnityEngine.Object)cinematicVolume.GetType().GetField("sharedProfile").GetValue(cinematicVolume)).name,
                    Is.EqualTo("Blue Hour"));
            }
            finally { UnityEngine.Object.DestroyImmediate(room); }
        }

        [TestCase("ch2-double-bedroom", false)]
        [TestCase("ch2-missing-water", false)]
        [TestCase("ch2-turning-table", false)]
        [TestCase("ch2-overgrown-frames", false)]
        [TestCase("ch2-crooked-clockwall", false)]
        [TestCase("ch2-stretched-hall", true)]
        [TestCase("ch2-drawing-wall", true)]
        [TestCase("ch2-unwound-toyroom", true)]
        public void DistortedApartmentKeepsOnlyDistinctLocalFixturePairs(string id, bool separate)
        {
            var look = AssetDatabase.LoadMainAssetAtPath(Root + "Art/Environment/Apartment/Evening.asset");
            var room = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                Root + "Floors/ChildhoodII/Rooms/" + id + ".prefab"));
            try
            {
                room.SetActive(false);
                var original = room.GetComponentsInChildren<Light>(true);
                var reading = original.Single(l => l.name == "Local reading light");
                var reflection = original.Single(l => l.name == "Local bluish reflection");
                look.GetType().GetMethod("Apply").Invoke(look,
                    new object[] { room.transform, id, new Vector2(16, 12), null, null });
                Assert.That(reading.enabled, Is.True);
                Assert.That(reflection.enabled, Is.EqualTo(separate));
                Assert.That(reflection.shadows, Is.EqualTo(LightShadows.None));
            }
            finally { UnityEngine.Object.DestroyImmediate(room); }
        }

        [TestCase("ch2-double-bedroom", "Torn silver wallpaper", "Watermarked parquet")]
        [TestCase("ch2-stretched-hall", "Wet hallway plaster", "Watermarked parquet")]
        [TestCase("ch2-missing-water", "Discoloured bath tile", "Soap stained mosaic")]
        [TestCase("ch2-television-tide", "Torn silver wallpaper", "Cracked linoleum")]
        public void DistortedApartmentRetainsAuthoredWallAndFloorFinishes(string id, string wall, string floor)
        {
            var look = AssetDatabase.LoadMainAssetAtPath(Root + "Art/Environment/Apartment/Evening.asset");
            var room = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                Root + "Floors/ChildhoodII/Rooms/" + id + ".prefab"));
            try
            {
                room.SetActive(false);
                var surfaces = room.GetComponentsInChildren<MeshRenderer>(true);
                Material[] Slots(string finish) => surfaces.Where(r => r.enabled && r.sharedMaterials.Length > 1 &&
                    r.sharedMaterials[1] && r.sharedMaterials[1].name == finish).Select(r => r.sharedMaterials[1]).ToArray();
                var oldWalls = Slots(wall);
                var oldFloors = Slots(floor);
                Assert.That(oldWalls, Is.Not.Empty);
                Assert.That(oldFloors, Is.Not.Empty);
                look.GetType().GetMethod("Apply").Invoke(look,
                    new object[] { room.transform, id, new Vector2(16, 12), null, null });
                Assert.That(Slots(wall), Is.EquivalentTo(oldWalls));
                Assert.That(Slots(floor), Is.EquivalentTo(oldFloors));
            }
            finally { UnityEngine.Object.DestroyImmediate(room); }
        }

        [Test]
        public void BigMouthArenaHasWindowProjectionAndFinishedSurfaces()
        {
            var arena = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Floors/ChildhoodI/Rooms/dinner-arena.prefab");
            var rig = arena.GetComponentsInChildren<MonoBehaviour>(true)
                .Single(component => component.GetType().Name == "RoomLightRig");
            var setup = new SerializedObject(rig);
            var window = setup.FindProperty("window").objectReferenceValue as Light;
            Assert.That(window.type, Is.EqualTo(LightType.Spot));
            Assert.That(window.cookie, Is.Not.Null);
            Assert.That(window.shadows, Is.Not.EqualTo(LightShadows.None));
            foreach (string key in new[] { "air", "motes" })
            {
                var layer = setup.FindProperty(key).objectReferenceValue as MeshRenderer;
                Assert.That(layer.GetComponent<MeshFilter>().sharedMesh, Is.Not.Null);
                var shader = layer.sharedMaterial.shader;
                Assert.That(shader.name, Does.StartWith("FamilyPortrait/"));
                Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
            }
            Assert.That(rig.GetComponentsInChildren<Collider>(true), Is.Empty);
            var finishes = arena.GetComponentsInChildren<MeshRenderer>(true)
                .SelectMany(renderer => renderer.sharedMaterials).Where(material => material).ToArray();
            Assert.That(finishes.Any(mat => mat.name == "Medallion" && mat.GetTexture("_BaseMap")), Is.True);
            Assert.That(finishes.Any(mat => mat.name == "Old Oak" && mat.GetTexture("_BumpMap")), Is.True);
            Assert.That(finishes.Any(mat => mat.name == "Stage04 Floor BedroomParquet"), Is.False);
        }

        [Test]
        public void BigMouthArenaHasRigCuesAndDormantReward()
        {
            var arena = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Floors/ChildhoodI/Rooms/dinner-arena.prefab");
            Assert.That(arena, Is.Not.Null);
            var encounter = arena.GetComponentsInChildren<MonoBehaviour>(true)
                .Single(component => component.GetType().Name == "BigMouthEncounter");
            var setup = new SerializedObject(encounter);
            var boss = setup.FindProperty("boss").objectReferenceValue as Component;
            var prize = setup.FindProperty("reward").objectReferenceValue as Component;
            var hatch = setup.FindProperty("exit").objectReferenceValue as GameObject;
            Assert.That(boss, Is.Not.Null);
            Assert.That(prize.gameObject.activeSelf, Is.False);
            Assert.That(hatch.activeSelf, Is.False);

            var animator = boss.GetComponentInChildren<Animator>(true);
            Assert.That(animator.avatar, Is.Not.Null);
            string[] clips = animator.runtimeAnimatorController.animationClips.Select(clip => clip.name).ToArray();
            Assert.That(clips, Has.Length.EqualTo(21));
            Assert.That(clips, Does.Contain("Intro").And.Contain("PhaseTransition").And.Contain("Death"));
            Assert.That(clips, Does.Contain("TelegraphMilkTeeth").And.Contain("MilkTeeth"));
            Assert.That(clips, Does.Contain("TelegraphKnell").And.Contain("Knell"));
            var skin = boss.GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(mesh => mesh.sharedMaterials);
            Assert.That(skin.All(material => material.GetTexture("_BaseMap")?.name == "BigMouth_Atlas"), Is.True);
            Assert.That(skin.All(material => material.GetTexture("_BumpMap")?.name == "BigMouth_Normal"), Is.True);
            var fields = new SerializedObject(boss);
            foreach (string reference in new[] { "mouth", "jaw", "phaseWounds", "enamel", "remains" })
                Assert.That(fields.FindProperty(reference).objectReferenceValue, Is.Not.Null, reference);
            foreach (string cue in new[] { "breath", "grind", "laugh", "inhale", "shoutSound", "biteSound",
                         "spitSound", "slam", "hurt", "phaseSound", "death", "burstSound",
                         "hurtLow", "hurtHigh", "milkSnap", "knellSound" })
                Assert.That(fields.FindProperty(cue).objectReferenceValue, Is.TypeOf<AudioClip>(), cue);
        }

        [Test]
        public void ItemVoiceAccentsAreShortAndPersonalScoreHasNoDeadZone()
        {
            var audio = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Audio/Stage02/Stage02Audio.prefab");
            var provider = audio.GetComponents<Component>().Single(component => component.GetType().Name == "Stage02Audio");
            var fields = new SerializedObject(provider);
            var echo = fields.FindProperty("delayTap").objectReferenceValue as AudioClip;
            var charge = fields.FindProperty("chargeAccent").objectReferenceValue as AudioClip;
            Assert.That(echo, Is.Not.Null);
            Assert.That(charge, Is.Not.Null);
            Assert.That(echo.name, Is.EqualTo("Scream Delay Tap"));
            Assert.That(charge.name, Is.EqualTo("Scream Charge Accent"));
            Assert.That(echo.length, Is.InRange(.12f, .20f));
            Assert.That(charge.length, Is.InRange(.12f, .20f));
            Assert.That(echo.channels, Is.EqualTo(1));
            Assert.That(charge.channels, Is.EqualTo(1));

            var crossfade = provider.GetType().GetMethod("ScoreCrossfade",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.That(crossfade, Is.Not.Null);
            Vector2 previous = Vector2.right;
            for (int step = 0; step <= 40; step++)
            {
                var mix = (Vector2)crossfade.Invoke(null, new object[] { step / 40f });
                Assert.That(mix.sqrMagnitude, Is.EqualTo(1f).Within(.00001f));
                Assert.That(mix.x, Is.LessThanOrEqualTo(previous.x));
                Assert.That(mix.y, Is.GreaterThanOrEqualTo(previous.y));
                previous = mix;
            }
            Assert.That(previous, Is.EqualTo(Vector2.up));
        }

        [Test]
        public void GameplayFoleyClipsUseRecordedPcmAndKeepTheirBindings()
        {
            const string folder = Root + "Audio/Stage02/";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Stage02Audio.prefab");
            var provider = prefab.GetComponents<Component>().Single(component => component.GetType().Name == "Stage02Audio");
            var fields = new SerializedObject(provider);
            var steps = fields.FindProperty("steps");
            Assert.That(steps.arraySize, Is.EqualTo(4));
            for (int i = 0; i < steps.arraySize; i++)
                CheckRecordedFoley(steps.GetArrayElementAtIndex(i).objectReferenceValue as AudioClip, "Step" + (i + 1));
            foreach (var (field, name) in new[] {
                ("doorOpen", "DoorOpen"), ("doorClose", "DoorClose"), ("hit", "Hit"),
                ("playerHurt", "Adam Hurt"), ("roomClear", "Room Clear"), ("pickup", "Pickup"),
                ("breakable", "Break"), ("uiContact", "UI Confirm")
            })
                CheckRecordedFoley(fields.FindProperty(field).objectReferenceValue as AudioClip, name);

            void CheckRecordedFoley(AudioClip clip, string name)
            {
                Assert.That(clip, Is.Not.Null, name);
                string path = AssetDatabase.GetAssetPath(clip);
                Assert.That(path, Is.EqualTo(folder + name + ".wav"));
                Assert.That(clip.channels, Is.EqualTo(1), name);
                Assert.That(clip.frequency, Is.EqualTo(32000), name);
                Assert.That(clip.length, Is.InRange(.14f, .52f), name);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                Assert.That(importer.userData, Does.StartWith("Recorded CC0 gameplay Foley"), name);
                Assert.That(importer.defaultSampleSettings.compressionFormat, Is.EqualTo(AudioCompressionFormat.PCM));
                var pcm = new float[clip.samples];
                Assert.That(clip.GetData(pcm, 0), Is.True, name);
                Assert.That(pcm.Max(sample => Mathf.Abs(sample)), Is.InRange(.23f, .52f), name);
                Assert.That(Array.FindIndex(pcm, sample => Mathf.Abs(sample) > .015f),
                    Is.InRange(0, 1759), name);
                Assert.That(pcm[0], Is.Zero, name);
                Assert.That(pcm[pcm.Length - 1], Is.Zero, name);
            }
        }

        [Test]
        public void ChildhoodActionCuesAreImportedAndRouted()
        {
            var audio = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Audio/Stage02/Stage02Audio.prefab");
            var provider = audio.GetComponents<Component>().Single(component => component.GetType().Name == "Stage02Audio");
            var fields = new SerializedObject(provider);
            var effects = fields.FindProperty("effectsOutput").objectReferenceValue as AudioMixerGroup;
            Assert.That(effects, Is.Not.Null);
            Assert.That(effects.name, Is.EqualTo("SFX"));

            var hit = fields.FindProperty("hit").objectReferenceValue as AudioClip;
            var hurt = fields.FindProperty("playerHurt").objectReferenceValue as AudioClip;
            var clear = fields.FindProperty("roomClear").objectReferenceValue as AudioClip;
            Assert.That(hit, Is.Not.Null);
            Assert.That(hurt, Is.Not.Null);
            Assert.That(clear, Is.Not.Null);
            Assert.That(hurt.name, Is.EqualTo("Adam Hurt"));
            Assert.That(clear.name, Is.EqualTo("Room Clear"));
            Assert.That(hurt, Is.Not.SameAs(hit));

            foreach (var (slot, count) in new[] { ("steps", 4), ("screams", 4), ("overloadedScreams", 3) })
            {
                var variants = fields.FindProperty(slot);
                Assert.That(variants.arraySize, Is.EqualTo(count), slot);
                var clips = Enumerable.Range(0, count)
                    .Select(index => variants.GetArrayElementAtIndex(index).objectReferenceValue as AudioClip).ToArray();
                Assert.That(clips.All(clip => clip != null), Is.True, slot);
                Assert.That(clips.Distinct().Count(), Is.EqualTo(count), slot);
                Assert.That(clips.All(clip => clip.length > .05f && clip.length < .35f), Is.True, slot);
            }
        }
    }
}
