using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace FamilyPortrait.Cinematics
{
    [TrackColor(.74f, .52f, .35f)]
    [TrackClipType(typeof(IntroDialogueClip))]
    [TrackBindingType(typeof(IntroDialogueView))]
    public sealed class IntroDialogueTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int count) =>
            ScriptPlayable<DialogueMixer>.Create(graph, count);

        public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            if (director.GetGenericBinding(this) is IntroDialogueView view)
                view.GatherPreview(driver);
            base.GatherProperties(director, driver);
        }

        private sealed class DialogueMixer : PlayableBehaviour
        {
            private IntroDialogueView view;

            public override void ProcessFrame(Playable playable, FrameData info, object playerData)
            {
                if (playerData is not IntroDialogueView target)
                    return;

                view = target;
                for (int i = 0; i < playable.GetInputCount(); ++i)
                {
                    if (playable.GetInputWeight(i) <= 0f)
                        continue;

                    var input = (ScriptPlayable<IntroDialogueClip.Line>)playable.GetInput(i);
                    target.Show(input.GetBehaviour().Asset, (float)input.GetTime(),
                        info.evaluationType == FrameData.EvaluationType.Playback);
                    return;
                }

                target.Show(null, 0f, false);
            }

            public override void OnGraphStop(Playable playable)
            {
                if (view != null)
                    view.Show(null, 0f, false);
            }
        }
    }
}
