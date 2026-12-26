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
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static GameObject model;

        private Renderer display, beam, lens;
        private Transform reelLeft, reelRight;
        private MaterialPropertyBlock displayBlock, beamBlock, lensBlock;
        private Light projectionLight, bounce;
        private Texture2D picture;
        private float age, transitionAge;
        private bool entering;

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

        internal Vector3 GuidanceAnchor => display != null ? Centre(display) + Vector3.up * .74f :
            transform.position + Vector3.up * 2f;

        private void MakeLights()
        {
            Vector3 from = Centre(lens), to = Centre(display);
            Vector3 ray = to - from;
            if (ray.sqrMagnitude < .01f) return;
            projectionLight = NewLight("Лампа проектора", from + ray.normalized * .035f, LightType.Spot);
            projectionLight.transform.rotation = Quaternion.LookRotation(ray);
            projectionLight.spotAngle = 65f;
            projectionLight.innerSpotAngle = 39f;
            projectionLight.range = ray.magnitude + .28f;
            bounce = NewLight("Отражённый свет экрана", to - ray.normalized * .43f, LightType.Point);
            bounce.range = 2.45f;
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
            age = transitionAge = 0f;
            entering = false;
            if (display != null) Apply(AccessibilitySettings.EffectsIntensity < .01f ? 1f : 0f);
        }

        private void Update()
        {
            if (display == null || Time.deltaTime <= 0f) return;
            age += Time.deltaTime;
            if (entering) transitionAge += Time.deltaTime;
            float intensity = AccessibilitySettings.EffectsIntensity;
            float warm = intensity < .01f ? 1f : Mathf.SmoothStep(0f, 1f, age / .55f);
            // Slow lamp warming, no strobing or screen shake. Reuse the
            // existing accessibility setting to suppress decorative variation.
            float gentle = 1f + Mathf.Sin(age * 1.7f) * .018f * intensity;
            float bloom = entering ? .23f * Mathf.SmoothStep(0f, 1f, transitionAge / .55f) * intensity : 0f;
            // Each spool is a real articulated mesh with its origin at the hub.
            float spin = Time.deltaTime * (entering ? 72f : 34f) * warm * intensity;
            if (reelLeft) reelLeft.Rotate(Vector3.up, spin, Space.World);
            if (reelRight) reelRight.Rotate(Vector3.up, -spin * .78f, Space.World);
            Apply(warm * gentle + bloom);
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

            beamBlock.SetFloat(Intensity, .12f * strength);
            beam.SetPropertyBlock(beamBlock);
            lensBlock.SetColor(Emission, new Color(.8f, .42f, .12f) * strength);
            lens.SetPropertyBlock(lensBlock);

            if (projectionLight) projectionLight.intensity = 2.5f * strength;
            if (bounce) bounce.intensity = 1.65f * strength;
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
            Apply(1f);
            if (frame == null || AccessibilitySettings.EffectsIntensity < .01f)
                return;
            // A small push into the very frame which the existing movie will open on.
            // No additional wait, actor lock, sound, save, or transition sequence.
            frame.FrameRoom(new Bounds(Centre(display), new Vector3(1.63f, 1.12f, .12f)),
                .1f, false, false, 18f);
        }
    }
}
