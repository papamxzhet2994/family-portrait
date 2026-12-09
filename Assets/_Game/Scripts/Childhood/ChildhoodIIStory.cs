using System;
using System.Collections.Generic;
using UnityEngine;
using FamilyPortrait.Floors;
using FamilyPortrait.Progression;

namespace FamilyPortrait
{
    internal static class ChildhoodIIStory
    {
        internal const string Resource = "Story/ChildhoodII/Memories";
        internal const string Threshold = "childhood-ii-threshold", Epilogue = "after-childhood-ii";

        [Serializable]
        internal sealed class Beat
        {
            public float seconds;
            public string speaker;
            public string line;
        }

        [Serializable]
        internal sealed class Entry
        {
            public string id, title, medium, prompt, prop, visual;
            public Beat[] beats;

            internal string Id => id;
            internal string Title => title;
            internal string Medium => medium;
            internal string Prompt => prompt;
            internal string Body => prop;
        }

        [Serializable]
        private sealed class Catalog { public Entry[] entries; }

        private static Entry[] entries;
        internal static Entry[] Entries => entries ??= Load();

        private static Entry[] Load()
        {
            if (ChildhoodCampaign.Demo) return Array.Empty<Entry>();
            var asset = Resources.Load<TextAsset>(Resource);
            if (asset == null) return Array.Empty<Entry>();
            var parsed = JsonUtility.FromJson<Catalog>(asset.text);
            if (parsed?.entries == null) return Array.Empty<Entry>();
            var valid = new List<Entry>(parsed.entries.Length);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var e in parsed.entries)
            {
                if (e == null || string.IsNullOrEmpty(e.Id) || string.IsNullOrEmpty(e.Title) ||
                    e.beats == null || e.beats.Length == 0 || !ids.Add(e.Id)) continue;
                valid.Add(e);
            }
            return valid.ToArray();
        }

        internal static Entry Find(string id) => Array.Find(Entries, e => e.Id == id);
        internal static bool Discovered(string id) => Find(id) != null && ProfileProgress.Has("memory", id);
        internal static bool Discover(string id)
        {
            if (Find(id) == null || Discovered(id) || ProfileProgress.SuppressOrdinaryRunStats) return false;
            ProfileProgress.FoundMemory(id);
            return Discovered(id);
        }

        internal static string VoiceResource(string id, int beat) =>
            $"Story/ChildhoodII/Voice/{id}/{(beat + 1).ToString("00", System.Globalization.CultureInfo.InvariantCulture)}";
    }
}
