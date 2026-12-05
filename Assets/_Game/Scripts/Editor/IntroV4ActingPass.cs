using System;
using System.Linq;
using FamilyPortrait.Cinematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using static FamilyPortrait.Editor.ApartmentSet;
using static FamilyPortrait.Editor.IntroV4Cast;

namespace FamilyPortrait.Editor
{
    internal static class IntroV4ActingPass
    {
        private const string Reaction = "I · Соня отводит взгляд";
        private const double ReactionCut = 30.25;

        internal static void Apply(TimelineAsset timeline, PlayableDirector director)
        {
            IntroShotTrack camera = timeline.GetOutputTracks().OfType<IntroShotTrack>().Single();
            if (camera.GetClips().Any(clip => clip.displayName == Reaction))
                return;
            if (director.playableAsset != timeline || Math.Abs(timeline.fixedDuration - IntroV4VoiceTiming.Duration) > .001)
                throw new InvalidOperationException("The acting pass requires the voiced V4 timeline.");

            var tracks = timeline.GetOutputTracks().OfType<AnimationTrack>().ToDictionary(track => track.name);
            var sonya = Take("Aunt");
            var adam = Take("Дверь · жест наушников · у кровати");
            var walk = Take("У двери и кровати");
            Bedroom(adam.clip, adam.root, walk.clip, walk.root);

            Transform head = sonya.root.Find("Aunt/Head");
            PatchRotations(sonya.clip, sonya.root, new[] { head }, null, null, new[] { (29.71, 33.25) }, time =>
            {
                float lower = Pulse(time, 29.71, 30.73, 31.52, 33.25);
                float turn = Pulse(time, 30.03, 30.98, 31.84, 33.20);
                head.localRotation *= Quaternion.Euler(18f * lower, 7f * turn, -2f * lower);
            });
            AddReactionShot(timeline, director, camera);
            EditorUtility.SetDirty(timeline);

            (AnimationClip clip, Transform root) Take(string name)
            {
                AnimationTrack track = tracks[name];
                var clip = (AnimationPlayableAsset)track.GetClips().Single().asset;
                return (clip.clip, ((Animator)director.GetGenericBinding(track)).transform);
            }
        }

        private static void Bedroom(AnimationClip pose, Transform model, AnimationClip motion, Transform mover)
        {
            var bones = model.GetComponentsInChildren<Transform>(true).ToLookup(bone => bone.name);
            var pelvis = bones["Pelvis"].Single();
            var head = bones["Head"].Single();
            float facing = Mathf.Sign(model.InverseTransformDirection(bones["Mouth Mount"].Single().position -
                bones["Head Mount"].Single().position).z);
            var sides = new[] { "L", "R" }.Select(side => (
                arm: new IntroHeroMotion.Limb(bones["UpperArm_" + side].Single(), bones["Forearm_" + side].Single(),
                    bones["Hand_" + side].Single(), 118f),
                thigh: bones["Thigh_" + side].Single(), knee: bones["Shin_" + side].Single())).ToArray();

            PatchRotations(pose, model,
                sides.SelectMany(side => new[] { side.arm.Upper, side.arm.Joint, side.arm.End }).Append(head).ToArray(),
                motion, mover, new[] { (61.50, 62.11), (63.91, 69.25) }, time =>
            {
                float plant = Pulse(time, 61.50, 61.83, 61.96, 62.11);
                float rest = Pulse(time, 63.91, 64.43, 68.66, 69.25);
                for (int i = 0; i < sides.Length; i++)
                {
                    // Adam handles the phone with his left hand.
                    float weight = Mathf.Max(plant, i == 1 ? rest : 0f);
                    if (weight <= 0f)
                        continue;

                    var (arm, thigh, knee) = sides[i];
                    Vector3 up = model.up;
                    Vector3 outward = Vector3.ProjectOnPlane(thigh.position - pelvis.position, up).normalized;
                    Vector3 fingers = Vector3.ProjectOnPlane(knee.position - thigh.position, up).normalized;
                    Vector3 contact = Vector3.Lerp(thigh.position, knee.position, .49f) + up * .133f + outward * .016f;
                    Quaternion upper = arm.Upper.localRotation;
                    Quaternion joint = arm.Joint.localRotation;
                    Quaternion wrist = arm.End.localRotation;
                    arm.PlaceHand(contact, outward * .58f - up - fingers * .3f, fingers - up * .05f, 47f);
                    arm.Upper.localRotation = Quaternion.Slerp(upper, arm.Upper.localRotation, weight);
                    arm.Joint.localRotation = Quaternion.Slerp(joint, arm.Joint.localRotation, weight);
                    arm.End.localRotation = Quaternion.Slerp(wrist, arm.End.localRotation, weight);
                }

                head.rotation = Quaternion.AngleAxis(5f * plant * facing, model.right) * head.rotation;
            });
        }

        private static void AddReactionShot(TimelineAsset timeline, PlayableDirector director, IntroShotTrack camera)
        {
            TimelineClip adam = camera.GetClips().Single(clip => clip.displayName == "I · Зачем приехала");
            var earlier = (IntroShotClip)camera.GetClips().Single(clip => clip.displayName == "I · Прогуляемся").asset;
            Transform reference = earlier.start.Resolve(director);
            Transform marks = Group(reference.parent.parent, Reaction);
            Transform start = Group(marks, "Начало", new Vector3(1.38f, 1.38f, -.10f));
            Transform end = Group(marks, "Конец", new Vector3(1.46f, 1.37f, -.06f));
            Vector3 target = new(2.40f, 1.035f, .64f);
            start.rotation = Quaternion.LookRotation(target - start.position);
            end.rotation = Quaternion.LookRotation(target - end.position);

            var edit = new IntroTimelineAuthoring(timeline, director, true);
            double endOfScene = adam.end;
            adam.duration = ReactionCut - adam.start;
            TimelineClip clip = camera.CreateClip<IntroShotClip>();
            IntroTimelineAuthoring.Place(clip, Reaction, ReactionCut, endOfScene);
            var shot = (IntroShotClip)clip.asset;
            shot.start = edit.Reference(start);
            shot.end = edit.Reference(end);
            shot.lens = 37f;
            shot.endLens = 35f;
            shot.pathBend = new Vector3(.012f, -.014f, .017f);
            EditorUtility.SetDirty(shot);
            EditorUtility.SetDirty(camera);
            EditorUtility.SetDirty(director);
        }
    }
}
