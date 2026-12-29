using UnityEngine;

namespace FamilyPortrait.Cinematics
{
    // Film seconds are the dialogue clock. Pose is a coordinate into the authored
    // blocking, not a playback speed for the dialogue, cloth, gaze or sound cues.
    internal static class AlbumStory
    {
        internal const float Length = 405.464f;
        internal const float CorridorReveal = 387.14f, Threshold = 395.02f;
        internal const float Memory = 91.8f, Return = 104.4f, Photo = 208.04f,
            Hall = 216.5f, Promise = 248.8f, Room = 260.8f, Scream = 384.951f;
        internal const float DeskInsert = 285.20f, DeskReturn = 287.65f;
        internal const float FirstReflection = 302.18f, FirstReflectionEnd = 303.48f,
            LastReflection = 373.43f, LastReflectionEnd = 375.32f, MirrorBreak = 385.841f;
        // These are contact frames, on the same clock as the recorded audio.
        internal const float KnockbackMemory = 365.5f, KnockbackReturn = 367.82f;
        internal const float FirstKnock = 366.07f, SecondKnock = 366.58f, LastKnock = 367.20f;
        internal const float FootStops = 99.48f, FootLeaves = 102.27f;
        internal const float KeyShot = 380.13f, KeySeats = 381.10f, KeyTurns = 381.46f,
            KeySettles = 381.84f, KeyReturn = 382.85f;

        internal const float Send=282.15f;
        internal const string Draft="Забери меня отсюда.", Reply="Спасибо, что приехала.";
        internal static float MessageAge(float pose)=>Mathf.Max(0,(pose-98.26f)*1.8f);

        // The finger lands on the half-integer at which the on-screen text changes.
        internal static float Letters(float age)
        {
            if(age<3.6f)return Draft.Length*Mathf.InverseLerp(1f,3.08f,age);
            if(age<6f)return Draft.Length*(1-Mathf.InverseLerp(5.24f,6f,age));
            return Reply.Length*Mathf.InverseLerp(6.6f,9.3f,age);
        }

        private static readonly (float seconds, float pose)[] Poses =
        {
            (0,0),(3.4f,1.92f),(9.8f,4.6f),(12.4f,6.45f),(14.6f,8.19f),
            (16.6f,10.52f),(18,11.38f),(19.65f,13.28f),(20.47f,17.92f),(22.5f,19.94f),
            (90,21.2f),(Memory,21.4f),(Return,34),(110,36.4f),(111.7f,37.88f),
            (114.7f,39.65f),(126.9f,45.4f),(140.8f,47.41f),(154.4f,49.34f),(170.78f,52f),
            (173,52.74f),(176.9f,55.55f),(184,56.9f),(188.2f,57.29f),(190.44f,59.42f),
            (192.5f,60.09f),(194.45f,60.66f),(197.24f,61.29f),(199.67f,62.5f),
            (203.8f,63.6f),(207.52f,64.68f),(Photo,65.18f),(210.42f,67.56f),
            (214.42f,68.9f),(216.47f,69.95f),(Hall,70),(219.95f,73.43f),
            (223.98f,74.04f),(225.75f,75.61f),(231.37f,76.52f),(233.3f,77.2f),
            (235.87f,78.29f),(237.5f,79.48f),(245.2f,80.57f),(Promise,82),(Room,94),
            (264.9f,98.30f),(268.75f,98.33f),(270.28f,98.77f),(271,98.82f),
            (273.2f,100.16f),(277.42f,101.12f),(278.25f,101.61f),(281.78f,103.96f),
            (283.3f,104.43f),(284.65f,105.68f),(286,106.98f),(289.3f,107.78f),
            (293.61f,109.7f),(298.52f,110.85f),(299.65f,111.94f),(301.15f,113.37f),
            (FirstReflection,113.8f),(FirstReflectionEnd,114.98f),(305.37f,115.35f),
            (309.98f,117.38f),(312.65f,120),(347.4f,123.8f),(349.43f,124.31f),
            (352.36f,126.48f),(356.07f,129.94f),(358.4f,132.03f),(361,134.24f),
            (365.5f,134.35f),(368,136.42f),(370.45f,136.88f),(372.38f,138.45f),
            (375.6f,139.01f),(378.54f,140.21f),(380.13f,140.98f),(381.1f,141.95f),
            (381.84f,142.69f),(382.85f,143.7f),(383.526f,144f),
            (Scream,145.15f),(MirrorBreak,146.04f),(386.7f,146.9f),(389.7f,149.1f),
            (394.43f,152f),(397.5f,152.8f),(402.95f,155.55f),(Length,158f)
        };

        internal static float Pose(float seconds)
        {
            for(int i=1;i<Poses.Length;i++)
            {
                var a=Poses[i-1];
                var b=Poses[i];
                if(seconds<=b.seconds)
                    return Mathf.Lerp(a.pose,b.pose,Mathf.InverseLerp(a.seconds,b.seconds,seconds));
            }
            return Poses[^1].pose;
        }
    }
}
