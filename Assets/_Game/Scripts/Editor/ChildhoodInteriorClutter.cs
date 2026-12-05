using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Slot = FamilyPortrait.Environment.RoomDressing.SlotKind;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodInteriorBuilder
    {
        private const string ClutterDirectory = Art + "/RoomClutter";
        private static string[] ClutterPlacementRows() =>
            File.ReadLines(ClutterDirectory + "/Placement.csv").Skip(1).ToArray();

        private static void LoadClutterLibrary(Dictionary<string, Model> models)
        {
            var used = new HashSet<string>(ClutterPlacementRows().Select(row => row.Split(',')[2]),
                StringComparer.Ordinal);
            foreach (string row in File.ReadLines(ClutterDirectory + "/Inventory.csv").Skip(1))
            {
                string[] fields = row.Split(',');
                string name = fields[0];
                if (!used.Remove(name))
                    continue;

                string category = "RoomClutter/" + fields[1];
                string path = $"{Art}/{category}/{name}.fbx";
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (source == null)
                    throw new InvalidOperationException($"Missing model at {path}.");
                models.Add(name, new Model(category, name, Use.Decorative, source,
                    new Vector3(Number(fields[2]), Number(fields[3]), Number(fields[4]))));
            }
            if (used.Count != 0)
                throw new InvalidOperationException("Models absent from the clutter index: " + string.Join(", ", used));
        }

        private static void DressClutter(string id, Composition c)
        {
            var groups = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach (string row in ClutterPlacementRows())
            {
                string[] fields = row.Split(',');
                if (!string.Equals(fields[0], id, StringComparison.Ordinal))
                    continue;

                if (!groups.TryGetValue(fields[1], out Transform group))
                {
                    group = c.Group("Бытовые детали / " + fields[1], 0, 0);
                    groups.Add(fields[1], group);
                }
                c.Put(Enum.Parse<Slot>(fields[3]), fields[2], Number(fields[4]), Number(fields[5]),
                    Number(fields[6]), Number(fields[7]), group, Number(fields[8]));
            }
        }

        private static float Number(string value) => float.Parse(value, CultureInfo.InvariantCulture);
    }
}
