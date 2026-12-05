using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using FamilyPortrait.Characters;
using FamilyPortrait.Core;
using FamilyPortrait.Environment;
using FamilyPortrait.Floors;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed class Stage02Run : MonoBehaviour
    {
        [SerializeField] private GameObject player;
        [SerializeField] private RoomCameraFrame frame;
        [SerializeField] private Stage02Room[] rooms;
        [SerializeField] private SceneTransition transition;
        [SerializeField] private Stage02Hud hud;
        [SerializeField] private BrokenMicrophone microphone;
        [SerializeField] private GameObject extension;
        [SerializeField] private GameObject passageEnd;
        [SerializeField] private Stage02Audio stageAudio;
        [SerializeField] private ProjectilePool projectiles;
        [SerializeField] private FloorSession floor;
        [SerializeField] private float musicDelay = .9f;
        [SerializeField] private float deathDelay = 1.05f;

        private PlayerCombat combat;
        private GameplayHeroMotor motor;
        private Health health;
        private Stage02Room current;
        private bool started, pauseReady, deathStarted, leaving, usingGamepad;
        private float timeOfDeath;
        private const string Menu = "Assets/_Game/Scenes/MainMenu.unity";
        private const string StartScene = "Assets/_Game/Scenes/Childhood.unity";

        public Health Health => health;
        public bool Paused { get; private set; }
        public bool Dead => deathStarted;
        public bool ShowDeath => deathStarted && Time.unscaledTime >= timeOfDeath + deathDelay;
        public float DeathFade => !deathStarted ? 0f :
            Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - timeOfDeath) / Mathf.Max(.1f, deathDelay));
        public PlayerCombat Player => combat;
        public Stage02Room CurrentRoom => current;
        public int EnemyCount => current != null ? current.Remaining : 0;
        public bool UsingGamepad => usingGamepad;
        public FloorSession Floor => floor != null && floor.Layout != null ? floor : null;
        private BrokenMicrophone CurrentMicrophone => Floor != null ? floor.CurrentReward : microphone;
        public bool CanTakeItem => started && !Paused && !Dead && CurrentMicrophone != null &&
            CurrentMicrophone.InRange(player.transform);

        public void Begin()
        {
            if (started)
                return;
            combat = player.GetComponent<PlayerCombat>();
            health = player.GetComponent<Health>();
            if (combat == null || health == null)
            {
                Debug.LogError("CHILDHOOD I: player has no combat or health component.", this);
                return;
            }
            started = true;
            motor = player.GetComponent<GameplayHeroMotor>();
            if (floor != null && floor.Begin(this, rooms[0], motor, projectiles, microphone, extension))
                extension.SetActive(false);
            else
                BeginFixedRooms();
            passageEnd.SetActive(false);
            health.Died += Die;
            health.Hit += Hit;
            combat.Fired += Fired;
            if (motor != null)
                motor.Stepped += Step;
            if (stageAudio != null)
            {
                stageAudio.gameObject.SetActive(true);
                stageAudio.Begin(musicDelay);
            }
            EnterRoom(rooms[0]);
            hud.gameObject.SetActive(true);
            if (!Application.isFocused && !Application.isBatchMode)
                SetPaused(true);
        }

        private void BeginFixedRooms()
        {
            extension.SetActive(true);
            var extensionRoot = extension.transform;
            extensionRoot.Find("Tutorial")?.gameObject.SetActive(true);
            var east = extensionRoot.Find("Hall/Hall east gate");
            var west = extensionRoot.Find("Hall/Hall west gate");
            RoomDoor eastGate = east != null ? east.GetComponent<RoomDoor>() : null;
            RoomDoor westGate = west != null ? west.GetComponent<RoomDoor>() : null;
            if (eastGate == null || westGate == null)
                Debug.LogError("CHILDHOOD I: could not resolve the corridor doors.", extension);
            rooms[1].SetDoors(eastGate, westGate);
            rooms[2].SetDoors(westGate);
            foreach (var room in rooms)
                room.Cleared += RoomCleared;
        }

        internal void EnterRoom(Stage02Room room)
        {
            current = room;
            room.Enter(player.transform);
            frame.FrameRoom(room.CameraBounds, room.CameraPadding, room.TrackPlayerWithCamera);
            Stage02Audio.Active?.SetCombat(room.State == Stage02Room.Progress.Active);
        }

        private void Update()
        {
            if (!started || leaving)
                return;

            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            bool pauseHeld = keyboard?.escapeKey.isPressed == true || pad?.startButton.isPressed == true;
            pauseReady |= !pauseHeld;
            if (Dead)
                return;

            bool pausePressed = keyboard?.escapeKey.wasPressedThisFrame == true || pad?.startButton.wasPressedThisFrame == true;
            bool cancelPressed = Paused && pad?.buttonEast.wasPressedThisFrame == true;
            if (pauseReady && (pausePressed || cancelPressed))
            {
                if (!hud.CloseSettings())
                    SetPaused(!Paused);
                return;
            }

            if (Paused)
                return;

            if (!combat.IsScreamHeld)
                stageAudio?.EndScream();

            if (pad == null || keyboard?.anyKey.wasPressedThisFrame == true ||
                Mouse.current?.leftButton.wasPressedThisFrame == true)
                usingGamepad = false;
            else if (pad.leftStick.ReadValue().sqrMagnitude > .1f || pad.rightStick.ReadValue().sqrMagnitude > .1f ||
                pad.rightTrigger.isPressed || pad.buttonSouth.wasPressedThisFrame)
                usingGamepad = true;

            if (Floor != null)
                floor.Tick();
            else
                UpdateFixedRoom();

            bool interact = keyboard?.eKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true;
            if (interact && CanTakeItem && CurrentMicrophone.Take(combat))
            {
                projectiles?.PlayPickupSurge(player.transform.position);
                frame.Shake(.087f);
                string body = "+20% к урону · +19% к радиусу";
                if (Floor == null)
                    body += "\nФрагмент CHILDHOOD I пройден";
                hud.Announce("СЛОМАННЫЙ МИКРОФОН", body, 5f);
            }
        }

        private void UpdateFixedRoom()
        {
            Vector3 position = player.transform.position;
            foreach (var room in rooms)
            {
                if (!room.Contains(position))
                    continue;
                if (room != current && current.State != Stage02Room.Progress.Active)
                    EnterRoom(room);
                break;
            }
        }

        public void SetPaused(bool value)
        {
            if (!started || Dead || leaving || Paused == value)
                return;
            if (!value)
                hud.CloseSettings();
            Paused = value;
            if (value)
                stageAudio?.CutScream();
            combat.SetControlEnabled(!value);
            Time.timeScale = value ? 0f : 1f;
            AudioListener.pause = value;
        }

        public void Restart() => Leave(Floor != null ? gameObject.scene.path : StartScene);

        public void ReturnToMenu() => Leave(Menu);

        private void Leave(string path)
        {
            if (leaving || transition == null || !transition.Load(path))
                return;

            leaving = true;
            combat.SetControlEnabled(false);
            Time.timeScale = 0f;
            stageAudio?.FadeOut();
            // Keep the existing transition canvas above the pause or death overlay.
            hud.gameObject.SetActive(false);
        }

        private void Fired(bool overloaded)
        {
            Stage02Audio.Active?.PlayScream(combat.LastShotOrigin, overloaded, 1f / combat.Stats.FireRate);
            if (overloaded)
                frame.Shake(.038f);
        }

        private void Hit(DamageHit hit)
        {
            if (!health.IsDead)
                Stage02Audio.Active?.PlayHurt(player.transform.position);
            frame.Shake(.106f);
        }

        private void Step() => Stage02Audio.Active?.PlayStep(player.transform.position);
        internal void OnFloorRoomCleared(Stage02Room room)
        {
            floor.Cleared(room);
            RoomCleared(room);
        }

        private void RoomCleared(Stage02Room room)
        {
            projectiles?.Clear(hostileOnly: true);
            if (Stage02Audio.Active != null)
            {
                Stage02Audio.Active.SetCombat(false);
                Stage02Audio.Active.PlayRoomClear(player.transform.position);
            }
            if (Floor == null)
                hud.Announce("ДВЕРИ ОТКРЫТЫ", string.Empty, 1.8f);
        }

        private void Die(Health sender)
        {
            deathStarted = true;
            timeOfDeath = Time.unscaledTime;
            combat.SetControlEnabled(false);
            projectiles?.Clear();
            stageAudio?.CutScream();
            Stage02Audio.Active?.PlayDeath(player.transform.position);
            stageAudio?.FadeOut();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                SetPaused(true);
        }

        private void OnDestroy()
        {
            if (!started)
                return;
            foreach (var room in rooms)
                if (room != null)
                    room.Cleared -= RoomCleared;
            if (health != null)
            {
                health.Died -= Die;
                health.Hit -= Hit;
            }
            if (combat != null)
                combat.Fired -= Fired;
            if (motor != null)
                motor.Stepped -= Step;
            if (Paused || leaving)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }
        }
    }
}
