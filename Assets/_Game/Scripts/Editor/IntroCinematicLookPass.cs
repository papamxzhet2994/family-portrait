using System;
using System.IO;
using System.Linq;
using FamilyPortrait.Cinematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace FamilyPortrait.Editor
{
    // A photographed, warm practical against cool dusk. Applied only to the
    // opening scene and its private assets; never to the additive playable room.
    public static class IntroCinematicLookPass
    {
        private const string ScenePath = "Assets/_Game/Scenes/Intro.unity";
        private const string Design = "Cinema lighting | dusk and tungsten";
        private const string Materials = "Assets/_Game/Art/Materials/Intro/ModernSet/";

        [MenuItem("Family Portrait/Cinematics/Refine cinematic look")]
        public static void Apply()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var director = roots.Select(r => r.GetComponent<PlayableDirector>()).Single(d => d != null);
            var timeline = (TimelineAsset)director.playableAsset;
            var track = timeline.GetOutputTracks().OfType<IntroShotTrack>().Single();
            var picture = (IntroPicture)director.GetGenericBinding(track);
            var serial = new SerializedObject(picture);
            var volume = (Volume)serial.FindProperty("apartmentLook").objectReferenceValue;
            var title = (CanvasGroup)serial.FindProperty("modernTitle").objectReferenceValue;
            var existing = (GameObject)serial.FindProperty("modernLightRig").objectReferenceValue;
            if (existing == null || title == null) throw new InvalidOperationException("Run the modern authoring pass first.");
            var prior = existing.transform.Find(Design);
            if (prior != null) UnityEngine.Object.DestroyImmediate(prior.gameObject);
            var lights = new GameObject(Design).transform;
            lights.SetParent(existing.transform, false);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#626A71");
            RenderSettings.ambientEquatorColor = Hex("#333B48");
            RenderSettings.ambientGroundColor = Hex("#40352E");
            RenderSettings.ambientIntensity = .82f;

            Light diningKey = null;
            // Narrow, overlapping pools instead of even front light.
            var allLights = roots.SelectMany(r => r.GetComponentsInChildren<Light>(true));
            foreach (var light in allLights)
            {
                if (light.transform.IsChildOf(lights)) continue;
                if (light.name == "Faces · warm bounce")
                {
                    light.transform.SetPositionAndRotation(new(-.64f,2.52f,.76f),
                        Quaternion.LookRotation(new Vector3(.69f,1.14f,1.56f)-new Vector3(-.64f,2.52f,.76f)));
                    diningKey = light;
                    light.color = Hex("#FFD39F");
                    light.spotAngle = 92;
                    light.innerSpotAngle = 56;
                    light.shadowStrength = .72f;
                }
                else if (light.name is "Dining window — cool edge" or "Window spill" or "Portrait · side bounce" or
                         "Soft fill for dinner faces" or "Bedroom window — evening light" or
                         "Bedroom lamp — reflection off plaster" or "Corridor — warm spill from doorway")
                    light.enabled = false;
                else if (light.name == "Photo wall bounce")
                    light.intensity = .22f;
                EditorUtility.SetDirty(light);
            }
            Spot("Dining window | sky softbox", new(-2.51f,2.04f,2.57f),new(.13f,1.16f,1.06f),
                "#A5CEE5",2.80f,5.55f,91f,false);
            Spot("Table lamp | soft face bounce", new(-.46f,1.74f,-.21f),new(.52f,1.22f,1.58f),
                "#FFCAA0",1.20f,4.4f,82f,false);
            Spot("Dining window | far rim", new(1.04f,2.29f,3.10f),new(.86f,1.15f,1.63f),
                "#9BBFD6",1.40f,4.0f,75f,false);
            var hallKey = Spot("Hall | amber pool", new(5.41f,2.53f,-.18f),new(6.6f,.63f,.08f),
                "#FFC58D",2.70f,5.20f,74f,true);
            var bedroomKey = Spot("Bedroom | blue hour", new(12.35f,2.16f,1.17f),new(11.02f,1.22f,-.54f),
                "#9ABEE2",3.06f,4.50f,81f,true);
            Spot("Bedroom | bedside shade spill", new(10.03f,1.75f,.86f),new(11.21f,1.15f,-.88f),
                "#FFD6AE",1.35f,4.4f,79f,false);

            if (diningKey == null) throw new InvalidOperationException("The dining key light is missing.");
            var keys = serial.FindProperty("cinematicShadowKeys");
            keys.arraySize = 3;
            keys.GetArrayElementAtIndex(0).objectReferenceValue = diningKey;
            keys.GetArrayElementAtIndex(1).objectReferenceValue = hallKey;
            keys.GetArrayElementAtIndex(2).objectReferenceValue = bedroomKey;
            serial.ApplyModifiedPropertiesWithoutUndo();
            hallKey.shadows = bedroomKey.shadows = LightShadows.None;
            var look = volume.sharedProfile;
            if (look.TryGet(out ColorAdjustments grade))
            {
                grade.contrast.Override(17f);
                grade.saturation.Override(-7f);
                grade.colorFilter.Override(Color.white);
                EditorUtility.SetDirty(grade);
            }
            if (look.TryGet(out Bloom bloom))
            {
                bloom.threshold.Override(1.15f);
                bloom.intensity.Override(.24f);
                bloom.scatter.Override(.59f);
                EditorUtility.SetDirty(bloom);
            }
            if (look.TryGet(out DepthOfField blur))
            {
                blur.gaussianMaxRadius.Override(1.10f);
                EditorUtility.SetDirty(blur);
            }
            if (!look.TryGet(out SplitToning split))
            {
                split = look.Add<SplitToning>();
                split.name = nameof(SplitToning);
                split.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
                AssetDatabase.AddObjectToAsset(split, look);
            }
            split.shadows.Override(Hex("#718E9C"));
            split.highlights.Override(Hex("#A78A73"));
            split.balance.Override(11f);
            EditorUtility.SetDirty(split);
            EditorUtility.SetDirty(look);

            // Intro-only finishes: a real colour hierarchy even before correcting the grade.
            Tone("Printed wallpaper", "#BFC4BA", .20f);
            Tone("Darkened joinery", "#534037", .32f);
            Tone("Blue night glass", "#456577", .52f);
            Tone("Butter muslin shade", "#D1AB7E", .24f);
            foreach (Text label in title.GetComponentsInChildren<Text>(true))
            {
                label.color = Hex("#F4E7D7");
                label.fontSize = label.name == "PORTRAIT" ? 88 : 36;
                label.resizeTextMaxSize = label.fontSize;
                EditorUtility.SetDirty(label);
            }

            foreach (var cut in track.GetClips().OrderBy(c => c.start))
            {
                var shot = (IntroShotClip)cut.asset;
                var start = shot.start.Resolve(director);
                var end = shot.end.Resolve(director);
                if (shot.gameplay || shot.childhood || shot.photo || start == null || end == null) continue;
                shot.exposure = shot.endExposure = cut.start < 50.3 ? .31f : .38f;
                if (cut.start >= 69.2) shot.endExposure = .22f;

                if (cut.start < .01)
                {
                    // Establish the people at eye level, leaving one foreground
                    // chair and lamp to frame them rather than covering Adam.
                    Mark(start,new(-2.54f,1.75f,-2.36f),new(.61f,1.15f,1.41f));
                    Mark(end,new(-2.38f,1.71f,-2.30f),new(.62f,1.15f,1.42f));
                    shot.lens = shot.endLens = 38;
                    shot.pathBend = new(.035f,0,.020f);
                }
                else if (cut.start > 13.5 && cut.start < 14.4)
                {
                    // Pull attention from Elena's profile to Adam's eyes, without
                    // crossing the established side of the table.
                    Mark(start,new(-.93f,1.29f,1.07f),new(-.40f,1.24f,1.76f));
                    Mark(end,new(-.88f,1.30f,1.12f),new(-.40f,1.25f,1.76f));
                    shot.lens=40; shot.endLens=36;
                    shot.focusStart=1.16f; shot.endFocusStart=1.0f;
                }
                else if (cut.start > 29.8 && cut.start < 30.5)
                {
                    shot.lens=32; shot.endLens=30;
                    shot.focusStart=1.56f; shot.endFocusStart=1.30f;
                    shot.pathBend=Vector3.zero;
                }
                else if (cut.start > 68.9 && cut.start < 69.5)
                {
                    shot.lens=38; shot.endLens=34;
                    shot.focusStart=1.48f; shot.endFocusStart=1.31f;
                }
                EditorUtility.SetDirty(shot);
            }

            IntroScreenFinish.Apply(scene,timeline,director);
            EditorUtility.SetDirty(timeline);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Unable to save the cinematic pass.");
            AssetDatabase.SaveAssets();
            Debug.Log("FP_CINEMA_DUSK_AUTHORED");

            Light Spot(string name, Vector3 pos, Vector3 aim, string tint, float intensity, float range, float cone, bool shadows)
            {
                var light = new GameObject(name).AddComponent<Light>();
                light.transform.SetParent(lights,false);
                light.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(aim-pos));
                light.type=LightType.Spot;
                light.color=Hex(tint);
                light.intensity=intensity;
                light.range=range;
                light.spotAngle=cone;
                light.innerSpotAngle=cone*.60f;
                light.shadows=shadows ? LightShadows.Soft : LightShadows.None;
                light.shadowResolution=LightShadowResolution.High;
                light.shadowStrength=.64f;
                light.shadowNormalBias=.10f;
                light.shadowBias=.019f;
                light.shadowNearPlane=.15f;
                return light;
            }
        }

        private static Color Hex(string html) => ColorUtility.TryParseHtmlString(html,out var c) ? c : Color.white;

        private static void Tone(string name, string color, float roughHighlight)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Materials + name + ".mat");
            if (material == null) return;
            material.SetColor("_BaseColor", Hex(color));
            material.SetFloat("_Smoothness", roughHighlight);
            EditorUtility.SetDirty(material);
        }

        private static void Mark(Transform anchor, Vector3 at, Vector3 aim)
        {
            anchor.SetPositionAndRotation(at,Quaternion.LookRotation(aim-at));
            EditorUtility.SetDirty(anchor);
        }
    }
}
