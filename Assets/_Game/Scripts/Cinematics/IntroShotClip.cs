using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace FamilyPortrait.Cinematics
{
    public sealed class IntroShotClip : PlayableAsset, ITimelineClipAsset
    {
        public ExposedReference<Transform> start;
        public ExposedReference<Transform> end;
        [Range(15f, 85f)] public float lens = 42f;
        [Tooltip("Leave at zero to keep the starting lens.")]
        [Range(0f, 85f)] public float endLens;
        [Tooltip("World-space offset from the straight path at the midpoint of the shot.")]
        public Vector3 pathBend;
        [Tooltip("Far defocus starts here, in metres; zero leaves the shot sharp.")]
        [Min(0f)] public float focusStart;
        [Min(0f)] public float endFocusStart;
        [Range(-2f, 2f)] public float exposure;
        [Range(-2f, 2f)] public float endExposure;
        public bool photo;
        public bool childhood;
        public bool gameplay;

        public ClipCaps clipCaps => ClipCaps.None;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var clip = ScriptPlayable<Shot>.Create(graph);
            Shot shot = clip.GetBehaviour();
            shot.Start = start.Resolve(graph.GetResolver());
            shot.End = end.Resolve(graph.GetResolver());
            shot.Lens = lens;
            shot.EndLens = endLens > 0f ? Mathf.Max(15f, endLens) : lens;
            shot.PathBend = pathBend;
            shot.FocusStart = focusStart;
            shot.EndFocusStart = endFocusStart > 0f ? endFocusStart : focusStart;
            shot.Exposure = exposure;
            shot.EndExposure = endExposure;
            shot.Photo = photo;
            shot.Childhood = childhood;
            shot.Gameplay = gameplay;
            return clip;
        }

        public sealed class Shot : PlayableBehaviour
        {
            public Transform Start, End;
            public float Lens, EndLens, FocusStart, EndFocusStart, Exposure, EndExposure;
            public Vector3 PathBend;
            public bool Photo, Childhood, Gameplay;
        }
    }
}
