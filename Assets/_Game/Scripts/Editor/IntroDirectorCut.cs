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
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace FamilyPortrait.Editor
{
    /// <summary>The opening as a short film: staged coverage, inserts and contrast, not a global camera filter.</summary>
    public static class IntroDirectorCut
    {
        private const string ScenePath = "Assets/_Game/Scenes/Intro.unity";
        private const string Markers = "Opening film · director's camera marks";
        private const double FirstPortrait = 46.22;

        [MenuItem("Family Portrait/Cinematics/Author director's cut")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var director = roots.Select(item => item.GetComponent<PlayableDirector>()).Single(item => item != null);
            if (director.playableAsset is not TimelineAsset timeline || Math.Abs(timeline.fixedDuration - 100.2) > .001)
                throw new InvalidOperationException("The director's cut needs the voiced V4 opening.");
            if (roots.Any(node => node.name == Markers))
            {
                var candle = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                    .Single(item => item.name == "Birthday cake and candles");
                AnimateCandle(timeline,new IntroTimelineAuthoring(timeline,director,true),candle);
                SetPressure(director,roots);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Unable to save practicals and pressure.");
                AssetDatabase.SaveAssets();
                Debug.Log("FP_DIRECTOR_CUT authored practicals only; existing coverage retained");
                return;
            }

            var track = timeline.GetOutputTracks().OfType<IntroShotTrack>().Single();
            var previous = track.GetClips().ToDictionary(clip => clip.displayName, StringComparer.Ordinal);
            var marks = new GameObject(Markers).transform;
            var author = new IntroTimelineAuthoring(timeline, director, true);
            var picture = (IntroPicture)director.GetGenericBinding(track);
            var pictureData = new SerializedObject(picture);
            Transform Find(string name) =>
                roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Single(t => t.name == name);

            // I. The birthday is seen from Adam's seat first, not from a high expositional wide.
            // Candle flame and his red headphones carry the cut together.
            var cake = Find("Birthday cake and candles");
            Vector3 wick = cake.TransformPoint(new Vector3(0, .325f, 0));
            Split("I · День рождения", 1.48, "01 · Свечи до первого слова",
                wick + new Vector3(-.25f, .020f, -.73f), wick + new Vector3(-.025f, -.045f, .02f),
                wick + new Vector3(-.16f, .006f, -.67f), wick + new Vector3(.012f, -.028f, .015f), 35, 33, .24f, 1.65f);
            Frame("I · День рождения", "02 · Стол с места Адама",
                new(-2.51f, 1.50f, -2.35f), new(.54f, 1.14f, 1.45f),
                new(-2.30f, 1.48f, -2.31f), new(.54f, 1.13f, 1.44f), 36f, 35f, .16f);
            Frame("I · Сними наушники", "03 · Просьба Елены",
                new(-1.36f, 1.40f, 1.05f), new(-.07f, 1.19f, 1.67f),
                new(-1.22f, 1.39f, 1.09f), new(-.10f, 1.18f, 1.68f), 39f, 39f, .20f, 2.15f);
            Frame("I · Виктор", "04 · Вопрос через стол",
                new(2.58f,1.35f,.04f),new(1.43f,1.26f,1.72f),
                new(2.52f,1.36f,.15f),new(1.45f,1.24f,1.70f),36f,33.5f,.27f,2.0f);
            Frame("I · Адам", "05 · Попытка ответить",
                new(-.93f,1.28f,1.18f),new(-.40f,1.29f,1.74f),
                new(-.90f,1.29f,1.21f),new(-.41f,1.28f,1.74f),37f,34f,.20f,1.27f);
            var comparison = previous["I · Сравнение"];
            if (comparison.end <= 17.65) throw new InvalidOperationException("Comparison cut no longer covers Adam's reaction.");
            SplitTail("I · Сравнение",17.76,"07 · Слова остаются за кадром",
                new(-.93f,1.23f,1.13f),new(-.38f,1.225f,1.76f),
                new(-.90f,1.23f,1.16f),new(-.39f,1.20f,1.76f),35f,34f,.16f,1.23f);
            Frame("I · Сравнение", "06 · Елена не слышит паузу",
                new(.00f,1.37f,.59f),new(.56f,1.23f,1.75f),
                new(-.05f,1.35f,.66f),new(.54f,1.22f,1.76f),34f,34f,.26f,1.92f);
            Frame("I · Соня", "08 · Соня вмешивается",
                new(1.42f,1.29f,-.08f),new(2.42f,1.15f,.64f),
                new(1.47f,1.31f,-.06f),new(2.41f,1.19f,.64f),36f,34f,.24f,1.63f);
            Frame("I · Что я сказала", "09 · Елена собирается ответить",
                new(.01f,1.39f,.66f),new(.54f,1.22f,1.76f),
                new(.00f,1.38f,.71f),new(.54f,1.23f,1.75f),33f,34f,.22f,1.83f);
            Frame("I · Прогуляемся", "10 · Соня говорит тише",
                new(1.54f,1.22f,-.07f),new(2.42f,1.17f,.61f),
                new(1.59f,1.25f,-.05f),new(2.43f,1.18f,.61f),37f,34f,.25f,1.47f);
            Frame("I · Зачем приехала", "11 · Ответ на другой вопрос",
                new(-.84f,1.29f,1.17f),new(-.41f,1.22f,1.76f),
                new(-.84f,1.29f,1.17f),new(-.40f,1.23f,1.76f),36f,36f,.16f,1.28f);
            Frame("I · Соня отводит взгляд", "12 · Некому ответить",
                new(1.54f,1.28f,-.09f),new(2.42f,1.13f,.61f),
                new(1.67f,1.27f,-.10f),new(2.42f,1.14f,.60f),33f,32f,.14f,1.44f);

            // II. Phone, standing bodies, release, flash. Hold the composition for the print
            // exactly; the photograph and shutters maintain their established timeline triggers.
            Existing("II · Телефон Елены","13 · Снимок вместо разговора",.23f,.59f,.72f,2f);
            Existing("II · Пора сниматься","14 · Просьба и отказ",.18f,.13f,.9f,2.2f);
            Existing("II · К фотографии","15 · Все на свои места",.19f,.14f,.65f,-2f);
            Existing("II · Таймер","16 · Последняя секунда",.20f,.22f,0f,-1f);
            Existing("II · Перед вспышкой","17 · Семья в кадре",.15f,.12f,0f,-2f);
            Existing("II · На телефоне","18 · Фотография",.15f,.05f,0f,0f);
            Existing("II · Адам смотрит на экран","19 · Улыбка уже не нужна",.15f,.11f,.88f,-4f);
            Existing("II · Уходит","20 · Пустеющее место",.14f,.12f,.68f,1f);

            // III. Follow the empty dark hall, then let the door stop the camera as well as Adam.
            Existing("III · Коридор","21 · За Адамом",.15f,.05f,.90f,-4f);
            Existing("III · Закрывает дверь","22 · Щелчок замка",.10f,.03f,.90f,-3f);
            Existing("III · Пауза у кровати","23 · В комнате без семьи",.27f,.10f,.72f,-4f);
            Existing("III · Сообщение Сони","24 · Недописанный ответ",.25f,.19f,0f,-2f);
            Frame("III · Голоса в наушниках","25 · Голоса ближе лица",
                new(10.21f,1.36f,.44f),new(11.25f,1.18f,-.83f),
                new(10.52f,1.31f,.16f),new(11.25f,1.19f,-.82f),40f,32f,.12f,1.59f);
            Existing("III · Экран меняется","26 · Экран гасит разговор",.13f,.07f,.86f,1f);
            Existing("III · Голоса остались","27 · Сидит в синем свете",.12f,.03f,.55f,-2f);
            Existing("IV · Два ребёнка","28 · Фотография на стене",.06f,.06f,0f,0f);
            Existing("IV · Первый стук","29 · Дверь отвечает первой",.05f,.10f,.88f,-4f);
            Existing("IV · Оставь меня","30 · Не смотрит в камеру",.11f,.06f,.44f,-1f);
            Existing("IV · Ручка дёргается","31 · Ручка",.08f,.04f,.84f,-5f);
            Existing("IV · Крик","32 · Срыв",.18f,.32f,.28f,-4f);
            Existing("IV · Зеркало","33 · После звука",.12f,.05f,0f,0f);
            Existing("IV · Игрушки","34 · Падает тишина",.08f,.02f,0f,0f);
            Existing("IV · За дверью","35 · Порог и титр",.13f,.00f,.40f,-5f);

            var final = track.GetClips().OrderBy(clip => clip.start).ToArray();
            if (Math.Abs(final[0].start) > .001 || Math.Abs(final[^1].end - 100.2) > .001 ||
                !((IntroShotClip)final[^1].asset).gameplay ||
                final.Zip(final.Skip(1), (a,b) => Math.Abs(a.end - b.start)).Any(gap => gap > .001) ||
                final.Any(clip => clip.duration < .08) ||
                Math.Abs(final.Single(clip => ((IntroShotClip)clip.asset).photo).start - FirstPortrait) > .001)
                throw new InvalidOperationException("A camera cut introduced a gap or moved the flash/gameplay handoff.");

            LightFilm();
            SetPressure(director,roots);
            AnimateCandle(timeline,author,cake);
            EditorUtility.SetDirty(track);
            EditorUtility.SetDirty(timeline);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Unable to save the director's cut.");
            AssetDatabase.SaveAssets();
            Debug.Log($"FP_DIRECTOR_CUT authored {final.Length} cuts across the complete 100.2s opening.");

            void Frame(string name,string title,Vector3 start,Vector3 aim,Vector3 finish,Vector3 endAim,
                float lens, float endLens,float exposure,float focus=0)
                => Stage(previous[name], title, start, aim, finish, endAim, lens, endLens, exposure, focus);

            void Split(string name,double boundary,string title,Vector3 start,Vector3 aim,Vector3 finish,Vector3 endAim,
                float lens,float endLens,float exposure,float focus)
            {
                var clip = previous[name];
                double first = clip.start, last = clip.end;
                clip.start = boundary;
                clip.duration = last - boundary;
                var insert = track.CreateClip<IntroShotClip>();
                IntroTimelineAuthoring.Place(insert, title, first, boundary);
                Stage(insert,title,start,aim,finish,endAim,lens,endLens,exposure,focus);
            }

            void SplitTail(string name,double boundary,string title,Vector3 start,Vector3 aim,Vector3 finish,
                Vector3 endAim,float lens,float endLens,float exposure,float focus)
            {
                var clip = previous[name];
                double last = clip.end;
                clip.duration = boundary - clip.start;
                var insert = track.CreateClip<IntroShotClip>();
                IntroTimelineAuthoring.Place(insert, title, boundary, last);
                Stage(insert,title,start,aim,finish,endAim,lens,endLens,exposure,focus);
            }

            void Stage(TimelineClip clip,string title,Vector3 at,Vector3 aim,Vector3 end,Vector3 endAim,float lens,
                float endLens,float exposure,float focus)
            {
                clip.displayName = title;
                var shot = (IntroShotClip)clip.asset;
                var group = NewMark(marks,title,Vector3.zero,Vector3.forward);
                shot.start = author.Reference(NewMark(group,"Начало",at,aim-at));
                shot.end = author.Reference(NewMark(group,"Конец",end,endAim-end));
                shot.lens = lens;
                shot.endLens = endLens;
                shot.pathBend = new Vector3(.018f,.006f,.012f);
                shot.exposure = shot.endExposure = exposure;
                shot.focusStart = shot.endFocusStart = focus;
                EditorUtility.SetDirty(shot);
            }

            void Existing(string name,string title,float exposure,float endExposure,float travel,float lensDelta)
            {
                if (!previous.TryGetValue(name,out var clip))
                    throw new InvalidOperationException($"Missing camera block {name}. Available: {string.Join(" | ",previous.Keys)}");
                clip.displayName = title;
                var shot = (IntroShotClip)clip.asset;
                if (shot.photo || shot.gameplay || shot.childhood) return;
                Transform a = shot.start.Resolve(director), b = shot.end.Resolve(director);
                b.SetPositionAndRotation(Vector3.LerpUnclamped(a.position,b.position,travel),
                    Quaternion.SlerpUnclamped(a.rotation,b.rotation,travel));
                shot.pathBend *= travel;
                shot.exposure = exposure;
                shot.endExposure = endExposure;
                shot.lens = Mathf.Max(24f,shot.lens+lensDelta);
                if (shot.endLens > 0) shot.endLens = Mathf.Max(24f,shot.endLens+lensDelta);
                EditorUtility.SetDirty(shot);
            }

            void LightFilm()
            {
                Light lamp = Find("Faces · warm bounce").GetComponent<Light>();
                Light sky = Find("Dining window | sky softbox").GetComponent<Light>();
                Light rim = Find("Dining window | far rim").GetComponent<Light>();
                Light spill = Find("Table lamp | soft face bounce").GetComponent<Light>();
                lamp.intensity *= 1.14f;
                lamp.color = Hex("#FFD6A0");
                sky.intensity *= .80f;
                sky.color = Hex("#97C5DF");
                rim.intensity *= 1.24f;
                rim.color = Hex("#91C4DB");
                spill.intensity *= .76f;
                Light room = Find("Bedroom | blue hour").GetComponent<Light>();
                room.color = Hex("#B0D5F5");
                room.intensity *= 1.13f;
                Light roomWarm = Find("Bedroom | bedside shade spill").GetComponent<Light>();
                roomWarm.color = Hex("#DFAC7E");
                roomWarm.intensity *= .59f;
                RenderSettings.ambientSkyColor = Hex("#656C78");
                RenderSettings.ambientEquatorColor = Hex("#38434D");
                RenderSettings.ambientGroundColor = Hex("#3C2E29");
                if (!(pictureData.FindProperty("apartmentLook").objectReferenceValue is Volume volume))
                    throw new InvalidOperationException("Opening volume is missing.");
                var profile = volume.sharedProfile;
                if (profile.TryGet(out ColorAdjustments grade))
                {
                    grade.contrast.Override(13f);
                    grade.saturation.Override(1f);
                    EditorUtility.SetDirty(grade);
                }
                if (profile.TryGet(out Bloom bloom))
                {
                    bloom.threshold.Override(1.10f);
                    bloom.intensity.Override(.16f);
                    EditorUtility.SetDirty(bloom);
                }
                if (profile.TryGet(out SplitToning split))
                {
                    split.shadows.Override(Hex("#7299B0"));
                    split.highlights.Override(Hex("#BD976D"));
                    split.balance.Override(2f);
                    EditorUtility.SetDirty(split);
                }
                EditorUtility.SetDirty(profile);
                if (pictureData.FindProperty("modernTitle").objectReferenceValue is CanvasGroup title)
                {
                    foreach (var label in title.GetComponentsInChildren<Text>(true))
                    {
                        label.color = Hex("#F4DDC3");
                        label.fontStyle = label.name == "PORTRAIT" ? FontStyle.Normal : FontStyle.Bold;
                    }
                }
            }


        }

        private static void AnimateCandle(TimelineAsset timeline, IntroTimelineAuthoring author, Transform cake)
        {
            var flames = cake.Cast<Transform>().Where(child => child.name.StartsWith("Candle flame",StringComparison.Ordinal)).ToArray();
            var candleLight = cake.Find("Candle light").GetComponent<Light>();
            if (flames.Length != 5) throw new InvalidOperationException("Five practical candle flames expected.");
            author.Section("Director's cut · practicals");
            author.Drive(cake,"Свечи · жизнь в кадре",curves =>
            {
                for (int i = 0; i < flames.Length; i++)
                {
                    Transform flame = flames[i]; float offset = .414f * i;
                    flame.name = "Candle flame · film " + (i+1);
                    var points = Enumerable.Range(0,140).Select(j =>
                    {
                        float t = j * .36f;
                        float x = Mathf.Sin(15f * t + offset) * 4.5f + Mathf.Sin(t*5f - offset)*2f;
                        return ((double)t,Quaternion.Euler(x,0f,Mathf.Sin(t*10f+offset)*5f));
                    }).ToArray();
                    curves.Rotations(flame.name,points);
                    // Generic clips bind the full scale vector once one axis is animated.
                    // Keep the other two authored, otherwise Timeline restores them to unit scale.
                    curves.Float(flame.name,typeof(Transform),"m_LocalScale.x",(0,flame.localScale.x),(100.2,flame.localScale.x));
                    curves.Float(flame.name,typeof(Transform),"m_LocalScale.z",(0,flame.localScale.z),(100.2,flame.localScale.z));
                    curves.Float(flame.name,typeof(Transform),"m_LocalScale.y",
                        Enumerable.Range(0,141).Select(j => (j*.36,flame.localScale.y*(1f+.11f*Mathf.Sin(j*1.6f+offset)))).ToArray());
                }
                curves.Float(candleLight.name,typeof(Light),"m_Intensity",
                    Enumerable.Range(0,140).Select(i => (i*.36,.47f + .036f*Mathf.Sin(.71f*i) + .022f*Mathf.Sin(2.2f*i))).ToArray());
            });
            TimelineClip clip = timeline.GetOutputTracks().OfType<AnimationTrack>()
                .Single(item => item.name == "Свечи · жизнь в кадре").GetClips().Single();
            clip.duration = timeline.fixedDuration;
        }

        private static void SetPressure(PlayableDirector director, GameObject[] roots)
        {
            const string path = "Assets/_Game/Art/VFX/Opening Pressure.mat";
            var cue = roots.SelectMany(r => r.GetComponentsInChildren<IntroPulseCue>(true)).Single();
            var cast = director.playableAsset as TimelineAsset;
            var track = cast.GetOutputTracks().OfType<IntroShotTrack>().Single();
            var picture = (IntroPicture)director.GetGenericBinding(track);
            picture.GetComponent<Camera>().GetUniversalAdditionalCameraData().requiresColorOption = CameraOverrideOption.On;
            var shader = Shader.Find("FamilyPortrait/OpeningPressure");
            if (shader == null) throw new InvalidOperationException("Missing the opening-only pressure shader.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material,path);
            }
            cue.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Color Hex(string color) => ColorUtility.TryParseHtmlString(color,out Color tint) ? tint : Color.white;

        private static Transform NewMark(Transform parent,string name,Vector3 at,Vector3 aim)
        {
            var mark = new GameObject(name).transform;
            mark.SetParent(parent,false);
            mark.SetPositionAndRotation(at,Quaternion.LookRotation(aim));
            return mark;
        }
    }
}