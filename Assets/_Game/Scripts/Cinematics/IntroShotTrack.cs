using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace FamilyPortrait.Cinematics
{
    [TrackColor(.45f, .64f, .67f)]
    [TrackClipType(typeof(IntroShotClip))]
    [TrackBindingType(typeof(IntroPicture))]
    public sealed class IntroShotTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int count) =>
            ScriptPlayable<ShotMixer>.Create(graph, count);

        public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            if (director.GetGenericBinding(this) is IntroPicture picture)
                picture.GatherPreview(driver);
            base.GatherProperties(director, driver);
        }

        private sealed class ShotMixer : PlayableBehaviour
        {
            public override void ProcessFrame(Playable playable, FrameData info, object playerData)
            {
                if (playerData is not IntroPicture picture)
                    return;

                for (int i = 0; i < playable.GetInputCount(); ++i)
                {
                    if (playable.GetInputWeight(i) <= 0f)
                        continue;

                    var input = (ScriptPlayable<IntroShotClip.Shot>)playable.GetInput(i);
                    var shot = input.GetBehaviour();
                    if (shot.Start == null || shot.End == null)
                        return;

                    float elapsed = (float)input.GetTime();
                    float travel = Mathf.Max(.05f, (float)input.GetDuration() - (shot.Gameplay ? .32f : 0f));
                    float progress = Mathf.SmoothStep(0f, 1f, elapsed / travel);
                    float flash = shot.Photo ? 1f - Mathf.SmoothStep(0f, 1f, elapsed / .42f) : 0f;
                    double time = playable.GetGraph().GetResolver() is PlayableDirector director ? director.time : -1;
                    picture.Apply(shot, progress, flash, time);
                    return;
                }
            }
        }
    }
}
