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
                    Assert.That(rigLights.Count(l => l.shadows == LightShadows.Soft), Is.EqualTo(2));
                    Assert.That(room.GetComponentsInChildren<Light>(true).Length, Is.EqualTo(originalLights.Length + 7));
                    Assert.That(room.GetComponentsInChildren<Collider>(true), Is.EquivalentTo(blockers));
                    Assert.That(room.GetComponentsInChildren<MeshRenderer>(true).Length, Is.EqualTo(originalRenderers.Length + 2));
                    Assert.That(room.GetComponentsInChildren<MeshFilter>(true).Length, Is.EqualTo(originalMeshes.Length + 2));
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
                    Assert.That(window.shadows, Is.EqualTo(LightShadows.Soft));
                    Assert.That(window.intensity, Is.InRange(320f, 400f));
                    Assert.That(window.spotAngle, Is.EqualTo(62f));
                    Assert.That(fill.type, Is.EqualTo(LightType.Point));
                    Assert.That(fill.shadows, Is.EqualTo(LightShadows.None));
                    Assert.That(fill.intensity, Is.InRange(5.8f, 6.9f));
                    Assert.That(fill.color, Is.EqualTo(Color.Lerp(window.color, Color.white, .34f)));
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
                    cookies.Add(window.cookie);
                    roomsChecked++;
                }
                finally { UnityEngine.Object.DestroyImmediate(room); }
            }
            Assert.That(roomsChecked, Is.EqualTo(29));
            Assert.That(keyColors.Count, Is.GreaterThanOrEqualTo(5));
            Assert.That(cookies.Count, Is.GreaterThanOrEqualTo(3));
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
