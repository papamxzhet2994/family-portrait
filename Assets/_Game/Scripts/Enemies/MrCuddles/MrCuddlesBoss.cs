using System;
using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    [DisallowMultipleComponent, RequireComponent(typeof(Health), typeof(CharacterController))]
    public sealed partial class MrCuddlesBoss : MonoBehaviour
    {
        private enum State { Idle, Intro, Ready, Warn, Attack, Rest, Transition, Dying, Off }
        [SerializeField] private GameObject model;
        [SerializeField] private MrCuddlesCue cue;
        [SerializeField, Min(80f)] private float hitPoints = 102f;
        [SerializeField] private float visualYaw = 180f;

        private Health health;
        private Health target;
        private ProjectilePool shots;
        private Bounds arena;
        private BossFinale finale;
        private CharacterController body;
        private Transform visual;
        private Animation motions;
        private Rect usable;
        private State state;
        private CuddlesAttack move;
        private Vector3 origin, locked, aim, leapPosition;
        private Quaternion visualBind, deathRotation;
        private Vector3 deathPosition;
        private float shufflePhase, shuffleWeight;
        private float since, until, baseY, radius;
        private int index, seedOffset;
        private bool first, second, outerHit, deathSoundPlayed;
        private float hugContactAt;
        private float poseDelta, poseAge, poseProgress;
        private bool reboundQueued, rebound;
        private int leapCount;

        internal bool HardPatterns { get; set; }
        internal float EffectClockScale => target != null ? Mathf.Clamp01(target.BossClockScale) : 1f;

        public Health Health => health != null ? health : GetComponent<Health>();
        public int Phase { get; private set; } = 1;
        public RoomCameraFrame CameraFeedback { get; set; }
        public event Action Defeated;

        private void Awake()
        {
            health = GetComponent<Health>();
            body = GetComponent<CharacterController>();
            health.Configure(hitPoints, .04f);
            health.DamageEnabled = false;
            health.Died += Die;
            health.Hit += Flinch;
            baseY = transform.position.y;
            if (model != null)
            {
                visual = Instantiate(model, transform, false).transform;
                visual.name = "Mr. Cuddles · sewn body";
                visualBind = Quaternion.Euler(0f, visualYaw, 0f) * visual.localRotation;
                visual.localRotation = visualBind;
                motions = visual.GetComponentInChildren<Animation>();
                if (visual.Find("Hips"))
                {
                    plush = new FoeRig(visual,"Hips");
                    hipRest = plush["Hips"].localPosition;
                }
            }
            PlayMotion("Idle", 1f, true);
        }

        public void Begin(Transform player, ProjectilePool projectiles, Bounds room, int seed)
        {
            if (state != State.Idle || player == null)
                return;
            target = player.GetComponent<Health>();
            Stage02Audio.Active?.PrepareCuddlesSounds();
            shots = projectiles;
            arena = room;
            usable = Rect.MinMaxRect(room.min.x + 1.65f, room.min.z + 1.65f, room.max.x - 1.65f, room.max.z - 1.65f);
            seedOffset = (int)(unchecked((uint)seed) % 4u);
            Face(player.position - transform.position, 360f);
            PlayMotion("Windup", .55f);
            Go(State.Intro, 3f);
        }

        public void Activate()
        {
            if (state != State.Intro)
                return;
            health.DamageEnabled = true;
            PlayMotion("Idle", 1f, true);
            Go(State.Ready, .93f);
        }

        public void Abort()
        {
            if (state == State.Off)
                return;
            finale?.Release();
            finale = null;
            health.DamageEnabled = false;
            cue?.Clear();
            shots?.ClearHostile(gameObject);
            threads?.Clear();
            ResetContactEffects();
            if (visual != null)
            {
                visual.localPosition = Vector3.zero;
                visual.localRotation = visualBind;
            }
            if (!health.IsDead)
                body.enabled = true;
            Go(State.Off, 0f);
        }

        private void Update()
        {
            float delta = Time.deltaTime;
            poseDelta = 0f;
            if (delta <= 0f)
                return;
            if (state != State.Idle && state != State.Off && (target == null || target.IsDead))
            {
                Abort();
                return;
            }

            if (target != null && state is not (State.Idle or State.Intro or State.Dying or State.Off))
            {
                float loss = delta * (1f - target.BossClockScale);
                since += loss;
                until += loss;
                delta -= loss;
            }
            float age = Time.time - since;
            bool next = Time.time >= until;
            switch (state)
            {
                case State.Ready:
                case State.Rest:
                    Vector3 from = transform.position;
#if UNITY_EDITOR
                    if (!PreviewLabHold)
#endif
                    if (state == State.Ready || !reboundQueued && age > .48f)
                        Shuffle(delta);
                    PoseShuffle((Flat(transform.position) - Flat(from)).magnitude, delta);
                    if (next)
                    {
                        float ratio = health.Current / health.Max;
                        int desired = ratio <= .26f ? 3 : ratio <= .57f ? 2 : 1;
                        if (desired > Phase)
                        {
                            Phase++;
                            reboundQueued = false;
                            PlayMotion("Stagger", .95f);
                            Go(State.Transition, 1.08f);
                        }
                        else if (reboundQueued)
                            WarnRebound();
#if UNITY_EDITOR
                        else if (PreviewLabHold)
                        {
                            if (state == State.Rest) Go(State.Ready, 0f);
                        }
#endif
                        else
                            Telegraph();
                    }
                    break;
                case State.Warn:
                    if (next)
                        Engage();
                    break;
                case State.Attack:
                    Strike(age, delta, next);
                    break;
                case State.Transition:
                    if (next)
                    {
                        PlayMotion("Idle", 1f, true);
                        Go(State.Ready, .65f);
                    }
                    break;
                case State.Dying:
                    if (!deathSoundPlayed && age >= .43f)
                    {
                        deathSoundPlayed=true;
                        Stage02Audio.Active?.PlayCuddlesCue(CuddlesSound.Collapse,transform.position);
                    }
                    if (finale.Draw(age)) CameraFeedback?.Shake(.125f);
                    if (visual != null && visual.gameObject.activeSelf)
                    {
                        float catchWeight = Mathf.SmoothStep(0f, 1f, age / .25f);
                        float knees = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.10f, .71f, age));
                        float fall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.40f, 1.23f, age));
                        float cloth = Mathf.Sin((age - 1.04f) * 17f) * Mathf.Exp(-5.4f * Mathf.Max(0f, age - 1.04f)) * fall;
                        visual.localPosition = Vector3.Lerp(deathPosition,
                            new Vector3(.055f * fall, -.18f * knees - .24f * fall, -.07f * fall), catchWeight);
                        visual.localRotation = Quaternion.Slerp(deathRotation,
                            visualBind * Quaternion.Euler(10f * knees - 7f * fall, 3f * fall, -34f * fall + 3f * cloth), catchWeight);
                    }
                    if (next)
                    {
                        Go(State.Off, 0f);
                        Defeated?.Invoke();
                    }
                    break;
            }

            poseAge = Mathf.Max(0f, Time.time - since);
            poseProgress = Mathf.Clamp01(poseAge / Mathf.Max(.01f, until - since));
            poseDelta = delta;
            // The bear communicates the attack through its body; no targeting paint,
            // countdown rings or artificial recovery reticles underneath the model.
            cue?.Clear();
        }

        // Legacy animation samples its tracks after Update. Apply the authored physical
        // pose and sample the paw sockets only after those tracks have been sampled.
        private void LateUpdate()
        {
            if (poseDelta <= 0f || state == State.Off)
                return;
            if (plush != null && visual != null && visual.gameObject.activeSelf)
                PosePlush(poseAge, poseProgress, poseDelta);
            DrawThreads(poseAge, poseProgress);
            FlushContactEffects();
        }

