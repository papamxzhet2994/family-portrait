using System;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class SchoolInteriorLightingTests
    {
        [Test]
        public void FallbackSchoolLightKeepsThreeSourcesAndImprovesDirectCoverageWithoutNewCollisions()
        {
            var catalog = Resources.Load<FloorConfiguration>("SchoolI/SchoolIFloor");
            Assert.That(catalog, Is.Not.Null);
            var lighting = Type.GetType("FamilyPortrait.Environment.SchoolInteriorLighting, Assembly-CSharp", true);
            var configure = lighting.GetMethod("Configure", BindingFlags.NonPublic | BindingFlags.Static);
            int roomsChecked = 0;
            foreach (var template in catalog.Templates)
            {
                var room = UnityEngine.Object.Instantiate(template.Environment);
                room.SetActive(false);
                var fill = new GameObject("Test school fill").AddComponent<Light>();
                fill.transform.SetParent(room.transform, false);
                fill.transform.localPosition = new Vector3(.3f, 5.8f, -.6f);
                fill.type = LightType.Point;
                fill.range = 15f;
                fill.intensity = 11.8f;
                fill.color = template.FillColor;
                fill.shadows = LightShadows.None;
                try
                {
                    var original = room.GetComponentsInChildren<Light>(true);
                    var fixtures = original.Where(l => l.name == "Fluorescent spill").OrderBy(l => l.transform.localPosition.x).ToArray();
                    Assert.That(fixtures.Length, Is.EqualTo(2), template.Identifier);
                    var originalPositions = original.Select(l => l.transform.localPosition).ToArray();
                    var originalPowers = original.Select(l => l.intensity).ToArray();
                    var originalColors = original.Select(l => l.color).ToArray();
                    var originalRanges = original.Select(l => l.range).ToArray();
                    var blockers = room.GetComponentsInChildren<Collider>(true);
                    var surface = new[] { Vector3.zero }.Concat(template.EntryPoints.ToArray()).ToArray();
                    for (int i = 0; i < surface.Length; i++) surface[i].y = .24f;
                    var prior = surface.Select(point => DirectField(original, room.transform.TransformPoint(point))).ToArray();
                    configure.Invoke(null, new object[] { room.transform, fill, template.Identifier, template.RoomSize });
                    Assert.That(room.GetComponentsInChildren<Light>(true), Is.EquivalentTo(original), template.Identifier);
                    Assert.That(room.GetComponentsInChildren<Collider>(true), Is.EquivalentTo(blockers), template.Identifier);
                    if (template.Identifier == "school1-assembly-hall")
                    {
                        Assert.That(original.Select(l => l.transform.localPosition), Is.EqualTo(originalPositions));
                        Assert.That(original.Select(l => l.intensity), Is.EqualTo(originalPowers));
                        Assert.That(original.Select(l => l.color), Is.EqualTo(originalColors));
                        Assert.That(original.Select(l => l.range), Is.EqualTo(originalRanges));
                        continue;
                    }
                    roomsChecked++;
                    Assert.That(fixtures.All(l => l.enabled && l.shadows == LightShadows.None), Is.True);
                    Assert.That(fixtures.All(l => l.intensity <= 4f && l.range <= 9f), Is.True);
                    Assert.That(fill.type, Is.EqualTo(LightType.Point));
                    Assert.That(fill.intensity, Is.EqualTo(11.8f));
                    Assert.That(fill.color, Is.EqualTo(Color.Lerp(template.FillColor,
                        Color.Lerp(fixtures[0].color, fixtures[1].color, .5f), .7f)));
                    for (int i = 0; i < surface.Length; ++i)
                    {
                        float after = DirectField(original, room.transform.TransformPoint(surface[i]));
                        Assert.That(after, Is.GreaterThanOrEqualTo(prior[i]), template.Identifier + "/" + i);
                        if (i == 0) Assert.That(after, Is.LessThanOrEqualTo(prior[i] * 1.3f));
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(room); }
            }
            Assert.That(roomsChecked, Is.EqualTo(28));
        }

        [Test]
        public void SchoolUsesTheSameProjectedRigAsChildhoodWithoutApartmentGeometryOrExtraSpills()
        {
            var catalog = Resources.Load<FloorConfiguration>("SchoolI/SchoolIFloor");
            var look = AssetDatabase.LoadMainAssetAtPath("Assets/_Game/Art/Environment/Apartment/Evening.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(look, Is.Not.Null);
            var apply = look.GetType().GetMethod("Apply");
            var sharedRig = (Component)look.GetType().GetField("rig").GetValue(look);
            var sharedMaterials = sharedRig.GetComponentsInChildren<MeshRenderer>(true).Select(r => r.sharedMaterial).ToArray();
            Assert.That(sharedMaterials.Length, Is.EqualTo(2));
            var keyColors = new System.Collections.Generic.HashSet<Color>();
            var cookies = new System.Collections.Generic.HashSet<Texture>();
            var cones = new System.Collections.Generic.HashSet<float>();
            var fills = new System.Collections.Generic.HashSet<float>();
            int roomsChecked = 0;
            foreach (var template in catalog.Templates)
            {
                var room = UnityEngine.Object.Instantiate(template.Environment);
                room.SetActive(false);
                var fill = new GameObject("Test school fill").AddComponent<Light>();
                fill.transform.SetParent(room.transform, false);
                fill.transform.localPosition = new Vector3(.3f, 5.8f, -.6f);
                fill.type = LightType.Point;
                fill.range = 15f;
                fill.intensity = 11.8f;
                fill.color = template.FillColor;
                fill.shadows = LightShadows.None;
                try
                {
                    var originalLights = room.GetComponentsInChildren<Light>(true);
                    var retired = originalLights.Where(l => l.name == "Fluorescent spill").ToArray();
                    Assert.That(retired.Length, Is.EqualTo(2), template.Identifier);
                    var prior = originalLights.Select(l => (light: l, position: l.transform.localPosition,
                        power: l.intensity, color: l.color, range: l.range, enabled: l.enabled, shadows: l.shadows)).ToArray();
                    var originalRenderers = room.GetComponentsInChildren<MeshRenderer>(true);
                    var originalMaterials = originalRenderers.Select(r => r.sharedMaterials).ToArray();
                    var originalMeshes = room.GetComponentsInChildren<MeshFilter>(true);
                    var originalMeshAssets = originalMeshes.Select(f => f.sharedMesh).ToArray();
                    var blockers = room.GetComponentsInChildren<Collider>(true);

                    var rig = (Component)apply.Invoke(look, new object[] { room.transform, template.Identifier,
                        template.RoomSize, fill, null });
                    Assert.That(rig, Is.Not.Null, template.Identifier);
                    Assert.That(rig.GetType(), Is.EqualTo(sharedRig.GetType()));
                    var rigLights = rig.GetComponentsInChildren<Light>(true);
                    Assert.That(rigLights.Length, Is.EqualTo(7));
                    Assert.That(rigLights.All(l => l.enabled && l.type == LightType.Spot), Is.True);
                    AssertRoomShadowKey(rig);
                    var breathingRim = (Light)rig.GetType().GetField("breathingRim", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(rig);
                    bool unstable = template.Identifier is "school1-long-corridor" or "school1-returning-corridor" or
                        "school1-computer-lab" or "school1-chemistry";
                    if (unstable)
                    {
                        Assert.That(breathingRim, Is.Not.Null, template.Identifier);
                        Assert.That(breathingRim.name, Is.EqualTo("Cold rim"));
                        Assert.That(breathingRim.shadows, Is.EqualTo(LightShadows.None));
                        float stable = breathingRim.intensity;
                        breathingRim.intensity *= .9f;
                        rig.GetType().GetMethod("FilmTime", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(rig, new object[] { 0f });
                        Assert.That(breathingRim.intensity, Is.EqualTo(stable));
                        rig.GetType().GetMethod("FilmTime", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(rig, new object[] { -1f });
                    }
                    else Assert.That(breathingRim, Is.Null, template.Identifier);
                    Assert.That(room.GetComponentsInChildren<Light>(true).Length, Is.EqualTo(originalLights.Length + 7));
                    Assert.That(room.GetComponentsInChildren<Collider>(true), Is.EquivalentTo(blockers));
                    int hardware = room.transform.Find("School - period wall hardware") ? 1 : 0;
                    // Every contextual history group is one independently owned,
                    // batched mesh, with no change to fixtures or existing geometry.
                    var history = new[] { "Room floor history", "Room wall history",
                        "Room object history", "Room furniture wear" }
                        .Select(label => rig.transform.Find(label)).Where(node => node != null).ToArray();
                    Assert.That(history.Length, Is.LessThanOrEqualTo(4));
                    foreach (var node in history)
                    {
                        Assert.That(node.GetComponentsInChildren<MeshRenderer>(true).Length, Is.EqualTo(1));
                        Assert.That(node.GetComponentsInChildren<MeshFilter>(true).Length, Is.EqualTo(1));
                        Assert.That(node.GetComponentsInChildren<Collider>(true), Is.Empty);
                        Assert.That(node.GetComponentsInChildren<Light>(true), Is.Empty);
                        var renderer = node.GetComponentInChildren<MeshRenderer>(true);
                        Assert.That(renderer.sharedMaterials.All(m => m && !ShaderUtil.ShaderHasError(m.shader)), Is.True);
                    }
                    Assert.That(room.GetComponentsInChildren<MeshRenderer>(true).Length, Is.EqualTo(originalRenderers.Length + 5 + hardware + history.Length));
                    Assert.That(room.GetComponentsInChildren<MeshFilter>(true).Length, Is.EqualTo(originalMeshes.Length + 5 + hardware + history.Length));
                    var relief = rig.transform.Find("Wall returns and service lines").GetComponent<MeshFilter>();
                    Assert.That(relief.sharedMesh.vertexCount, Is.InRange(100, 8000));
                    Assert.That(relief.GetComponent<Collider>(), Is.Null);
                    Assert.That(relief.sharedMesh.vertices.All(p => Mathf.Abs(p.x)>1.1f), Is.True);
                    var pages = rig.transform.Find("Loose pages").GetComponent<MeshFilter>();
                    Assert.That(pages.sharedMesh.vertexCount, Is.InRange(54, 1512));
                    Assert.That(pages.sharedMesh.tangents.Length, Is.EqualTo(pages.sharedMesh.vertexCount));
                    Assert.That(pages.GetComponent<MeshRenderer>().sharedMaterial.name, Is.EqualTo("Notebook"));
                    Assert.That(pages.GetComponent<Collider>(), Is.Null);
                    for (int i = 0; i < originalRenderers.Length; i++)
                        Assert.That(originalRenderers[i].sharedMaterials, Is.EqualTo(originalMaterials[i]));
                    Assert.That(originalMeshes.Select(f => f.sharedMesh), Is.EqualTo(originalMeshAssets));
                    foreach (var old in prior)
                    {
                        if (old.light == fill) continue;
                        Assert.That(old.light.enabled, Is.EqualTo(old.light.name == "Fluorescent spill" ? false : old.enabled));
                        Assert.That(old.light.transform.localPosition, Is.EqualTo(old.position));
                        Assert.That(old.light.intensity, Is.EqualTo(old.power));
                        Assert.That(old.light.color, Is.EqualTo(old.color));
                        Assert.That(old.light.range, Is.EqualTo(old.range));
                        Assert.That(old.light.shadows, Is.EqualTo(old.shadows));
                    }
                    var setup = new SerializedObject(rig);
                    var window = (Light)setup.FindProperty("window").objectReferenceValue;
                    var air = (MeshRenderer)setup.FindProperty("air").objectReferenceValue;
                    var motes = (MeshRenderer)setup.FindProperty("motes").objectReferenceValue;
                    Assert.That(window.cookie, Is.Not.Null);
                    var mask = template.Identifier switch
                    {
                        "school1-computer-lab" => "Lab shutters",
                        "school1-gym" => "Gym panes",
                        _ => null
                    };
                    if (mask != null) Assert.That(window.cookie.name, Is.EqualTo(mask));
                    else Assert.That(window.cookie.name is "Lab shutters" or "Gym panes", Is.False);
                    Assert.That(window.shadows, Is.EqualTo(LightShadows.Soft));
                    float pilotCone = template.Identifier switch
                    {
                        "school1-reading-room" => 44f,
                        "school1-computer-lab" => 47f,
                        "school1-gym" => 51f,
                        _ => 0f
                    };
                    if (pilotCone > 0f)
                    {
                        float scale = mask == null ? .70f : .70f * .78f * .80f;
                        Assert.That(window.intensity, Is.InRange(330f * scale, 575f * scale));
                        Assert.That(window.spotAngle, Is.EqualTo(pilotCone));
                    }
                    else
                    {
                        Assert.That(window.intensity, Is.InRange(330f, 575f));
                        Assert.That(window.spotAngle, Is.InRange(52f, 59f));
                    }
                    Assert.That(fill.type, Is.EqualTo(LightType.Point));
                    Assert.That(fill.shadows, Is.EqualTo(LightShadows.None));
                    Assert.That(fill.intensity, Is.InRange(4.5f, 5.4f));
                    Assert.That(fill.color, Is.EqualTo(Color.Lerp(window.color, Color.white, .50f)));
                    Assert.That(setup.FindProperty("haze").floatValue, Is.Positive);
                    Assert.That(setup.FindProperty("dust").floatValue, Is.Positive);
                    Assert.That(new[] { air.sharedMaterial, motes.sharedMaterial }, Is.EquivalentTo(sharedMaterials));
                    foreach (var material in sharedMaterials)
                        Assert.That(ShaderUtil.ShaderHasError(material.shader), Is.False);
                    var grade = rig.GetComponentsInChildren<Component>(true).Single(c => c && c.GetType().Name == "Volume");
                    var schoolGrade = AssetDatabase.LoadMainAssetAtPath("Assets/_Game/Art/Environment/AfterDinner/Blue Hour School I.asset");
                    Assert.That(grade.GetType().GetField("sharedProfile").GetValue(grade), Is.EqualTo(schoolGrade));
                    Assert.That(grade.GetType().GetMethod("HasInstantiatedProfile").Invoke(grade, null), Is.EqualTo(false));
                    // Refresh applies the existing projected cookie & volume payload; it may
                    // disable the air pass on a pipeline without a depth texture, as before.
                    rig.GetType().GetMethod("Refresh", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(rig, null);
                    var block = new MaterialPropertyBlock();
                    motes.GetPropertyBlock(block);
                    Assert.That(block.GetTexture(Shader.PropertyToID("_Window")), Is.EqualTo(window.cookie));
                    Assert.That(block.GetVector(Shader.PropertyToID("_NightTint")).w, Is.GreaterThan(0f));
                    var payload = block.GetVector(Shader.PropertyToID("_Air"));
                    Assert.That(payload.y, Is.Positive);
                    Assert.That(payload.z, Is.Positive);
                    Assert.That(payload.w, Is.Positive);
                    var repeated = apply.Invoke(look, new object[] { room.transform, template.Identifier,
                        template.RoomSize, fill, null });
                    Assert.That(repeated, Is.SameAs(rig));
                    Assert.That(room.GetComponentsInChildren<Light>(true).Length, Is.EqualTo(originalLights.Length + 7));
                    keyColors.Add(window.color);
                    cones.Add(window.spotAngle);
                    fills.Add(fill.intensity);
                    cookies.Add(window.cookie);
                    roomsChecked++;
                }
                finally { UnityEngine.Object.DestroyImmediate(room); }
            }
            Assert.That(roomsChecked, Is.EqualTo(29));
            Assert.That(keyColors.Count, Is.GreaterThanOrEqualTo(5));
            Assert.That(cookies.Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(cones.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(fills.Count, Is.GreaterThanOrEqualTo(5));
        }

        [TestCase("school1-classroom", 16f, 12f)]
        [TestCase("school1-long-corridor", 20f, 8.5f)]
        [TestCase("school1-back-stairs", 10f, 16f)]
        [TestCase("school1-gym", 20f, 15.2f)]
        [TestCase("school1-service-closet", 12f, 10f)]
        [TestCase("school1-assembly-hall", 20f, 15.2f)]
        [TestCase("school1-computer-lab", 16f, 12f)]
        [TestCase("school1-reading-room", 16f, 12f)]
        public void SchoolLightPoolsProtectEntrancesAndRetainProjectedPowerAcrossFormats(string id, float width, float depth)
        {
            var look = AssetDatabase.LoadMainAssetAtPath("Assets/_Game/Art/Environment/Apartment/Evening.asset");
            var apply = look.GetType().GetMethod("Apply");
            var catalog = Resources.Load<FloorConfiguration>("SchoolI/SchoolIFloor");
            var template = catalog.Templates.Single(room => room.Identifier == id);
            Vector2 size = new(width, depth);
            float reference = 0f;
            foreach (Vector2 format in new[] { new Vector2(16f,12f), size })
            {
                var room = UnityEngine.Object.Instantiate(template.Environment);
                room.SetActive(false);
                try
                {
                    var rig = (Component)apply.Invoke(look, new object[] { room.transform, id, format, null, null });
                    var lights = rig.GetComponentsInChildren<Light>(true);
                    Assert.That(lights.Length, Is.EqualTo(7));
                    AssertRoomShadowKey(rig);
                    var window = (Light)new SerializedObject(rig).FindProperty("window").objectReferenceValue;
                    float distance = (window.transform.localPosition.y - .24f) / -window.transform.forward.y;
                    Assert.That(distance, Is.InRange(.1f, window.range));
                    float irradiance = window.intensity / (distance * distance);
                    if (reference == 0f) reference = irradiance;
                    Assert.That(irradiance, Is.EqualTo(reference).Within(.001f));
                    foreach (var source in lights.Where(l => l.name is "Landing spill" or "Floor bounce"
                        or "Light under nursery door" or "Light across chairs"))
                    {
                        Vector3 target = source.name switch
                        {
                            "Landing spill" => new(0f,.5f,format.y*.5f-1.35f),
                            "Floor bounce" => new(0f,.5f,-format.y*.5f+1.35f),
                            "Light under nursery door" => new(-format.x*.5f+1.35f,.5f,0f),
                            _ => new(format.x*.5f-1.35f,.5f,0f)
                        };
                        Vector3 offset = target - source.transform.localPosition;
                        Assert.That(offset.magnitude, Is.LessThan(source.range), source.name);
                        Assert.That(Vector3.Angle(source.transform.localRotation * Vector3.forward, offset),
                            Is.LessThan(source.innerSpotAngle*.5f), id + " " + source.name);
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(room); }
            }
        }


        [TestCase("school1-reading-room", false, true)]
        [TestCase("school1-reading-room", true, true)]
        [TestCase("school1-locked-library", false, false)]
        public void ReadingWindowAndDeskPoolAreLocalToTheirAuthoredRoom(string id, bool shaped, bool reading)
        {
            var look = AssetDatabase.LoadMainAssetAtPath("Assets/_Game/Art/Environment/Apartment/Evening.asset");
            var catalog = Resources.Load<FloorConfiguration>("SchoolI/SchoolIFloor");
            var template = catalog.Templates.Single(room => room.Identifier == id);
            var prefab = shaped ? template.ShapeEnvironment : template.Environment;
            Assert.That(prefab, Is.Not.Null);
            var room = UnityEngine.Object.Instantiate(prefab);
            room.SetActive(false);
            try
            {
                const BindingFlags Methods = BindingFlags.Static | BindingFlags.NonPublic;
                var profileType = Type.GetType("FamilyPortrait.Environment.SchoolInteriorLighting, Assembly-CSharp",true);
                var scheme = profileType.GetMethod("VolumeScheme",Methods).Invoke(null,
                    new object[] {look,id,room.GetComponentsInChildren<Light>(true)});
                Assert.That(scheme, Is.Not.Null);
                var exposure = (float)scheme.GetType().GetField("exposure").GetValue(scheme);
                var daylight = (Color)scheme.GetType().GetField("daylight").GetValue(scheme);
                var rig = (Component)look.GetType().GetMethod("Apply").Invoke(look,
                    new object[] {room.transform,id,template.RoomSize,null,null});
                var lights = rig.GetComponentsInChildren<Light>(true);
                var window = (Light)new SerializedObject(rig).FindProperty("window").objectReferenceValue;
                var warm = lights.Single(l => l.name == "Tungsten from hallway");
                Assert.That(lights.Length, Is.EqualTo(7));
                AssertRoomShadowKey(rig);
                // Both rooms use the original Archive power/exposure calculation.
                float balance = (float)rig.GetType().GetMethod("BalanceColorPower",Methods)
                    .Invoke(null,new object[] {daylight,window.color});
                Assert.That(window.intensity, Is.EqualTo(405f * exposure * balance * (reading ? .7f : 1f)).Within(.01f));
                Assert.That(window.spotAngle, Is.EqualTo(reading ? 44f : 52f));
                Assert.That(window.innerSpotAngle, Is.EqualTo(window.spotAngle * .67f).Within(.0001f));
                var setup = new SerializedObject(rig);
                // The independent _WindowDepth halo remains unchanged on purpose;
                // the existing shader multiplies projected brightness by _Air.w.
                var motes = (MeshRenderer)setup.FindProperty("motes").objectReferenceValue;
                var block = new MaterialPropertyBlock();
                motes.GetPropertyBlock(block);
                Assert.That(block.GetVector(Shader.PropertyToID("_Air")).w,
                    Is.EqualTo(window.intensity / 390f).Within(.001f));
                Assert.That(block.GetVector(Shader.PropertyToID("_WindowDepth")).x, Is.EqualTo(.72f).Within(.0001f));
                Assert.That(warm.shadows, Is.EqualTo(LightShadows.None));
                if (!reading)
                {
                    Assert.That(warm.range, Is.GreaterThanOrEqualTo(15f));
                    Assert.That(warm.spotAngle, Is.EqualTo(61f));
                    Assert.That(warm.intensity, Is.EqualTo(112f * exposure).Within(.01f));
                    return;
                }
                // The actual prop collider in both meshes proves this is above the
                // existing right desk, not a floating pool in the aisle or cutout.
                var desk = room.GetComponentsInChildren<BoxCollider>(true)
                    .Single(c => c.name == "School prop: double-desk" && c.transform.localPosition.x > 0);
                Assert.That(warm.transform.localPosition, Is.EqualTo(
                    desk.transform.localPosition + 2f * Vector3.up));
                Vector3 target = rig.transform.TransformPoint(new Vector3(4.42f,.77f,4.05f));
                Assert.That(Vector3.Angle(warm.transform.forward,target - warm.transform.position),
                    Is.LessThan(.05f));
                Assert.That(warm.color, Is.EqualTo(new Color(1f,.68f,.36f)));
                Assert.That(warm.type, Is.EqualTo(LightType.Spot));
                Assert.That(warm.spotAngle, Is.EqualTo(55f));
                Assert.That(warm.innerSpotAngle, Is.EqualTo(35f));
                Assert.That(warm.intensity, Is.EqualTo(10f * exposure).Within(.01f));
                Assert.That(warm.range, Is.InRange(2.9f,3.1f));
                Assert.That(Vector3.Distance(warm.transform.position, rig.transform.position),
                    Is.GreaterThan(warm.range));
            }
            finally { UnityEngine.Object.DestroyImmediate(room); }
        }

        [TestCase("school1-computer-lab",16f,12f,400f,47f,5.85f,.77f,4.34f)]
        [TestCase("school1-gym",16f,12f,455f,51f,-6.15f,.48f,-3.42f)]
        [TestCase("school1-gym",20f,15.2f,455f,51f,-7.15f,.42f,5.10f)]
        public void PilotWindowAndPracticalKeepTheirOwnRoomScale(string id, float width, float depth,
            float power, float cone, float x, float y, float z)
        {
            var look = AssetDatabase.LoadMainAssetAtPath("Assets/_Game/Art/Environment/Apartment/Evening.asset");
            var catalog = Resources.Load<FloorConfiguration>("SchoolI/SchoolIFloor");
            var template = catalog.Templates.Single(room => room.Identifier == id);
            var room = UnityEngine.Object.Instantiate(template.Environment);
            room.SetActive(false);
            try
            {
                const BindingFlags Methods = BindingFlags.Static | BindingFlags.NonPublic;
                var profileType = Type.GetType("FamilyPortrait.Environment.SchoolInteriorLighting, Assembly-CSharp",true);
                var scheme = profileType.GetMethod("VolumeScheme",Methods).Invoke(null,
                    new object[] {look,id,room.GetComponentsInChildren<Light>(true)});
                var schemeType = scheme.GetType();
                var exposure = (float)schemeType.GetField("exposure").GetValue(scheme);
                var daylight = (Color)schemeType.GetField("daylight").GetValue(scheme);
                var source = (Vector3)schemeType.GetField("source").GetValue(scheme);
                var focus = (Vector2)schemeType.GetField("focus").GetValue(scheme);
                Vector3 referenceFocus = new(focus.x,.24f,focus.y);
                Vector3 scale = new(width/16f,1f,depth/12f);
                float ratio = Vector3.Scale(source-referenceFocus,scale).magnitude /
                    (source-referenceFocus).magnitude;
                var rig = (Component)look.GetType().GetMethod("Apply").Invoke(look,
                    new object[] {room.transform,id,new Vector2(width,depth),null,null});
                var lights = rig.GetComponentsInChildren<Light>(true);
                Assert.That(lights.Length, Is.EqualTo(7));
                AssertRoomShadowKey(rig);
                var window = (Light)new SerializedObject(rig).FindProperty("window").objectReferenceValue;
                float balance = (float)rig.GetType().GetMethod("BalanceColorPower",Methods)
                    .Invoke(null,new object[] {daylight,window.color});
                float previous = power * .70f * .78f * exposure * ratio * ratio * balance;
                Assert.That(window.intensity, Is.EqualTo(previous * .80f).Within(.02f));
                Assert.That(window.spotAngle, Is.EqualTo(cone));
                Assert.That(window.innerSpotAngle, Is.EqualTo(cone*.67f).Within(.001f));
                var warm = lights.Single(l => l.name == "Tungsten from hallway");
                Vector3 target = rig.transform.TransformPoint(new Vector3(x,y,z));
                Vector3 ray = target-warm.transform.position;
                Assert.That(warm.shadows, Is.EqualTo(LightShadows.None));
                if (id == "school1-computer-lab")
                {
                    Assert.That(warm.color, Is.EqualTo(new Color(.37f,.89f,.68f)));
                    Assert.That(warm.intensity, Is.EqualTo(3.2f * exposure).Within(.005f));
                }
                else Assert.That(warm.color, Is.EqualTo(new Color(1f,.68f,.36f)));
                Assert.That(Vector3.Angle(warm.transform.forward,ray), Is.LessThan(.05f));
                Assert.That(warm.range, Is.EqualTo(ray.magnitude + 1.35f).Within(.01f));
                Assert.That(Vector3.Distance(warm.transform.position,rig.transform.position),
                    Is.GreaterThan(warm.range), "The compact practical must not light the room center.");
            }
            finally { UnityEngine.Object.DestroyImmediate(room); }
        }

        [Test]
        public void AmbientElectricalDipsAreRareSmoothBoundedAndDeterministic()
        {
            var type=Type.GetType("FamilyPortrait.Environment.RoomLightRig, Assembly-CSharp", true);
            var seedFor=type.GetMethod("AmbientBreathSeed",BindingFlags.Static | BindingFlags.NonPublic);
            var evaluate=type.GetMethod("AmbientBreathMultiplier",BindingFlags.Static | BindingFlags.NonPublic);
            float Power(uint seed,float time,float effects) => (float)evaluate.Invoke(null,new object[]{seed,time,effects});
            var rooms=new[]{"ch2-television-tide","ch2-stretched-hall","ch2-negative-darkroom",
                "school1-long-corridor","school1-returning-corridor","school1-computer-lab","school1-chemistry"};
            var hashes=new System.Collections.Generic.HashSet<uint>();
            foreach (string room in rooms)
            {
                uint seed=(uint)seedFor.Invoke(null,new object[]{room});
                Assert.That(seed, Is.Not.Zero); Assert.That(hashes.Add(seed),Is.True);
                int dips=0;bool dipping=false;float previous=1f, first=-1f, min=1f;
                for(int i=0;i<12000;i++)
                {
                    float time=i*.01f,value=Power(seed,time,1f);
                    Assert.That(value,Is.InRange(.87999f,1f),room);
                    Assert.That(Mathf.Abs(value-previous),Is.LessThanOrEqualTo(.005f),room+" sharp flash");
                    bool active=value<.99999f;
                    if(active && !dipping){dips++;if(first<0f)first=time;}
                    dipping=active;previous=value;min=Mathf.Min(min,value);
                    if (i%37==0)
                    {
                        Assert.That(Power(seed,time,0f),Is.EqualTo(1f));
                        Assert.That(Power(seed,time,.5f),Is.EqualTo(1f-(1f-value)*.5f).Within(.00001f));
                        Assert.That(Power(seed,time,1f),Is.EqualTo(value));
                    }
                }
                Assert.That(dips,Is.InRange(5,9),room);
                Assert.That(first,Is.InRange(6f,11.1f),room);
                Assert.That(min,Is.InRange(.87999f,.94001f),room);
            }
            foreach (string id in new[]{"bedroom","hall-clock","televisions-single","school1-assembly-hall",
                "school1-classroom","ch2-mr-cuddles-arena","ch2-puppet-master","ch2-other-me","ch2-uninvited"})
            {
                uint seed=(uint)seedFor.Invoke(null,new object[]{id});
                Assert.That(seed,Is.Zero,id);
                Assert.That(Power(seed,8f,1f),Is.EqualTo(1f),id);
            }
        }

        [Test]
        public void SchoolContactGroundingUsesOneSharedClippedMeshForEveryVariant()
        {
            var catalog = Resources.Load<FloorConfiguration>("SchoolI/SchoolIFloor");
            var look = AssetDatabase.LoadMainAssetAtPath("Assets/_Game/Art/Environment/Apartment/Evening.asset");
            var apply = look.GetType().GetMethod("Apply");
            var shade = (Material)look.GetType().GetField("shade").GetValue(look);
            Assert.That(shade.GetFloat("_ContactOpacity"), Is.EqualTo(1f), "Apartment strength remains unchanged");
            Assert.That(ShaderUtil.ShaderHasError(shade.shader), Is.False);
            int checkedRooms = 0;
            foreach (var template in catalog.Templates)
            {
                var variants = new System.Collections.Generic.List<(GameObject prefab, Vector2 size, bool shaped)>
                {
                    (template.Environment, template.RoomSize, false)
                };
                if (template.SchoolFormatEnvironment != null)
                    variants.Add((template.SchoolFormatEnvironment, template.SchoolFormatSize, false));
                if (template.ShapeEnvironment != null)
                    variants.Add((template.ShapeEnvironment, template.RoomSize, true));
                foreach (var variant in variants)
                {
                    var room = UnityEngine.Object.Instantiate(variant.prefab);
                    room.SetActive(false); // Same dormant instance as room warmup.
                    var fill = new GameObject("Test contact fill").AddComponent<Light>();
                    fill.transform.SetParent(room.transform, false);
                    Mesh asset = null;
                    try
                    {
                        asset = Resources.Load<Mesh>("SchoolI/Contacts/" + variant.prefab.name);
                        Assert.That(asset, Is.Not.Null, variant.prefab.name);
                        Assert.That(asset.vertexCount, Is.InRange(3, 108));
                        Assert.That(asset.subMeshCount, Is.EqualTo(1));
                        Assert.That((int)asset.GetIndexCount(0) / 3, Is.InRange(1, 36));
                        var vertices=asset.vertices;
                        foreach (var v in vertices)
                        {
                            Assert.That(Mathf.Abs(v.x), Is.LessThanOrEqualTo(variant.size.x * .5f));
                            Assert.That(Mathf.Abs(v.z), Is.LessThanOrEqualTo(variant.size.y * .5f));
                            Assert.That(v.y, Is.InRange(.007f,.10f));
                            if (variant.shaped)
                                Assert.That(RoomTemplate.IsShapeVoid(v, template.ShapeCutouts, -.00002f), Is.False, variant.prefab.name);
                        }
                        if (variant.shaped)
                        {
                            var indices = asset.triangles;
                            for (int i=0; i<indices.Length; i+=3)
                            {
                                Vector3 center = (vertices[indices[i]]+vertices[indices[i+1]]+vertices[indices[i+2]])/3f;
                                Assert.That(RoomTemplate.IsShapeVoid(center, template.ShapeCutouts), Is.False, variant.prefab.name);
                            }
                        }
                        var rig=(Component)apply.Invoke(look, new object[] {room.transform,
                            template.Identifier, variant.size, fill, null});
                        Assert.That(rig, Is.Not.Null);
                        var contact=rig.GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name=="School furniture contact");
                        Assert.That(contact.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(asset));
                        Assert.That(contact.sharedMaterial, Is.SameAs(shade));
                        Assert.That(contact.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
                        Assert.That(contact.receiveShadows, Is.False);
                        var block=new MaterialPropertyBlock();
                        contact.GetPropertyBlock(block);
                        Assert.That(block.GetFloat("_ContactOpacity"), Is.EqualTo(.60f));
                        AssertRoomShadowKey(rig);
                        Assert.That(apply.Invoke(look, new object[] {room.transform,template.Identifier,variant.size,fill,null}), Is.SameAs(rig));
                        Assert.That(rig.GetComponentsInChildren<MeshRenderer>(true).Count(r=>r.name=="School furniture contact"), Is.EqualTo(1));
                        checkedRooms++;
                    }
                    finally { UnityEngine.Object.DestroyImmediate(room); }
                    // Warmup room may never have activated. Its imported shared
                    // mesh must remain valid, with no transient mesh to leak.
                    Assert.That(asset, Is.Not.Null, variant.prefab.name);
                    Assert.That(Resources.Load<Mesh>("SchoolI/Contacts/" + variant.prefab.name), Is.SameAs(asset));
                }
            }
            Assert.That(checkedRooms, Is.EqualTo(40));
        }


        // Check the actual room prefab/material workflow, not only an arithmetic
        // proxy. Tests use reflection because the test assembly intentionally does
        // not reference Assembly-CSharp or the URP assembly directly.
        private static void AssertRoomShadowKey(Component rig)
        {
            var window = (Light)new SerializedObject(rig).FindProperty("window").objectReferenceValue;
            var lights = rig.GetComponentsInChildren<Light>(true);
            Assert.That(window, Is.Not.Null);
            Assert.That(window.enabled && window.type == LightType.Spot, Is.True);
            Assert.That(window.shadows, Is.EqualTo(LightShadows.Soft));
            Assert.That(lights.Where(l => l != window).All(l => l.shadows == LightShadows.None), Is.True);
            Assert.That(window.shadowStrength, Is.InRange(.78f, .90f));
            Assert.That(window.shadowBias, Is.EqualTo(.075f).Within(.0001f));
            Assert.That(window.shadowNormalBias, Is.EqualTo(.30f).Within(.0001f));
            var settings = window.GetComponents<Component>().Single(c => c &&
                c.GetType().Name == "UniversalAdditionalLightData");
            Assert.That(new SerializedObject(settings).FindProperty("m_UsePipelineSettings").boolValue, Is.False);
        }

        // This fixture loads the raw room prefab, not optional ChildhoodInterior
        // dressing. Sonya's original physical sash is already authored in the room.
        [TestCase("ChildhoodI","sonya-window")]
        [TestCase("ChildhoodII","ch2-double-bedroom")]
        public void ChildhoodRoomsShareTheSingleGameplayShadowKey(string floor, string id)
        {
            var look = AssetDatabase.LoadMainAssetAtPath("Assets/_Game/Art/Environment/Apartment/Evening.asset");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Floors/" + floor + "/Rooms/" + id + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var room = UnityEngine.Object.Instantiate(prefab);
            room.SetActive(false);
            try
            {
                var rig = (Component)look.GetType().GetMethod("Apply").Invoke(look,
                    new object[] {room.transform, id, new Vector2(16f,12f), null, null});
                Assert.That(rig, Is.Not.Null);
                AssertRoomShadowKey(rig);
            }
            finally { UnityEngine.Object.DestroyImmediate(room); }
        }

        [Test]
        public void UndressedRabbitRoomSuppressesPhantomWindowWithoutLosingPracticalLights()
        {
            const string id = "playroom-rabbit";
            var look = AssetDatabase.LoadMainAssetAtPath("Assets/_Game/Art/Environment/Apartment/Evening.asset");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodI/Rooms/" + id + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var room = UnityEngine.Object.Instantiate(prefab);
            room.SetActive(false);
            try
            {
                // In the campaign an optional Port velvet inset can be added by
                // ChildhoodInterior before lighting. The raw fixture contains no
                // aperture at all and must never manufacture a window beam.
                Assert.That(room.GetComponentsInChildren<Transform>(true).Any(t =>
                    t.name is "SashWindow" or "Window courtyard glass" or "Port velvet" or "Teal velvet"), Is.False);
                var rig = (Component)look.GetType().GetMethod("Apply").Invoke(look,
                    new object[] {room.transform, id, new Vector2(16f,12f), null, null});
                Assert.That(rig, Is.Not.Null);
                var data = new SerializedObject(rig);
                var window = (Light)data.FindProperty("window").objectReferenceValue;
                Assert.That(window, Is.Not.Null);
                Assert.That(window.type, Is.EqualTo(LightType.Spot));
                Assert.That(window.enabled, Is.False, "No physical aperture, no enabled window key.");
                Assert.That(rig.GetComponentsInChildren<Light>(true)
                    .Any(l => l.enabled && l.shadows != LightShadows.None), Is.False);
                Assert.That(room.GetComponentsInChildren<Light>(true)
                    .Count(l => l != window && l.enabled && l.intensity > 0), Is.GreaterThan(2),
                    "The authored practicals and secondary light pools still illuminate the room.");
                const BindingFlags privateFields = BindingFlags.Instance | BindingFlags.NonPublic;
                Assert.That((bool)rig.GetType().GetField("childhoodWindowSuppressed",privateFields)
                    .GetValue(rig), Is.True);
                var block = (MaterialPropertyBlock)rig.GetType().GetField("block",privateFields).GetValue(rig);
                Assert.That(block, Is.Not.Null);
                Assert.That(block.GetVector("_WindowDepth"), Is.EqualTo(Vector4.zero));
                Assert.That(block.GetVector("_Air").w, Is.Zero);
                var air = (MeshRenderer)data.FindProperty("air").objectReferenceValue;
                Assert.That(air, Is.Not.Null);
                if (air.enabled)
                {
                    var rendered = new MaterialPropertyBlock();
                    air.GetPropertyBlock(rendered);
                    Assert.That(rendered.GetVector("_WindowDepth"), Is.EqualTo(Vector4.zero));
                    Assert.That(rendered.GetVector("_Air").w, Is.Zero);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(room); }
        }

        [TestCase("ch2-linen-canyon", .1878757f, .5992408f)]
        [TestCase("ch2-static-archive", .1187594f, .4696085f)]
        [TestCase("ch2-faded-projection", .0484957f, .1731085f)]
        [TestCase("ch2-negative-darkroom", .0484957f, .1731085f)]
        [TestCase("ch2-double-bedroom", -1f, 0f)]
        [TestCase("ch2-mirror-seam", -1f, 0f)]
        [TestCase("ch2-other-me", -1f, 0f)]
        public void ChildhoodIIDiffusePilotOnlyChangesFourSharedCookiesAndPreservesKeyBudget(
            string id, float expectedMean, float expectedCentral)
        {
            var look = AssetDatabase.LoadMainAssetAtPath("Assets/_Game/Art/Environment/Apartment/Evening.asset");
            var scheme = ((Array)look.GetType().GetField("rooms").GetValue(look)).Cast<object>()
                .Single(x => (string)x.GetType().GetField("room").GetValue(x) == id);
            var original = (Texture2D)scheme.GetType().GetField("window").GetValue(scheme);
            Assert.That(original, Is.Not.Null);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Floors/ChildhoodII/Rooms/" + id + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var room = UnityEngine.Object.Instantiate(prefab);
            room.SetActive(false);
            Texture2D generated = null;
            try
            {
                int fixtures = room.GetComponentsInChildren<Light>(true).Length;
                var source = (Component)look.GetType().GetField("rig").GetValue(look);
                var rig = (Component)look.GetType().GetMethod("Apply").Invoke(look,
                    new object[] {room.transform, id, new Vector2(16f,12f), null, null});
                Assert.That(rig, Is.Not.Null);
                var data = new SerializedObject(rig);
                var window = (Light)data.FindProperty("window").objectReferenceValue;
                Assert.That(room.GetComponentsInChildren<Light>(true).Length,
                    Is.EqualTo(fixtures + source.GetComponentsInChildren<Light>(true).Length));
                Assert.That(scheme.GetType().GetField("window").GetValue(scheme), Is.SameAs(original));
                if (expectedMean < 0f)
                {
                    Assert.That(window.cookie, Is.SameAs(original), "Non-pilot scheme is unchanged.");
                    return;
                }

                AssertRoomShadowKey(rig);
                generated = window.cookie as Texture2D;
                Assert.That(generated, Is.Not.Null);
                Assert.That(generated, Is.Not.SameAs(original));
                Assert.That(generated.name, Is.EqualTo("Childhood II diffuse key · " + id));
                var getter = rig.GetType().GetMethod("CreateChildhoodIIDiffuseCookie", BindingFlags.Static | BindingFlags.NonPublic);
                Assert.That(getter.Invoke(null, new object[]{id,original}), Is.SameAs(generated),
                    "Prewarm/revisit must reuse a bounded profile rather than allocating per room.");
                Vector3 origin = (Vector3)scheme.GetType().GetField("source").GetValue(scheme);
                Vector2 focus = (Vector2)scheme.GetType().GetField("focus").GetValue(scheme);
                float exposure = (float)scheme.GetType().GetField("exposure").GetValue(scheme);
                Color daylight = (Color)scheme.GetType().GetField("daylight").GetValue(scheme);
                const BindingFlags methods = BindingFlags.Static | BindingFlags.NonPublic;
                Color key = (Color)rig.GetType().GetMethod("LateKey",methods)
                    .Invoke(null,new object[]{scheme,false});
                float power = (float)rig.GetType().GetMethod("BalanceColorPower",methods)
                    .Invoke(null,new object[]{daylight,key});
                Assert.That(window.transform.localPosition, Is.EqualTo(origin));
                Assert.That(Vector3.Dot(window.transform.localRotation * Vector3.forward,
                    (new Vector3(focus.x,.24f,focus.y)-origin).normalized), Is.GreaterThan(.9999f));
                Assert.That(window.color, Is.EqualTo(key));
                Assert.That(window.intensity, Is.EqualTo(355f*exposure*power).Within(.0001f));
                Assert.That(window.spotAngle, Is.EqualTo(62f));
                Assert.That(window.innerSpotAngle, Is.EqualTo(42f));

                var pixels = generated.GetPixels32();
                int size = generated.width;
                Assert.That(generated.height, Is.EqualTo(size));
                Assert.That(pixels.All(p=>p.r==p.g && p.r==p.b && p.r==p.a), Is.True);
                Assert.That(pixels.Average(p=>p.r/255f), Is.EqualTo(expectedMean).Within(.001f));
                double center = 0; int count = 0, maxJump = 0;
                for (int y=0;y<size;y++)
                for (int x=0;x<size;x++)
                {
                    float u=(x+.5f)*2f/size-1f, v=(y+.5f)*2f/size-1f;
                    if (u*u+v*v < .55f*.55f)
                    {
                        center+=pixels[y*size+x].r/255f;
                        count++;
                    }
                    // Bound neighboring brightness, so hard shutter/muntin edges
                    // cannot reappear while satisfying only a mean-energy test.
                    if (x>0) maxJump=Mathf.Max(maxJump,Mathf.Abs(pixels[y*size+x].r-pixels[y*size+x-1].r));
                    if (y>0) maxJump=Mathf.Max(maxJump,Mathf.Abs(pixels[y*size+x].r-pixels[(y-1)*size+x].r));
                }
                Assert.That(maxJump, Is.LessThan(22));
                Assert.That(center/count, Is.EqualTo(expectedCentral).Within(.025));
                var air = (MeshRenderer)data.FindProperty("air").objectReferenceValue;
                if (air.enabled)
                {
                    var block = new MaterialPropertyBlock();
                    air.GetPropertyBlock(block);
                    Assert.That(block.GetTexture("_Window"), Is.SameAs(generated));
                }
                if (id=="ch2-static-archive")
                {
                    var screens = room.GetComponentsInChildren<MeshRenderer>(true).Where(draw =>
                        draw.name=="ScreenGlass" && draw.sharedMaterial != null &&
                        draw.sharedMaterial.name=="FP_CH2_ArchiveCRT_Glass").ToArray();
                    Assert.That(screens.Length,Is.EqualTo(4));
                    foreach (var screen in screens)
                    {
                        Color originalEmission=screen.sharedMaterial.GetColor("_EmissionColor");
                        var block=new MaterialPropertyBlock();
                        screen.GetPropertyBlock(block);
                        Color fitted=block.GetColor("_EmissionColor");
                        Assert.That(originalEmission.r,Is.EqualTo(.15f).Within(.001f));
                        Assert.That(fitted.r,Is.EqualTo(originalEmission.r*1.20f).Within(.001f));
                        Assert.That(fitted.g,Is.EqualTo(originalEmission.g*1.20f).Within(.001f));
                        Assert.That(fitted.b,Is.EqualTo(originalEmission.b*1.20f).Within(.001f));
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(room);
            }
        }

        [Test]
        public void GameplayFillAppliesBudgetWithoutChangingTheCinematicRigAsset()
        {
            var look = AssetDatabase.LoadMainAssetAtPath("Assets/_Game/Art/Environment/Apartment/Evening.asset");
            var source = (Component)look.GetType().GetField("rig").GetValue(look);
            var original = source.GetComponentsInChildren<Light>(true);
            var snapshot = original.Select(l => (l.shadows,l.shadowStrength,l.shadowBias,l.shadowNormalBias)).ToArray();
            var instance = UnityEngine.Object.Instantiate(source.gameObject);
            instance.SetActive(false);
            try
            {
                var rig = instance.GetComponent(source.GetType());
                var lights = rig.GetComponentsInChildren<Light>(true);
                var method = source.GetType().GetMethod("ConfigureFill");
                // AlbumEvening hands off the bedroom without a fill during filming.
                method.Invoke(rig, new object[] {null,null});
                Assert.That(lights.Select(l => (l.shadows,l.shadowStrength,l.shadowBias,l.shadowNormalBias)), Is.EqualTo(snapshot));
                var fill = new GameObject("Gameplay room fill").AddComponent<Light>();
                fill.transform.SetParent(instance.transform,false);
                fill.type = LightType.Point;
                fill.shadows = LightShadows.None;
                method.Invoke(rig, new object[] {fill,null});
                AssertRoomShadowKey(rig);
                Assert.That(fill.shadows, Is.EqualTo(LightShadows.None));
                Assert.That(original.Select(l => (l.shadows,l.shadowStrength,l.shadowBias,l.shadowNormalBias)), Is.EqualTo(snapshot));
                method.Invoke(rig, new object[] {fill,null});
                AssertRoomShadowKey(rig);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }

        [Test]
        public void PcContactOcclusionIsStrongerWithoutIncreasingMobileOrShadowBudgets()
        {
            var pc = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/Settings/PC_Renderer.asset"));
            var mobile = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/Settings/Mobile_Renderer.asset"));
            var ao = pc.FindProperty("m_RendererFeatures");
            Assert.That(ao.arraySize, Is.EqualTo(1));
            var settings = new SerializedObject(ao.GetArrayElementAtIndex(0).objectReferenceValue);
            Assert.That(settings.FindProperty("m_Active").boolValue, Is.True);
            Assert.That(settings.FindProperty("m_Settings.Intensity").floatValue, Is.EqualTo(.8f).Within(.001f));
            Assert.That(settings.FindProperty("m_Settings.Radius").floatValue, Is.EqualTo(.3f).Within(.001f));
            Assert.That(settings.FindProperty("m_Settings.DirectLightingStrength").floatValue, Is.EqualTo(.25f).Within(.001f));
            Assert.That(mobile.FindProperty("m_RendererFeatures").arraySize, Is.Zero);
            var pcPipeline = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/Settings/PC_RPAsset.asset"));
            var mobilePipeline = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/Settings/Mobile_RPAsset.asset"));
            Assert.That(pcPipeline.FindProperty("m_AdditionalLightShadowsSupported").boolValue, Is.True);
            Assert.That(pcPipeline.FindProperty("m_SoftShadowsSupported").boolValue, Is.True);
            Assert.That(pcPipeline.FindProperty("m_AdditionalLightsShadowmapResolution").intValue, Is.EqualTo(2048));
            Assert.That(pcPipeline.FindProperty("m_AdditionalLightsShadowResolutionTierHigh").intValue, Is.EqualTo(512));
            Assert.That(mobilePipeline.FindProperty("m_AdditionalLightShadowsSupported").boolValue, Is.False);
            Assert.That(mobilePipeline.FindProperty("m_SoftShadowsSupported").boolValue, Is.False);
        }

        // A conservative scalar direct-light proxy at actor-floor height. Actual
        // material shading, camera exposure, reflections and shadows need Play Mode.
        private static float DirectField(Light[] lamps, Vector3 point)
        {
            float total = 0;
            foreach (Light lamp in lamps)
            {
                if (!lamp.enabled || lamp.type != LightType.Point) continue;
                Vector3 delta = lamp.transform.position - point;
                float squared = delta.sqrMagnitude;
                float distance = Mathf.Sqrt(Mathf.Max(.0001f, squared));
                float rangeRatio = distance / lamp.range;
                float fade = Mathf.Clamp01(1f - rangeRatio * rangeRatio * rangeRatio * rangeRatio);
                total += lamp.intensity * fade * fade / Mathf.Max(.05f, squared) *
                         Mathf.Clamp01(delta.y / distance);
            }
            return total;
        }
    }
}
