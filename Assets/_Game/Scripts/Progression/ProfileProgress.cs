using System;
using System.Collections.Generic;
using UnityEngine;

namespace FamilyPortrait.Progression
{
    /// <summary>Local album owned by this profile, independent of suspended runs.</summary>
    public static class ProfileProgress
    {
        private const string Key = "family-portrait.profile.album";
        private const string PreviousKey = Key + ".previous";

        [Serializable]
        private sealed class Document
        {
            public int version;
            public string[] facts;
        }

        private static ProgressBook book;
        private static bool newerFormat;
        private static string lastGood;
        private static readonly HashSet<string> reported = new(StringComparer.Ordinal);

        public static event Action<string> AchievementUnlocked;

        private static ProgressBook Book
        {
            get
            {
                if (book != null)
                    return book;
                if (Ephemeral)
                    return book = new ProgressBook();
                string current = PlayerPrefs.GetString(Key);
                Document primary = Read(current);
                newerFormat = primary?.version > ProgressBook.FormatVersion;
                Document candidate = primary?.version == ProgressBook.FormatVersion && primary.facts != null
                    ? primary : Read(PlayerPrefs.GetString(PreviousKey));
                if (candidate?.version == ProgressBook.FormatVersion && candidate.facts != null)
                {
                    book = new ProgressBook(candidate.facts);
                    lastGood = JsonUtility.ToJson(candidate);
                }
                else
                    book = new ProgressBook();
                foreach (var achievement in ProfileAlbumEntries.Achievements)
                    if (book.Awarded(achievement.Id))
                        reported.Add(achievement.Id);
                return book;
            }
        }

        public static void PickedUp(string itemId) => Record("item", itemId);
        public static void Encountered(string enemyId) => Record("enemy", enemyId);
        public static void Defeated(string enemyId) => Record("defeated", enemyId);
        public static void EncounterVariant(string variantId) => Record("variant", variantId);

        public static void DefeatVariant(string variantId)
        {
            bool changed = Book.Record("variant", variantId);
            changed |= Book.Record("variant_defeated", variantId);
            Store(changed);
        }
        public static void Visited(string roomKindId) => Record("room", roomKindId);
        public static void ChallengeCleared() => Record("milestone", "challenge_cleared");
        public static void MirrorAccepted() => Record("milestone", "mirror_accepted");
        public static void FoundMemory(string memoryId) => Record("memory", memoryId);
        public static void ExchangeCompleted() => Record("milestone", "exchange_completed");

        public static void FloorCompleted(bool damageFree = false)
        {
            bool changed = Book.Record("milestone", "floor_completed");
            if (damageFree)
                changed |= Book.Record("milestone", "damage_free_floor");
            Store(changed);
        }

        public static bool Has(string category, string id) => Book.Has(category, id);
        public static bool Awarded(string achievement) => Book.Awarded(achievement);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            book = null;
            newerFormat = false;
            lastGood = null;
            reported.Clear();
            AchievementUnlocked = null;
        }

        private static void Record(string category, string id) => Store(Book.Record(category, id));

        private static void Store(bool changed)
        {
            if (!changed)
                return;
            if (!newerFormat && !Ephemeral)
            {
                string current = JsonUtility.ToJson(new Document
                {
                    version = ProgressBook.FormatVersion,
                    facts = Book.Export()
                });
                if (!string.IsNullOrEmpty(lastGood))
                    PlayerPrefs.SetString(PreviousKey, lastGood);
                PlayerPrefs.SetString(Key, current);
                PlayerPrefs.Save();
                lastGood = current;
            }
            foreach (var achievement in ProfileAlbumEntries.Achievements)
                if (Book.Awarded(achievement.Id) && reported.Add(achievement.Id))
                    AchievementUnlocked?.Invoke(achievement.Id);
        }

        private static bool Ephemeral
        {
            get
            {
                // Both GUI and headless Editor test runs must avoid shared persistent state.
#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
                return true;
#else
                if (Application.isBatchMode || System.Environment.GetEnvironmentVariable("FP_EPHEMERAL_PROFILE") == "1")
                    return true;
                foreach (string argument in System.Environment.GetCommandLineArgs())
                    if (argument is "-runTests" or "-testPlatform")
                        return true;
                return false;
#endif
            }
        }

        private static Document Read(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;
            try { return JsonUtility.FromJson<Document>(text); }
            catch (ArgumentException) { return null; }
        }
    }
}
