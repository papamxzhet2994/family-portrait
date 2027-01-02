using System;
using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using FamilyPortrait.Environment;
using UnityEngine;

namespace FamilyPortrait.Enemies
{
    [DisallowMultipleComponent, RequireComponent(typeof(Health), typeof(CharacterController))]
    public sealed partial class NoSignalBoss : MonoBehaviour
    {
        private enum State { Idle, Intro, Ready, Warn, Attack, Recover, Switching, RasterWarn, RasterPass, Dying, Off }
        private static readonly int ColorId = Shader.PropertyToID("_EmissionColor");
        [SerializeField] private GameObject model;
        [SerializeField] private NoSignalCue cue;
        [SerializeField] private AudioClip tuning, staticCharge, broadcast, cable, powerOff, rasterScan;
        [SerializeField, Min(80f)] private float hitPoints = 106f;
        [SerializeField, Range(.55f, .9f)] private float dimmedPracticalLight = .73f;
        [SerializeField, Min(.4f)] private float cableWidth = .58f;

        private Health health;
        private Health target;
        private CharacterController body;
        private ProjectilePool shots;
        private Bounds arena;
        private BossFinale finale;
        private Transform visual, cabinet, cableLeft, cableRight, screen, port;
        private Quaternion visualHeading, cabinetBind, cableLeftBind, cableRightBind;
        private Renderer screenSurface;
        private MaterialPropertyBlock screenState;
        private Light[] practical;
        private float[] practicalBase;
        private Rect usable, broadcastBounds;
        private Vector3 home, attackOrigin, facing, broadcastOrigin, recoveryTarget;
        private Vector2 cableEnd, echoCableEnd;
        private Vector3 previousPosition;
        private float gait, strideWeight, hitPose, lastKick = -10f;
        private float coilPose, snapPose, crouchPose, leanPose, antennaPose, recoilPose, scanPose;
        private State state;
        private NoSignalAttack mode;
        private float started, due, dim = 1f, stageFloor, damageResponse;
        private int index, offset, emitted, rasterFirstLane, rasterPass;
        private float rasterPrevious;
        private float previousSurge;
        private bool playedRaster, rasterHit;
        private bool staticEchoPending, staticEcho;
        private int staticAttacks;
        internal bool HardPatterns { get; set; }
        internal float TacticalRecovery { get; set; } = 1f;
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
            home = previousPosition = transform.position;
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
                if (visual.Find("Cabinet"))
                    receiver = new FoeRig(visual,"Cabinet");
                cabinetBind = cabinet != null ? cabinet.localRotation : Quaternion.identity;
                cableLeftBind = cableLeft != null ? cableLeft.localRotation : Quaternion.identity;
                cableRightBind = cableRight != null ? cableRight.localRotation : Quaternion.identity;
                screenSurface = receiver != null ? visual.GetComponentInChildren<SkinnedMeshRenderer>() :
                    screen != null ? screen.GetComponent<Renderer>() : null;
                screenState = new MaterialPropertyBlock();
            }
            if (cue == null)
                cue = GetComponentInChildren<NoSignalCue>(true);
            if (rasterScan == null)
                rasterScan = Resources.Load<AudioClip>("FP_NoSignalRaster");
        }

        public void Begin(Transform player, ProjectilePool projectiles, Bounds room, int seed)
        {
            if (state != State.Idle || player == null)
                return;

            target = player.GetComponent<Health>();
            shots = projectiles;
            arena = room;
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
            if (port && !glassLight)
            {
                var bulb=new GameObject("Reflected CRT glow");
                bulb.transform.SetParent(port,false);
                bulb.transform.localPosition=Vector3.forward*.53f;
                glassLight=bulb.AddComponent<Light>();
                glassLight.type=LightType.Point;
                glassLight.shadows=LightShadows.None;
                glassLight.intensity=0;
                glassLight.range=3.25f;
            }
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
            finale?.Release();
            finale = null;
            health.DamageEnabled = false;
            shots?.ClearHostile(gameObject);
            ClearVoltage();
            cue?.Clear();
            if (glassLight) glassLight.enabled=false;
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

            if (target != null && state is not (State.Idle or State.Intro or State.Dying or State.Off))
            {
                float loss = dt * (1f - target.BossClockScale);
                started += loss;
                due += loss;
                lastKick += loss;
                dt -= loss;
            }
            float age = Time.time - started;
            bool next = Time.time >= due;
            switch (state)
            {
                case State.Ready:
                case State.Recover:
                {
                    // Finish the ordinary turn before the wind-up. Crossing the
                    // cabinet after this point never redirects a queued attack.
                    bool turn=due-Time.time>.15f;
                    bool step=state==State.Recover && age>.22f;
#if UNITY_EDITOR
                    turn|=PreviewLabHold && state==State.Ready;
                    step&=!PreviewLabHold;
#endif
                    if (turn) Face(target.transform.position-transform.position,dt*138f);
                    if (step)
                        Slide(dt);
                    if (next)
                    {
                        float ratio = health.Current / health.Max;
                        int desired = ratio <= .29f ? 3 : ratio <= .64f ? 2 : 1;
                        if (desired > Channel)
                            SwitchChannel(Channel + 1);
#if UNITY_EDITOR
                        else if (PreviewLabHold)
                        {
                            if (state == State.Recover) Go(State.Ready, 0f);
                        }
#endif
                        else
                            Telegraph();
                    }
                    break;
                }
                case State.Warn:
                    if (next)
                    {
                        Go(State.Attack, AttackTime);
                        Emit();
                    }
                    break;
                case State.Attack:
                    if (mode == NoSignalAttack.Ram)
                        StepRam(age);
                    else if (mode == NoSignalAttack.Reel)
                        StepReel(age);
                    else if (mode == NoSignalAttack.Scan)
                        StepScan(age);
                    else if (mode == NoSignalAttack.Static)
                        StrikeTiles();
                    else if (mode == NoSignalAttack.Broadcast)
                        StepVolley(age);
                    else if (mode == NoSignalAttack.Cable)
                        StepWhip(age);
                    if (next)
                    {
                        if (mode == NoSignalAttack.Static && staticEchoPending)
                        {
                            // Drop the first set of danger tiles before warning the inverse checkerboard.
                            // The centre corridor remains safe through both strikes.
                            staticEchoPending = false;
                            staticEcho = true;
                            flip = !flip;
                            Go(State.Warn, 1.12f);
                            Play(staticCharge, .46f, .82f);
                            break;
                        }
                        cue?.Clear();
                        SetRecoveryPoint();
                        Go(State.Recover, (staticEcho ? 1.47f :
                            mode == NoSignalAttack.Cable ? (Channel == 3 ? 1.32f : 1.53f) :
                            (Channel == 3 ? 1.03f : 1.19f)) * TacticalRecovery);
                    }
                    break;
                case State.Switching:
                    if (next)
                    {
#if UNITY_EDITOR
                        if (PreviewLabHold)
                            Go(State.Ready, .65f);
                        else
#endif
                        if (Channel == 3 && !playedRaster)
                            StartRaster();
                        else
                            Go(State.Ready, .65f);
                    }
                    break;
                case State.RasterWarn:
                    if (next)
                    {
                        rasterPrevious = 0f;
                        rasterHit = false;
                        lastKick = Time.time;
                        Go(State.RasterPass, NoSignalPattern.RasterTravel);
                        CameraFeedback?.Shake(.067f + rasterPass * .018f);
                        Play(rasterScan != null ? rasterScan : broadcast, .76f, .84f + rasterPass * .12f);
                    }
                    break;
                case State.RasterPass:
                    StepRaster(age);
                    if (next && state == State.RasterPass)
                        EndRasterPass();
                    break;
                case State.Dying:
                    UpdatePresentation(dt);
                    if (visual && visual.gameObject.activeSelf)
                        finale.FollowReceiver(port, CablePlug);
                    if (finale.Draw(age)) CameraFeedback?.Shake(.135f);
                    if (next)
                    {
                        Go(State.Off, 0f);
                        RestoreLights();
                        Defeated?.Invoke();
                    }
                    return;
            }

            UpdatePresentation(dt);
            DrawVoltage();
            if (cue != null)
            {
                float fraction = (Time.time - started) / Mathf.Max(.01f, due - started);
                if (state is State.RasterWarn or State.RasterPass)
                    cue.DrawRaster(broadcastBounds, NoSignalPattern.RasterSafe(broadcastBounds, rasterFirstLane, rasterPass),
                        stageFloor, fraction, state == State.RasterPass, RasterReverse, rasterPass);
                else if (state == State.Recover)
                    cue.DrawRecovery(NoSignalPattern.Ground(transform.position), stageFloor, fraction);
                else if (state is State.Warn or State.Attack)
                {
                    if (mode==NoSignalAttack.Static)
                        cue.Draw(mode,usable,NoSignalPattern.Ground(attackOrigin),cableEnd,
                            stageFloor,fraction,state==State.Attack,flip,cableWidth,Channel);
                    else cue.Clear();
                }
                else
                    cue.Clear();
            }
        }

        private bool RasterReverse => ((rasterPass + offset) & 1) != 0;

        private void StartRaster()
        {
            playedRaster = true;
            rasterPass = 0;
            rasterFirstLane = NoSignalPattern.RasterStart(broadcastBounds, target.transform.position.x, flip);
            shots?.ClearHostile(gameObject);
            ClearVoltage();
            Go(State.RasterWarn, NoSignalPattern.RasterFirstTell);
            Play(tuning, .65f, .73f);
        }

        private void StepRaster(float age)
        {
            float progress = NoSignalPattern.RasterProgress(rasterPass,age / NoSignalPattern.RasterTravel);
            Rect swept = NoSignalPattern.RasterBand(broadcastBounds, RasterReverse, rasterPrevious, progress);
            rasterPrevious = progress;
            if (rasterHit || target == null || target.IsDead)
                return;
            Vector2 point = NoSignalPattern.Ground(target.transform.position);
            Rect safe = NoSignalPattern.RasterSafe(broadcastBounds, rasterFirstLane, rasterPass);
            if (!safe.Contains(point) && swept.Contains(point))
            {
                rasterHit = true;
                target.ApplyDamage(1f, (RasterReverse ? Vector3.back : Vector3.forward) * 1.55f, gameObject);
            }
        }

        private void EndRasterPass()
        {
            if (++rasterPass < NoSignalPattern.RasterPasses)
            {
                Go(State.RasterWarn, NoSignalPattern.RasterNextTell);
                Play(staticCharge, .46f, .79f + rasterPass * .11f);
                return;
            }

            cue?.Clear();
            SetRecoveryPoint();
            Go(State.Recover, NoSignalPattern.RasterRest * TacticalRecovery);
            Play(powerOff, .42f, 1.15f);
        }

        private void Telegraph() => TelegraphAttack(null);

        private void TelegraphAttack(NoSignalAttack? forced)
        {
            var selected = NoSignalPattern.Choose(Channel, index++, offset);
            mode = forced ?? selected;
            staticEcho = staticEchoPending = false;
            if (mode == NoSignalAttack.Static)
            {
                flip = !flip;
                staticEchoPending = HardPatterns && Channel >= 2 && staticAttacks++ % 2 == 0;
            }
            attackOrigin = transform.position;
            facing=Planar(transform.forward);
            broadcastOrigin = attackOrigin + Vector3.up*1.42f + facing*.91f;
            ramLength=Reach(facing,5.75f,body.radius+.18f);
            ramStopTime=RamTime;
            var echo=Quaternion.AngleAxis(Handedness*34f,Vector3.up)*facing;
            cableEnd=NoSignalPattern.Ground(attackOrigin+facing*Reach(facing,7.25f,.36f));
            echoCableEnd=NoSignalPattern.Ground(attackOrigin+echo*Reach(echo,7.25f,.36f));
            if (mode == NoSignalAttack.Scan) TuneLines();
            // Lock all geometry here; do not track the player during the warning.
            Go(State.Warn, mode switch
            {
                NoSignalAttack.Static => 1.24f, NoSignalAttack.Broadcast => .87f,
                NoSignalAttack.Ram => 1.08f, NoSignalAttack.Reel => 1.26f,
                NoSignalAttack.Cable => 1.14f-WhipFall, _ => 1.14f
            });
            Play(mode switch
            {
                NoSignalAttack.Cable or NoSignalAttack.Reel => cable,
                NoSignalAttack.Ram => tuning, _ => staticCharge
            },.46f);
        }

        private void Emit()
        {
            emitted = 0;
            switch (mode)
            {
                case NoSignalAttack.Ram:
                case NoSignalAttack.Reel:
                    BeginContact();
                    break;
                case NoSignalAttack.Scan:
                    LaunchScan(false);
                    StepScan(0);
                    break;
                case NoSignalAttack.Static:
                    lastKick = Time.time;
                    previousSurge=0;
                    CameraFeedback?.Shake(.073f);
                    Play(staticCharge, .70f);
                    StrikeTiles();
                    break;
                case NoSignalAttack.Broadcast:
                    StepVolley(0);
                    break;
                case NoSignalAttack.Cable:
                    previousWhip=0;
                    contactSpent=false;
                    break;
            }
        }

        private void StrikeTiles()
        {
            if (emitted != 0)
                return;
            Vector2 point = NoSignalPattern.Ground(target.transform.position);
            float progress=Mathf.Clamp01((Time.time-started)/(due-started));
            float near=NoSignalPattern.SurgeCenter(previousSurge)-NoSignalPattern.SurgeHalfWidth;
            float far=NoSignalPattern.SurgeCenter(progress)+NoSignalPattern.SurgeHalfWidth;
            previousSurge=progress;
            for (int i = 0; i < 4; i++)
            {
                if (Channel == 1 && (i == 0 || i == 3))
                    continue;
                var tile=NoSignalPattern.Tile(usable,i,flip);
                if (!tile.Contains(point)) continue;
                float depth=NoSignalPattern.WireDepth(usable,tile,point.y);
                if (depth<near || depth>far) continue;
                emitted = 1;
                DamagePlayer(2.4f);
                break;
            }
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
        }

        private void SwitchChannel(int number)
        {
            cue?.Clear();
            shots?.ClearHostile(gameObject);
            ClearVoltage();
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

        private void Play(AudioClip clip, float gain, float pitch = 1f)
        {
            if (clip != null)
                Stage02Audio.Active?.PlayEnemyCue(clip, transform.position + Vector3.up, gain, pitch - .01f, pitch + .01f);
        }

        private float nextHitFlash;
        private void Hit(DamageHit _)
        {
            if (CombatVisuals.TryFlash(Time.time, ref nextHitFlash))
                damageResponse = .26f;
            hitPose = 1f;
        }

        private void Die(Health sender)
        {
            finale = new BossFinale(Breakup.Receiver, transform, visual, transform.position, arena);
            health.DamageEnabled = false;
            cue?.Clear();
            shots?.ClearHostile(gameObject);
            ClearVoltage();
            body.enabled = false;
            Play(powerOff, .74f);
            Go(State.Dying, 2.26f);
        }

        private void UpdatePresentation(float dt)
        {
            float elapsed = Time.time - started;
            float fraction = Mathf.Clamp01(elapsed / Mathf.Max(.01f, due - started));
            float death = state == State.Dying ? Mathf.Clamp01(elapsed/BossFinale.TubeBreakAt) :
                state == State.Off && health.IsDead ? 1f : 0f;
            float depth = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.16f, .86f, death));
            float powerCut = FoeRig.Ease(.78f,1f,death);
            float springFail = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.07f, .51f, death));
            bool raster = state is State.RasterWarn or State.RasterPass;
            float comfort = AccessibilitySettings.FlashIntensity;
            float wantedDim = Channel == 3 && state != State.Dying && state != State.Off
                ? Mathf.Lerp(1f, raster ? Mathf.Max(.64f, dimmedPracticalLight - .09f) : dimmedPracticalLight, comfort) : 1f;
            float blend = 1f - Mathf.Exp(-dt * 3f);
            dim = Mathf.Lerp(dim, wantedDim, blend);
            if (practical != null)
                for (int i = 0; i < practical.Length; i++)
                    if (practical[i] != null)
                        practical[i].intensity = practicalBase[i] * dim;

            damageResponse = Mathf.MoveTowards(damageResponse, 0f, dt * 1.3f);
            if (visual == null || !visual.gameObject.activeSelf)
                return;
            // Pose the authored pivots. Root/collider stays in the simulation's hands.
            float stride = (transform.position - previousPosition).magnitude;
            if (mode==NoSignalAttack.Ram && state==State.Attack) stride*=.17f;
            previousPosition = transform.position;
            gait += stride * 7.2f;
            float walk = strideWeight = Mathf.Lerp(strideWeight,
                Mathf.Clamp01(stride / Mathf.Max(.001f, dt * .9f)), 1f - Mathf.Exp(-dt * 14f));
            hitPose = Mathf.MoveTowards(hitPose, 0f, dt * 5f);
            float step = Mathf.Sin(gait) * walk;
            float breath = Mathf.Sin(Time.time * 2.3f) * (1f - depth);
            float anticipation = state == State.Warn ? Mathf.SmoothStep(0f, 1f, fraction) : 0f;
            float recoil = Mathf.Max(0f, 1f - (Time.time - lastKick) / .31f);
            float kick = recoil * recoil;
            if (state==State.Attack && mode==NoSignalAttack.Ram)
                kick*=emitted==0 ? .18f : .52f;
            if (state==State.Attack && mode==NoSignalAttack.Broadcast)
                kick*=emitted<PrimaryBeats ? .49f : .79f;
            float tuningPose = state is State.Switching or State.Intro ? Mathf.Sin(fraction * Mathf.PI) : 0f;
            float powerDip = state == State.Switching ? .29f * tuningPose : 0f;
            float sag = state == State.Recover ? Mathf.Sin(fraction * Mathf.PI) : 0f;
            float side = -Handedness;
            bool cableAttack = mode == NoSignalAttack.Cable;
            // Coil toward the next cable, but recoil in the direction of the one just fired.
            float snapSide = state == State.Attack && emitted > 1 ? -side : side;
            float echoCoil = state == State.Attack && cableAttack && Channel == 3 && emitted == 1
                ? .72f * FoeRig.Ease(.08f, NoSignalPattern.CableEchoDelay, elapsed-WhipFall)
                : 0f;
            float poseBlend = 1f - Mathf.Exp(-dt * 18f);
            float impactBlend = 1f - Mathf.Exp(-dt * 32f);
            float cableCoil = coilPose = Mathf.Lerp(coilPose, cableAttack ? anticipation * side - echoCoil * side : 0f, poseBlend);
            float cableSnap = snapPose = Mathf.Lerp(snapPose, cableAttack && !raster ? kick * snapSide : 0f, impactBlend);
            float crouch = crouchPose = Mathf.Lerp(crouchPose, mode == NoSignalAttack.Static ? anticipation : 0f, poseBlend);
            float rear = leanPose = Mathf.Lerp(leanPose, mode == NoSignalAttack.Broadcast ? anticipation : 0f, poseBlend);
            bool scanning = mode == NoSignalAttack.Scan && state is State.Warn or State.Attack;
            float antennaTarget = scanning ? (state == State.Warn ? anticipation : 1f-kick*.7f) :
                state == State.RasterWarn ? Mathf.SmoothStep(0f, 1f, fraction) :
                state == State.RasterPass ? 1f - .28f * fraction : 0f;
            float antenna = antennaPose = Mathf.Lerp(antennaPose, antennaTarget, poseBlend);
            float scanTarget = scanning && state == State.Attack ?
                19f*(emitted==1 ? 1f : -1f)*Mathf.Sin(Mathf.PI*Mathf.Clamp01((elapsed-(emitted==1?0:RetraceAt))/SweepTime)) :
                state == State.RasterPass ? (RasterReverse ? -1f : 1f) *
                Mathf.Lerp(-11f,11f,NoSignalPattern.RasterProgress(rasterPass,fraction)) : 0f;
            float scanTilt = scanPose = Mathf.Lerp(scanPose, scanTarget, poseBlend);
            kick = recoilPose = Mathf.Lerp(recoilPose, kick, impactBlend);
            ContactPose(elapsed,anticipation,poseBlend);

            visual.localPosition = new Vector3(step * .08f,
                .07f * Mathf.Abs(step) + .032f * breath - .26f * antenna - .21f * crouch + .13f * kick - .13f * sag - .39f * depth,
                -.11f * rear - .15f * kick + .09f * antenna - .09f * springFail)
                +new Vector3(.105f*reelLean,-.22f*brace-.09f*surge-.12f*wind,
                    -.29f*brace+.24f*surge-.14f*brake);
            visual.localRotation = visualHeading * Quaternion.Euler(5f * walk + 11f * crouch - 18f * kick - 7f * springFail,
                12f * cableCoil + 10f * tuningPose * Mathf.Sin(fraction * 7f),
                step * 9f - 14f * cableCoil + 18f * cableSnap + 23f * depth)
                *Quaternion.Euler(-13*brace+15*surge+21*brake,12*wind*Handedness,-12*reelLean);
            if (receiver != null)
            {
                PoseReceiver(step,breath,crouch,rear,cableCoil,cableSnap,antenna,scanTilt,kick,sag,tuningPose,depth);
                receiver.Settle(dt,kick);
            }
            if (cabinet != null)
                cabinet.localRotation = cabinetBind * Quaternion.Euler(
                    15f * rear - 21f * antenna - 16f * crouch - 23f * kick + 12f * sag - 13f * tuningPose + 17f * depth - 7f * hitPose,
                    -18f * cableCoil + 16f * cableSnap + 12f * tuningPose * Mathf.Sin(fraction * 9f),
                    -6f * step + 3f * breath + 25f * depth + scanTilt);
            if (cableLeft != null)
                cableLeft.localRotation = cableLeftBind * Quaternion.Euler(
                    27f * step + 22f * crouch - 37f * cableSnap - 31f * depth,
                    6f * breath - 43f * antenna + 42f * cableCoil - 58f * cableSnap,
                    -12f * step - 12f * tuningPose + 18f * rear);
            if (cableRight != null)
                cableRight.localRotation = cableRightBind * Quaternion.Euler(
                    -27f * step + 22f * crouch + 30f * cableSnap - 28f * depth,
                    -6f * breath + 43f * antenna + 24f * cableCoil - 31f * cableSnap,
                    -12f * step + 15f * tuningPose - 18f * rear);
            if (screenSurface != null)
            {
                Color channel = Channel == 1 ? new(.65f, .76f, .71f) :
                    Channel == 2 ? new(.80f, .64f, .38f) : new(.56f, .68f, .84f);
                float lamp = Mathf.Lerp(.05f, .88f, 1f - powerCut) + damageResponse * comfort * (1f - powerCut);
                if (raster)
                    channel = new Color(.53f, .91f, .88f);
                lamp = lamp * (1f - powerDip * comfort) +
                    (anticipation * .16f + kick * .43f + antenna * .32f) * comfort;
                int glass = receiver != null ? 1 : 0;
                screenState ??= new MaterialPropertyBlock();
                screenSurface.GetPropertyBlock(screenState,glass);
                TuneScreen(dt,channel,Mathf.Max(Mathf.Max(anticipation,antenna),Mathf.Max(tuningPose,kick)),death,comfort);
                screenState.SetColor(ColorId, channel * lamp * Mathf.Lerp(.65f, 1f, comfort));
                screenSurface.SetPropertyBlock(screenState,glass);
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
            voltage?.Release();
            finale?.Release();
            RestoreLights();
            if (health != null)
            {
                health.Hit -= Hit;
                health.Died -= Die;
            }
        }

        private static Vector3 Planar(Vector3 value) => new Vector3(value.x, 0f, value.z).normalized;
