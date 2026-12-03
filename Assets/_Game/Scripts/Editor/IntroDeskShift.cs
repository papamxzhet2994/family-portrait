using System;
using System.IO;
using System.Linq;
using FamilyPortrait.Cinematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using static FamilyPortrait.Editor.ApartmentSet;
using static FamilyPortrait.Editor.InitialPrototypeBuilder;
using static FamilyPortrait.Editor.IntroSequenceBuilder;

namespace FamilyPortrait.Editor
{
    internal static class IntroDeskShift
    {
        private const double SwitchTime = 121;
        private const double RevealEnd = 123.8;
        private const string DeskShot = "V · Экран меняется";

        public static void Apply()
        {
            var opening = EditorSceneManager.OpenScene(IntroScene);
            var director = UnityEngine.Object.FindFirstObjectByType<PlayableDirector>();
            var timeline = (TimelineAsset)director.playableAsset;
            var camera = timeline.GetOutputTracks().OfType<IntroShotTrack>().Single();
            if (camera.GetClips().Any(clip => clip.displayName == DeskShot))
                return;

            var childhood = EditorSceneManager.OpenScene(ArrivalScene, OpenSceneMode.Additive);
            var bedroom = childhood.GetRootGameObjects().Select(root => root.GetComponent<SharedBedroom>())
                .Single(room => room != null);
            Transform room = bedroom.transform;
            Transform monitor = room.Find("Desk insert · computer");
            Transform television = room.Find("Desk insert · childhood television");
            Transform toys = room.Find("Floor insert · childhood toys");
            Transform monitorBody = Group(monitor, "Monitor assembly");
            Transform peripherals = Group(room, "Desk peripherals", monitor.localPosition);
            peripherals.localRotation = monitor.localRotation;
            foreach (Transform item in monitor.Cast<Transform>().ToArray())
            {
                if (item.name is "Flat monitor case" or "Bezel" or "Idle computer screen" or "Stand neck" or "Stand plate")
                    item.SetParent(monitorBody, true);
                else if (item.name is "Keyboard tray" or "Key" or "Mouse body")
                    item.SetParent(peripherals, true);
            }
            television.Find("ToyTruck").SetParent(toys, true);

            MergeCamera(timeline, camera, director);
            var authoring = new IntroTimelineAuthoring(timeline, director, true);
            authoring.Section("Предметы и свет");
            authoring.Show(peripherals.gameObject, "Клавиатура и мышь", (0, 126));
            var peripheralsTrack = authoring.Track<ActivationTrack>("Клавиатура и мышь", peripherals.gameObject);

            Vector3 televisionPosition = television.localPosition;
            // Keep the glass close to the lowered LCD while the cabinet fills out around it.
            Vector3 shallowPosition = televisionPosition + new Vector3(.048f, .022f, .031f);
            var shallowScale = new Vector3(.84f, .85f, .16f);
            const string motionName = "Форма монитора и ЭЛТ";
            authoring.Drive(room, motionName, curves =>
            {
                string tvPath = AnimationUtility.CalculateTransformPath(television, room);
                string flatPath = AnimationUtility.CalculateTransformPath(monitorBody, room);
                curves.Positions(tvPath, (0, shallowPosition), (SwitchTime, shallowPosition),
                    (RevealEnd, televisionPosition), (Runtime, televisionPosition));
                curves.Float(tvPath, typeof(Transform), "m_LocalScale.x", (0, shallowScale.x), (SwitchTime, shallowScale.x), (RevealEnd, 1), (Runtime, 1));
                curves.Float(tvPath, typeof(Transform), "m_LocalScale.y", (0, shallowScale.y), (SwitchTime, shallowScale.y), (RevealEnd, 1), (Runtime, 1));
                curves.Float(tvPath, typeof(Transform), "m_LocalScale.z", (0, shallowScale.z), (SwitchTime, shallowScale.z), (RevealEnd, 1), (Runtime, 1));
                curves.Float(flatPath, typeof(Transform), "m_LocalScale.y", (0, 1), (119.15, 1), (SwitchTime, .73f), (Runtime, .73f));
            });
            var animator = room.GetComponent<Animator>();
            var motion = authoring.Track<AnimationTrack>(motionName, animator);
            AnimateSignal(motion, room, monitorBody, television);

            Configure(bedroom, ("deskTelevision", television), ("deskTelevisionPosition", televisionPosition));
            var settings = new SerializedObject(bedroom);
            var ordinaryDressing = settings.FindProperty("ordinaryDressing");
            ordinaryDressing.arraySize++;
            ordinaryDressing.GetArrayElementAtIndex(ordinaryDressing.arraySize - 1).objectReferenceValue = peripherals.gameObject;
            var roomBindings = settings.FindProperty("timelineBindings");
            AddBinding(peripheralsTrack, peripherals.gameObject);
            AddBinding(motion, animator);
            settings.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(director);
            EditorUtility.SetDirty(timeline);
            if (!EditorSceneManager.SaveScene(opening) || !EditorSceneManager.SaveScene(childhood))
                throw new IOException("Could not save the desk transition.");
            AssetDatabase.SaveAssets();
            EditorSceneManager.CloseScene(childhood, true);

            void AddBinding(TrackAsset track, UnityEngine.Object target)
            {
                roomBindings.arraySize++;
                var entry = roomBindings.GetArrayElementAtIndex(roomBindings.arraySize - 1);
                entry.FindPropertyRelative("track").objectReferenceValue = track;
                entry.FindPropertyRelative("target").objectReferenceValue = target;
                director.ClearGenericBinding(track);
            }
        }

