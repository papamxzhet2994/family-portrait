using System;
using System.IO;
using System.Linq;
using FamilyPortrait.Cinematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace FamilyPortrait.Editor
{
    /// <summary>Blocking for the close coverage. These are isolated takes, with no foot or prop timing changes.</summary>
    public static class IntroDirectorBlocking
    {
        private const string Marker = " · film blocking";

        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Intro.unity");
            var roots = scene.GetRootGameObjects();
            if (!roots.Any(node => node.name == "Opening film · director's camera marks"))
                throw new InvalidOperationException("Author the film coverage before baking these takes.");
            var director = roots.Select(node => node.GetComponent<PlayableDirector>()).Single(node => node != null);
            var tracks = ((TimelineAsset)director.playableAsset).GetOutputTracks().OfType<AnimationTrack>()
                .ToDictionary(track => track.name);
            var elena = Take("Mother");
            var sonya = Take("Aunt");
            var bedroom = Take("Дверь · жест наушников · у кровати");
            var bedroomMotion = Take("У двери и кровати");
            if (new[] { elena, sonya, bedroom }.Any(t => t.clip.name.Contains(Marker,StringComparison.Ordinal)))
                throw new InvalidOperationException("Film blocking is already baked. Restore the original takes before editing the source.");

            // Elena starts to make a case for herself with one hand, then stops the gesture
            // when Sonya turns away. The shoulder starts before the palm comes round.
            Adult(elena, "Mother", "Right", (21.72,22.26,22.78,23.91),
                heroWorldOffset: new(-.027f,.073f,-.041f), palmTurn: -22f);

            // Sonya makes a small, low, open-handed invitation rather than waving while speaking.
            // Her hand withdraws before Adam rejects the offer; no contact with the tableware.
            Adult(sonya, "Aunt", "Left", (24.36,25.04,25.81,27.23),
                heroWorldOffset: new(-.106f,.060f,.026f), palmTurn: 26f);

            // After the voices, Adam braces his free hand on his thigh. The release anticipates
            // the next cut to the door. Preserve the phone, headphones, feet and original scream.
            Transform Joint(string name) =>
                bedroom.actor.GetComponentsInChildren<Transform>(true).Single(node => node.name == name);
            var support = new IntroHeroMotion.Limb(Joint("UpperArm_R"),Joint("Forearm_R"),Joint("Hand_R"),122f);
            var femur = Joint("Thigh_R");
            var knee = Joint("Shin_R");
            var pelvis = Joint("Pelvis");
            IntroV4Cast.PatchRotations(bedroom.clip,bedroom.actor,new[] { support.Upper,support.Joint,support.End },
                bedroomMotion.clip,bedroomMotion.actor,new[] { (75.52,78.40) },time =>
                {
                    float grip = Envelope(time,75.52,76.21,77.46,78.40);
                    if (grip <= 0f) return;
                    Vector3 up = bedroom.actor.up;
                    Vector3 outwards = Vector3.ProjectOnPlane(femur.position - pelvis.position,up).normalized;
                    Vector3 target = Vector3.Lerp(femur.position,knee.position,.57f) + up*.127f + outwards*.020f;
                    Vector3 kneeDir = (knee.position - femur.position).normalized;
                    Quaternion wrist = support.End.rotation;
                    float pull = Mathf.Min(.09f,Vector3.Distance(target,support.End.position));
                    target = Vector3.MoveTowards(support.End.position,target,pull);
                    Move(support,target,outwards*.76f-up*.68f,
                        Quaternion.AngleAxis(-12f,kneeDir)*wrist,grip*.92f);
                });

            foreach (var t in new[] { elena,sonya,bedroom })
            {
                t.clip.name += Marker;
                EditorUtility.SetDirty(t.clip);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("FP_DIRECTOR_BLOCKING authored elbow and hand performances in three existing takes.");

            (Transform actor, AnimationClip clip) Take(string name)
            {
                AnimationTrack track = tracks[name];
                return (((Animator)director.GetGenericBinding(track)).transform,
                        ((AnimationPlayableAsset)track.GetClips().Single().asset).clip);
            }
        }

        private static void Adult((Transform actor, AnimationClip clip) take,string role,string side,
            (double begin,double reach,double hold,double end) beat,Vector3 heroWorldOffset,float palmTurn)
        {
            Transform root = take.actor.Find(role);
            Transform shoulder = root.Find(side + " shoulder");
            Transform elbow = shoulder.Find(side + " elbow");
            Transform hand = elbow.Find(side + " hand");
            var arm = new IntroHeroMotion.Limb(shoulder,elbow,hand,115f);
            float sign = side == "Left" ? -1f : 1f;
            IntroV4Cast.PatchRotations(take.clip,take.actor,new[] { shoulder,elbow,hand },
                null,null,new[] { (beat.begin,beat.end) },time =>
                {
                    float amount = Envelope(time,beat.begin,beat.reach,beat.hold,beat.end);
                    if (amount <= 0f) return;
                    Vector3 upper = elbow.position - shoulder.position;
                    Vector3 pole = Vector3.ProjectOnPlane(upper,hand.position-shoulder.position).normalized;
                    if (pole.sqrMagnitude < .01f) pole = root.right*sign - Vector3.up;
                    Move(arm,hand.position+heroWorldOffset,pole,
                        Quaternion.AngleAxis(palmTurn,hand.position-elbow.position)*hand.rotation,amount);
                });
        }

        private static void Move(IntroHeroMotion.Limb limb,Vector3 position,Vector3 pole,Quaternion rotation,float weight)
        {
            Quaternion upper = limb.Upper.localRotation, elbow = limb.Joint.localRotation, wrist = limb.End.localRotation;
            limb.Place(position,pole,rotation);
            limb.Upper.localRotation = Quaternion.Slerp(upper,limb.Upper.localRotation,weight);
            limb.Joint.localRotation = Quaternion.Slerp(elbow,limb.Joint.localRotation,weight);
            limb.End.localRotation = Quaternion.Slerp(wrist,limb.End.localRotation,weight);
        }

        private static float Envelope(double time,double start,double peak,double hold,double end)
        {
            if (time <= start || time >= end) return 0f;
            if (time < peak) return Mathf.SmoothStep(0f,1f,(float)((time-start)/(peak-start)));
            return time <= hold ? 1f : Mathf.SmoothStep(1f,0f,(float)((time-hold)/(end-hold)));
        }
    }
}