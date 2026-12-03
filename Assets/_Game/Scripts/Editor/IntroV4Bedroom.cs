using System;
using System.Linq;
using FamilyPortrait.Cinematics;
using FamilyPortrait.Environment;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using static FamilyPortrait.Editor.ApartmentSet;
using static FamilyPortrait.Editor.InitialPrototypeBuilder;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Editor
{
    internal static class IntroV4Bedroom
    {
        private const double End = IntroV4.Duration;
        private const double ScreenSwitch = 58.2;
        private const double MirrorImpact = 71.43;
        private const double PassageReveal = 70.95;
        private const float OpenDoor = 83f;
        private const float RestingLamp = .92f;
        private const float PassageEnd = 5.91f;

        private readonly struct Pose
        {
            public readonly double Time;
            public readonly Vector3 Position;
            public readonly Quaternion Rotation;

            public Pose(double time, Vector3 position, Vector3 angles)
            {
                Time = time;
                Position = position;
                Rotation = Quaternion.Euler(angles);
            }
        }

        internal static void Apply(TimelineAsset asset, PlayableDirector director, SharedBedroom bedroom)
        {
            Transform room = bedroom.transform;
            var edit = new IntroTimelineAuthoring(asset, director, true);
            edit.Section("Предметы и свет");
            var settings = new SerializedObject(bedroom);
            var bindings = settings.FindProperty("timelineBindings");
            var finals = settings.FindProperty("childhoodDressing");
            var door = (Transform)settings.FindProperty("door").objectReferenceValue;
            var handle = (Transform)settings.FindProperty("handle").objectReferenceValue;
            var lamp = (Light)settings.FindProperty("lamp").objectReferenceValue;

            RetimeDesk(asset);
            SetInterval(asset, "Плакаты", 0, 60);
            SetInterval(asset, "Рисунки и обои", 60, End);
            SetInterval(asset, "Детские игрушки", 60.8, End);
            BuildDrawing(room.Find("Wall insert · childhood drawings"));

            StageDoor(edit, director, door, handle, lamp);
            var cracks = BuildMirror(room);
            var passage = BuildPassage(room);
            BindFinalProp(edit, director, bindings, finals, cracks, "Трещины на зеркале", MirrorImpact);
            BindFinalProp(edit, director, bindings, finals, passage, "Тёмный проход", PassageReveal);
            AppendReference(settings.FindProperty("nearWall"), passage.Find("Near wall").GetComponent<Renderer>());
            settings.FindProperty("passageCeiling").objectReferenceValue = passage.Find("Ceiling").GetComponent<Renderer>();
            settings.FindProperty("gameplayDoorAngle").floatValue = OpenDoor;
            settings.FindProperty("gameplayHandleHeight").floatValue = handle.localPosition.y;
            settings.FindProperty("gameplayLampIntensity").floatValue = RestingLamp;
            StageToys(edit, director, settings, room);
            settings.ApplyModifiedPropertiesWithoutUndo();
            FitPassageCamera(room);
        }

        private static void RetimeDesk(TimelineAsset asset)
        {
            SetInterval(asset, "Монитор", 0, ScreenSwitch);
            SetInterval(asset, "ЭЛТ на столе", ScreenSwitch, End);
            SetInterval(asset, "Клавиатура и мышь", 0, 59.2);
            var motionTrack = asset.GetOutputTracks().Single(track => track.name == "Форма монитора и ЭЛТ");
            TimelineClip motion = motionTrack.GetClips().Single();
            var clip = ((AnimationPlayableAsset)motion.asset).clip;
            if (clip.length > End + .05)
            {
                foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
                {
                    var keys = AnimationUtility.GetEditorCurve(clip, binding).keys;
                    AnimationUtility.SetEditorCurve(clip, binding, IntroTimelineAuthoring.Curves.Spline(
                        keys.Select(key => (Remap(key.time), key.value)).ToArray()));
                }

                foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                {
                    var keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                    for (int i = 0; i < keys.Length; i++)
                        keys[i].time = (float)Remap(keys[i].time);
                    AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
                }
                EditorUtility.SetDirty(clip);
            }
            motion.duration = End;
            EditorUtility.SetDirty(motionTrack);

            static double Remap(float time) => time switch
            {
                <= 119.15f => 57 * time / 119.15,
                <= 121 => 57 + (ScreenSwitch - 57) * (time - 119.15) / (121 - 119.15),
                <= 123.8f => ScreenSwitch + (60 - ScreenSwitch) * (time - 121) / (123.8 - 121),
                _ => 60 + (End - 60) * (time - 123.8) / (155 - 123.8)
            };
        }

        private static void StageDoor(IntroTimelineAuthoring edit, PlayableDirector director, Transform door, Transform handle, Light lamp)
        {
            Drive(door.parent, "Дверь спальни", curves =>
                curves.Yaw(door.name, (0, OpenDoor), (43.46, OpenDoor), (43.64, 73), (44, 0), (71.11, 0),
                    (71.29, 18), (71.57, 61), (71.84, 86), (72.18, OpenDoor), (End, OpenDoor)));
            Drive(handle.parent, "Высота дверной ручки", curves =>
                curves.Float(handle.name, typeof(Transform), "localEulerAnglesRaw.x",
                    (0, 0), (43.96, 0), (44.03, -7), (44.14, 0),
                    (62.40, 0), (62.45, 10), (62.51, -5), (62.58, 0),
                    (64.95, 0), (65.01, 13), (65.07, -7), (65.14, 0),
                    (68.98, 0), (69.03, 17), (69.09, -8), (69.16, 0),
                    (70.65, 0), (70.72, 23), (70.81, -12), (70.90, 8), (71.11, 0), (End, 0)));
            Drive(lamp.transform, "Свет спальни", curves =>
                curves.Float("", typeof(Light), "m_Intensity", (0, 2.45f), (55, 2.45f), (60, 1.65f),
                    (70.65, 1.65f), (70.85, 1.21f), (72.2, RestingLamp), (End, RestingLamp)));

            void Drive(Transform target, string name, Action<IntroTimelineAuthoring.Curves> build)
            {
                edit.Drive(target, name, build);
                var track = edit.Track<AnimationTrack>(name, target.GetComponent<Animator>());
                track.GetClips().Single().duration = End;
                EditorUtility.SetDirty(track);
                director.ClearGenericBinding(track);
            }
        }

        private static void StageToys(IntroTimelineAuthoring edit, PlayableDirector director, SerializedObject settings, Transform room)
        {
            Transform toys = room.Find("Floor insert · childhood toys");
            Transform falling = toys.Find("Falling toys");
            if (falling == null)
            {
                falling = Group(toys, "Falling toys");
                Transform truck = toys.Cast<Transform>().Single(toy => toy.name == "ToyTruck" && toy.localPosition.y > .5f);
                truck.SetParent(falling, true);
                toys.Find("ToyRabbit").SetParent(falling, true);
            }

            var truckMotion = new Pose[]
            {
                new(0, new(10.99f, .856f, 1.52f), new(0, -6, 0)),
                new(71.67, new(10.99f, .856f, 1.52f), new(0, -6, 0)),
                new(71.87, new(10.82f, .88f, 1.43f), new(4, -7, 0)),
                new(72.03, new(10.66f, .91f, 1.28f), new(26, -8, 8)),
                new(72.28, new(10.59f, .32f, 1.15f), new(100, -5, 6)),
                new(72.33, new(10.60f, .164f, 1.15f), new(111, -4, 6)),
                new(72.43, new(10.63f, .237f, 1.16f), new(102, -3, 0)),
                new(72.58, new(10.64f, .15f, 1.16f), new(90, -3, 0)),
                new(End, new(10.64f, .15f, 1.16f), new(90, -3, 0))
            };
            var rabbitMotion = new Pose[]
            {
                new(0, new(10.81f, .42f, -1.23f), new(0, 13, 0)),
                new(70.77, new(10.81f, .42f, -1.23f), new(0, 13, 0)),
                new(70.95, new(10.68f, .55f, -1.24f), new(0, 9, 23)),
                new(71.13, new(10.46f, .53f, -1.25f), new(0, 4, 66)),
                new(71.33, new(10.43f, .216f, -1.24f), new(0, 0, 93)),
                new(71.44, new(10.46f, .205f, -1.24f), new(0, 0, 90)),
                new(End, new(10.46f, .205f, -1.24f), new(0, 0, 90))
            };
            const string trackName = "Падение игрушек";
            Transform truckTarget = falling.Find("ToyTruck");
            Transform rabbitTarget = falling.Find("ToyRabbit");
            edit.Drive(falling, trackName, curves =>
            {
                StagePose(curves, truckTarget, truckMotion);
                StagePose(curves, rabbitTarget, rabbitMotion);
            });
            var animator = falling.GetComponent<Animator>();
            var track = edit.Track<AnimationTrack>(trackName, animator);
            track.GetClips().Single().duration = End;
            AppendBinding(director, settings.FindProperty("timelineBindings"), track, animator);
            WriteFinalPoses(settings.FindProperty("gameplayPoses"));

            static void StagePose(IntroTimelineAuthoring.Curves curves, Transform toy, Pose[] poses)
            {
                toy.SetLocalPositionAndRotation(poses[0].Position, poses[0].Rotation);
                curves.Positions(toy.name, Array.ConvertAll(poses, pose => (pose.Time, pose.Position)));
                curves.Rotations(toy.name, Array.ConvertAll(poses, pose => (pose.Time, pose.Rotation)));
            }

            void WriteFinalPoses(SerializedProperty poses)
            {
                poses.arraySize = 2;
                Set(poses.GetArrayElementAtIndex(0), truckTarget, truckMotion[^1]);
                Set(poses.GetArrayElementAtIndex(1), rabbitTarget, rabbitMotion[^1]);

                static void Set(SerializedProperty entry, Transform target, Pose pose)
                {
                    entry.FindPropertyRelative("target").objectReferenceValue = target;
                    entry.FindPropertyRelative("position").vector3Value = pose.Position;
                    entry.FindPropertyRelative("rotation").quaternionValue = pose.Rotation;
                }
            }
        }

        private static void BuildDrawing(Transform wall)
        {
            if (wall.Find("Two children") != null)
                return;
            Object.DestroyImmediate(wall.Find("DrawingPeople").gameObject);
            Transform sheet = Group(wall, "Two children", new Vector3(10.20f, 1.93f, 2.229f));
            sheet.localRotation = Quaternion.Euler(0, 0, -5f);
            var paper = IntroArtAssets.Material("Bedroom drawing · paper", "#D7BD8C",
                AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Textures/Damp Plaster.png"));
            Box(sheet, "Dog-eared sheet", 0, 0, 0, .66f, .54f, .003f, paper);
            Box(sheet, "Masking tape", -.19f, .267f, -.004f, .056f, .093f, .003f, paper)
                .localRotation = Quaternion.Euler(0, 0, 9);
            Box(sheet, "Masking tape", .21f, .267f, -.004f, .056f, .090f, .003f, paper)
                .localRotation = Quaternion.Euler(0, 0, -12);

            Crayon(sheet, "Crayon · two children left", "#7E473B", new[]
            {
                new[] { new Vector2(-.155f, .168f), new(-.106f, .140f), new(-.100f, .093f), new(-.140f, .063f),
                    new(-.198f, .073f), new(-.217f, .121f), new(-.186f, .164f), new(-.155f, .168f) },
                new[] { new Vector2(-.156f, .064f), new(-.145f, -.061f), new(-.201f, -.168f) },
                new[] { new Vector2(-.145f, -.063f), new(-.086f, -.174f) },
                new[] { new Vector2(-.251f, -.010f), new(-.202f, .018f), new(-.155f, .038f), new(-.095f, .008f),
                    new(-.026f, -.034f), new(.009f, -.019f) }
            });
            Crayon(sheet, "Crayon · two children right", "#486153", new[]
            {
                new[] { new Vector2(.137f, .126f), new(.183f, .116f), new(.205f, .074f), new(.186f, .035f), new(.145f, .028f),
                    new(.102f, .049f), new(.087f, .089f), new(.111f, .122f), new(.137f, .126f) },
                new[] { new Vector2(.150f, .030f), new(.081f, -.095f), new(.219f, -.098f), new(.150f, .030f) },
                new[] { new Vector2(.128f, -.100f), new(.110f, -.170f) },
                new[] { new Vector2(.177f, -.099f), new(.208f, -.173f) },
                new[] { new Vector2(.010f, -.020f), new(.094f, -.004f), new(.15f, .015f), new(.225f, -.020f), new(.266f, -.058f) }
            });

            static void Crayon(Transform sheet, string name, string color, Vector2[][] paths)
            {
                Mesh strokes = IntroArtAssets.Mesh(name, () => Strokes(paths, .009f));
                Model(sheet, name, strokes, IntroArtAssets.Material(name, color), new Vector3(0, 0, -.003f), Vector3.one);
            }
        }

        private static Transform BuildMirror(Transform room)
        {
            Transform mirror = room.Find("Bedroom mirror");
            if (mirror != null)
                return mirror.Find("Cracked silver");
            mirror = Group(room, "Bedroom mirror", new Vector3(12.831f, 1.56f, .84f));
            mirror.localRotation = Quaternion.Euler(0, 90, 0);
            var wood = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Art/Materials/Varnished Walnut.mat");
            var silver = IntroArtAssets.Material("Bedroom mirror · aged silver", "#73867D", smoothness: .88f);
            var shadow = IntroArtAssets.Material("Bedroom mirror · faded reflection", "#52655C", unlit: true);
            var gleam = IntroArtAssets.Material("Bedroom mirror · window light", "#8A9B90", unlit: true);
            Box(mirror, "Silvered glass", 0, 0, -.011f, .59f, .75f, .019f, silver);
            foreach (int side in new[] { -1, 1 })
            {
                Box(mirror, "Wood stile", side * .312f, 0, -.008f, .046f, .833f, .056f, wood);
                Box(mirror, "Wood rail", 0, side * .394f, -.008f, .668f, .045f, .056f, wood);
            }
            Box(mirror, "Faint silver edge", -.269f, 0, -.022f, .009f, .724f, .001f, gleam);
            Box(mirror, "Window reflected at the edge", .210f, .194f, -.022f, .066f, .277f, .001f, shadow)
                .localRotation = Quaternion.Euler(0, 0, 8);
            Box(mirror, "Window reflected highlight", .210f, .200f, -.023f, .009f, .254f, .001f, gleam)
                .localRotation = Quaternion.Euler(0, 0, 8);

            Transform cracks = Group(mirror, "Cracked silver", new Vector3(0, 0, -.026f));
            var center = new Vector2(.049f, .063f);
            Vector2[][] paths =
            {
                new[] { center, new(-.018f, .114f), new(-.041f, .203f), new(-.122f, .246f), new(-.169f, .370f) },
                new[] { center, new(.095f, .129f), new(.162f, .168f), new(.191f, .244f), new(.284f, .277f) },
                new[] { center, new(.126f, .004f), new(.147f, -.081f), new(.225f, -.113f), new(.288f, -.202f) },
                new[] { center, new(.020f, -.007f), new(-.018f, -.057f), new(-.018f, -.155f), new(-.101f, -.227f), new(-.155f, -.371f) },
                new[] { center, new(-.045f, .046f), new(-.099f, -.005f), new(-.173f, -.006f), new(-.287f, -.079f) },
                new[] { new Vector2(-.173f, -.006f), new(-.236f, .038f), new(-.278f, .076f) },
                new[] { new Vector2(.095f, .129f), new(.072f, .207f), new(.080f, .261f), new(.033f, .355f) },
                new[] { new Vector2(.147f, -.081f), new(.099f, -.168f), new(.133f, -.223f), new(.115f, -.303f) },
                new[] { new Vector2(-.041f, .203f), new(-.118f, .163f), new(-.156f, .191f), new(-.210f, .200f) }
            };
            var fissure = IntroArtAssets.Material("Bedroom mirror · fissure", "#28342E", unlit: true);
            const string splits = "Bedroom mirror · main splits";
            Model(cracks, splits, IntroArtAssets.Mesh(splits, () => Strokes(paths, .0041f)),
                fissure, Vector3.zero, Vector3.one);
            const string edges = "Bedroom mirror · silver edges";
            Model(cracks, edges, IntroArtAssets.Mesh(edges, () => Strokes(paths, .0014f)),
                gleam, new Vector3(.0034f, .0019f, -.001f), Vector3.one);
            return cracks;
        }

        private static Mesh Strokes(Vector2[][] paths, float width)
        {
            int segmentCount = paths.Sum(path => path.Length - 1);
            var positions = new Vector3[segmentCount * 4];
            var indices = new int[segmentCount * 6];
            int i = 0;
            foreach (Vector2[] path in paths)
            {
                for (int point = 1; point < path.Length; ++point)
                {
                    Vector2 from = path[point - 1];
                    Vector2 to = path[point];
                    Vector2 step = (to - from).normalized * (width * .5f);
                    Vector2 across = new(-step.y, step.x);
                    int vertex = i * 4;
                    positions[vertex] = from - step - across;
                    positions[vertex + 1] = from - step + across;
                    positions[vertex + 2] = to + step + across;
                    positions[vertex + 3] = to + step - across;
                    int triangle = i * 6;
                    indices[triangle] = vertex;
                    indices[triangle + 1] = vertex + 1;
                    indices[triangle + 2] = vertex + 2;
                    indices[triangle + 3] = vertex + 2;
                    indices[triangle + 4] = vertex + 3;
                    indices[triangle + 5] = vertex;
                    i++;
                }
            }
            var mesh = new Mesh { vertices = positions, triangles = indices };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Transform BuildPassage(Transform room)
        {
            Transform passage = room.Find("Unknown passage");
            if (passage != null)
                return passage;
            passage = Group(room, "Unknown passage");
            const float entry = 8.326f;
            float center = (entry + PassageEnd) * .5f;
            float length = entry - PassageEnd;
            var floor = IntroArtAssets.Material("Dark passage · floor", "#272823",
                AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Environment/Childhood/Textures/Floorboards.png"));
            var wall = IntroArtAssets.Material("Dark passage · damp plaster", "#242924",
                AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Textures/Damp Plaster.png"));
            var trim = IntroArtAssets.Material("Dark passage · skirting", "#332D24");
            var dark = IntroArtAssets.Material("Dark passage · end shadow", "#100F13", unlit: true);
            Solid("Floor", center, -.103f, 0, length, .2f, 1.75f, floor);
            Solid("Ceiling", center, 2.295f, 0, length, .16f, 1.75f, wall);
            Solid("Near wall", center, 1.15f, -.825f, length, 2.30f, .16f, wall);
            Solid("Far wall", center, 1.15f, .825f, length, 2.30f, .16f, wall);
            Solid("Shadow at passage end", PassageEnd, 1.15f, 0, .16f, 2.30f, 1.65f, dark);
            Box(passage, "Weathered skirting", center, .086f, .737f, length, .172f, .034f, trim);
            Box(passage, "Weathered threshold", 8.31f, -.011f, 0, .165f, .020f, 1.48f, trim);
            Point(passage, "Faint cold light", new Vector3(7.46f, 1.05f, .30f), "#9BABA7", .12f, 1.35f);
            return passage;

            void Solid(string name, float x, float y, float z, float w, float h, float d, Material material) =>
                Box(passage, name, x, y, z, w, h, d, material).gameObject.AddComponent<BoxCollider>();
        }

        private static void FitPassageCamera(Transform room)
        {
            var arrival = room.gameObject.scene.GetRootGameObjects().Select(item => item.GetComponent<ChildhoodArrival>())
                .Single(item => item != null);
            var frame = arrival.GameplayCamera.GetComponent<RoomCameraFrame>();
            var settings = new SerializedObject(frame);
            var minimum = settings.FindProperty("boundsMinimum");
            var width = settings.FindProperty("maximumViewportWidth");
            if (width.floatValue <= 0)
                width.floatValue = settings.FindProperty("boundsMaximum").vector3Value.x - minimum.vector3Value.x;
            Vector3 bounds = minimum.vector3Value;
            bounds.x = PassageEnd;
            minimum.vector3Value = bounds;
            settings.ApplyModifiedPropertiesWithoutUndo();
            frame.Fit();
        }

        private static void BindFinalProp(IntroTimelineAuthoring edit, PlayableDirector director, SerializedProperty bindings,
            SerializedProperty finals, Transform prop, string name, double start)
        {
            edit.Show(prop.gameObject, name, (start, End));
            var track = edit.Track<ActivationTrack>(name, prop.gameObject);
            AppendReference(finals, prop.gameObject);
            AppendBinding(director, bindings, track, prop.gameObject);
        }

        private static void AppendBinding(PlayableDirector director, SerializedProperty bindings, TrackAsset track, Object target)
        {
            for (int i = 0; i < bindings.arraySize; i++)
            {
                if (bindings.GetArrayElementAtIndex(i).FindPropertyRelative("track").objectReferenceValue == track)
                {
                    director.ClearGenericBinding(track);
                    return;
                }
            }

            int index = bindings.arraySize;
            bindings.arraySize++;
            var entry = bindings.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("track").objectReferenceValue = track;
            entry.FindPropertyRelative("target").objectReferenceValue = target;
            director.ClearGenericBinding(track);
        }

        private static void AppendReference(SerializedProperty array, Object target)
        {
            for (int i = 0; i < array.arraySize; i++)
                if (array.GetArrayElementAtIndex(i).objectReferenceValue == target)
                    return;
            int index = array.arraySize;
            array.arraySize++;
            array.GetArrayElementAtIndex(index).objectReferenceValue = target;
        }

        private static void SetInterval(TimelineAsset asset, string trackName, double start, double end)
        {
            var track = asset.GetOutputTracks().Single(item => item.name == trackName);
            IntroTimelineAuthoring.Place(track.GetClips().Single(), trackName, start, end);
            EditorUtility.SetDirty(track);
        }
    }
}
