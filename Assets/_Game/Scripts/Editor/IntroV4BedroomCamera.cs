using System;
using System.Linq;
using FamilyPortrait.Cinematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace FamilyPortrait.Editor
{
    internal static class IntroV4BedroomCamera
    {
        internal static void Apply(TimelineAsset asset, PlayableDirector director)
        {
            var track = asset.GetOutputTracks().OfType<IntroShotTrack>().Single();
            var clips = track.GetClips().ToDictionary(clip => clip.displayName, StringComparer.Ordinal);

            Stage("III · Коридор",
                new(4.29f, 1.42f, -.57f), new(6.51f, 1.11f, .08f),
                new(6.43f, 1.47f, -.48f), new(8.43f, 1.25f, .06f),
                53f, 47f, new(.08f, -.08f, .11f));
            Stage("III · Закрывает дверь",
                new(10.39f, 1.43f, -1.70f), new(8.99f, 1.02f, .02f),
                new(10.61f, 1.45f, -1.53f), new(9.20f, 1.03f, -.27f),
                52f, 46f, new(.12f, -.035f, -.06f));
            Stage("III · Пауза у кровати",
                new(9.62f, 1.50f, 1.25f), new(10.67f, .92f, -.47f),
                new(9.97f, 1.39f, .73f), new(11.12f, 1.03f, -.85f),
                52f, 43f, new(-.07f, .02f, .14f));
            Stage("III · Голоса в наушниках",
                new(10.00f, 1.40f, .47f), new(11.24f, 1.12f, -.82f),
                new(10.35f, 1.35f, .22f), new(11.23f, 1.18f, -.83f),
                42f, 37f, new(-.06f, -.04f, .03f));
            Stage("IV · За дверью",
                new(10.16f, 1.43f, -.14f), new(7.86f, 1.17f, .07f),
                new(9.97f, 1.48f, -.23f), new(7.73f, 1.19f, .04f),
                45f, 40f, new(.04f, -.02f, -.07f));
            Stage("IV · Подъём к игровой камере",
                new(10.13f, 1.61f, 1.28f), new(10.58f, 1.15f, -.47f),
                new(10.48f, 1.95f, .88f), new(10.63f, 1.03f, -.57f),
                46f, 46f, new(1.02f, -4.70f, 3.8f));

            EditorUtility.SetDirty(track);
            EditorUtility.SetDirty(asset);

            void Stage(string name, Vector3 start, Vector3 startTarget, Vector3 end, Vector3 endTarget,
                float lens, float endLens, Vector3 bend)
            {
                var shot = (IntroShotClip)clips[name].asset;
                SetAnchor(shot.start.Resolve(director), start, startTarget);
                SetAnchor(shot.end.Resolve(director), end, endTarget);
                shot.lens = lens;
                shot.endLens = endLens;
                shot.pathBend = bend;
                EditorUtility.SetDirty(shot);
            }
        }

        private static void SetAnchor(Transform anchor, Vector3 position, Vector3 target)
        {
            if (anchor == null)
                throw new InvalidOperationException("The bedroom shot is missing an anchor.");
            anchor.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
            EditorUtility.SetDirty(anchor);
        }
    }
}
