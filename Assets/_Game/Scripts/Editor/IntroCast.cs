using System;
using System.Linq;
using FamilyPortrait.Characters;
using UnityEditor;
using UnityEngine;
using static FamilyPortrait.Editor.ApartmentSet;
using static FamilyPortrait.Editor.InitialPrototypeBuilder;
using static FamilyPortrait.Editor.IntroSequenceBuilder;
using static FamilyPortrait.Editor.IntroTimelineAuthoring;

namespace FamilyPortrait.Editor
{
    internal static class IntroCast
    {
        private const string AnimationFolder = Root + "/Art/Animations/YoungMan/";
        public static void Stage(IntroTimelineAuthoring edit, CinematicApartment set)
            => Stage(edit, set.Dining, set.Cast);

        public static void Stage(IntroTimelineAuthoring edit, Transform dining, Transform cast)
        {
            edit.Section("Движение · герой");
            Hero seated = new(cast, "Герой · за столом", edit.Updating);
            edit.Movement(seated.Parent, "Посадка и подъём", IntroBlocking.Dining);
            SeatedAndPortrait(edit, seated);
            if (!edit.Updating)
            {
                edit.Show(seated.Parent.gameObject, "За столом и на снимке", (0, 89));
                edit.Show(seated.Headphones, "Наушники за столом", (0, 59.4));
                edit.Show(PhotoAbrasion(seated), "Повреждение эмульсии", (79, 80.4), (82.5, 84.1), (86.5, 87.6));
            }

            Hero walking = new(cast, "Герой · коридор", edit.Updating);
            edit.Movement(walking.Parent, "От стола через порог", IntroBlocking.Hall);
            edit.Drive(walking.Model, "Шаг", curves =>
                IntroWalk.Bake(curves, walking.Model, walking.Forward, NeutralMotion("Walk"), IntroBlocking.Hall),
                walking.Animator);
            if (!edit.Updating)
            {
                walking.Headphones.SetActive(false);
                edit.Show(walking.Parent.gameObject, "Идёт", (89, 101));
            }

            StageBedroom(edit, cast);
            IntroFamilyMotion.Stage(edit, dining, cast);
            edit.Section("Предметы и свет");
        }

        public static void StageBedroom(IntroTimelineAuthoring edit, Transform cast)
        {
            Hero atBed = new(cast, "Герой · спальня", edit.Updating);
            edit.Movement(atBed.Parent, "У двери и кровати", IntroBlocking.Bedroom);
            BedroomPose(edit, atBed);
            if (!edit.Updating)
            {
                edit.Show(atBed.Parent.gameObject, "Спальня", (101, Runtime));
                atBed.Headphones.SetActive(false);
                edit.Show(atBed.WearHeadphones(), "Надевает наушники", (105.1, Runtime));
            }
        }

        private static void SeatedAndPortrait(IntroTimelineAuthoring edit, Hero hero)
        {
            Transform head = hero.Bone("Head");
            Quaternion headBase = head.localRotation;
            var route = new IntroBlocking.Path(IntroBlocking.Dining);
            edit.Drive(hero.Model, "За столом · жесты и мимика", curves =>
            {
                IntroHeroMotion.Dining(curves, hero.Model, hero.Forward, route.Sample);
                curves.Rotations(hero.Path(head), (0, headBase * Quaternion.Euler(7, -10, -3)),
                    (19, headBase * Quaternion.Euler(8, -9, -1)), (29.9, headBase * Quaternion.Euler(-3, 10, 2)),
                    (31.7, headBase * Quaternion.Euler(-7, 8, 2)), (34.4, headBase * Quaternion.Euler(12, -9, -1)),
                    (51.5, headBase * Quaternion.Euler(9, -7, -4)), (52.7, headBase * Quaternion.Euler(-1, 7, 1)),
                    (54, headBase * Quaternion.Euler(10, -4, 1)), (60.7, headBase * Quaternion.Euler(13, 9, -2)),
                    (72, headBase * Quaternion.Euler(4, 17, 0)), (77, headBase), (85.4, headBase),
                    (88.2, headBase * Quaternion.Euler(-6, -8, 6)), (89, headBase));
                hero.Shape(curves, "Scream", (0, 0), (31, 0), (31.2, 22), (31.55, 4), (31.95, 17), (32.3, 0),
                    (52, 0), (52.32, 18), (52.95, 0), (87.6, 0), (88.02, 30), (88.36, 16), (88.88, 0));
                hero.Shape(curves, "Blink", (0, 0), (20.6, 0), (20.7, 100), (20.81, 0), (54.9, 0), (55.0, 100),
                    (55.12, 0), (75.5, 0), (75.62, 100), (75.73, 0), (89, 0));
            }, hero.Animator);
        }

