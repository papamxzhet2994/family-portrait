using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using FamilyPortrait.Progression;
using FamilyPortrait.Enemies;
using FamilyPortrait.Floors;
using FamilyPortrait.Environment;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed partial class Stage02Room : MonoBehaviour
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
        public bool HasCombat => Boss != null || enemies.Length > 0 || waves != null;
        public BossEncounter Boss { get; private set; }
        internal System.ReadOnlySpan<Stage02Enemy> CameraSubjects =>
            State == Progress.Active ? enemies : System.Array.Empty<Stage02Enemy>();
        internal bool TrackPlayerWithCamera { get; private set; }
        internal bool HasRangedThreats { get; private set; }
        public float CameraPadding => cameraPadding;
        public Bounds CameraBounds => new(transform.position + focusOffset, size);
        // Generated arenas keep taller encounter bounds for boss gameplay.
        // The playable camera uses the same authored height as any regular room.
        internal Bounds GameplayCameraBounds => new(transform.position + focusOffset,
            TrackPlayerWithCamera ? new Vector3(size.x, 3f, size.z) : size);
        public Progress State { get; private set; }
        public int Remaining { get; private set; }
        public bool ChallengePending => bell != null && State == Progress.Unvisited;
        public int ChallengeWave { get; private set; }
        public bool BetweenWaves => nextWaveAt >= 0f;
        internal bool AmbushPending => BetweenWaves && ChallengeWave == 0;
        internal bool IsChallenge => bell != null;
        internal EncounterStyle StyleOfEncounter { get; private set; }
        internal int WaveCount => waves?.Length ?? 0;
        internal event System.Action<int> ChallengeWaveStarted;
        private System.Func<Stage02Enemy, Stage02Enemy[], Stage02Enemy[]> splitChildren;
        private System.Action<Stage02Enemy[]> refreshCrowd;
        private Transform combatTarget;

        // Two broad, shadowless side fills for the approved school pilot rooms.
        // Bit 7 is reserved locally; keep the other rendering layer bits on
        // enemy bodies so the window and Adam's existing fill still affect them.
        internal const uint ReadingRoomEnemyLayer = 1u << 7;
        private Light readingRoomEnemyLight;
        internal bool UsesSchoolPilotLook { get; private set; }

        internal void ConfigureReadingRoomEnemyLight(string templateId)
        {
            UsesSchoolPilotLook = RoomLightRig.UsesSchoolPilotLook(templateId);
            if (!UsesSchoolPilotLook || readingRoomEnemyLight)
                return;
            Vector3 scale = new(Mathf.Max(1f, size.x / 16f), 1f, Mathf.Max(1f, size.z / 12f));
            var target = new Vector3(0f, .85f, 0f);

            Light SideFill(string label, Vector3 standard, float power)
            {
                var node = new GameObject(label);
                node.transform.SetParent(transform, false);
                Vector3 from = Vector3.Scale(standard, scale);
                float ratio = (target - from).magnitude / (target - standard).magnitude;
                node.transform.SetLocalPositionAndRotation(from, Quaternion.LookRotation(target - from));
                var light = node.AddComponent<Light>();
                light.type = LightType.Spot;
                light.color = new Color(.56f, .75f, 1f);
                light.intensity = power * ratio * ratio;
                light.range = 22f * Mathf.Max(scale.x, scale.z);
                light.spotAngle = 116f;
                light.innerSpotAngle = 100f;
                light.shadows = LightShadows.None;
                light.GetUniversalAdditionalLightData().renderingLayers = ReadingRoomEnemyLayer;
                return light;
            }

            // Preserve the approved left key and balance the far/right enemy with a
            // weaker opposing fill. Both are body-only, never an aura or floor wash.
            string prefix = templateId == "school1-reading-room" ? "Reading hall" : "School pilot";
            readingRoomEnemyLight = SideFill(prefix + " enemy rim", new(-4.2f, 5.6f, -4.8f), 160f);
            SideFill(prefix + " enemy counter-rim", new(4.2f, 5.6f, -4.8f), 82f);
        }

        private void ActivateRoomEnemy(Stage02Enemy enemy, Transform actor)
        {
            enemy.ActivateInRoom(actor);
            if (UsesSchoolPilotLook)
                enemy.UseSchoolAttackArt();
            if (readingRoomEnemyLight)
                enemy.AddReadingRoomLightLayer(ReadingRoomEnemyLayer);
        }

        internal void ConfigureSplitter(System.Func<Stage02Enemy, Stage02Enemy[], Stage02Enemy[]> spawn,
            System.Action<Stage02Enemy[]> crowd)
        {
            splitChildren = spawn;
            refreshCrowd = crowd;
        }

        private ChallengeBell bell;
        private Stage02Enemy[][] waves;
        private Health challenger;
        private float nextWaveAt = -1f;
        public event System.Action<Stage02Room> Cleared;
        private ProjectilePool projectiles;
        private ChildhoodElectricalFault[] electricalFaults = System.Array.Empty<ChildhoodElectricalFault>();
        private int contentSeed;
        private float ambushDelay, waveDelay = 1.6f, attackGap, attackAvailableAt;
        private System.Func<Stage02Enemy[], Transform, Stage02Enemy[]> relocateWave;
        private System.Predicate<Transform> singleChallengePlacement;
        private bool mirroredCrossfire;
        private System.Func<bool> enemyOpeningGate;
        internal void SetEnemyOpeningGate(System.Func<bool> ready) => enemyOpeningGate = ready;
        internal bool EnemyActionsReady() => enemyOpeningGate == null || enemyOpeningGate();
        private Stage02Enemy currentAttacker, closeAttacker, rangedAttacker;
        private float closeAttackAt, rangedAttackAt, nextMixedAttackAt;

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
            environmentAmbushMarker?.Release();
        }

        internal void ConfigureFloorRoom(string roomTitle, Vector2 dimensions, RoomDoor[] gates, Stage02Enemy[] roster,
            BossEncounter encounter = null, ProjectilePool shots = null, int seed = 0)
        {
            title = roomTitle;
            size = new Vector3(dimensions.x, encounter != null ? 3.75f : 3f, dimensions.y);
            focusOffset = Vector3.up;
            TrackPlayerWithCamera = true;
            doors = gates;
            enemies = roster;
            foreach (var actor in roster)
                if (actor.CombatBackline)
                    HasRangedThreats = true;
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
            if (State != Progress.Unvisited || ChallengePending)
                return false;
            combatTarget = actor;
            if (!IsChallenge && waves != null)
            {
                challenger = actor.GetComponentInParent<Health>() ?? actor.GetComponentInChildren<Health>();
                State = Progress.Active;
                Doors(DoorState.Blocked);
                if (mirroredCrossfire)
                    Stage02Audio.Active?.PlayWhiteNoiseBurst(transform.position);
                if (ambushDelay > 0f)
                {
                    environmentAmbushArmed = environmentAmbushConfigured;
                    nextWaveAt = Time.time + (environmentAmbushArmed ? EnvironmentAmbushWait : ambushDelay);
                    if (environmentAmbushArmed)
                        BeginEnvironmentAmbushWait(actor);
                }
                else
                    StartWave(0);
                return true;
            }
            Remaining = Boss != null ? 1 : enemies.Length;
            if (Remaining == 0)
            {
                State = Progress.Cleared;
                return true;
            }

            State = Progress.Active;
            Doors(DoorState.Blocked);
            if (Boss != null)
            {
                ProfileProgress.EncounteredBoss(Boss.EncounterId);
                Boss.Begin(actor, projectiles, CameraBounds, contentSeed);
            }
            for (int i = 0; i < enemies.Length; i++)
            {
                Stage02Enemy enemy = enemies[i];
                if (Boss == null)
                    enemy.StageEntryApproach(actor.position, i);
                RecordEnemy(enemy, false);
                ActivateRoomEnemy(enemy, actor);
            }
            foreach (var fault in electricalFaults)
                fault.Begin(actor, enemies);
            return true;
        }

        internal void ConfigureFirstFloorPressure(Stage02Enemy[] roster)
        {
            foreach (var actor in roster)
                actor.EnableFirstFloorPressure();
        }

        internal void ConfigureEncounter(EncounterStyle style, Stage02Enemy[] roster, EncounterTuning tuning,
            System.Func<Stage02Enemy[], Transform, Stage02Enemy[]> relocate) =>
            ConfigureEncounterWaves(style, roster, tuning, relocate, 1);

        internal void ConfigureEncounterWaves(EncounterStyle style, Stage02Enemy[] roster, EncounterTuning tuning,
            System.Func<Stage02Enemy[], Transform, Stage02Enemy[]> relocate, int firstWaveSize)
        {
            StyleOfEncounter = roster.Length < 2 && style is EncounterStyle.Waves or EncounterStyle.Ambush ?
                EncounterStyle.Group : style;
            if (roster.Length == 0)
                return;
            attackGap = tuning.AttackGap;
            waveDelay = tuning.WaveDelay;
            relocateWave = relocate;
            for (int i = 0; i < roster.Length; i++)
            {
                roster[i].SetAttackPermission(TryCommitAttack);
                roster[i].ConfigureSecondFloorGroup(roster, i);
            }

            if (style == EncounterStyle.Waves && roster.Length >= 2)
            {
                int split = Mathf.Clamp(firstWaveSize, 1, roster.Length - 1);
                var first = new Stage02Enemy[split];
                var second = new Stage02Enemy[roster.Length - split];
                System.Array.Copy(roster, first, split);
                System.Array.Copy(roster, split, second, 0, second.Length);
                waves = new[] { first, second };
            }
            else if (style == EncounterStyle.Ambush && roster.Length >= 2)
            {
                ambushDelay = tuning.AmbushDelay;
                waves = new[] { roster };
            }
            else
                return;

            foreach (var actor in roster)
                actor.gameObject.SetActive(false);
            enemies = System.Array.Empty<Stage02Enemy>();
        }

        private bool TryCommitAttack(Stage02Enemy attacker)
        {
            if (!EnemyActionsReady())
                return false;
            if (attacker.UsesSecondFloorCombat || attacker.UsesFirstFloorPressure)
                return attacker.CombatBackline
                    ? TryCommitSecondFloorAttack(attacker, ref rangedAttacker, ref rangedAttackAt)
                    : TryCommitSecondFloorAttack(attacker, ref closeAttacker, ref closeAttackAt);

            if (currentAttacker != null && currentAttacker.isActiveAndEnabled &&
                currentAttacker.OccupiesAttackLane)
                return false;
            if (currentAttacker != null)
            {
                attackAvailableAt = currentAttacker.AttackEndedAt + attackGap;
                currentAttacker = null;
            }
            if (Time.time < attackAvailableAt)
                return false;
            currentAttacker = attacker;
            return true;
        }

        private bool TryCommitSecondFloorAttack(Stage02Enemy attacker, ref Stage02Enemy owner, ref float readyAt)
        {
            if (owner != null && owner.isActiveAndEnabled &&
                owner.OccupiesAttackLane)
                return false;

            float now = Time.time;
            if (owner != null)
            {
                // Measure from the end of the last attack. A lane that has been
                // empty for a while should never make a newly arrived enemy wait.
                readyAt = owner.AttackEndedAt + Mathf.Clamp(attackGap * .33f, .12f, .22f);
                owner = null;
            }

            // A melee move and a volley can overlap, but cannot start on the same beat.
            if (now < readyAt || now < nextMixedAttackAt)
                return false;
            owner = attacker;
            nextMixedAttackAt = now + .18f;
            return true;
        }

        internal void ConfigureChallenge(ChallengeBell switchBell, Stage02Enemy[][] challengeWaves)
        {
            bell = switchBell;
            waves = challengeWaves;
        }

        internal void SetChallengeWavePlacement(System.Func<Stage02Enemy[], Transform, Stage02Enemy[]> relocate)
            => relocateWave = relocate;

        // The curated second-floor fixture is one optional fight, not a renamed two-wave bell room.
        internal void ConfigureSingleChallenge(ChallengeBell switchBell, Stage02Enemy[] roster,
            EncounterTuning tuning, System.Predicate<Transform> placePair)
        {
            ConfigureEncounter(EncounterStyle.Group, roster, tuning, null);
            ConfigureChallenge(switchBell, new[] { roster });
            singleChallengePlacement = placePair;
        }

        internal void ConfigureMirroredCrossfire(Stage02Enemy[] roster, EncounterTuning tuning)
        {
            ConfigureEncounter(EncounterStyle.Group, roster, tuning, null);
            waves = new[] { roster };
            mirroredCrossfire = true;
        }

        internal bool CanStartChallenge(Transform actor) => ChallengePending && waves != null &&
            (singleChallengePlacement != null
                ? waves.Length == 1 && waves[0].Length == 2
                : waves.Length == 2 && waves[0].Length > 0 && waves[1].Length > 0) &&
            bell.CanReach(actor);

        internal bool StartChallenge(PlayerCombat player)
        {
            if (!CanStartChallenge(player.transform) || !player.CanControl ||
                singleChallengePlacement != null && !singleChallengePlacement(player.transform))
                return false;
            challenger = player.Health;
            State = Progress.Active;
            Doors(DoorState.Blocked);
            bell.Ring();
            StartWave(0);
            return true;
        }

        private void StartWave(int index)
        {
            nextWaveAt = -1f;
            HideEnvironmentAmbushWarning();
            foreach (var old in enemies)
                if (old != null)
                    old.Defeated -= EnemyDefeated;
            enemies = waves[index];
            ChallengeWave = index + 1;
            if (relocateWave != null && (IsChallenge || ambushDelay > 0f || index > 0))
                enemies = relocateWave(enemies, challenger.transform);
            Remaining = enemies.Length;
            currentAttacker = closeAttacker = rangedAttacker = null;
            attackAvailableAt = closeAttackAt = rangedAttackAt = nextMixedAttackAt = Time.time;
            if (Remaining == 0)
            {
                // A custom small room can be too crowded for a legal spawn. Do not
                // activate an actor at its unsafe authored point or skip a later wave.
                if (ChallengeWave < waves.Length)
                    nextWaveAt = Time.time + waveDelay;
                else
                    CompleteCombat();
                return;
            }
            for (int i = 0; i < enemies.Length; i++)
            {
                var enemy = enemies[i];
                if (index == 0 && !IsChallenge && ambushDelay <= 0f)
                    enemy.StageEntryApproach(challenger.transform.position, i);
                enemy.Defeated += EnemyDefeated;
                RecordEnemy(enemy, false);
                ActivateRoomEnemy(enemy, challenger.transform);
            }
            ChallengeWaveStarted?.Invoke(ChallengeWave);
        }

        private void Update()
        {
            if (nextWaveAt < 0f || Time.deltaTime <= 0f)
                return;
            if (challenger == null || challenger.IsDead)
            {
                HideEnvironmentAmbushWarning();
                return;
            }
            if (environmentAmbushArmed)
            {
                if (Time.time >= nextWaveAt || PassedEnvironmentAmbush())
                    NotifyEnvironmentInteraction();
            }
            else if (Time.time >= nextWaveAt)
                StartWave(ChallengeWave);
            DrawEnvironmentAmbushWarning();
        }

        private void EnemyDefeated(Stage02Enemy enemy)
        {
            if (State != Progress.Active)
                return;
            RecordEnemy(enemy, true);
            if (enemy.LeavesSplitChildren && splitChildren != null && combatTarget != null)
            {
                var spawned = splitChildren(enemy, enemies);
                if (spawned.Length > 0)
                {
                    int oldCount = enemies.Length;
                    System.Array.Resize(ref enemies, oldCount + spawned.Length);
                    spawned.CopyTo(enemies, oldCount);
                    Remaining += spawned.Length; // Claim the room before the parent releases its slot.
                    refreshCrowd?.Invoke(enemies);
                    for (int i = 0; i < spawned.Length; i++)
                    {
                        var child = spawned[i];
                        child.Defeated += EnemyDefeated;
                        child.SetAttackPermission(TryCommitAttack);
                        if (!child.IsSecondFloorMinor) child.EnableFirstFloorPressure();
                        child.StageEntryApproach(combatTarget.position, i);
                        ActivateRoomEnemy(child, combatTarget);
                    }
                }
            }
            Remaining = Mathf.Max(0, Remaining - 1);
            if (Remaining != 0)
                return;
            if (waves != null && ChallengeWave < waves.Length)
            {
                projectiles?.Clear(hostileOnly: true);
                nextWaveAt = Time.time + waveDelay;
                return;
            }
            CompleteCombat();
        }

        private static void RecordEnemy(Stage02Enemy enemy, bool defeated)
        {
            if (enemy.IsSplitterWhelp)
                return; // Children count for clearing the room, not as extra bestiary entries.
            if (defeated)
                ProfileProgress.Defeated(enemy.BaseBestiaryId);
            else
                ProfileProgress.Encountered(enemy.BaseBestiaryId);
            if (string.IsNullOrEmpty(enemy.VariantId))
                return;
            if (defeated)
                ProfileProgress.DefeatVariant(enemy.VariantId);
            else
                ProfileProgress.EncounterVariant(enemy.VariantId);
        }

        private void CompleteCombat()
        {
            Remaining = 0;
            State = Progress.Cleared;
            nextWaveAt = -1f;
            environmentAmbushArmed = false;
            HideEnvironmentAmbushWarning();
            foreach (var fault in electricalFaults)
                fault.Stop();
            Doors(DoorState.Open);
            if (reward != null)
                reward.SetActive(true);
            if (Boss?.Reward is RunPickup prize && prize.gameObject.activeInHierarchy)
            {
                RoomInteractionAccent.Emit(transform, prize.transform.position + Vector3.up * .06f,
                    RoomInteractionAccent.Kind.BossReward, 1.15f);
            }
            Cleared?.Invoke(this);
        }

        private void Doors(DoorState next)
        {
            foreach (var door in doors)
            {
                if (door == null || door.State == next)
                    continue;
                door.SetStateWithRoomCue(next);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(.8f, .63f, .37f, .6f);
            Gizmos.DrawWireCube(transform.position, size);
        }
    }
}
