using System;
using System.IO;
using System.Linq;
using System.Reflection;
using FamilyPortrait.Cinematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;

namespace FamilyPortrait.Editor
{
    // One deliberately intro-only authoring entry point. Production assets remain fully
    // serialized Unity data; no editor generator is invoked by New Game.
    public static class IntroModernCinematic
    {
        private const string ScenePath = "Assets/_Game/Scenes/Intro.unity";

        [MenuItem("Family Portrait/Cinematics/Author modern opening")]
        public static void Apply() => Build(false);
        public static void CameraPreview() => Build(true);

        public static void RefineEstablishingFrame()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var director = scene.GetRootGameObjects().Select(item => item.GetComponent<PlayableDirector>())
                .Single(item => item != null);
            var timeline = (TimelineAsset)director.playableAsset;
            var shots = timeline.GetOutputTracks().OfType<IntroShotTrack>().Single();
            IntroModernCinematography.Reframe(shots, director, onlyFirst: true);
            ValidateShots(timeline, director);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save the establishing shot.");
            AssetDatabase.SaveAssets();
            Debug.Log("FP_MODERN_INTRO_REFINED");
        }

        private static void Build(bool cameraOnly)
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var director = scene.GetRootGameObjects().Select(item => item.GetComponent<PlayableDirector>())
                .Single(item => item != null);
            if (director.playableAsset is not TimelineAsset timeline || Math.Abs(timeline.fixedDuration - 100.20) > .001)
                throw new InvalidOperationException("The modern opening expects the published 100.20s voiced cut.");
            if (scene.GetRootGameObjects().Any(root => root.name == "Modern opening — authored"))
                throw new InvalidOperationException("The modern pass has already been committed here. Restore the V4 scene and timeline to rebuild from scratch.");

            if (!cameraOnly)
            {
                MethodInfo[] passes = {
                    Resolve("IntroModernActing", typeof(TimelineAsset), typeof(PlayableDirector)),
                    Resolve("IntroModernCastLook", typeof(Scene)),
                    Resolve("IntroModernSet", typeof(Scene)),
                    Resolve("IntroCinematicSoundPass", typeof(TimelineAsset), typeof(PlayableDirector))
                };
                passes[0].Invoke(null, new object[] { timeline, director });
                passes[1].Invoke(null, new object[] { scene });
                passes[2].Invoke(null, new object[] { scene });
                passes[3].Invoke(null, new object[] { timeline, director });
            }
            IntroModernCinematography.Apply(scene, timeline, director);
            ValidateShots(timeline, director);
            if (!cameraOnly)
                new GameObject("Modern opening — authored");
            EditorUtility.SetDirty(timeline);
            EditorUtility.SetDirty(director);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save the modern Intro scene.");
            AssetDatabase.SaveAssets();
            Debug.Log($"FP_MODERN_INTRO_AUTHORED {timeline.fixedDuration:F2}s, cameraOnly={cameraOnly}");
        }

        private static MethodInfo Resolve(string pass, params Type[] arguments)
        {
            return typeof(IntroModernCinematic).Assembly.GetType("FamilyPortrait.Editor." + pass, throwOnError: true)
                       .GetMethod("Apply", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                           null, arguments, null)
                   ?? throw new MissingMethodException(pass, "Apply");
        }

        private static void ValidateShots(TimelineAsset timeline, PlayableDirector director)
        {
            var shots = timeline.GetOutputTracks().OfType<IntroShotTrack>().Single().GetClips()
                .OrderBy(item => item.start).ToArray();
            double end = 0;
            foreach (var clip in shots)
            {
                var shot = (IntroShotClip)clip.asset;
                if (Math.Abs(clip.start - end) > .002 || clip.duration < .08 ||
                    shot.start.Resolve(director) == null || shot.end.Resolve(director) == null)
                    throw new InvalidOperationException($"Camera discontinuity or missing anchor: {clip.displayName}");
                end = clip.end;
            }
            if (Math.Abs(end - timeline.fixedDuration) > .002 || !((IntroShotClip)shots[^1].asset).gameplay)
                throw new InvalidOperationException("The final shot must still match the gameplay camera.");
        }
    }
}