        private static void BedroomPose(IntroTimelineAuthoring edit, Hero hero)
        {
            Transform head = hero.Bone("Head");
            Quaternion rest = head.localRotation;
            var route = new IntroBlocking.Path(IntroBlocking.Bedroom);
            edit.Drive(hero.Model, "Дверь · жест наушников · у кровати", curves =>
            {
                IntroHeroMotion.Bedroom(curves, hero.Model, hero.Forward, route.Sample);
                curves.Rotations(hero.Path(head), (0, rest), (102, rest * Quaternion.Euler(-1, -12, 2)),
                    (105, rest * Quaternion.Euler(7, 0, -4)), (108, rest), (112, rest * Quaternion.Euler(8, -7, 1)),
                    (130, rest * Quaternion.Euler(6, -4, 2)), (134, rest * Quaternion.Euler(-5, -12, 2)),
                    (139.5, rest * Quaternion.Euler(-8, -16, -3)),
                    (141.4, rest * Quaternion.Euler(-5, -12, -3)), (147.4, rest), (Runtime, rest));
            }, hero.Animator);
        }

        private static GameObject PhotoAbrasion(Hero hero)
        {
            var paper = GameObject.CreatePrimitive(PrimitiveType.Quad);
            paper.name = "Photo · damaged facial detail";
            UnityEngine.Object.DestroyImmediate(paper.GetComponent<Collider>());
            paper.transform.SetParent(hero.FaceMount, false);
            Vector3 forward = hero.Model.TransformDirection(Vector3.forward * hero.Forward);
            paper.transform.position = hero.FaceMount.position + forward * .085f + Vector3.up * .016f;
            paper.transform.rotation = Quaternion.LookRotation(-forward);
            paper.transform.localScale = new Vector3(.247f, .227f, 1f);
            var material = AssetDatabase.LoadAssetAtPath<Material>(AssetFolder + "/Photo Abrasion.mat");
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                material.name = "Photo Abrasion";
                AssetDatabase.CreateAsset(material, AssetFolder + "/Photo Abrasion.mat");
            }

            if (material.GetFloat("_AlphaClip") < .5f)
            {
                material.SetColor("_BaseColor", new Color(.29f, .232f, .192f));
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", .5f);
                material.EnableKeyword("_ALPHATEST_ON");
                var texture = material.GetTexture("_BaseMap") as Texture2D;
                if (texture == null)
                {
                    texture = new Texture2D(96, 96, TextureFormat.RGBA32, true) { name = "Uneven emulsion" };
                    AssetDatabase.AddObjectToAsset(texture, material);
                }
                var random = new System.Random(184);
                for (int y = 0; y < 96; y++)
                for (int x = 0; x < 96; x++)
                {
                    float radius = Vector2.Distance(new Vector2(x, y), new Vector2(47.5f, 47.5f));
                    float vignette = Mathf.Clamp01(1 - radius / 65f);
                    float grit = (float)random.NextDouble();
                    float grain = .48f + vignette * .26f + grit * .24f + (x % 41 == 12 ? .13f : 0f);
                    float edge = 37f + 12f * Mathf.PerlinNoise(x * .095f, y * .065f);
                    texture.SetPixel(x, y, new Color(grain, grain, grain, radius < edge + grit * 4 ? 1f : 0f));
                }
                texture.Apply();
                material.SetTexture("_BaseMap", texture);
                EditorUtility.SetDirty(texture);
                EditorUtility.SetDirty(material);
            }
            paper.GetComponent<MeshRenderer>().sharedMaterial = material;
            paper.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return paper;
        }

