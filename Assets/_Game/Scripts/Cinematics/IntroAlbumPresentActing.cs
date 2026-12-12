using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FamilyPortrait.Cinematics
{
    // Present-day performances. Timed independently of the inherited clips;
    // all reaches preserve the imported shoulder/elbow/wrist lengths.
    internal sealed class IntroAlbumPresentActing
    {
        private struct Pose
        {
            internal Transform Bone;
            internal Quaternion Rotation;
            internal Vector3 Position;
        }

        private sealed class Rig
        {
            internal readonly Transform Root, Head, Chest, Hips;
            internal readonly Arm Left, Right;
            internal Rig(Transform root)
            {
                Root = root;
                if (!root) return;
                var bones = root.GetComponentsInChildren<Transform>(true);
                Head = Find(bones, "Head");
                Chest = Find(bones, "Chest", "Torso", "Spine2", "Spine1", "Spine");
                Hips = Find(bones, "Hips", "Pelvis");
                Left = new Arm(bones, true);
                Right = new Arm(bones, false);
            }
            internal bool Visible => Root && Root.gameObject.activeInHierarchy;
            internal Vector3 Eyes => Head ? Head.position : Root.position + Vector3.up * 1.45f;
            internal Vector3 Body => Chest ? Chest.position : Root.position + Vector3.up * 1.15f;
            internal Arm Near(Vector3 at)
            {
                if (!Left.Ready) return Right;
                if (!Right.Ready) return Left;
                return (Left.Upper.position - at).sqrMagnitude <= (Right.Upper.position - at).sqrMagnitude ? Left : Right;
            }
        }

        private sealed class Arm
        {
            internal readonly Transform Upper, Elbow, Hand;
            internal Arm(Transform[] bones, bool left)
            {
                string s = left ? "L" : "R", name = left ? "Left" : "Right";
                Hand = Find(bones, "Hand_" + s, name + " hand", name + "Hand", name + "_Hand", "Hand." + s, "hand_" + s);
                Elbow = Find(bones, "Forearm_" + s, "LowerArm_" + s, name + " forearm", name + "ForeArm", name + "_ForeArm", "Forearm." + s);
                Upper = Find(bones, "UpperArm_" + s, name + " upper arm", name + "Arm", name + "_Arm", "UpperArm." + s);
                if (Hand && !Elbow) Elbow = Hand.parent;
                if (Elbow && !Upper) Upper = Elbow.parent;
            }
            internal bool Ready => Upper && Elbow && Hand && Hand.IsChildOf(Elbow) && Elbow.IsChildOf(Upper);
        }

        private readonly Rig adam, sonya, mother, father, hallAdam, roomAdam;
        private Rig hallwaySonya;
        private readonly List<Pose> poses = new(48);
        private readonly HashSet<Transform> touched = new();
        private readonly Transform phone, tabletop;
        private const float Photo = 65.18f;

        internal IntroAlbumPresentActing(Transform parent, Transform adam, Transform sonya,
            Transform mother, Transform father, Transform hallAdam, Transform roomAdam, Transform tabletop)
        {
            this.adam = new Rig(adam);
            this.sonya = new Rig(sonya);
            this.mother = new Rig(mother);
            this.father = new Rig(father);
            this.hallAdam = new Rig(hallAdam);
            this.roomAdam = new Rig(roomAdam);
            this.tabletop = tabletop;
            var prefab = Resources.Load<GameObject>("FamilyAlbumCut/HeroProps/SonyaPhone");
            if (prefab)
            {
                phone = Object.Instantiate(prefab, parent, false).transform;
                phone.name = "Sonya's first phone / held";
                foreach (var collider in phone.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                phone.gameObject.SetActive(false);
            }
        }

        internal Transform EarlyPhone => phone && phone.gameObject.activeSelf ? phone : null;

        internal void Restore()
        {
            // Restore before the Timeline samples the next frame, including seeks.
            // This also covers static FBX bones that no clip writes.
            for (int i = poses.Count - 1; i >= 0; --i)
            {
                Pose item = poses[i];
                if (!item.Bone) continue;
                item.Bone.localRotation = item.Rotation;
                item.Bone.localPosition = item.Position;
            }
            poses.Clear();
            touched.Clear();
        }

        internal void Apply(float t, int memory, Transform hallSonya, Transform camera)
        {
            bool showPhone = memory == 0 && t >= 5.84f && t < 10.91f && sonya.Visible && adam.Visible;
            if (phone && phone.gameObject.activeSelf != showPhone) phone.gameObject.SetActive(showPhone);
            if (memory != 0) return;

            if (t < 11.4f) Table(t, showPhone);
            else if (t >= 34f && t < 52f) Refusal(t);
            else if (t >= 62.15f && t < 69.99f) Portrait(t, camera);
            else if (t >= 70f && t < 82f) Hall(t, hallSonya);
            else if (t >= 94f && t < 109.67f) Bedroom(t);
        }

        private void Table(float t, bool showPhone)
        {
            if (sonya.Visible && adam.Visible)
            {
                float offer = Beat(t, 5.84f, 6.85f, 8.47f, 10.91f);
                float needle = Beat(t, 6.41f, 7.03f, 7.84f, 8.52f);
                Vector3 toAdam = Across(adam.Body - sonya.Body);
                Lean(sonya, toAdam, 13f * offer, 8f * needle);
                Arm arm = sonya.Near(adam.Body);
                if (showPhone && phone)
                {
                    var tabletopMesh=tabletop?tabletop.GetComponentInChildren<Renderer>(true):null;
                    Vector3 center=tabletopMesh?tabletopMesh.bounds.center:
                        Vector3.Lerp(sonya.Body,adam.Body,.50f);
                    if(tabletopMesh)center.y=tabletopMesh.bounds.max.y;
                    if(center.y<.64f)center.y=Mathf.Max(.81f,sonya.Body.y-.18f);
                    Vector3 phoneSpot=Vector3.Lerp(center,sonya.Body,.29f)+toAdam*.07f;
                    phoneSpot.y=center.y+.021f;
                    Vector3 grip = phoneSpot-toAdam*.09f+Vector3.up*.035f;
                    if (arm != null && arm.Ready)
                        Reach(arm, grip, Vector3.down, offer * .91f);
                    // The phone is supported by the tabletop the entire time.
                    // Sonya tips it toward Adam and withdraws her hand.
                    Vector3 palm=phoneSpot;
                    Vector3 screenNormal=(Vector3.up+toAdam*(.20f*offer)).normalized;
                    phone.SetPositionAndRotation(palm,Quaternion.LookRotation(screenNormal,-toAdam));
                    EyesAt(sonya, palm + toAdam * .09f, .29f * offer);
                    EyesAt(adam, palm, .66f * Beat(t, 6.47f, 7.23f, 8.89f, 10.22f));
                }
                float halfReach = Beat(t, 7.23f, 8.03f, 8.39f, 9.16f);
                Lean(adam, -toAdam, 8f * halfReach, -4f * halfReach);
                if (phone && showPhone && halfReach > 0f)
                    Reach(adam.Near(phone.position), phone.position - toAdam * .12f - Vector3.up * .14f,
                        Vector3.down, .51f * halfReach);
            }
            AvoidEyes(father, mother, .73f * Beat(t, 2.45f, 3.64f, 7.42f, 9.68f));
        }

        private void Refusal(float t)
        {
            AvoidEyes(father, mother, Beat(t, 36.82f, 39.83f, 46.08f, 49.46f));
            if (!adam.Visible || !father.Visible) return;
            Vector3 question = Across(father.Body - adam.Body);
            float start = Beat(t, 38.05f, 39.39f, 43.72f, 45.23f);
            float fold = Beat(t, 44.38f, 46.8f, 50.18f, 51.95f);
            Lean(adam, question, 8f * start, 0f);
            Lean(adam, Across(adam.Root.forward), 11f * fold, -6f * fold);
            Reach(adam.Near(father.Body), adam.Body + question * .24f - Vector3.up * .29f, Vector3.down,
                .52f * start * (1f - fold));
            Vector3 down = adam.Body + Across(adam.Root.forward) * .17f - Vector3.up * .53f;
            EyesAt(adam, down, .36f * fold);
        }

        private void Portrait(float t, Transform camera)
        {
            if (!adam.Visible || !camera) return;
            Vector3 center = adam.Body;
            if (sonya.Visible) center = (center + sonya.Body) * .5f;
            float gather = Beat(t, 62.18f, 63.55f, 65.71f, 68.88f);
            float still = Beat(t, 63.29f, 64.68f, 65.48f, 66.61f);
            float delayed = Beat(t, Photo - .63f, Photo - .18f, Photo + .17f, Photo + .73f);
            Gather(sonya, center, camera.position, gather, still, 1f);
            Gather(mother, center, camera.position, gather, still, .68f);
            Gather(father, center, camera.position, gather, still, .35f);
            Lean(adam, Across(center - adam.Body), -7f * gather * (1f - delayed), -2f * delayed);
            EyesAt(adam, camera.position, .63f * delayed);

            if (!sonya.Visible || !adam.Chest || !sonya.Chest) return;
            Vector3 near = Across(sonya.Body - adam.Body);
            // Placement is tied to Adam's sleeve, not floating in a camera plane.
            Vector3 sleeve = adam.Body + near * .142f + Vector3.up * .032f;
            Arm hand = sonya.Near(sleeve);
            if (hand != null && hand.Ready &&
                Vector3.Distance(hand.Upper.position, sleeve) < (Vector3.Distance(hand.Upper.position, hand.Elbow.position) +
                Vector3.Distance(hand.Elbow.position, hand.Hand.position)) * .96f)
            {
                float shoulder = Beat(t, 63.35f, 64.22f, 65.3f, 66.17f);
                Reach(hand, sleeve, Vector3.down, shoulder * .94f);
            }
        }

        private void Hall(float t, Transform other)
        {
            if (!hallAdam.Visible || !other || !other.gameObject.activeInHierarchy) return;
            if (hallwaySonya == null || hallwaySonya.Root != other) hallwaySonya = new Rig(other);
            Rig a = hallAdam, s = hallwaySonya;
            Vector3 direction = Across(s.Body - a.Body);
            float talk = Beat(t, 71.15f, 72.62f, 78.26f, 80.04f);
            float reach = Beat(t, 74.2f, 75.92f, 76.34f, 78.55f);
            float close = Beat(t, 77.0f, 78.1f, 78.83f, 80.1f);
            Lean(a, direction, 8f * talk, -6f * reach);
            EyesAt(a, s.Eyes + Vector3.down * (.10f + .27f * close), .72f * talk);
            Vector3 between = Vector3.Lerp(a.Body, s.Body, .51f) - Vector3.up * .22f;
            Reach(a.Near(between), between, Vector3.down, reach * .86f);
            Lean(s, -direction, (9f * close - 5f * reach), 4f * close);
            EyesAt(s, a.Eyes, .46f * talk);
            Reach(s.Near(between), between - direction * .045f - Vector3.up * .035f, Vector3.down, .74f * close);
        }

        private void Bedroom(float t)
        {
            if (!roomAdam.Visible) return;
            Rig a = roomAdam;
            Vector3 forward = Across(a.Root.forward), right = Vector3.Cross(Vector3.up, forward);
            float drop = Beat(t, 94.12f, 95.26f, 96.12f, 96.83f);
            float fold = Beat(t, 103.93f, 105.36f, 108.26f, 109.56f);
            Lean(a, forward, drop * 9f + fold * 18f, -6f * fold);
            Vector3 grip = a.Body + forward * .22f - Vector3.up * .43f;
            Reach(a.Near(grip - right * .17f), grip - right * .17f, -right - Vector3.up, .74f * fold);
            Reach(a.Near(grip + right * .17f), grip + right * .17f - Vector3.up * .04f, right - Vector3.up, .78f * fold);
            EyesAt(a, grip, .55f * fold);
        }

        private void Gather(Rig r, Vector3 center, Vector3 camera, float gather, float still, float amount)
        {
            if (!r.Visible) return;
            Lean(r, Across(center - r.Body), 12f * amount * gather, 3f * amount * gather);
            EyesAt(r, camera, .59f * still);
        }

        private void AvoidEyes(Rig r, Rig near, float weight)
        {
            if (!r.Visible || weight <= .001f) return;
            Vector3 toTable = Across(r.Root.forward);
            if (near.Visible)
                toTable = Across(toTable * .76f - Across(near.Body - r.Body) * .61f);
            Lean(r, toTable, 8f * weight, -6f * weight);
            Vector3 paper = r.Body + toTable * .34f - Vector3.up * .37f;
            EyesAt(r, paper, .83f * weight);
            Reach(r.Near(paper), paper - Vector3.up * .11f, Vector3.down, .57f * weight);
        }

        private void Keep(Transform bone)
        {
            if (bone && touched.Add(bone))
                poses.Add(new Pose { Bone = bone, Rotation = bone.localRotation, Position = bone.localPosition });
        }

        private void Lean(Rig r, Vector3 worldDirection, float degrees, float twist)
        {
            if (!r.Chest || worldDirection.sqrMagnitude < .05f || Mathf.Abs(degrees) + Mathf.Abs(twist) <= .01f) return;
            Keep(r.Chest);
            r.Chest.rotation = Quaternion.AngleAxis(degrees, Vector3.Cross(Vector3.up, worldDirection)) *
                Quaternion.AngleAxis(twist, Vector3.up) * r.Chest.rotation;
            if (r.Hips && r.Chest.IsChildOf(r.Hips))
            {
                Keep(r.Hips);
                r.Hips.position += worldDirection * (degrees * .0016f);
            }
        }

        private void EyesAt(Rig r, Vector3 target, float weight)
        {
            if (!r.Head || weight <= .001f) return;
            Vector3 wanted = target - r.Head.position, current = r.Head.forward;
            if (wanted.sqrMagnitude < .004f || Vector3.Dot(Across(current), Across(wanted)) < -.45f) return;
            Quaternion look = Quaternion.FromToRotation(current, wanted.normalized);
            Keep(r.Head);
            r.Head.rotation = Quaternion.RotateTowards(Quaternion.identity, look, 31f * Mathf.Clamp01(weight)) * r.Head.rotation;
        }

        private void Reach(Arm arm, Vector3 goal, Vector3 knee, float amount)
        {
            if (arm == null || !arm.Ready || amount <= .001f) return;
            Transform upper = arm.Upper, elbow = arm.Elbow, hand = arm.Hand;
            Vector3 a = upper.position, b = elbow.position, c = hand.position;
            float first = Vector3.Distance(a,b), second = Vector3.Distance(b,c);
            if (first < .025f || second < .025f) return;
            Vector3 axis = Vector3.Lerp(c, goal, Mathf.Clamp01(amount)) - a;
            float length = axis.magnitude;
            if (length < .009f) return;
            axis /= length;
            float distance = Mathf.Clamp(length, Mathf.Abs(first-second) + .009f, first + second - .012f);
            Vector3 pole = Vector3.ProjectOnPlane(b - a, axis).normalized;
            Vector3 bend = Vector3.ProjectOnPlane(knee, axis).normalized;
            if (bend.sqrMagnitude > .05f) pole = Vector3.Lerp(pole, bend, .46f * amount).normalized;
            if (pole.sqrMagnitude < .05f) pole = Vector3.ProjectOnPlane(Vector3.forward, axis).normalized;
            if (pole.sqrMagnitude < .05f) pole = Vector3.ProjectOnPlane(Vector3.right, axis).normalized;
            float baseAlong = (first*first-second*second+distance*distance)/(2f*distance);
            Vector3 newElbow = a + axis*baseAlong + pole*Mathf.Sqrt(Mathf.Max(0f, first*first-baseAlong*baseAlong));
            Vector3 newHand = a + axis*distance;
            Keep(upper); Keep(elbow);
            upper.rotation = Quaternion.FromToRotation(b-a,newElbow-a)*upper.rotation;
            elbow.rotation = Quaternion.FromToRotation(hand.position-elbow.position,newHand-elbow.position)*elbow.rotation;
        }

        private static Vector3 Across(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up).normalized;
        private static float Beat(float t, float a, float b, float c, float d) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a,b,t)) *
            (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(c,d,t)));

        private static Transform Find(Transform[] nodes, params string[] aliases)
        {
            foreach (string alias in aliases)
                foreach (Transform node in nodes)
                    if (string.Equals(node.name, alias, StringComparison.OrdinalIgnoreCase) ||
                        node.name.EndsWith(":" + alias, StringComparison.OrdinalIgnoreCase))
                        return node;
            return null;
        }
    }
}
