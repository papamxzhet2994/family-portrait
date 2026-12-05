using UnityEngine;

namespace FamilyPortrait.Audio
{
    // Optional personal-use files live in a gitignored Resources folder.
    // The distributed project and its builds work without them.
    public static class PersonalScore
    {
        public const string ResourceFolder = "FamilyPortraitLocalScore";
        public const string Menu = "MenuLoop";
        public const string Calm = "ChildhoodCalm";
        public const string Combat = "ChildhoodCombat";
        public const string Boss = "ChildhoodBoss";

        public static AudioClip Load(string name) =>
            Resources.Load<AudioClip>(ResourceFolder + "/" + name);
    }
}
