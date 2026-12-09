using System;
using System.Collections.Generic;
using FamilyPortrait.Floors;
using FamilyPortrait.Progression;
using UnityEngine;
using UnityEngine.Video;

namespace FamilyPortrait.Core
{
    internal static class FloorTransitionCatalog
    {
        private const string ResourceKey = "FloorTransitions/Catalog";
        private const string LastKey = "FamilyPortrait.Transition.LastShown";
        private static Entry[] entries;
        private static AudioClip music;

        [Serializable]
        private sealed class Document
        {
            public string music;
            public Entry[] entries;
        }

        [Serializable]
        internal sealed class Entry
        {
            public string id, title, video;
            public int artworkWidth, artworkHeight;
            internal string Id => id;
            internal string Title => title;
            internal int Width => artworkWidth;
            internal int Height => artworkHeight;
            internal VideoClip Clip { get; set; }
        }

        internal static IReadOnlyList<Entry> Entries
        {
            get { EnsureLoaded(); return entries; }
        }

        internal static AudioClip Music
        {
            get { EnsureLoaded(); return music; }
        }

        internal static bool Available => Entries.Count != 0 && Music != null;

        private static void EnsureLoaded()
        {
            if (entries != null) return;
            entries = Array.Empty<Entry>();
            if (ChildhoodCampaign.Demo) return;
            var config = Resources.Load<TextAsset>(ResourceKey);
            if (config == null) return;
            Document doc;
            try { doc = JsonUtility.FromJson<Document>(config.text); }
            catch (ArgumentException e)
            {
                Debug.LogWarning("Invalid floor transition catalog: " + e.Message);
                return;
            }
            if (doc?.entries == null || string.IsNullOrEmpty(doc.music)) return;
            music = Resources.Load<AudioClip>(doc.music);
            if (music == null) return;
            var found = new List<Entry>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var e in doc.entries)
            {
                if (e == null || string.IsNullOrWhiteSpace(e.id) || !e.id.StartsWith("floor-transition-", StringComparison.Ordinal) ||
                    string.IsNullOrWhiteSpace(e.title) || string.IsNullOrWhiteSpace(e.video) || ids.Contains(e.id))
                    continue;
                e.Clip = Resources.Load<VideoClip>(e.video);
                if (e.Clip == null || e.Clip.frameCount == 0) continue;
                if (e.Width <= 0 || e.Height <= 0 || e.Width > e.Clip.width || e.Height > e.Clip.height) continue;
                ids.Add(e.id);
                found.Add(e);
            }
            entries = found.ToArray();
        }

        internal static Entry Pick()
        {
            if (!Available) return null;
            // Do not touch UnityEngine.Random, which is also used by combat and generation.
            string last = PlayerPrefs.GetString(LastKey, "");
            int excluded = Array.FindIndex(entries, e => e.Id == last);
            int count = entries.Length - (entries.Length > 1 && excluded >= 0 ? 1 : 0);
            return entries[SelectIndex(entries.Length, excluded, Choice.Next(count))];
        }

        private static readonly System.Random Choice = new System.Random();

        // Kept independent of engine RNG, run seed, floor identity and room generation.
        internal static int SelectIndex(int count, int excluded, int roll)
        {
            if (count < 1) return -1;
            return count > 1 && excluded >= 0 && excluded < count && roll >= excluded ? roll + 1 : roll;
        }

        internal static bool Discovered(string id) =>
            !string.IsNullOrEmpty(id) && ProfileProgress.Has("memory", id);

        internal static void MarkShown(Entry entry)
        {
            if (entry == null || ProfileProgress.SuppressOrdinaryRunStats) return;
            PlayerPrefs.SetString(LastKey, entry.Id);
            PlayerPrefs.Save();
            ProfileProgress.FoundMemory(entry.Id);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            entries = null;
            music = null;
        }
    }
}
