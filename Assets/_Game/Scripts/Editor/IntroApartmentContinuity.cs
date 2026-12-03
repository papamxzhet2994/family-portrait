using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FamilyPortrait.Cinematics;
using FamilyPortrait.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using static FamilyPortrait.Editor.InitialPrototypeBuilder;
using static FamilyPortrait.Editor.IntroSequenceBuilder;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static class IntroApartmentContinuity
    {
        private static readonly string[] RoomTracks =
        {
            "Монитор", "ЭЛТ на столе", "Плакаты", "Рисунки и обои", "Детские игрушки",
            "Дверь спальни", "Высота дверной ручки", "Свет спальни"
        };
        private static readonly string[] FinalDressing = { "ЭЛТ на столе", "Рисунки и обои", "Детские игрушки" };

        public static void Apply()
        {
            Scene openingScene = EditorSceneManager.OpenScene(IntroScene);
            GameObject[] openingRoots = openingScene.GetRootGameObjects();
            Transform apartment = openingRoots.Single(root => root.name == "Apartment · connected sets").transform;
            Transform room = apartment.Find("Apartment · adult bedroom");
            if (room == null)
                return;

            var director = openingRoots.Select(root => root.GetComponent<PlayableDirector>()).Single(item => item != null);
            var timeline = (TimelineAsset)director.playableAsset;
            var tracks = timeline.GetOutputTracks().ToDictionary(track => track.name);
            var roomBindings = RoomTracks.Select(name => (track: tracks[name], target: director.GetGenericBinding(tracks[name]))).ToArray();
            var targets = roomBindings.ToDictionary(binding => binding.track.name, binding => binding.target);
            if (targets.Values.Any(target => target == null))
                throw new InvalidOperationException("The opening bedroom has incomplete Timeline bindings.");

            IntroPublicRooms.Apply(apartment);
            IntroBedroomArt.Apply(room);
            ConfigureBedroomActor(director, timeline, tracks, apartment.Find("Family"), openingRoots);
            IntroEdit.ReframeBedroomEnding(director, (IntroShotTrack)tracks["Камера"]);
            ExtendPropClips(tracks, FinalDressing);
            RemoveLegacyTrack(director, timeline, tracks, "Потолок детской");
            GameObject fakeCeiling = openingRoots.FirstOrDefault(root => root != null && root.name == "Childhood · ceiling seen from below");
            if (fakeCeiling != null)
                Object.DestroyImmediate(fakeCeiling);

            Scene gameplayScene = EditorSceneManager.OpenScene(ArrivalScene, OpenSceneMode.Additive);
            var arrival = gameplayScene.GetRootGameObjects().Select(root => root.GetComponent<ChildhoodArrival>()).Single(item => item != null);
            var settings = new SerializedObject(arrival);
            var previousRoom = (GameObject)settings.FindProperty("room").objectReferenceValue;
            var look = (GameObject)settings.FindProperty("look").objectReferenceValue;
            var camera = (Camera)settings.FindProperty("gameplayCamera").objectReferenceValue;
            var cameraFrame = camera.GetComponent<RoomCameraFrame>();
            var player = (GameObject)settings.FindProperty("player").objectReferenceValue;
            if (previousRoom != null)
                Object.DestroyImmediate(previousRoom);

            room.SetParent(null, true);
            SceneManager.MoveGameObjectToScene(room.gameObject, gameplayScene);
            foreach (var binding in roomBindings)
                director.ClearGenericBinding(binding.track);

            var bedroom = room.gameObject.AddComponent<SharedBedroom>();
            ConfigureRoom(bedroom, roomBindings, targets);
            Configure(arrival, ("room", room.gameObject), ("bedroom", bedroom));
            AddRoomColliders(room);
            AddRoomAudio(room);

            var sun = look.GetComponentInChildren<Light>(true);
            if (sun != null)
                Object.DestroyImmediate(sun.gameObject);
            look.GetComponentInChildren<Volume>(true).sharedProfile = apartment.GetComponentInChildren<Volume>(true).sharedProfile;
            player.transform.SetPositionAndRotation(Spawn, Quaternion.Euler(0, SpawnYaw, 0));
            camera.farClipPlane = 64f;
            Configure(cameraFrame, ("boundsMinimum", BedroomMinimum), ("boundsMaximum", BedroomMaximum),
                ("halfHeight", 1.65f), ("focusOffset", new Vector3(0, .35f, .28f)), ("distance", 12f));
            cameraFrame.Fit();
            director.playOnAwake = false;
            EditorUtility.SetDirty(director);
            EditorUtility.SetDirty(timeline);
            if (!EditorSceneManager.SaveScene(openingScene) || !EditorSceneManager.SaveScene(gameplayScene))
                throw new IOException("Could not save both opening scenes.");
            AssetDatabase.SaveAssets();
            EditorSceneManager.CloseScene(gameplayScene, true);
        }

        private static void ConfigureBedroomActor(PlayableDirector director, TimelineAsset timeline,
            Dictionary<string, TrackAsset> tracks, Transform cast, GameObject[] sceneRoots)
        {
            var edit = new IntroTimelineAuthoring(timeline, director, true);
            edit.Section("Движение · герой");
            IntroCast.StageBedroom(edit, cast);
            cast.Find("Герой · спальня").SetParent(null, true);
            ExtendPropClips(tracks, new[] { "Спальня", "Надевает наушники" });
            RemoveLegacyTrack(director, timeline, tracks, "Дыхание");
            RemoveLegacyTrack(director, timeline, tracks, "В детской");
            GameObject duplicateActor = sceneRoots.FirstOrDefault(root => root.name == "Герой · до передачи управления");
            if (duplicateActor != null)
                Object.DestroyImmediate(duplicateActor);
        }

        private static void ExtendPropClips(Dictionary<string, TrackAsset> tracks, IEnumerable<string> names)
        {
            foreach (string name in names)
            {
                var track = tracks[name];
                var clip = track.GetClips().Single();
                clip.duration = Runtime - clip.start;
                EditorUtility.SetDirty(track);
            }
        }

        private static void RemoveLegacyTrack(PlayableDirector director, TimelineAsset timeline,
            Dictionary<string, TrackAsset> tracks, string name)
        {
            if (!tracks.TryGetValue(name, out TrackAsset track))
                return;
            director.ClearGenericBinding(track);
            timeline.DeleteTrack(track);
        }

        private static void ConfigureRoom(SharedBedroom bedroom, (TrackAsset track, Object target)[] bindings,
            Dictionary<string, Object> targets)
        {
            Transform room = bedroom.transform;
            var nearWall = room.Cast<Transform>().Where(item => item.localPosition.z < 0f &&
                (item.name == "Peeling painted wallpaper" || item.name == "Paint lip under ceiling"))
                .SelectMany(item => item.GetComponentsInChildren<Renderer>(true)).ToList();
            Transform trim = room.Find("Bedroom · interior finish/South wall trim");
            if (trim != null)
                nearWall.AddRange(trim.GetComponentsInChildren<Renderer>(true));
            Animator doorMotion = (Animator)targets["Дверь спальни"];
            Animator handleMotion = (Animator)targets["Высота дверной ручки"];
            Animator lampMotion = (Animator)targets["Свет спальни"];
            Configure(bedroom, ("door", doorMotion.transform.Find("Bedroom door hinge")),
                ("handle", handleMotion.transform.Find("Lever and latch height")),
                ("lamp", lampMotion.GetComponent<Light>()), ("ceiling", room.Find("Low ceiling").GetComponent<Renderer>()));

            var serialized = new SerializedObject(bedroom);
            var trackBindings = serialized.FindProperty("timelineBindings");
            trackBindings.arraySize = bindings.Length;
            for (int i = 0; i < bindings.Length; i++)
            {
                var entry = trackBindings.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("track").objectReferenceValue = bindings[i].track;
                entry.FindPropertyRelative("target").objectReferenceValue = bindings[i].target;
            }
            SetArray("ordinaryDressing", new[] { targets["Монитор"], targets["Плакаты"] });
            SetArray("childhoodDressing", FinalDressing.Select(name => targets[name]).ToArray());
            SetArray("nearWall", nearWall.ToArray());
            serialized.ApplyModifiedPropertiesWithoutUndo();

            void SetArray(string property, Object[] values)
            {
                SerializedProperty array = serialized.FindProperty(property);
                array.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++)
                    array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static void AddRoomColliders(Transform room)
        {
            string[] solidSurfaces = { "Linoleum continuous from the corridor", "Peeling painted wallpaper",
                "Wall beside bed", "Entrance wall north", "Entrance wall south", "Entrance overdoor", "Walnut door slab" };
            foreach (Transform item in room.GetComponentsInChildren<Transform>(true))
            {
                if (solidSurfaces.Contains(item.name) && !item.TryGetComponent<Collider>(out _))
                    item.gameObject.AddComponent<BoxCollider>();
            }
        }

        private static void AddRoomAudio(Transform room)
        {
            var sound = new PrototypeSound();
            sound.Source(room, "Bedroom room tone", "Ambience", sound.Hum, .22f);
            AudioSource staticNoise = sound.Source(room, "Bedroom CRT tone", "Ambience", sound.Tv, .11f);
            staticNoise.transform.localPosition = new Vector3(11.45f, 1.15f, 1.78f);
            staticNoise.spatialBlend = .38f;
        }
    }
}
