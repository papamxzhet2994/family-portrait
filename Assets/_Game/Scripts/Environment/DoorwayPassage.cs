using System.Collections.Generic;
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
        private readonly List<Renderer> duplicateRenderers = new();
        private readonly List<bool> rendererWasHidden = new();

        internal Vector3 CrossingPoint { get; private set; }
        internal Vector3 StartPivot { get; private set; }
        internal Quaternion StartAngle { get; private set; }
        internal float StartSize { get; private set; }

        internal DoorwayPassage(Camera camera, Transform actor)
        {
            this.camera = camera;
            this.actor = actor;
        }

        internal void Begin(Transform room, Vector3 join, Vector3 departure, float distance,
            RoomOpening exitOpening, RoomOpening entryOpening)
        {
            Finish();
            outgoing = room;
            // Each shell owns a doorway in the standalone view. After joining,
            // render only the destination's assembly and omit the opaque stop;
            // drawing both creates coincident frames, sills and duplicate leaves.
            bool hasExit = exitOpening && exitOpening.HasDoor;
            bool hasEntry = entryOpening && entryOpening.HasDoor;
            if (hasExit && hasEntry)
            {
                duplicateRenderers.AddRange(exitOpening.JoinedDoorwayRenderers());
                duplicateRenderers.AddRange(entryOpening.PassageEndRenderers());
            }
            else if (hasExit || hasEntry)
            {
                // The authored bedroom has no RoomOpening component. Its film
                // leaf already stays hidden; the generated side supplies the
                // only physical door. Remove just that side's opaque stop.
                duplicateRenderers.AddRange((hasExit ? exitOpening : entryOpening).PassageEndRenderers());
            }
            roomDelta = join;
            CrossingPoint = departure + join;
            stride = CrossingPoint - actor.position;
            StartPivot = camera.transform.position + camera.transform.forward * distance + join;
            StartAngle = camera.transform.rotation;
            StartSize = camera.orthographicSize;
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
            rendererWasHidden.Clear();
            foreach (Renderer item in duplicateRenderers)
            {
                rendererWasHidden.Add(!item || item.forceRenderingOff);
                if (item) item.forceRenderingOff = true;
            }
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
            for (int i = 0; i < duplicateRenderers.Count; i++)
                if (duplicateRenderers[i])
                    duplicateRenderers[i].forceRenderingOff = rendererWasHidden[i];
            rendererWasHidden.Clear();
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
            duplicateRenderers.Clear();
        }
    }
}
