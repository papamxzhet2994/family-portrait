using System;
using System.Linq;
using FamilyPortrait.Cinematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace FamilyPortrait.Editor
{
    internal static class IntroModernCinematography
    {
        private const string LookPath = "Assets/_Game/Settings/Intro Modern Cinematic Look.asset";

        internal static void Apply(Scene scene, TimelineAsset timeline, PlayableDirector director)
        {
            var shots = timeline.GetOutputTracks().OfType<IntroShotTrack>().Single();
            var picture = (IntroPicture)director.GetGenericBinding(shots);
            var view = picture.GetComponent<Camera>();
            var urp = view.GetUniversalAdditionalCameraData();
            urp.renderPostProcessing = true;
            urp.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            urp.antialiasingQuality = AntialiasingQuality.High;
            urp.requiresDepthTexture = true;
            view.allowHDR = true;
            EditorUtility.SetDirty(urp);

            var settings = new SerializedObject(picture);
            var look = (Volume)settings.FindProperty("apartmentLook").objectReferenceValue;
            look.sharedProfile = Look();
            look.priority = 4;
            EditorUtility.SetDirty(look);
            GameObject apartment = scene.GetRootGameObjects().Single(root => root.name == "Apartment · connected sets");
            var rig = LightApartment(apartment.transform);
            settings.FindProperty("modernLightRig").objectReferenceValue = rig;
            var sequence = new SerializedObject(director.GetComponent<IntroSequence>());
            var canvas = (GameObject)sequence.FindProperty("cinematicUI").objectReferenceValue;
            settings.FindProperty("modernTitle").objectReferenceValue = Title(canvas.transform);
            settings.ApplyModifiedPropertiesWithoutUndo();
            Reframe(shots, director);
        }

        private static VolumeProfile Look()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(LookPath);
            if (profile != null)
                return profile;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, LookPath);
            var tone = Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.Neutral);
            var grade = Add<ColorAdjustments>();
            grade.postExposure.Override(.18f);
            grade.contrast.Override(5f);
            grade.saturation.Override(-7f);
            grade.colorFilter.Override(new Color(.997f, .982f, .962f));
            var vignette = Add<Vignette>();
            vignette.intensity.Override(.11f);
            vignette.smoothness.Override(.55f);
            vignette.color.Override(new Color(.11f,.105f,.10f));
            var bloom = Add<Bloom>();
            bloom.threshold.Override(1.34f);
            bloom.intensity.Override(.14f);
            bloom.scatter.Override(.59f);
            var depth = Add<DepthOfField>();
            depth.mode.Override(DepthOfFieldMode.Gaussian);
            depth.gaussianStart.Override(2f);
            depth.gaussianEnd.Override(4f);
            depth.gaussianMaxRadius.Override(.55f);
            depth.highQualitySampling.Override(true);
            depth.active = false;
            EditorUtility.SetDirty(profile);
            return profile;

            T Add<T>() where T : VolumeComponent
            {
                T item = profile.Add<T>();
                item.name = typeof(T).Name;
                item.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
                AssetDatabase.AddObjectToAsset(item, profile);
                return item;
            }
        }

        private static GameObject LightApartment(Transform apartment)
        {
            Transform existing = apartment.Find("Cinematic practicals — modern look");
            if (existing != null)
                return existing.gameObject;
            var rig = new GameObject("Cinematic practicals — modern look");
            rig.transform.SetParent(apartment, false);

            // The authored warm key already has a Timeline curve. Preserve its
            // dramatic falloff, replace only the baked shadow/colour design.
            foreach (var light in apartment.GetComponentsInChildren<Light>(true))
            {
                switch (light.name)
                {
                    case "Faces · warm bounce":
                        light.color = new Color(1f, .91f, .81f);
                        light.shadows = LightShadows.Soft;
                        light.shadowStrength = .67f;
                        // AimDiningKey sets a custom size in pixels. URP would read VeryHigh as 3 px.
                        light.shadowBias = .018f;
                        light.shadowNormalBias = .09f;
                        break;
                    case "Portrait · side bounce":
                        light.color = new Color(.73f, .82f, 1f);
                        light.intensity = .82f;
                        break;
                    case "Soft fill for dinner faces":
                        light.color = new Color(.90f,.93f,1f);
                        light.intensity = .64f;
                        break;
                    case "Photo wall bounce":
                        light.intensity = .18f;
                        break;
                    case "Weak hallway ceiling light":
                        light.color = new Color(1f,.88f,.76f);
                        light.intensity = .96f;
                        break;
                }
                EditorUtility.SetDirty(light);
            }
            Spot("Dining window — cool edge", new(-2.2f,2.25f,2.12f), new(.4f,1.24f,1.55f),
                new(.67f,.79f,1f), 1.27f, 5.2f, 78f, false);
            Spot("Corridor — warm spill from doorway", new(4.02f,2.13f,-.30f), new(6.7f,.80f,.02f),
                new(1f,.85f,.68f), .89f, 5.0f, 74f, false);
            Spot("Bedroom window — evening light", new(12.45f,2.10f,1.03f), new(11.02f,1.07f,-.69f),
                new(.62f,.76f,1f), 2.45f, 4.65f, 81f, true);
            Spot("Bedroom lamp — reflection off plaster", new(9.95f,1.73f,1.55f), new(11.28f,1.11f,-.70f),
                new(1f,.80f,.65f), .74f, 4.65f, 77f, false);
            return rig;

            void Spot(string name, Vector3 pos, Vector3 aim, Color color, float power, float range, float cone, bool shadow)
            {
                var lamp = new GameObject(name).AddComponent<Light>();
                lamp.transform.SetParent(rig.transform, false);
                lamp.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(aim-pos));
                lamp.type = LightType.Spot;
                lamp.color = color;
                lamp.intensity = power;
                lamp.range = range;
                lamp.spotAngle = cone;
                lamp.innerSpotAngle = .55f * cone;
                lamp.shadows = shadow ? LightShadows.Soft : LightShadows.None;
                lamp.shadowStrength = .58f;
                lamp.shadowBias = .017f;
                lamp.shadowNormalBias = .10f;
                lamp.shadowNearPlane = .14f;
                lamp.shadowResolution = LightShadowResolution.High;
                lamp.lightmapBakeType = LightmapBakeType.Realtime;
            }
        }

        private static CanvasGroup Title(Transform canvas)
        {
            if (canvas.Find("FAMILY PORTRAIT — title") is Transform prior)
                return prior.GetComponent<CanvasGroup>();
            var root = new GameObject("FAMILY PORTRAIT — title", typeof(RectTransform), typeof(CanvasGroup));
            root.transform.SetParent(canvas, false);
            var rect = (RectTransform)root.transform;
            rect.anchorMin = new Vector2(.085f, .114f);
            rect.anchorMax = new Vector2(.68f, .285f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var group = root.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false;
            var paper = new Color(.93f,.89f,.82f);
            Label("FAMILY", "F A M I L Y", .55f, .88f, 38, FontStyle.Normal, paper);
            Label("PORTRAIT", "PORTRAIT", .02f, .64f, 72, FontStyle.Bold, paper);
            return group;

            void Label(string name, string words, float bottom, float top, int size, FontStyle style, Color color)
            {
                var label = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow)).GetComponent<Text>();
                label.transform.SetParent(rect, false);
                var r = label.rectTransform;
                r.anchorMin = new Vector2(0f,bottom);
                r.anchorMax = new Vector2(1f,top);
                r.offsetMin = r.offsetMax = Vector2.zero;
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.text = words;
                label.fontStyle = style;
                label.fontSize = size;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 12;
                label.resizeTextMaxSize = size;
                label.alignment = TextAnchor.MiddleLeft;
                label.color = color;
                label.raycastTarget = false;
                var shade = label.GetComponent<Shadow>();
                shade.effectColor = new Color(.04f,.04f,.038f,.85f);
                shade.effectDistance = new Vector2(2f,-2f);
            }
        }

        internal static void Reframe(IntroShotTrack track, PlayableDirector director, bool onlyFirst = false)
        {
            foreach (var clip in track.GetClips().OrderBy(item => item.start))
            {
                var shot = (IntroShotClip)clip.asset;
                var from = shot.start.Resolve(director);
                var to = shot.end.Resolve(director);
                if (from == null || to == null)
                    throw new InvalidOperationException("Unbound opening camera shot: " + clip.displayName);
                if (onlyFirst && clip.start > .001) continue;
                if (shot.childhood || shot.gameplay)
                    continue;
                shot.exposure = shot.endExposure = clip.start < 50.30 ? .12f : .22f;
                if (clip.start >= 69.20) shot.endExposure = .09f;
                if (!onlyFirst && !shot.photo)
                    shot.pathBend *= .50f; // Less independent motion during speech.

                switch (clip.displayName)
                {
                    case "I · День рождения":
                        // Start at table height with the foreground place setting, then
                        // ease just high enough to reveal everyone's seat in one shot.
                        Set(from,new(-2.31f,1.82f,-2.58f),new(.46f,1.13f,1.40f));
                        Set(to,new(-2.12f,1.84f,-2.54f),new(.55f,1.16f,1.39f));
                        Lens(40f,40f);
                        break;
                    case "I · Адам":
                        Set(from,new(-.94f,1.33f,1.04f),new(-.40f,1.22f,1.75f));
                        Set(to,new(-.92f,1.32f,1.09f),new(-.40f,1.23f,1.75f));
                        Lens(40f,38f,1.04f,1.0f);
                        break;
                    case "I · Зачем приехала":
                        // Hold Adam's end rather than chasing his lowered eyes.
                        to.SetPositionAndRotation(from.position,from.rotation);
                        Lens(shot.lens,shot.lens,1.25f,1.18f);
                        break;
                    case "I · Соня отводит взгляд":
                        Lens(37f,36f,1.52f,1.35f);
                        break;
                    case "II · Перед вспышкой":
                        // Reserve clean room around the two outer figures. The following
                        // still portrait keeps the same scene axis and its existing frame.
                        Lens(46f,46f);
                        break;
                    case "III · Пауза у кровати":
                        Lens(53f,44f,2.7f,1.70f);
                        break;
                    case "III · Голоса в наушниках":
                        Lens(41f,37f,1.66f,1.28f);
                        break;
                    case "IV · Оставь меня":
                        Lens(43f,40f,1.95f,1.58f);
                        break;
                }
                EditorUtility.SetDirty(shot);

                void Lens(float a,float b,float focus=0f,float endFocus=0f)
                {
                    shot.lens=a; shot.endLens=b; shot.focusStart=focus; shot.endFocusStart=endFocus;
                }
            }
            EditorUtility.SetDirty(track);

            static void Set(Transform anchor, Vector3 pos, Vector3 target)
            {
                anchor.SetPositionAndRotation(pos,Quaternion.LookRotation(target-pos));
                EditorUtility.SetDirty(anchor);
            }
        }
    }
}
