using System.Collections.Generic;
using FamilyPortrait.Environment;
using Unity.Profiling;
using UnityEngine;

namespace FamilyPortrait.Floors
{
    public sealed partial class FloorSession
    {
        private static readonly ProfilerMarker WarmRoomSample = new("FP.Floor.WarmEnvironment");
        private static readonly ProfilerMarker CloneEnvironmentSample = new("FP.Floor.CloneEnvironment");
        private static readonly ProfilerMarker ReuseEnvironmentSample = new("FP.Floor.ReuseEnvironment");
        private GameObject environmentWarmupRoot;
        private AsyncInstantiateOperation<GameObject> environmentWarmup;
        private FloorRoom warmingRoom, preparedRoom;
        private (RoomInstance instance, GameObject environment, List<RoomDoor> doors, string title) preparedShell;

        private void WarmEnvironment(FloorRoom room)
        {
            if (room == null) return;
            // Spend separate approach frames on the clone, dressing and navigation.
            // Rewards, enemies and visit state still belong to the actual crossing.
            if (room == preparedRoom)
            {
                // Storage gets a blocking crate during CreateRoom.
                if (preparedShell.instance.SpawnSpace == null &&
                    !room.Template.Identifier.StartsWith("storage-", System.StringComparison.Ordinal))
                {
                    using var grid = WarmRoomSample.Auto();
                    preparedShell.instance.SpawnSpace = BuildSpawnSpace(room, preparedShell.instance);
                }
                return;
            }
            if (room == warmingRoom)
            {
                if (environmentWarmup.isDone && Layout != null && room.Kind == RoomKind.Combat)
                {
                    using var shell = WarmRoomSample.Auto();
                    preparedShell = BuildRoomShell(room);
                    preparedRoom = room;
                }
                return;
            }
            // Do not repeatedly cancel a still-running clone if Adam moves between doors.
            if (environmentWarmup != null && !environmentWarmup.isDone)
                return;

            GameObject prefab = room.Template.Environment;
            // Only project assets can safely defer serialization: a live source might be edited.
            if (!prefab || prefab.scene.IsValid())
                return;

            using var sample = WarmRoomSample.Auto();
            DiscardEnvironmentWarmup();
            if (!environmentWarmupRoot)
            {
                environmentWarmupRoot = new GameObject("Room environment preloader");
                environmentWarmupRoot.SetActive(false);
                environmentWarmupRoot.transform.SetParent(transform, false);
            }
            warmingRoom = room;
            environmentWarmup = InstantiateAsync(prefab, new InstantiateParameters
            {
                parent = environmentWarmupRoot.transform,
                worldSpace = false,
                originalImmutable = true
            }, default);
        }

        private GameObject InstantiateRoomEnvironment(FloorRoom room, Transform parent)
        {
            if (warmingRoom == room && environmentWarmup is { isDone: true } &&
                environmentWarmup.Result is { Length: 1 } ready && ready[0])
            {
                using var sample = ReuseEnvironmentSample.Auto();
                GameObject clone = ready[0];
                // Both roots are inactive, so no room scripts, lights or colliders run yet.
                environmentWarmup = null;
                warmingRoom = null;
                clone.transform.SetParent(parent, false);
                return clone;
            }

            // Do not stall at a door waiting for a speculative operation.
            DiscardEnvironmentWarmup();
            using (CloneEnvironmentSample.Auto())
                return Instantiate(room.Template.Environment, parent);
        }

        private void DiscardEnvironmentWarmup()
        {
            if (preparedRoom != null)
            {
                if (preparedShell.instance.Root) Destroy(preparedShell.instance.Root);
                preparedRoom = null;
                preparedShell = default;
            }
            if (environmentWarmup == null)
                return;
            if (!environmentWarmup.isDone)
                environmentWarmup.Cancel();
            else if (environmentWarmup.Result is { Length: 1 } ready && ready[0])
                Destroy(ready[0]);
            environmentWarmup = null;
            warmingRoom = null;
        }
    }
}
