using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    // Floor layout coordinates include empty space between cells. Join only the
    // rendered thresholds, leaving gameplay, navigation and saves in floor space.
    internal sealed class DoorwayPassage
    {
        private readonly Camera camera;
        private readonly Transform actor;
        private Transform outgoing;
        private Vector3 roomDelta, stride, roomRest;
        private Vector3[] childRest = System.Array.Empty<Vector3>();
        private bool posed;
        private float remaining;
        private int childCount;

        internal Vector3 CrossingPoint { get; private set; }
        internal Vector3 StartPivot { get; private set; }
        internal Quaternion StartAngle { get; private set; }
        internal float StartSize { get; private set; }

        internal DoorwayPassage(Camera camera, Transform actor)
        {
            this.camera = camera;
            this.actor = actor;
        }

        internal void Begin(Transform room, Vector3 join, Vector3 departure, float startSize, float distance)
        {
            Finish();
            outgoing = room;
            roomDelta = join;
            CrossingPoint = departure + join;
            stride = CrossingPoint - actor.position;
            StartPivot = camera.transform.position + camera.transform.forward * distance + join;
            StartAngle = camera.transform.rotation;
            StartSize = Mathf.Max(.2f, startSize);
            remaining = 1f;
            RenderPipelineManager.beginCameraRendering += Pose;
            RenderPipelineManager.endCameraRendering += Restore;
        }

        internal void Sample(float progress)
        {
            remaining = 1f - Mathf.SmoothStep(0f, 1f, progress);
            if (progress >= 1f) Finish();
        }

        private void Pose(ScriptableRenderContext context, Camera view)
        {
            if (view != camera || posed || !outgoing || !actor) return;
            roomRest = outgoing.localPosition;
            outgoing.position += roomDelta;
            // Shift the animated model, never the character controller or aim origin.
            childCount = actor.childCount;
            if (childRest.Length < childCount) childRest = new Vector3[childCount];
            Vector3 offset = actor.InverseTransformVector(stride * remaining);
            for (int i = 0; i < childCount; i++)
            {
                Transform part = actor.GetChild(i);
                childRest[i] = part.localPosition;
                part.localPosition += offset;
            }
            posed = true;
        }

        private void Restore(ScriptableRenderContext context, Camera view)
        {
            if (view != camera || !posed) return;
            if (outgoing) outgoing.localPosition = roomRest;
            if (actor)
                for (int i = 0; i < Mathf.Min(actor.childCount, childCount); i++)
                    actor.GetChild(i).localPosition = childRest[i];
            posed = false;
        }

        internal void Finish()
        {
            Restore(default, camera);
            RenderPipelineManager.beginCameraRendering -= Pose;
            RenderPipelineManager.endCameraRendering -= Restore;
            outgoing = null;
        }
    }
}
