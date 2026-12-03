using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace FamilyPortrait.Cinematics
{
    public sealed class IntroDialogueClip : PlayableAsset, ITimelineClipAsset
    {
        public string id;
        public string speaker;
        [TextArea] public string russian;
        public AudioClip voice;
        [Range(0f, 1f)] public float voiceGain = 1f;
        [Min(0f)] public float lowPassHz;

        public ClipCaps clipCaps => ClipCaps.None;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<Line>.Create(graph);
            playable.GetBehaviour().Asset = this;
            return playable;
        }

        public sealed class Line : PlayableBehaviour
        {
            public IntroDialogueClip Asset;
        }
    }
}
