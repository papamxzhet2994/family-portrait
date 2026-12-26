using FamilyPortrait.Core;
using FamilyPortrait.Environment;
using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Childhood
{
    // One visual for all six arena exits. The serialized marker still owns the
    // interaction radius, defeated state, checkpoints and progression.
    [DisallowMultipleComponent]
    internal sealed class MemoryExitPresentation : MonoBehaviour
    {
        internal const string ResourceKey = "MemoryExit/ProjectorAssembly";
        private const string FrameFolder = "MemoryExit/Frames/";
        private const string ChildhoodStill = "floor-transition-family-portrait";
        private const string SchoolStill = "floor-transition-first-day";
        private static readonly int MainTex = Shader.PropertyToID("_MainTex");
        private static readonly int ImageAspect = Shader.PropertyToID("_ImageAspect");
        private static readonly int Glow = Shader.PropertyToID("_Glow");
        private static readonly int Intensity = Shader.PropertyToID("_Intensity");
        private static readonly int ObjectToBeam = Shader.PropertyToID("_ObjectToBeam");
        private static readonly int Age = Shader.PropertyToID("_Age");
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static GameObject model;

        private Renderer display, beam, lens;
        private Transform reelLeft, reelRight;
        private Vector3 leftAxis, rightAxis;
        private MaterialPropertyBlock displayBlock, beamBlock, lensBlock;
        private Light projectionLight, bounce;
        private Texture2D picture;
        private float age, transitionAge, approach, motion;
        private bool entering;
        internal BossEncounter Encounter { private get; set; }

        internal static MemoryExitPresentation Install(GameObject marker, bool schoolMemory)
        {
            if (marker == null) return null;
            if (marker.TryGetComponent(out MemoryExitPresentation existing)) return existing;
            if (!model) model = Resources.Load<GameObject>(ResourceKey);
            if (!model)
            {
                Debug.LogWarning("Memory exit artwork missing; keeping the original arena exit.", marker);
                return null;
            }

            // Do not touch the serialized fallback until the new renderers exist.
            int legacyChildren = marker.transform.childCount;
            var instance = Instantiate(model, marker.transform, false);
            instance.name = "Memory projector and cloth screen";
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            var display = Find(instance, "MemoryScreen", "MemoryExitProjection");
            var beam = Find(instance, "ProjectorBeam", "MemoryExitBeam");
            var lens = Find(instance, "ProjectorLens", "MemoryExitLens");
            if (!display || !beam || !lens)
            {
                instance.SetActive(false);
                if (Application.isPlaying) Destroy(instance);
                else DestroyImmediate(instance);
                Debug.LogWarning("Memory exit renderers missing; keeping the original arena exit.", marker);
                return null;
            }
            // All six encounter roots share room-local coordinates: x=0 on the
            // central axis, z>0 toward the upper wall. Keep a clear strip behind
            // the screen so an entrance on that wall remains approachable.
            Vector3 oldPosition = marker.transform.localPosition;
            marker.transform.localPosition = new Vector3(0f, oldPosition.y, 3.25f);
            FaceGameplayCamera(instance.transform, display, lens);
            // The marker is inactive when the encounter installs its art.
            // Only its legacy visual children are hidden; interaction follows the moved anchor.
            for (int i = 0; i < legacyChildren; i++)
                marker.transform.GetChild(i).gameObject.SetActive(false);

            marker.name = "Проектор воспоминаний · выход";
            var result = marker.AddComponent<MemoryExitPresentation>();
            result.display = display;
            result.beam = beam;
            result.lens = lens;
            result.reelLeft = FindPart(instance, "FilmReelLeft");
            result.reelRight = FindPart(instance, "FilmReelRight");
            result.leftAxis = Axle(result.reelLeft);
            result.rightAxis = Axle(result.reelRight);
            result.displayBlock = new MaterialPropertyBlock();
            result.beamBlock = new MaterialPropertyBlock();
            result.lensBlock = new MaterialPropertyBlock();
            result.picture = Resources.Load<Texture2D>(FrameFolder + (schoolMemory ? SchoolStill : ChildhoodStill));
            result.beam.shadowCastingMode = ShadowCastingMode.Off;
            result.beam.receiveShadows = false;
            result.display.shadowCastingMode = ShadowCastingMode.Off;
            result.MakeLights();
            result.Apply(0f);
            return result;
        }

        private static Renderer Find(GameObject root, string objectName, string materialName)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                if (renderer.name == objectName ||
                    renderer.sharedMaterial != null && renderer.sharedMaterial.name == materialName)
                    return renderer;
            return null;
        }

        private static Transform FindPart(GameObject root, string name)
        {
            foreach (Transform part in root.GetComponentsInChildren<Transform>(true))
                if (part.name == name) return part;
            return null;
        }

        private static Vector3 Axle(Transform reel)
        {
            if (!reel) return Vector3.zero;
            Vector3 size = reel.GetComponent<MeshFilter>().sharedMesh.bounds.size;
            return size.x < size.y && size.x < size.z ? Vector3.right :
                size.y < size.z ? Vector3.up : Vector3.forward;
        }

        private static Vector3 Centre(Renderer renderer)
        {
            if (renderer.TryGetComponent(out MeshFilter mesh) && mesh.sharedMesh != null)
                return renderer.transform.TransformPoint(mesh.sharedMesh.bounds.center);
            return renderer.bounds.center;
        }

        // The FBX importer can change handedness/axis conventions. Derive the
        // projection side from the thin dimension of the screen and its actual
        // lens instead of assuming that Blender forward equals Unity forward.
        internal static Vector3 ScreenFront(Renderer screen, Renderer projectorLens)
        {
            var mesh = screen.GetComponent<MeshFilter>();
            if (mesh == null || mesh.sharedMesh == null) return Vector3.zero;
            Vector3 size = mesh.sharedMesh.bounds.size;
            Vector3 axis = size.x <= size.y && size.x <= size.z ? Vector3.right :
                size.y <= size.z ? Vector3.up : Vector3.forward;
            Vector3 front = screen.transform.TransformDirection(axis);
            Vector3 towardsLens = Centre(projectorLens) - Centre(screen);
            if (Vector3.Dot(front, towardsLens) < 0f) front = -front;
            return Vector3.ProjectOnPlane(front, Vector3.up).normalized;
        }

        internal static void FaceGameplayCamera(Transform assembly, Renderer screen, Renderer projectorLens)
        {
            // RoomCameraFrame's normal gameplay camera has yaw zero and sits
            // on the negative-Z side. A small inward turn gives the projector
            // depth while leaving the image legible, without changing the
            // interaction radius or the footprint of the assembly.
            Vector3 front = ScreenFront(screen, projectorLens);
            if (front.sqrMagnitude < .01f) return;
            Vector3 target = Quaternion.Euler(0f, 10f, 0f) * Vector3.back;
            assembly.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(front, target, Vector3.up),
                Vector3.up) * assembly.rotation;
        }

        internal Vector3 GuidanceAnchor => display != null ? Centre(display) : transform.position;

        // The stand is offset from the old marker. A player approaching its
        // controls from below should be able to stop in front of the table.
        internal bool BesideProjector(Transform actor) => reelLeft && reelRight &&
            RunPickup.Within(actor, (reelLeft.position + reelRight.position) * .5f, .92f);

        private void MakeLights()
        {
            Vector3 from = Centre(lens), to = Centre(display);
            Vector3 ray = to - from;
            if (ray.sqrMagnitude < .01f) return;
            // Match the corners of the inclined canvas in build.py. Keep the
            // mapping local so moving a generated room cannot detach the beam.
            Vector3 front = ScreenFront(display, lens);
            Vector3 right = Vector3.Cross(front, Vector3.up);
            Vector3 up = (Vector3.up - front * .29f) * .69f;
            var basis = new Matrix4x4(right, up, ray, new Vector4(from.x, from.y, from.z, 1));
            beamBlock.SetMatrix(ObjectToBeam, basis.inverse * beam.localToWorldMatrix);

            // The screen and shaft shade themselves. Spend the two local
            // lights on the floor, Adam and the silhouette of the machine.
            Vector3 foot = transform.position + Vector3.back * .72f;
            projectionLight = NewLight("Свет с полотна", to + Vector3.up * .35f, LightType.Spot);
            projectionLight.transform.rotation = Quaternion.LookRotation(foot - projectionLight.transform.position);
            projectionLight.spotAngle = 87f;
            projectionLight.innerSpotAngle = 32f;
            projectionLight.range = 4.65f;
            bounce = NewLight("Свет лампы на катушках", from + Vector3.up * .89f + front * 1.12f, LightType.Point);
            bounce.color = new Color(1f, .66f, .32f);
            bounce.range = 2.35f;
        }

        private Light NewLight(string caption, Vector3 position, LightType type)
        {
            var node = new GameObject(caption);
            node.transform.SetParent(transform, false);
            node.transform.position = position;
            var light = node.AddComponent<Light>();
            light.type = type;
            light.color = new Color(1f, .76f, .43f);
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            return light;
        }

        private void OnEnable()
        {
            age = transitionAge = approach = motion = 0f;
            entering = false;
            if (display != null) Apply(AccessibilitySettings.EffectsIntensity < .01f ? 1f : 0f);
        }

        private void Update()
        {
            if (display == null || Time.deltaTime <= 0f) return;
            age += Time.deltaTime;
            if (entering) transitionAge += Time.deltaTime;
            float intensity = AccessibilitySettings.EffectsIntensity;
            motion += Time.deltaTime * intensity;
            bool near = Encounter != null && Encounter.NearExit;
            approach = Mathf.MoveTowards(approach, near ? 1f : 0f, Time.deltaTime * 3.5f);
            float warm = Mathf.Lerp(1f, Mathf.SmoothStep(0f, 1f, age / .58f), intensity);
            float settle = 1f - Mathf.SmoothStep(0f, 1f, (age - .58f) / .95f);
            float gentle = Mathf.Sin(age * 2.15f) * .065f * (1f - approach);
            float bloom = entering ? .45f * Mathf.SmoothStep(0f, 1f, transitionAge / .45f) : 0f;
            float spin = Time.deltaTime * (entering ? 128f : 46f + 32f * approach) * warm * intensity;
            if (reelLeft) reelLeft.Rotate(leftAxis, spin, Space.Self);
            if (reelRight) reelRight.Rotate(rightAxis, spin * 1.45f, Space.Self);
            Apply(warm * (1f + intensity * (settle * .36f + gentle + approach * .28f + bloom)));
        }

        private void Apply(float strength)
        {
            if (!display || displayBlock == null) return;
            if (picture)
            {
                displayBlock.SetTexture(MainTex, picture);
                displayBlock.SetFloat(ImageAspect, picture.width / (float)picture.height);
            }
            displayBlock.SetFloat(Glow, strength);
            display.SetPropertyBlock(displayBlock);

            beamBlock.SetFloat(Intensity, strength);
            beamBlock.SetFloat(Age, motion);
            beam.SetPropertyBlock(beamBlock);
            lensBlock.SetColor(Emission, new Color(5f, 2.65f, .82f) * strength);
            lens.SetPropertyBlock(lensBlock);

            if (projectionLight) projectionLight.intensity = 7.5f * strength;
            if (bounce) bounce.intensity = .96f * strength;
        }

        // Called only after LoadChapter has synchronously accepted the checkpoint.
        // The existing .65-second outgoing curtain stays responsible for timing.
        internal void EnterMemory(RoomCameraFrame frame, FloorTransitionCatalog.Entry cinematic)
        {
            if (!display) return;
            if (cinematic != null)
            {
                var next = Resources.Load<Texture2D>(FrameFolder + cinematic.Id);
                if (next != null) picture = next;
            }
            entering = true;
            transitionAge = 0f;
            Apply(1f + .28f * approach * AccessibilitySettings.EffectsIntensity);
            if (frame == null || AccessibilitySettings.EffectsIntensity < .01f)
                return;
            // A small push into the very frame which the existing movie will open on.
            // No additional wait, actor lock, sound, save, or transition sequence.
            frame.FrameRoom(new Bounds(Centre(display), new Vector3(2.15f, 1.49f, .42f)),
                .1f, false, false, 18f);
        }
    }
}
