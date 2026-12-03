using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using FamilyPortrait.Characters;
using FamilyPortrait.Core;
using FamilyPortrait.Environment;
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
        [SerializeField] private float musicDelay = .9f;
        [SerializeField] private float deathDelay = 1.05f;

        private PlayerCombat combat;
        private GameplayHeroMotor motor;
        private Health health;
        private Stage02Room current;
        private bool started, escapeReady, deathStarted, leaving;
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
        public bool CanTakeItem => started && !Paused && !Dead && microphone != null && microphone.InRange(player.transform);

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
            passageEnd.SetActive(false);
            foreach (var room in rooms)
                room.Cleared += RoomCleared;
            health.Died += Die;
            health.Hit += Hit;
            combat.Fired += Fired;
            motor = player.GetComponent<GameplayHeroMotor>();
            if (motor != null)
                motor.Stepped += Step;
            if (stageAudio != null)
            {
                stageAudio.gameObject.SetActive(true);
                stageAudio.Begin(musicDelay);
            }
            current = rooms[0];
            current.Enter(player.transform);
            frame.FrameRoom(current.CameraBounds, current.CameraPadding);
            hud.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!started || leaving)
                return;

            var keyboard = Keyboard.current;
            if (keyboard != null && !keyboard.escapeKey.isPressed)
                escapeReady = true;

            if (Dead)
            {
                if (ShowDeath && keyboard?.enterKey.wasPressedThisFrame == true)
                    Restart();
                return;
            }

            if (escapeReady && keyboard?.escapeKey.wasPressedThisFrame == true)
            {
                SetPaused(!Paused);
                return;
            }

            if (Paused)
                return;

            Vector3 position = player.transform.position;
            foreach (var room in rooms)
            {
                if (!room.Contains(position))
                    continue;
                if (room != current && current.State != Stage02Room.Progress.Active)
                {
                    current = room;
                    room.Enter(player.transform);
                    frame.FrameRoom(room.CameraBounds, room.CameraPadding);
                    Stage02Audio.Active?.SetCombat(room.State == Stage02Room.Progress.Active);
                }
                break;
            }

            if (CanTakeItem && keyboard?.eKey.wasPressedThisFrame == true && microphone.Take(combat))
            {
                projectiles?.PlayPickupSurge(player.transform.position);
                frame.Shake(AudioPreferences.ReducedFlashes ? .024f : .087f);
                hud.Announce("СЛОМАННЫЙ МИКРОФОН", "+20% к урону · импульс шире · голос перегружен\nФрагмент CHILDHOOD I пройден", 5f);
            }
        }

        public void SetPaused(bool value)
        {
            if (Dead || leaving || Paused == value)
                return;
            Paused = value;
            combat.SetControlEnabled(!value);
            Time.timeScale = value ? 0f : 1f;
            AudioListener.pause = value;
        }

        public void Restart() => Leave(StartScene);

        public void ReturnToMenu() => Leave(Menu);

        private void Leave(string path)
        {
            if (leaving || transition == null || !transition.Load(path))
                return;

            leaving = true;
            combat.SetControlEnabled(false);
            Time.timeScale = 0f;
            AudioListener.pause = true;
            // Keep the existing transition canvas above the pause or death overlay.
            hud.gameObject.SetActive(false);
        }

        private void Fired(bool overloaded)
        {
            Stage02Audio.Active?.PlayScream(player.transform.position + Vector3.up * 1.4f, overloaded);
            if (overloaded)
                frame.Shake(AudioPreferences.ReducedFlashes ? .014f : .038f);
        }

        private void Hit(DamageHit hit)
        {
            Stage02Audio.Active?.PlayHit(player.transform.position);
            frame.Shake(.106f);
        }

        private void Step() => Stage02Audio.Active?.PlayStep(player.transform.position);
        private void RoomCleared(Stage02Room room)
        {
            projectiles?.Clear(hostileOnly: true);
            Stage02Audio.Active?.SetCombat(false);
        }

        private void Die(Health sender)
        {
            deathStarted = true;
            timeOfDeath = Time.unscaledTime;
            combat.SetControlEnabled(false);
            projectiles?.Clear();
            Stage02Audio.Active?.PlayDeath(player.transform.position);
            Stage02Audio.Active?.SetCombat(false);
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
