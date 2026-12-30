using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace FamilyPortrait.Characters
{
    /// <summary>Plays the dining performance on the visible skeleton and transfers the recorded dialogue to the face.</summary>
    [DisallowMultipleComponent]
    public sealed class FamilyAppearance : MonoBehaviour
    {
        public enum Relative { Elena, Viktor, Sonya }

        [SerializeField] private Relative relative;
        [SerializeField] private PlayableDirector director;
        [SerializeField] private AnimationTrack performance;

        private GameObject visual;
        private Transform sourceJaw, targetHead, targetJaw;
        private Vector3 jawAxisInHead;
        private Quaternion jawBind;
        private (SkinnedMeshRenderer renderer, int shape)[] mouthShapes =
            Array.Empty<(SkinnedMeshRenderer, int)>();
        private const float AuthoredSpeechPitch = 5.3f;
        private const float FullSpeechJawPitch = 9f;
        private Animator performer;
        private Transform sonyaRightShoulder, sonyaRightElbow, sonyaRightWrist, sonyaLeftShoulder, sonyaLeftElbow, sonyaLeftWrist, sonyaHips;
        private readonly Quaternion[] sonyaArmSource = new Quaternion[6], sonyaArmCorrected = new Quaternion[6];
        private bool sonyaClearanceApplied;
        private Renderer[] originals;
        private bool[] visibility;

        private void Start()
        {
            GameObject model = relative == Relative.Sonya && gameObject.scene.name == "Intro"
                ? Resources.Load<GameObject>("FamilyAlbumCut/Portrait/SonyaPortrait") : null;
            if (!model) model = Resources.Load<GameObject>($"FamilyV42/{relative}");
            if (model == null || director == null || performance == null)
            {
                Debug.LogWarning($"Dining performance or model is missing for {relative}.", this);
                return;
            }

            originals = GetComponentsInChildren<Renderer>(true);
            visibility = originals.Select(item => item.forceRenderingOff).ToArray();
            visual = Instantiate(model, transform, false);
            visual.name = relative + " · visual";
            if (relative == Relative.Sonya)
                MatchSonyaPerformancePaths();
            var target = new Dictionary<string, Transform>();
            foreach (Transform item in visual.GetComponentsInChildren<Transform>(true))
                target.TryAdd(item.name, item);

            if (!TryBind(target))
            {
                Debug.LogWarning($"Could not bind the appearance of {relative}; using the original.", this);
                Destroy(visual);
                visual = null;
                return;
            }

            // Preserve the old detailed dining performance on the new anatomical rig.
            // This one standing pose needs a slightly different forearm path around
            // the fitted torso; use actual limb lengths, never mesh scale.
            if(relative==Relative.Sonya && target.ContainsKey("RightBreast"))
            {
                sonyaRightShoulder=target["RightArm"]; sonyaRightElbow=target["RightForeArm"];
                sonyaRightWrist=target["RightHand"]; sonyaLeftShoulder=target["LeftArm"];
                sonyaLeftElbow=target["LeftForeArm"];sonyaLeftWrist=target["LeftHand"];sonyaHips=target["Hips"];
            }
            performer = visual.GetComponent<Animator>();
            if (performer == null)
                performer = visual.AddComponent<Animator>();
            performer.applyRootMotion = false;
            performer.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            director.SetGenericBinding(performance, performer);
            director.RebindPlayableGraphOutputs();
            foreach (SkinnedMeshRenderer item in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                item.updateWhenOffscreen = true;
            foreach (Renderer item in originals)
                item.forceRenderingOff = true;

            SyncFace();
        }

        private void MatchSonyaPerformancePaths()
        {
            // The portrait FBX kept the same bones but removed the Sonya node.
            // The authored dining clip addresses Sonya/Sonya_Rig/Root/... .
            // Restore that path outside the import so its skin and internal armature
            // stay intact. The wrapper's Animator plays the generic transform clip.
            Transform portrait=visual.transform;
            if (portrait.Find("Sonya/Sonya_Rig") != null || portrait.Find("Sonya_Rig") == null)
                return;
            var wrapper=new GameObject(visual.name) { layer=visual.layer };
            wrapper.transform.SetParent(portrait.parent,false);
            wrapper.transform.SetLocalPositionAndRotation(portrait.localPosition,portrait.localRotation);
            wrapper.transform.localScale=portrait.localScale;
            portrait.SetParent(wrapper.transform,false);
            portrait.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            portrait.localScale=Vector3.one;
            portrait.name="Sonya";
            if (portrait.TryGetComponent(out Animator importedAnimator))
                importedAnimator.enabled=false;
            visual=wrapper;
        }

        private bool TryBind(Dictionary<string, Transform> target)
        {
            sourceJaw = transform.Find("Head/Jaw");
            if (sourceJaw == null || !target.TryGetValue("Head", out targetHead) ||
                !target.TryGetValue("Jaw", out targetJaw) ||
                !target.TryGetValue("LeftUpLeg", out var leftHip) || !target.TryGetValue("RightUpLeg", out var rightHip) ||
                !target.TryGetValue("LeftFoot", out var leftFoot) || !target.TryGetValue("LeftToeBase", out var leftToe) ||
                !target.TryGetValue("RightFoot", out var rightFoot) || !target.TryGetValue("RightToeBase", out var rightToe))
                return false;

            // The authored actor faces along local -Z.
            var toe = transform.InverseTransformVector(leftToe.position - leftFoot.position + rightToe.position - rightFoot.position);
            toe.y = 0f;
            if (toe.sqrMagnitude < .00001f)
                return false;
            // Turning around must keep the rig upright even when its forward axis is exactly opposite.
            float yaw = Vector3.SignedAngle(toe, Vector3.back, Vector3.up);
            visual.transform.localRotation = Quaternion.AngleAxis(yaw, Vector3.up) * visual.transform.localRotation;
            var hip = transform.InverseTransformPoint((leftHip.position + rightHip.position) * .5f);
            if (hip.y < .5f || hip.y > 1.3f)
                return false;
            // Keep the seat and floor at the authored height, without changing actor or camera keys.
            float scale = .862f / hip.y;
            visual.transform.localScale *= scale;
            visual.transform.localPosition += new Vector3(-hip.x * scale, 0f, .015f - hip.z * scale);

            // The performance clip animates the neck, head and eyes. Only speech comes from the proxy.
            jawAxisInHead = targetHead.InverseTransformDirection(transform.right);
            jawBind = targetJaw.localRotation;

            var renderers = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var shapes = new List<(SkinnedMeshRenderer renderer, int shape)>();
            foreach (var renderer in renderers)
            {
                Mesh mesh = renderer.sharedMesh;
                if (mesh == null)
                    continue;
                for (int i = 0; i < mesh.blendShapeCount; ++i)
                {
                    string name = mesh.GetBlendShapeName(i);
                    if (name == "MouthOpen" || name.EndsWith(".MouthOpen", StringComparison.Ordinal))
                        shapes.Add((renderer, i));
                }
            }
            mouthShapes = shapes.ToArray();
            return renderers.Length > 0;
        }

        private void LateUpdate()
        {
            if (performer != null)
            {
                KeepSonyaForearmClear();
                SyncFace();
            }
        }

        private void KeepSonyaForearmClear()
        {
            if(!sonyaRightShoulder||!director)return;
            var joints=new[]{sonyaRightShoulder,sonyaRightElbow,sonyaRightWrist,sonyaLeftShoulder,sonyaLeftElbow,sonyaLeftWrist};
            // Restore only the correction we own; the Timeline remains authoritative.
            if(sonyaClearanceApplied)
                for(int i=0;i<joints.Length;i++)
                    if(Quaternion.Angle(joints[i].localRotation,sonyaArmCorrected[i])<.001f)
                        joints[i].localRotation=sonyaArmSource[i];
            sonyaClearanceApplied=false;
            float original=(float)FamilyPortrait.Cinematics.IntroStoryTime.ToOriginal(director.time);
            float rise=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(43.85f,44.38f,original));
            float settle=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(46.95f,47.75f,original));
            float weight=rise*settle;
            if(weight<.0001f)return;
            for(int i=0;i<joints.Length;i++)sonyaArmSource[i]=joints[i].localRotation;
            Vector3 right=(sonyaRightShoulder.position-sonyaLeftShoulder.position).normalized;
            Vector3 torsoUp=((sonyaRightShoulder.position+sonyaLeftShoulder.position)*.5f-sonyaHips.position).normalized;
            Vector3 front=Vector3.Cross(right,torsoUp).normalized;
            for(int side=0;side<2;side++)
            {
                int i=side*3;
                var shoulder=joints[i];var forearm=joints[i+1];var hand=joints[i+2];
                Vector3 start=shoulder.position,elbow=forearm.position,wrist=hand.position;
                Vector3 outside=side==0?right:-right;
                Quaternion palm=hand.rotation;
                float upper=Vector3.Distance(start,elbow),lower=Vector3.Distance(elbow,wrist);
                // A gentle abduction/forward offset keeps the thicker new sleeve
                // clear without solving a singular elbow triangle during the flash.
                float sign=side==0?1f:-1f;
                shoulder.rotation=Quaternion.AngleAxis(sign*11f*weight,front)*
                    Quaternion.AngleAxis(-7f*weight,right)*shoulder.rotation;
                hand.rotation=palm;
            }
            for(int i=0;i<joints.Length;i++)sonyaArmCorrected[i]=joints[i].localRotation;
            sonyaClearanceApplied=true;
        }
        private void SyncFace()
        {
            if (sourceJaw != null)
            {
                float pitch = Mathf.DeltaAngle(0f, sourceJaw.localEulerAngles.x);
                if (mouthShapes.Length > 0)
                {
                    // The proxy jaw still carries the authored 25 Hz speech envelope.
                    // Use the sculpt for visible lip separation; the separate jaw
                    // rotation follows at the same strength for the lower teeth.
                    float opening = Mathf.InverseLerp(.25f, AuthoredSpeechPitch, -pitch);
                    foreach (var (renderer, shape) in mouthShapes)
                        renderer.SetBlendShapeWeight(shape, 100f * opening);
                    pitch = -FullSpeechJawPitch * opening;
                }
                targetJaw.rotation = Quaternion.AngleAxis(pitch, targetHead.TransformDirection(jawAxisInHead)) *
                    (targetJaw.parent.rotation * jawBind);
            }
        }

        private void OnDestroy()
        {
            if (visual == null || performer == null)
                return;
            if (director != null && director.GetGenericBinding(performance) == performer)
                director.ClearGenericBinding(performance);
            for (int i = 0; i < originals.Length; i++)
                if (originals[i] != null)
                    originals[i].forceRenderingOff = visibility[i];
            Destroy(visual);
        }
    }
}
