using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using FamilyPortrait.Enemies;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed class Stage02Room : MonoBehaviour
    {
        public enum Progress { Unvisited, Active, Cleared }

        [SerializeField] private string title;
        [SerializeField] private Vector3 size = new(6f, 3f, 4f);
        [SerializeField] private Vector3 focusOffset;
        [SerializeField] private Vector2 entranceX;
        [SerializeField, Min(.25f)] private float cameraPadding = .45f;
        [SerializeField] private RoomDoor[] doors;
        [SerializeField] private Stage02Enemy[] enemies;
        [SerializeField] private GameObject reward;

        public string Title => title;
        public bool HasCombat => Boss != null || enemies.Length > 0;
        public BigMouthEncounter Boss { get; private set; }
        internal bool TrackPlayerWithCamera { get; private set; }
        public float CameraPadding => cameraPadding;
        public Bounds CameraBounds => new(transform.position + focusOffset, size);
        public Progress State { get; private set; }
        public int Remaining { get; private set; }
        public event System.Action<Stage02Room> Cleared;
        private ProjectilePool projectiles;
        private ChildhoodElectricalFault[] electricalFaults = System.Array.Empty<ChildhoodElectricalFault>();
        private int contentSeed;

        private void Awake()
        {
            foreach (Stage02Enemy enemy in enemies)
                enemy.Defeated += EnemyDefeated;
            if (Boss != null)
                Boss.Completed += CompleteCombat;
            if (reward != null)
                reward.SetActive(false);
        }

        private void OnDestroy()
        {
            foreach (Stage02Enemy enemy in enemies)
                if (enemy != null)
                    enemy.Defeated -= EnemyDefeated;
            if (Boss != null)
                Boss.Completed -= CompleteCombat;
        }

        internal void ConfigureFloorRoom(string roomTitle, Vector2 dimensions, RoomDoor[] gates, Stage02Enemy[] roster,
            BigMouthEncounter encounter = null, ProjectilePool shots = null, int seed = 0)
        {
            title = roomTitle;
            size = new Vector3(dimensions.x, encounter != null ? 3.75f : 3f, dimensions.y);
            focusOffset = Vector3.up;
            TrackPlayerWithCamera = true;
            doors = gates;
            enemies = roster;
            Boss = encounter;
            electricalFaults = encounter == null ? GetComponentsInChildren<ChildhoodElectricalFault>(true) :
                System.Array.Empty<ChildhoodElectricalFault>();
            projectiles = shots;
            contentSeed = seed;
        }

        public void SetDoors(params RoomDoor[] roomDoors) => doors = roomDoors;

        public bool Contains(Vector3 point)
        {
            var local = point - transform.position;
            return point.x >= entranceX.x && point.x <= entranceX.y && Mathf.Abs(local.z) <= size.z * .5f;
        }

        public bool Enter(Transform actor)
        {
            if (State != Progress.Unvisited)
                return false;
            Remaining = Boss != null ? 1 : enemies.Length;
            if (Remaining == 0)
            {
                State = Progress.Cleared;
                return true;
            }

            State = Progress.Active;
            Doors(DoorState.Blocked);
            if (Boss != null)
                Boss.Begin(actor, projectiles, CameraBounds, contentSeed);
            foreach (Stage02Enemy enemy in enemies)
                enemy.Activate(actor);
            foreach (var fault in electricalFaults)
                fault.Begin(actor, enemies);
            return true;
        }

        private void EnemyDefeated(Stage02Enemy enemy)
        {
            if (State != Progress.Active)
                return;
            Remaining = Mathf.Max(0, Remaining - 1);
            if (Remaining == 0)
                CompleteCombat();
        }

        private void CompleteCombat()
        {
            Remaining = 0;
            State = Progress.Cleared;
            foreach (var fault in electricalFaults)
                fault.Stop();
            Doors(DoorState.Open);
            if (reward != null)
                reward.SetActive(true);
            Cleared?.Invoke(this);
        }

        private void Doors(DoorState next)
        {
            foreach (var door in doors)
            {
                if (door == null || door.State == next)
                    continue;
                door.SetState(next, Stage02Audio.Active == null);
                Stage02Audio.Active?.PlayDoor(door.transform.position, next == DoorState.Blocked);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(.8f, .63f, .37f, .6f);
            Gizmos.DrawWireCube(transform.position, size);
        }
    }
}