#if UNITY_EDITOR
        internal bool PreviewLabHold { get; set; }
        internal bool PreviewLabReady => target != null && !target.IsDead && health.DamageEnabled &&
            (state is State.Ready or State.Rest) && Time.time >= until && !reboundQueued &&
            (Phase == 3 || health.Current / health.Max > (Phase == 1 ? .57f : .26f));

        internal bool PreviewLabAttack(CuddlesAttack selected)
        {
            if (!PreviewLabReady || (selected is CuddlesAttack.Stomp or CuddlesAttack.Stitch) && Phase < 2)
                return false;
            TelegraphAttack(selected);
            return true;
        }
#endif

        private void Telegraph() => TelegraphAttack(null);

        private void TelegraphAttack(CuddlesAttack? forced)
        {
            int next = (index++ + seedOffset) % 4;
            move = forced ?? (Phase == 1 ? (next == 1 || next == 3 ? CuddlesAttack.Leap : CuddlesAttack.Hug) :
                next == 0 ? CuddlesAttack.Stomp : next == 2 ? CuddlesAttack.Hug :
                next == 3 ? CuddlesAttack.Stitch : CuddlesAttack.Leap);
            rebound = false;
            reboundQueued = HardPatterns && Phase >= 2 && move == CuddlesAttack.Leap && leapCount++ % 2 == 0;
            origin = transform.position;
            Vector3 position = target.transform.position;
            aim = Direction(position - origin);
            if (aim.sqrMagnitude < .5f)
                aim = transform.forward;
            Face(aim, 360f);
            float duration = CuddlesTiming.Windup(move);
            radius = move == CuddlesAttack.Hug ? 1.03f : move == CuddlesAttack.Leap ? 1.80f : 1.91f;
            if (move == CuddlesAttack.Stitch)
                PinStitches(position);
            else if (move == CuddlesAttack.Leap)
            {
                Vector3 travel = Vector3.ClampMagnitude(position - origin, Phase == 3 ? 6.7f : 5.85f);
                locked = Clamp(origin + travel);
            }
            else
                locked = Clamp(origin + aim * 5.32f);
            first = second = outerHit = false;
            hugContactAt = -1f;
            ResetContactEffects();
            Stage02Audio.Active?.PlayCuddlesCue(CuddlesSound.Windup,origin);
            PlayMotion("Windup", Mathf.Min(1.75f, .73f / duration));
            Go(State.Warn, duration);
        }

        private void WarnRebound()
        {
            reboundQueued = false;
            rebound = true;
            move = CuddlesAttack.Leap;
            origin = transform.position;
            Vector3 toward = target.transform.position - origin;
            toward.y = 0f;
            aim = toward.sqrMagnitude > .025f ? toward.normalized : transform.forward;
            Face(aim, 360f);
            locked = Clamp(origin + Vector3.ClampMagnitude(toward, 5.65f));
            radius = 1.80f;
            first = second = outerHit = false;
            const float warning = .40f;
            Stage02Audio.Active?.PlayCuddlesCue(CuddlesSound.Windup,origin);
            PlayMotion("Windup", Mathf.Min(1.75f, .73f / warning));
            Go(State.Warn, warning);
        }

        private void Engage()
        {
            float duration = move == CuddlesAttack.Hug ? .72f : move == CuddlesAttack.Leap ? .78f : move == CuddlesAttack.Stitch ? 1.24f : .82f;
            if (move == CuddlesAttack.Leap)
            {
                leapPosition = origin;
                pendingContacts |= 3; // soles push off together
                health.DamageEnabled = false;
                body.enabled = false;
            }
            if (move != CuddlesAttack.Leap)
                PlayMotion("Slam", move == CuddlesAttack.Stomp ? 1f : .86f);
            Go(State.Attack, duration);
        }

        private void Strike(float age, float dt, bool end)
        {
            if (move == CuddlesAttack.Leap)
            {
                float t = Mathf.Clamp01(age / CuddlesTiming.LeapImpact);
                leapPosition = Vector3.Lerp(origin, locked, Mathf.SmoothStep(0f, 1f, t));
                // The root travels to the physical landing point; the art alone lifts.
                if (!first)
                    transform.position = leapPosition;
                if (visual != null)
                {
                    float height = CuddlesTiming.LeapHeight(t);
                    float lift = height / CuddlesTiming.LeapPeakHeight;
                    visual.localPosition = Vector3.up * height;
                    // Takeoff leads with the shoulders; gravity brings the heavy torso down.
                    // Root travel and the landing hit point are still exactly the locked endpoint.
                    float fallPitch = Mathf.Lerp(-22f, 37f, Mathf.SmoothStep(0f, 1f, t));
                    float settle = 1f - Mathf.SmoothStep(0f, 1f,
                        Mathf.InverseLerp(CuddlesTiming.LeapImpact, CuddlesTiming.LeapImpact + .22f, age));
                    visual.localRotation = visualBind * Quaternion.Euler(
                        fallPitch * lift + (t >= 1f ? 5f * settle : 0f), 0f, 0f);
                }
                if (!first && age >= CuddlesTiming.LeapImpact)
                {
                    first = true;
                    body.enabled = true;
                    health.DamageEnabled = true;
                    PlayMotion("Slam", 1f, offset: .19f);
                    HurtInRing(0f, radius, locked, 3.8f);
                    pendingContacts |= 3;
                    Impact(locked, .119f, EnemyAttackFx.CuddlesLanding, radius * .72f);
                }
            }
            else if (move == CuddlesAttack.Stitch)
            {
                if (!first && age >= FirstRip)
                {
                    first = true;
                    Rip(0);
                }
                SweepStitch(0, age, dt);
                if (!second && age >= SecondRip)
                {
                    second = true;
                    Rip(1);
                }
                SweepStitch(1, age, dt);
            }
            else if (move == CuddlesAttack.Hug)
            {
                Vector3 before = transform.position;
                float strideBudget = CuddlesTiming.HugDistanceAt(age) - CuddlesTiming.HugDistanceAt(age - dt);
                if (strideBudget > 0f)
                {
                    Vector3 remaining = locked - transform.position;
                    remaining.y = 0f;
                    body.Move(Vector3.ClampMagnitude(remaining, strideBudget));
                    AddHugScuffs(Vector2.Distance(Flat(before), Flat(transform.position)));
                }
                // Sweep only the distance the arms actually covered this frame. A stopped
                // bear must not grab somebody standing at the far end of the planned lunge.
                if (!first && age >= CuddlesTiming.HugStart && age - dt < CuddlesTiming.HugEnd)
                {
                    if (CuddlesTiming.InHug(Flat(before),Flat(transform.position),Flat(aim),
                        Flat(target.transform.position),radius))
                    {
                        first = true;
                        hugContactAt = age;
                        target.ApplyDamage(1f, aim * 3.35f, gameObject);
                        // The squeeze effect belongs to contact, not an arbitrary frame mid-lunge.
                        if (!second)
                        {
                            second = true;
                            pendingContacts |= 12;
                            CameraFeedback?.Shake(.070f);
                            Stage02Audio.Active?.PlayCuddlesCue(CuddlesSound.Grip,transform.position);
                        }
                    }
                }
                if (!second && age >= CuddlesTiming.HugEnd)
                {
                    // A missed grab still closes the paws, but never produces a second hit.
                    second = true;
                    pendingContacts |= 12;
                    CameraFeedback?.Shake(.037f);
                    Stage02Audio.Active?.PlayCuddlesCue(CuddlesSound.GripMiss,transform.position);
                }
            }
            else
            {
                if (!first && age >= CuddlesTiming.StompImpact)
                {
                    first = true;
                    HurtInRing(0f, radius, origin, 3.1f);
                    pendingContacts |= 1;
                    Impact(origin, .091f, EnemyAttackFx.CuddlesStomp, radius * .70f);
                }
                if (!second && age >= CuddlesTiming.StompOuterImpact)
                {
                    second = true;
                    PlayMotion("Slam", 1f, offset: .19f);
                    pendingContacts |= 2;
                    Impact(origin, .061f, EnemyAttackFx.CuddlesOuterStomp, CuddlesTiming.StompOuterRadius);
                }
                if (second && !outerHit && CuddlesTiming.OuterWaveCrosses(age - dt, age,
                    Vector2.Distance(Flat(target.transform.position), Flat(origin))))
                {
                    outerHit = true;
                    target.ApplyDamage(1f, Direction(target.transform.position - origin) * 3.4f, gameObject);
                }
            }

            if (!end)
                return;
            if (visual != null)
            {
                visual.localPosition = Vector3.zero;
                visual.localRotation = visualBind;
            }
            cue?.Clear();
            PlayMotion("Stagger", .83f);
            Go(State.Rest, reboundQueued ? .83f : rebound ? 1.48f :
                move == CuddlesAttack.Leap ? 1.37f : move == CuddlesAttack.Stomp ? 1.30f : 1.18f);
        }

        private void Impact(Vector3 position, float magnitude, EnemyAttackFx effect, float size)
        {
            shots?.Effects?.Play(effect, gameObject, position + Vector3.up * .075f, aim, size);
            CameraFeedback?.Shake(magnitude);
            Stage02Audio.Active?.PlayCuddlesCue(effect switch
            {
                EnemyAttackFx.CuddlesLanding => CuddlesSound.Landing,
                EnemyAttackFx.CuddlesOuterStomp => CuddlesSound.OuterStomp,
                _ => CuddlesSound.Stomp
            },position);
        }

        private void HurtInRing(float inner, float outer, Vector3 center, float strength)
        {
            float distance = (Flat(target.transform.position) - Flat(center)).sqrMagnitude;
            if (distance >= inner * inner && distance <= outer * outer)
                target.ApplyDamage(1f, Direction(target.transform.position - center) * strength, gameObject);
        }

        private void Shuffle(float dt)
        {
            Vector3 toward = target.transform.position - transform.position;
            Face(toward, 150f * dt);
            if (Flat(toward).sqrMagnitude <= 15f)
                return;
            Vector3 destination = Clamp(transform.position + Direction(toward) * ((Phase == 3 ? 1.64f : 1.38f) * dt));
            body.Move(destination - transform.position);
        }

        private void PoseShuffle(float travel, float delta)
        {
            if (visual == null)
                return;
            AddWalkStep(travel);
            shufflePhase = Mathf.Repeat(shufflePhase + travel * 5.1f, Mathf.PI * 2f);
            shuffleWeight = Mathf.Lerp(shuffleWeight, Mathf.Clamp01(travel / Mathf.Max(.001f, 1.38f * delta)),
                1f - Mathf.Exp(-delta * 14f));
            float step = Mathf.Sin(shufflePhase) * shuffleWeight;
            visual.localPosition = new Vector3(.046f * step, .05f * Mathf.Abs(step), 0f);
            visual.localRotation = visualBind * Quaternion.Euler(3f * shuffleWeight, 0f, -5f * step);
        }

        private Vector3 Clamp(Vector3 point) => new(Mathf.Clamp(point.x, usable.xMin, usable.xMax), baseY,
            Mathf.Clamp(point.z, usable.yMin, usable.yMax));

        private void Face(Vector3 vector, float speed)
        {
            Vector3 planar = Direction(vector);
            if (planar.sqrMagnitude > .5f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(planar), speed);
        }

        private void PlayMotion(string id, float speed, bool loop = false, float offset = 0f)
        {
            if (motions == null || motions[id] == null)
                return;
            AnimationState clip = motions[id];
            clip.speed = speed;
            clip.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            motions.CrossFade(id, offset > 0f ? .045f : .12f);
            clip.time = offset;
        }

        private void Go(State step, float time)
        {
            state = step;
            since = Time.time;
            until = since + time;
        }

        private void Die(Health sender)
        {
            finale = new BossFinale(Breakup.Plush, transform, visual, transform.position, arena);
            health.DamageEnabled = false;
            body.enabled = false;
            cue?.Clear();
            shots?.ClearHostile(gameObject);
            threads?.Clear();
            ResetContactEffects();
            if (visual != null)
            {
                deathPosition = visual.localPosition;
                deathRotation = visual.localRotation;
            }
            PlayMotion("Stagger", .74f);
            deathSoundPlayed = false;
            Go(State.Dying, 1.9f);
        }

        private void OnDestroy()
        {
            threads?.Release();
            finale?.Release();
            if (health != null)
            {
                health.Died -= Die;
                health.Hit -= Flinch;
            }
        }

        private static Vector2 Flat(Vector3 value) => new(value.x, value.z);
        private static Vector3 Direction(Vector3 value) => new Vector3(value.x, 0f, value.z).normalized;
    }
}
