using System;
using System.Linq;
using System.Collections.Generic;
using FamilyPortrait.Cinematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace FamilyPortrait.Editor
{
    internal static partial class IntroModernActing
    {
        [MenuItem("Family Portrait/Cinematics/Refresh Opening Dialogue")]
        internal static void RefreshDialogue()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(IntroSequenceBuilder.TimelinePath);
            if (timeline == null || Math.Abs(timeline.fixedDuration - Duration) > .001)
                throw new InvalidOperationException("Refresh dialogue only on the current 100.20 s opening.");
            var track = timeline.GetOutputTracks().OfType<IntroDialogueTrack>().Single();
            var cues = IntroEdit.LoadDialogue().OrderBy(cue => cue.from).ToArray();
            var byId = track.GetClips().ToDictionary(clip => ((IntroDialogueClip)clip.asset).id, StringComparer.Ordinal);
            if (byId.Count != cues.Length || cues.Select(c => c.id).Distinct().Count() != cues.Length)
                throw new InvalidOperationException("The authored opening and dialogue sheet must have the same cue IDs.");

            double end = 0;
            foreach (var cue in cues)
            {
                var clip = IntroAudioStage.Voice(cue.id);
                if (!byId.ContainsKey(cue.id) || clip == null || clip.channels != 1 ||
                    cue.from < end - .001 || cue.duration + .001 < clip.length)
                    throw new InvalidOperationException($"Missing or overlong opening voice cue {cue.id}.");
                end = cue.from + cue.duration;
            }
            if (end > timeline.fixedDuration)
                throw new InvalidOperationException("Opening dialogue extends past the end of the sequence.");

            var scene = EditorSceneManager.OpenScene(InitialPrototypeBuilder.IntroScene);
            var director = scene.GetRootGameObjects().Select(root => root.GetComponent<PlayableDirector>())
                .Single(item => item != null);

            foreach (var cue in cues)
            {
                var clip = byId[cue.id];
                var line = (IntroDialogueClip)clip.asset;
                clip.start = cue.from;
                clip.duration = cue.duration;
                IntroEdit.BindVoice(line, cue);
                EditorUtility.SetDirty(line);
            }

            IEnumerable<TrackAsset> Walk(TrackAsset item) =>
                new[] { item }.Concat(item.GetChildTracks().SelectMany(Walk));
            var tracks = timeline.GetRootTracks().SelectMany(Walk).OfType<AnimationTrack>().ToArray();
            RefreshMouth("Mother", "Елена");
            RefreshMouth("Father", "Виктор");
            RefreshMouth("Aunt", "Соня");
            RefreshMouth("За столом · жесты и мимика", "Адам", hero: true);
            RefreshMouth("Дверь · жест наушников · у кровати", "Адам", hero: true, bed: true);
            bool phoneChanged = false;
            var phone = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Single(item => item.name == "Adam's messages");
            SetPhoneText("Message from Sonya/Body", IntroV4Phone.SonyaText);
            SetPhoneText("Input line/Draft begins", IntroV4Phone.DraftStart);
            SetPhoneText("Input line/Unsent draft", IntroV4Phone.DraftText);
            if (phoneChanged && !EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the opening phone captions.");
            EditorUtility.SetDirty(track);
            EditorUtility.SetDirty(timeline);
            AssetDatabase.SaveAssets();
            Debug.Log($"FP_INTRO_DIALOGUE refreshed {cues.Length} voice and subtitle cues; camera, timing, Foley and score unchanged.");

            void SetPhoneText(string path, string value)
            {
                var label = phone.Find("Phone screen/" + path).GetComponent<UnityEngine.UI.Text>();
                if (label.text == value)
                    return;
                label.text = value;
                EditorUtility.SetDirty(label);
                EditorSceneManager.MarkSceneDirty(scene);
                phoneChanged = true;
            }

            void RefreshMouth(string trackName, string actorName, bool hero = false, bool bed = false)
            {
                var actorTrack = tracks.Single(item => item.name == trackName);
                Animator animator = null;
                for (TrackAsset binding = actorTrack; binding != null && animator == null;
                     binding = binding.parent as TrackAsset)
                    animator = director.GetGenericBinding(binding) as Animator;
                if (animator == null)
                    throw new InvalidOperationException($"Missing animator for {trackName}.");
                var root = animator.transform;
                var performance = ((AnimationPlayableAsset)actorTrack.GetClips().Single().asset).clip;
                var actor = new Actor
                {
                    Root = root, Clip = performance, Name = actorName, Hero = hero, Bed = bed,
                    Head = hero ? null : root.Find(trackName + "/Head")
                };
                if (hero)
                {
                    var body = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(mesh => mesh.name == "Body");
                    HeroMouth(actor, body, cues, refresh: true);
                }
                else
                    FamilyMouth(actor, cues, refresh: true);
                EditorUtility.SetDirty(performance);
            }
        }
    }
}