        private static AnimationClip NeutralMotion(string name)
        {
            string path = AssetFolder + "/" + name + " Staging.anim";
            var saved = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (saved != null)
                return saved;

            var source = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimationFolder + name + ".anim");
            var clean = UnityEngine.Object.Instantiate(source);
            clean.name = name + " Staging";
            foreach (var binding in AnimationUtility.GetCurveBindings(clean))
            {
                if (binding.type == typeof(SkinnedMeshRenderer) && binding.propertyName.StartsWith("blendShape.", StringComparison.Ordinal))
                    AnimationUtility.SetEditorCurve(clean, binding, null);
            }
            AssetDatabase.CreateAsset(clean, path);
            return clean;
        }

        private sealed class Hero
        {
            public readonly Transform Parent;
            public readonly Transform Model;
            public readonly Animator Animator;
            public readonly GameObject Headphones;
            public readonly Transform FaceMount;
            public readonly float Forward;
            private readonly SkinnedMeshRenderer face;

            public Hero(Transform cast, string name, bool existing = false)
            {
                if (existing)
                {
                    Parent = cast.Find(name) ?? cast.gameObject.scene.GetRootGameObjects().Single(root => root.name == name).transform;
                    Animator = Parent.Find("Motion").GetComponentInChildren<Animator>(true);
                    Model = Animator.transform;
                    FaceMount = Bone("Face Mount");
                    Forward = Mathf.Sign(Model.InverseTransformDirection(Bone("Mouth Mount").position - Bone("Head Mount").position).z);
                    Headphones = Bone("Neck_Headphones").gameObject;
                    face = Model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(renderer =>
                        renderer.sharedMesh != null && renderer.sharedMesh.blendShapeCount > 0);
                    NeutralMotion("Idle").SampleAnimation(Model.gameObject, 0f);
                    return;
                }

                Parent = Group(cast, name);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(YoungManHeroBuilder.PrefabPath);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Parent);
                Model = instance.transform;
                Model.localScale = Vector3.one * (1.75f / 1.80f);
                var hero = instance.GetComponent<HeroRig>();
                hero.TryGetSocket(HeroSocket.Mouth, out Transform mouth);
                hero.TryGetSocket(HeroSocket.Head, out Transform skull);
                hero.TryGetSocket(HeroSocket.Face, out FaceMount);
                Forward = Mathf.Sign(Model.InverseTransformDirection(mouth.position - skull.position).z);
                face = hero.Face;
                Headphones = (GameObject)new SerializedObject(hero).FindProperty("headphones").objectReferenceValue;
                UnityEngine.Object.DestroyImmediate(hero);
                Animator = instance.GetComponent<Animator>();
                Animator.runtimeAnimatorController = null;
                Animator.applyRootMotion = false;
                Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                NeutralMotion("Idle").SampleAnimation(instance, 0f);
                for (int i = 0; i < face.sharedMesh.blendShapeCount; ++i)
                    face.SetBlendShapeWeight(i, 0f);
                IntroHeroAppearance.ApplyMatte(Model);
            }

            public Transform Bone(string name) => Model.GetComponentsInChildren<Transform>(true).Single(item => item.name == name);
            public string Path(Transform bone) => AnimationUtility.CalculateTransformPath(bone, Model);
            public GameObject WearHeadphones() => IntroHeroAppearance.WornHeadphones(Model, FaceMount, Bone("Head"), Forward);

            public void Shape(Curves curves, string name, params (double, float)[] keys)
            {
                Mesh mesh = face.sharedMesh;
                for (int i = 0; i < mesh.blendShapeCount; i++)
                {
                    string shape = mesh.GetBlendShapeName(i);
                    if (shape == name || shape.EndsWith("." + name, StringComparison.Ordinal))
                    {
                        curves.Float(Path(face.transform), typeof(SkinnedMeshRenderer), "blendShape." + shape, keys);
                        return;
                    }
                }
            }
        }
    }
}