#if UNITY_EDITOR
        internal bool PreviewLabHold { get; set; }
        internal bool PreviewLabReady => PreviewCanStartOrdinaryAttack &&
            Time.time >= due && (Channel == 3 || health.Current / health.Max > (Channel == 1 ? .64f : .29f));

        private bool PreviewCanStartOrdinaryAttack => target != null && !target.IsDead &&
            health.DamageEnabled && (state is State.Ready or State.Recover);

        internal bool PreviewLabAttack(NoSignalAttack selected)
        {
            if (!PreviewLabReady || (selected is NoSignalAttack.Cable or NoSignalAttack.Scan or NoSignalAttack.Reel) && Channel < 2)
                return false;
            TelegraphAttack(selected);
            return true;
        }

        public bool PreviewCanSetChannel => target != null && !target.IsDead && health.DamageEnabled &&
            (state is State.Ready or State.Recover or State.Warn or State.Attack);
        public bool PreviewCanStartRaster => PreviewCanSetChannel && Channel == 3 &&
            (state is State.Ready or State.Recover);

        public bool PreviewSetChannel(int channel)
        {
            if (!PreviewCanSetChannel || channel <= Channel || channel > 3)
                return false;
            float fraction = channel == 2 ? .63f : .28f;
            return health.ApplyDamage(health.Current - health.Max * fraction, Vector3.zero);
        }

        public bool PreviewRaster()
        {
            if (!PreviewCanStartRaster)
                return false;
            StartRaster();
            return true;
        }
#endif
    }
}
