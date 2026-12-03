using System;
using System.IO;
using FamilyPortrait.Cinematics;
using FamilyPortrait.Characters;
using FamilyPortrait.Environment;
using FamilyPortrait.Interaction;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static FamilyPortrait.Editor.ApartmentSet;
using static FamilyPortrait.Editor.InitialPrototypeBuilder;
using static FamilyPortrait.Editor.IntroSequenceBuilder;

namespace FamilyPortrait.Editor
{
    internal static class ChildhoodArrivalBuilder
    {
        public static void Build(PrototypeUI ui)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = PrototypeArt.Hex("#8C7970");
            RenderSettings.ambientEquatorColor = PrototypeArt.Hex("#675B51");
            RenderSettings.ambientGroundColor = PrototypeArt.Hex("#524239");
            RenderSettings.reflectionIntensity = .1f;

            var arrival = Group(null, "CHILDHOOD · arrival").gameObject.AddComponent<ChildhoodArrival>();
            Transform lights = Group(null, "Childhood light and grade");
            var grade = Group(lights, "Childhood look").gameObject.AddComponent<Volume>();
            grade.isGlobal = true;
            grade.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ChildhoodAssets.VolumePath);
            grade.priority = 2f;

            var actor = Instance(YoungManHeroBuilder.GameplayPath, scene);
            actor.transform.SetPositionAndRotation(Spawn, Quaternion.Euler(0, SpawnYaw, 0));
            actor.transform.localScale = Vector3.one * (1.75f / 1.80f);
            IntroHeroAppearance.FitAtArrival(actor.transform);
            var camera = CameraFor("Childhood · gameplay camera", Spawn + new Vector3(0, 10, -6), Spawn, 39f);
            camera.backgroundColor = PrototypeArt.Hex("#171B19");
            camera.farClipPlane = 64f;
            camera.allowHDR = true;
            UnityEngine.Object.DestroyImmediate(camera.GetComponent<AudioListener>());
            actor.AddComponent<AudioListener>();
            var frame = camera.gameObject.AddComponent<RoomCameraFrame>();
            Configure(frame, ("follow", actor.transform), ("boundsMinimum", BedroomMinimum),
                ("boundsMaximum", BedroomMaximum));
            frame.Fit();
            var motor = actor.GetComponent<GameplayHeroMotor>();
            Configure(motor, ("view", camera.transform), ("allowVoice", false));

            RectTransform canvas = ui.CanvasFor("Childhood controls");
            GameObject input = GameObject.Find("Input System UI");
            var menu = ui.Button(canvas, "В меню", Vector2.zero, new Vector2(32, 41), 148);
            ((RectTransform)menu.transform).sizeDelta = new Vector2(148, 38);
            var curtain = ui.Curtain(canvas);
            Configure(curtain, ("entrySeconds", .3f), ("startRevealed", true));
            var returnToMenu = canvas.gameObject.AddComponent<PrototypeReturn>();
            Configure(returnToMenu, ("transition", curtain), ("menuScene", MenuScene), ("playerControl", motor));
            UnityEventTools.AddPersistentListener(menu.onClick, returnToMenu.ReturnToMenu);
            AddSettings(arrival.transform, new PrototypeSound());

            Configure(arrival, ("look", lights.gameObject), ("gameplayCamera", camera), ("frame", frame),
                ("player", actor), ("controls", canvas.gameObject), ("inputUI", input));

            actor.SetActive(false);
            camera.gameObject.SetActive(false);
            canvas.gameObject.SetActive(false);
            input.SetActive(false);
            if (!EditorSceneManager.SaveScene(scene, ArrivalScene))
                throw new IOException($"Could not save {ArrivalScene}.");
        }

        private static GameObject Instance(string path, Scene scene)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                throw new InvalidOperationException($"Required prefab is missing: {path}");
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        }
    }
}
