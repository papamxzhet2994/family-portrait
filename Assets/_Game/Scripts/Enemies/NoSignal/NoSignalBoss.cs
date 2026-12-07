using System;
using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    [DisallowMultipleComponent, RequireComponent(typeof(Health), typeof(CharacterController))]
    public sealed class NoSignalBoss : MonoBehaviour
    {
        private enum State { Idle, Intro, Ready, Warn, Attack, Recover, Switching, Dying, Off }
        private static readonly int ColorId = Shader.PropertyToID("_EmissionColor");
        [SerializeField] private GameObject model;
        [SerializeField] private NoSignalCue cue;
        [SerializeField] private AudioClip tuning, staticCharge, broadcast, cable, powerOff;
        [SerializeField, Min(80f)] private float hitPoints = 208f;
        [SerializeField, Range(.55f, .9f)] private float dimmedPracticalLight = .73f;
        [SerializeField, Min(.4f)] private float cableWidth = .58f;

        private Health health;
        private Health target;
        private CharacterController body;
        private ProjectilePool shots;
        private Transform visual, cabinet, cableLeft, cableRight, screen, port;
        private Quaternion visualHeading, cabinetBind, cableLeftBind, cableRightBind;
        private Renderer screenSurface;
        private MaterialPropertyBlock screenState;
        private Light[] practical;
        private float[] practicalBase;
        private Rect usable, broadcastBounds;
        private Vector3 home, attackOrigin, facing, broadcastOrigin, recoveryTarget;
        private Vector2 cableEnd;
        private State state;
        private NoSignalAttack mode;
        private float started, due, dim = 1f, stageFloor, damageResponse;
        private int index, offset, emitted;
        private bool flip;

        public Health Health => health != null ? health : GetComponent<Health>();
        public int Channel { get; private set; } = 1;
        public RoomCameraFrame CameraFeedback { get; set; }
        public event Action Defeated;

        private void Awake()
        {
            health = GetComponent<Health>();
            body = GetComponent<CharacterController>();
            health.Configure(hitPoints, .04f);
            health.DamageEnabled = false;
            health.Hit += Hit;
            health.Died += Die;
            home = transform.position;
            stageFloor = home.y;
            if (model == null)
                model = Resources.Load<GameObject>("NoSignal/NoSignal");
            if (model != null)
            {
                visual = Instantiate(model, transform, false).transform;
                visual.name = "NO SIGNAL · корпус";
                foreach (var part in visual.GetComponentsInChildren<Transform>(true))
                {
                    if (part.name == "CRT_Head") cabinet = part;
                    else if (part.name == "CableRoot_L") cableLeft = part;
                    else if (part.name == "CableRoot_R") cableRight = part;
                    else if (part.name == "ScreenGlass") screen = part;
                    else if (part.name == "Port") port = part;
                }
                visualHeading = visual.localRotation;
                if (port != null && cabinet != null)
                {
                    Vector3 front = Planar(transform.InverseTransformVector(port.position - cabinet.position));
                    if (front.sqrMagnitude > .5f)
                        visualHeading = Quaternion.FromToRotation(front, Vector3.forward) * visualHeading;
                }
                visual.localRotation = visualHeading;
                cabinetBind = cabinet != null ? cabinet.localRotation : Quaternion.identity;
                cableLeftBind = cableLeft != null ? cableLeft.localRotation : Quaternion.identity;
                cableRightBind = cableRight != null ? cableRight.localRotation : Quaternion.identity;
                screenSurface = screen != null ? screen.GetComponent<Renderer>() : null;
                screenState = new MaterialPropertyBlock();
            }
            if (cue == null)
                cue = GetComponentInChildren<NoSignalCue>(true);
        }

        public void Begin(Transform player, ProjectilePool projectiles, Bounds room, int seed)
        {
            if (state != State.Idle || player == null)
                return;

            target = player.GetComponent<Health>();
            shots = projectiles;
            Bounds bounds = room;
            usable = Rect.MinMaxRect(bounds.min.x + .65f, bounds.min.z + .65f,
                bounds.max.x - .65f, bounds.max.z - .65f);
            broadcastBounds = Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z);
            offset = (int)(unchecked((uint)seed) % 4u);
            flip = (seed & 2) != 0;

            // Only practical lights authored in this room are affected. Shared key and attack cues stay on.
            Transform roomRoot = transform.parent != null ? transform.parent.parent : null;
            if (roomRoot != null)
            {
                practical = roomRoot.GetComponentsInChildren<Light>(false);
                practicalBase = new float[practical.Length];
                for (int i = 0; i < practical.Length; i++)
                    practicalBase[i] = practical[i].intensity;
            }

            Face(player.position - transform.position);
            Go(State.Intro, 3f);
            Play(tuning, .53f);
        }

        public void Activate()
        {
            if (state != State.Intro)
                return;
            health.DamageEnabled = true;
            Go(State.Ready, .93f);
        }

        public void Abort()
        {
            if (state == State.Off)
                return;
            health.DamageEnabled = false;
            shots?.ClearHostile(gameObject);
            cue?.Clear();
            RestoreLights();
            Go(State.Off, 0f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;
            if (state != State.Idle && state != State.Off &&
                (target == null || target.IsDead))
            {
                Abort();
                return;
            }

            float age = Time.time - started;
            bool next = Time.time >= due;
            switch (state)
            {
                case State.Ready:
                case State.Recover:
                {
                    if (state == State.Recover && age > .22f)
                        Slide(dt);
                    if (next)
                    {
                        float ratio = health.Current / health.Max;
                        int desired = ratio <= .29f ? 3 : ratio <= .64f ? 2 : 1;
                        if (desired > Channel)
                            SwitchChannel(Channel + 1);
                        else
                            Telegraph();
                    }
                    break;
                }
                case State.Warn:
                    if (next)
                    {
                        Go(State.Attack, mode == NoSignalAttack.Broadcast && Channel == 3 ? .49f :
                            mode == NoSignalAttack.Static ? .68f : .31f);
                        Emit();
                    }
                    break;
                case State.Attack:
                    if (mode == NoSignalAttack.Static)
                        StrikeTiles();
                    else if (mode == NoSignalAttack.Broadcast && Channel == 3 && emitted == 1 && age >= .30f)
                        Broadcast(true);
                    if (next)
                    {
                        cue?.Clear();
                        SetRecoveryPoint();
                        Go(State.Recover, mode == NoSignalAttack.Cable ? 1.53f : 1.19f);
                    }
                    break;
                case State.Switching:
                    if (next)
                        Go(State.Ready, .65f);
                    break;
                case State.Dying:
                    if (next)
                    {
                        Go(State.Off, 0f);
                        RestoreLights();
                        Defeated?.Invoke();
                    }
                    break;
            }

            if (cue != null)
            {
                float fraction = (Time.time - started) / Mathf.Max(.01f, due - started);
                if (state == State.Recover)
                    cue.DrawRecovery(NoSignalPattern.Ground(transform.position), stageFloor, fraction);
                else if (state is State.Warn or State.Attack)
                {
                    if (mode == NoSignalAttack.Broadcast)
                        cue.DrawBroadcast(broadcastBounds, NoSignalPattern.Ground(broadcastOrigin),
                            NoSignalPattern.Ground(facing), stageFloor, fraction, Channel, state == State.Warn,
                            Channel == 3 && (state == State.Warn || emitted == 1));
                    else
                        cue.Draw(mode, usable, NoSignalPattern.Ground(attackOrigin), cableEnd,
                            stageFloor, fraction, state == State.Attack, flip, cableWidth, Channel);
                }
                else
                    cue.Clear();
            }
            UpdatePresentation(dt);
        }

        private void Telegraph()
        {
            mode = NoSignalPattern.Choose(Channel, index++, offset);
            if (mode == NoSignalAttack.Static)
                flip = !flip;
            attackOrigin = transform.position;
            facing = Planar(target.transform.position - attackOrigin);
            if (facing.sqrMagnitude < .01f)
                facing = Vector3.forward;
            Face(facing);
            broadcastOrigin = (port != null ? port.position : attackOrigin + Vector3.up * 1.28f + facing * .58f)
                + facing * .22f;
            Vector2 start = NoSignalPattern.Ground(attackOrigin);
            cableEnd = NoSignalPattern.ClampInside(usable, start + NoSignalPattern.Ground(facing) * 7.25f);
            // Lock all geometry here; do not track the player during the warning.
            Go(State.Warn, mode == NoSignalAttack.Static ? 1.24f : mode == NoSignalAttack.Cable ? 1.13f : 1.19f);
            Play(mode == NoSignalAttack.Cable ? cable : staticCharge, .46f);
        }

        private void Emit()
        {
            emitted = 0;
            switch (mode)
            {
                case NoSignalAttack.Static:
                    CameraFeedback?.Shake(.037f);
                    Play(staticCharge, .70f);
                    StrikeTiles();
                    break;
                case NoSignalAttack.Broadcast:
                    CameraFeedback?.Shake(.053f);
                    Play(broadcast, .74f);
                    Broadcast(false);
                    break;
                default:
                    CameraFeedback?.Shake(.085f);
                    Play(cable, .82f);
                    Vector2 player = NoSignalPattern.Ground(target.transform.position);
                    if (NoSignalPattern.DistanceSquaredToSegment(player, NoSignalPattern.Ground(attackOrigin), cableEnd)
                        <= cableWidth * cableWidth)
                        DamagePlayer(3.2f);
                    break;
            }
        }

        private void StrikeTiles()
        {
            if (emitted != 0)
                return;
            Vector2 point = NoSignalPattern.Ground(target.transform.position);
            for (int i = 0; i < 4; i++)
            {
                if (Channel == 1 && (i == 0 || i == 3))
                    continue;
                if (!NoSignalPattern.Tile(usable, i, flip).Contains(point))
                    continue;
                emitted = 1;
                DamagePlayer(2.4f);
                break;
            }
        }

        private void Broadcast(bool answer)
        {
            int amount = NoSignalPattern.BroadcastCount(Channel, answer);
            Vector2 heading = NoSignalPattern.Ground(facing);
            for (int i = 0; i < amount; ++i)
            {
                Vector2 ray = NoSignalPattern.BroadcastDirection(heading, amount, i, answer);
                shots?.SpawnEnemy(broadcastOrigin, new Vector3(ray.x, 0f, ray.y), gameObject, 1f, 5.2f + Channel * .25f,
                    NoSignalPattern.BroadcastRange, 2.4f, HostileShot.Mockery, NoSignalPattern.BroadcastRadius);
            }
            emitted++;
        }

        private void DamagePlayer(float knockback)
        {
            Vector3 away = Planar(target.transform.position - attackOrigin);
            target.ApplyDamage(1f, away * knockback, gameObject);
        }

        private void SetRecoveryPoint()
        {
            float side = ((index + offset) & 1) == 1 ? -1f : 1f;
            Vector2 point = NoSignalPattern.ClampInside(usable,
                NoSignalPattern.Ground(home) + new Vector2(side * (1.75f + .27f * Channel), ((index & 2) - 1) * 1.1f));
            recoveryTarget = new Vector3(point.x, home.y, point.y);
        }

        private void Slide(float dt)
        {
            Vector3 flat = recoveryTarget - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > .018f)
                body.Move(Vector3.ClampMagnitude(flat, dt * (1.30f + Channel * .18f)));
            if (target != null)
                Face(target.transform.position - transform.position, dt * 109f);
        }

        private void SwitchChannel(int number)
        {
            cue?.Clear();
            shots?.ClearHostile(gameObject);
            Channel = number;
            Go(State.Switching, 1.41f);
            Play(tuning, .73f);
        }

        private void Go(State next, float duration)
        {
            state = next;
            started = Time.time;
            due = started + duration;
        }

        private void Face(Vector3 direction, float maximum = 360f)
        {
            Vector3 flat = Planar(direction);
            if (flat.sqrMagnitude < .01f)
                return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), maximum);
        }

        private void Play(AudioClip clip, float gain)
        {
            if (clip != null)
                Stage02Audio.Active?.PlayEnemyCue(clip, transform.position + Vector3.up, gain, .99f, 1.01f);
        }

        private void Hit(DamageHit _)
        {
            damageResponse = AudioPreferences.ReducedFlashes ? .10f : .26f;
        }

        private void Die(Health sender)
        {
            cue?.Clear();
            shots?.ClearHostile(gameObject);
            body.enabled = false;
            Play(powerOff, .74f);
            Go(State.Dying, 1.76f);
        }

        private void UpdatePresentation(float dt)
        {
            float elapsed = Time.time - started;
            float fraction = Mathf.Clamp01(elapsed / Mathf.Max(.01f, due - started));
            float depth = state == State.Dying ? Mathf.SmoothStep(0f, 1f, fraction) : state == State.Off && health.IsDead ? 1f : 0f;
            float wantedDim = Channel == 3 && state != State.Dying && state != State.Off
                ? AudioPreferences.ReducedFlashes ? .91f : dimmedPracticalLight : 1f;
            float blend = 1f - Mathf.Exp(-dt * 3f);
            dim = Mathf.Lerp(dim, wantedDim, blend);
            if (practical != null)
                for (int i = 0; i < practical.Length; i++)
                    if (practical[i] != null)
                        practical[i].intensity = practicalBase[i] * dim;

            damageResponse = Mathf.MoveTowards(damageResponse, 0f, dt * 1.3f);
            if (visual == null)
                return;
            float slow = AudioPreferences.ReducedFlashes ? .55f : 1f;
            float sway = Mathf.Sin(Time.time * 2.15f) * slow * (1f - depth);
            visual.localPosition = Vector3.up * (.029f * sway - .19f * depth);
            visual.localRotation = visualHeading * Quaternion.Euler(0f, 0f, 18f * depth + sway);
            if (cabinet != null)
                cabinet.localRotation = cabinetBind * Quaternion.Euler(state == State.Switching ? -7f * Mathf.Sin(Mathf.PI * fraction) :
                    state == State.Warn ? -3.2f * fraction : 0f, 0f, -2f * sway);
            if (cableLeft != null)
                cableLeft.localRotation = cableLeftBind * Quaternion.Euler(0f, state == State.Attack && mode == NoSignalAttack.Cable
                    ? 28f * Mathf.Sin(Mathf.PI * fraction) : sway * 5f, -sway * 4f);
            if (cableRight != null)
                cableRight.localRotation = cableRightBind * Quaternion.Euler(0f, sway * -5f, sway * 5f);
            if (screenSurface != null)
            {
                Color channel = Channel == 1 ? new(.65f, .76f, .71f) :
                    Channel == 2 ? new(.80f, .64f, .38f) : new(.56f, .68f, .84f);
                float lamp = Mathf.Lerp(.05f, .88f, 1f - depth) + damageResponse;
                if (state == State.Switching)
                    lamp *= 1f - .29f * Mathf.Sin(Mathf.PI * fraction);
                screenSurface.GetPropertyBlock(screenState);
                screenState.SetColor(ColorId, channel * lamp * slow);
                screenSurface.SetPropertyBlock(screenState);
            }
        }

        private void RestoreLights()
        {
            if (practical == null)
                return;
            for (int i = 0; i < practical.Length; ++i)
                if (practical[i] != null)
                    practical[i].intensity = practicalBase[i];
            dim = 1f;
        }

        private void OnDestroy()
        {
            RestoreLights();
            if (health != null)
            {
                health.Hit -= Hit;
                health.Died -= Die;
            }
        }

        private static Vector3 Planar(Vector3 value) => new Vector3(value.x, 0f, value.z).normalized;
    }
}
