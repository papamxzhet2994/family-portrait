using System;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Floors;
using NUnit.Framework;
using UnityEngine;

namespace FamilyPortrait.Tests
{
    public sealed class SchoolInteriorLightingTests
    {
        [Test]
        public void RuntimeSchoolLightKeepsThreeSourcesAndImprovesDirectCoverageWithoutNewCollisions()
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
