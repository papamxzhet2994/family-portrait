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

            Cut("III · Коридор", "III · Закрывает дверь", IntroV4BedroomMotion.Entrance);
            Cut("III · Закрывает дверь", "III · Пауза у кровати", IntroV4BedroomMotion.DoorTurn);
            Cut("III · Пауза у кровати", "III · Сообщение Сони", IntroV4BedroomMotion.Phone);
            Stage("III · Коридор",
                new(2.53f, 1.23f, -.47f), new(4.62f, .93f, .06f),
                new(6.55f, 1.37f, -.49f), new(8.92f, .98f, .03f),
                58f, 53f, new(.10f, -.07f, .08f));
            Stage("III · Закрывает дверь",
                new(10.35f, 1.40f, -1.87f), new(9.37f, .95f, .00f),
                new(10.78f, 1.34f, -1.91f), new(9.54f, .91f, -.03f),
                58f, 56f, new(.07f, -.03f, -.025f));
            Stage("III · Пауза у кровати",
                new(9.39f, 1.53f, 1.48f), new(10.58f, .91f, -.39f),
                new(9.91f, 1.41f, .83f), new(11.15f, 1.04f, -.82f),
                53f, 43f, new(-.07f, .02f, .14f));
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
                46f, 46f, new(.78f, -1.45f, 1.08f));

            EditorUtility.SetDirty(track);
            EditorUtility.SetDirty(asset);

            void Cut(string before, string after, double time)
            {
                var previous = clips[before];
                var next = clips[after];
                double end = next.end;
                previous.duration = time - previous.start;
                next.start = time;
                next.duration = end - time;
            }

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