        private static void MergeCamera(TimelineAsset timeline, IntroShotTrack camera, PlayableDirector director)
        {
            var close = camera.GetClips().Single(clip => clip.displayName == "V · Монитор");
            var wide = camera.GetClips().Single(clip => clip.displayName == "V · Экран и рисунки");
            var shot = (IntroShotClip)close.asset;
            var oldWide = (IntroShotClip)wide.asset;
            Transform start = shot.start.Resolve(director);
            Transform end = shot.end.Resolve(director);
            Transform unused = oldWide.start.Resolve(director).parent;
            var aim = new Vector3(11.45f, 1.22f, 1.64f);
            var endPosition = new Vector3(10.21f, 1.43f, .26f);
            start.rotation = Quaternion.LookRotation(aim - start.position);
            end.SetPositionAndRotation(endPosition, Quaternion.LookRotation(aim - endPosition));
            shot.lens = 48f;
            close.duration = wide.end - close.start;
            close.displayName = DeskShot;
            start.parent.name = DeskShot;
            // Unity stores the exposed reference keys independently of the object names.
            director.ClearReferenceValue(oldWide.start.exposedName);
            director.ClearReferenceValue(oldWide.end.exposedName);
            timeline.DeleteClip(wide);
            UnityEngine.Object.DestroyImmediate(unused.gameObject);
            EditorUtility.SetDirty(shot);
            EditorUtility.SetDirty(camera);
        }

        private static void AnimateSignal(AnimationTrack track, Transform room, Transform monitorBody, Transform television)
        {
            var clip = ((AnimationPlayableAsset)track.GetClips().Single().asset).clip;
            Transform glass = monitorBody.Find("Idle computer screen");
            Material normal = glass.GetComponent<Renderer>().sharedMaterial;
            Material staticGlass = television.Find("TelevisionScreen").GetComponentInChildren<Renderer>().sharedMaterial;
            string path = AnimationUtility.CalculateTransformPath(glass, room);
            var binding = EditorCurveBinding.PPtrCurve(path, typeof(MeshRenderer), "m_Materials.Array.data[0]");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, new[]
            {
                new ObjectReferenceKeyframe { time = 0, value = normal },
                new ObjectReferenceKeyframe { time = 119.15f, value = staticGlass },
                new ObjectReferenceKeyframe { time = 121.05f, value = normal }
            });
            EditorUtility.SetDirty(clip);
        }
    }
}
