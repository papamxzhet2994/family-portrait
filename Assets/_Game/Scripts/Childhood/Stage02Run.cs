using FamilyPortrait.Audio;
using FamilyPortrait.Combat;
using FamilyPortrait.Progression;
using FamilyPortrait.Characters;
using FamilyPortrait.Core;
using FamilyPortrait.Controls;
using FamilyPortrait.Challenges;
using FamilyPortrait.Difficulty;
using FamilyPortrait.Saving;
using FamilyPortrait.UI;
using FamilyPortrait.Environment;
using FamilyPortrait.Floors;
using UnityEngine;

namespace FamilyPortrait.Childhood
{
    [DisallowMultipleComponent]
    public sealed partial class Stage02Run : MonoBehaviour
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
        private bool started, pauseReady, deathStarted, leaving;
        private float timeOfDeath, completedAt;
        private string completionSummary;
        private const string Menu = "Assets/_Game/Scenes/MainMenu.unity";
        private const string StartScene = "Assets/_Game/Scenes/Childhood.unity";

        public RunDifficulty Difficulty { get; private set; }
        internal DifficultyDefinition DifficultyRules => DifficultyDefinition.For(Difficulty);
        internal bool HardRewardsEnabled { get; private set; }
        private bool RecordsDifficulty => Challenge == null && !HistoryPractice;
        public Health Health => health;
        public bool Paused { get; private set; }
        public bool Dead => deathStarted;
        public bool ShowDeath => deathStarted && Time.unscaledTime >= timeOfDeath + deathDelay;
        public float DeathFade => !deathStarted ? 0f :
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.62f, 1f,
                (Time.unscaledTime - timeOfDeath) / Mathf.Max(.1f, deathDelay)));
        public bool Completed { get; private set; }
        internal bool ShowCompletion => Completed && Time.unscaledTime >= completedAt + .65f;
        internal float CompletionFade => !Completed ? 0f :
            Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - completedAt) / .55f);
        internal string CompletionSummary => completionSummary;
        public PlayerCombat Player => combat;
        public Stage02Room CurrentRoom => current;
        public int EnemyCount => current != null ? current.Remaining : 0;
        public bool UsingGamepad => GameControls.UsingGamepad;
        // Aiming artwork must follow the actual input gate, not the current
        // time scale (hit stop, for example, must not switch the cursor).
        internal bool PointerInMenu => !leaving && (Paused || ShowDeath || ShowCompletion);
        internal bool PointerCanAim => isActiveAndEnabled && started && !leaving && !storyLocked &&
            !ChildhoodIIStoryPlayer.BlocksInput && !Paused && !Dead && !Completed &&
            combat != null && combat.CanControl && !waitForChapterReveal && revealControlAt <= 0f &&
            (transition == null || transition.GameplayRevealed);
        public FloorSession Floor => floor != null && floor.Layout != null ? floor : null;
        private RunPickup CurrentPickup => Floor == null ? microphone :
            current?.Boss != null ? current.Boss.Reward : floor.CurrentReward;
        public bool CanTakeItem => started && !storyLocked && !Paused && !Dead && !Completed &&
            CurrentPickup != null && CurrentPickup.InRange(player.transform) && (Floor?.PassiveShopPreferred(CurrentPickup) != false);
        internal Camera MemoryExitCamera => frame != null ? frame.GetComponent<Camera>() : null;
        internal bool CanFinishFloor => started && !storyLocked && !leaving && !Paused && !Dead && !Completed &&
            current?.Boss?.NearExit == true;
        internal string NearbyItemName => !CanTakeItem ? string.Empty : NearbyItemLabel(CurrentPickup);
        private string NearbyItemLabel(RunPickup pickup)
        {
            string label = pickup is CatalogPickup prize && FloorModifierIcons.Conceal(Floor, prize.ItemId)
                ? "Неизвестный предмет" : pickup.ItemName;
            int cost = Floor?.PassiveShopPrice(pickup) ?? 0;
            return cost > 0 ? (combat.Coins < cost ? $"{label} · нужно {cost} мон." : $"{label} · {cost} мон.") : label;
        }
        private ChildhoodTelevision NearbyTelevision => started && !leaving && !Paused && !Dead && !Completed
            ? Floor?.NearbyTelevision(player.transform.position) : null;
        internal string NearbyPropAction => !started || storyLocked || leaving || Paused || Dead || Completed
            ? string.Empty : Floor?.CanStartChallenge == true
                ? Floor.CurrentSpecialRoom == ChildhoodIISpecialRoomKind.DoubleTrouble ? "Позвонить в колокольчик" : "Начать: две волны" :
                Floor?.CanAnswerTelephone == true ? "Снять трубку" :
                Floor?.CanTakeWardrobeStash == true ? WardrobeStash.Prompt :
                Floor?.CanPowerCassette == true ? "Включить магнитофон" :
                Floor?.CanHearCassette == true ? "Послушать кассету" :
                Floor?.CanReadPhotoAlbum == true ? "Листать альбом" :
                Floor?.NearbySpecialRoomAction ?? Floor?.NearbyRouteAction ?? Floor?.NearbyActiveAction ?? Floor?.NearbyBargain ?? Floor?.NearbyQuietAction ?? Floor?.NearbyToyChest ??
                    Floor?.NearbyHazardAction ?? NearbyTelevision?.ActionLabel ?? NearbyStoryAction ?? string.Empty;

#if UNITY_EDITOR
        // The floating combat tool intentionally runs while the Game view has no keyboard focus.
        public static bool EditorCombatPreviewOpen { get; set; }
#endif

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
            PrepareRunCheckpoint();
            PrepareChallengeStats();
            combat.SetDifficultyRules(DifficultyRules);
            historyCombat = new RunCombatTelemetry(combat);
            bool generated = floor != null && floor.Begin(this, rooms[0], motor, projectiles, microphone, extension,
                floorHandoff, campaignConfiguration, campaignFloor);
            if (!generated && campaignFloor != 0)
            {
                // Never start an unrelated new run in place of a failed transition or later-floor save.
                checkpointDisabled = true;
                combat.SetControlEnabled(false);
                transition?.Load(Menu);
                leaving = true;
                Debug.LogWarning("Campaign floor failed to load; the previous checkpoint was preserved.", this);
                return;
            }
            if (generated)
            {
                combat.SetTacticalBalance(floor.TacticalEncounter ||
                    (requestedCheckpoint?.player?.balanceRevision ?? floorHandoff?.player?.balanceRevision ?? 0) == 1);
                extension.SetActive(false);
            }
            else if (Challenge == null && ReplayRecipe == null)
                BeginFixedRooms();
            passageEnd.SetActive(false);
            health.Died += Die;
            health.Hit += Hit;
            health.Healed += Healed;
            health.SavedFromDeath += SavedFromDeath;
            combat.Fired += Fired;
            combat.Echoed += Echoed;
            if (motor != null)
                motor.Stepped += Step;
            if (stageAudio != null)
            {
                stageAudio.gameObject.SetActive(true);
                stageAudio.SetSchoolFirstFloor(IsThirdFloor);
                stageAudio.SetChildhoodSecondFloor(IsSecondFloor);
                stageAudio.Begin(musicDelay);
            }
            hud.gameObject.SetActive(true);
            Stage02Room arrived = RestoreRunCheckpoint();
            if (arrived == null)
            {
                combat.SetControlEnabled(false);
                transition?.Load(Menu);
                leaving = true;
                return;
            }
            BeginRunJournal();
            EnterRoom(arrived);
            storyThresholdPending = IsSecondFloor && !IsDemoCampaign && !FloorTransitionCatalog.Available &&
                Floor.Current.Kind == RoomKind.Start && !ChildhoodIIStory.Discovered(StoryThresholdId);
            if (floorHandoff != null)
                CompleteCampaignArrival();
            else if (storyThresholdPending)
            {
                // A quit during the saved arrival fade should not lose the one-time scene.
                combat.SetControlEnabled(false);
                revealControlAt = Time.unscaledTime + .72f;
            }
            if (RankedDaily && (checkpointDisabled || dailyTicket.Snapshot != null && !resumedCheckpoint))
            {
                EndFailedChallenge("Сохранение дня не открыто", "unplayable");
                return;
            }
            if ((Challenge != null || ReplayRecipe != null) && !generated)
            {
                checkpointDisabled = true;
                EndFailedChallenge(ReplayRecipe != null ? "Этот сид больше нельзя повторить" :
                    "Не удалось собрать этаж", "unplayable");
                return;
            }
            if (Challenge != null)
                BeginChallengeContent();
            else if (!resumedCheckpoint)
                ProfileProgress.RunStarted();
            FlushProfileLedger();
            MarkCheckpointDirty();
            if (RankedDaily)
            {
                SaveStableCheckpoint();
                if (lastStableCheckpoint == null)
                {
                    EndFailedChallenge("Не удалось сохранить попытку", "unplayable");
                    return;
                }
            }
            GameControls.ConsumeDisconnect();
            if (!Application.isFocused && !Application.isBatchMode)
                OnApplicationFocus(false);
        }

        private void BeginFixedRooms()
        {
            extension.SetActive(true);
            var extensionRoot = extension.transform;
            var tutorial = extensionRoot.Find("Tutorial");
            if (tutorial != null)
                tutorial.gameObject.SetActive(true);
            if (tutorial != null && gameObject.scene.path == PendingRunCheckpoint.ChildhoodScene)
                BedroomChalk.Install(tutorial, tutorial, false, false);
            var east = extensionRoot.Find("Hall/Hall east gate");
            var west = extensionRoot.Find("Hall/Hall west gate");
            RoomDoor eastGate = east != null ? east.GetComponent<RoomDoor>() : null;
            RoomDoor westGate = west != null ? west.GetComponent<RoomDoor>() : null;
            if (eastGate == null || westGate == null)
                Debug.LogError("CHILDHOOD I: could not resolve the corridor doors.", extension);
            var controller = player.GetComponent<CharacterController>();
            eastGate?.ProtectActor(controller);
            westGate?.ProtectActor(controller);
            rooms[1].SetDoors(eastGate, westGate);
            rooms[2].SetDoors(westGate);
            foreach (var room in rooms)
                room.Cleared += RoomCleared;
        }

        private bool tookDamage, roomTookDamage;

        internal bool CrossingDoor => frame && frame.isActiveAndEnabled && frame.DoorProgress < 1f;
        internal void BeginDoorTravel(Transform outgoing, Vector3 join, Vector3 departure) =>
            frame.BeginDoorTravel(outgoing, join, departure);
        private bool roomCombatViewReady;
        internal bool RoomEnemiesMayAttack(Stage02Room room)
        {
            if (current != room || leaving || Paused || Dead || Completed || !combat.CanControl ||
                transition != null && !transition.GameplayRevealed)
                return false;
            if (!roomCombatViewReady)
                roomCombatViewReady = frame == null || frame.CombatViewReady;
            return roomCombatViewReady;
        }

        internal void EnterRoom(Stage02Room room)
        {
            hud?.ClearActiveItemNotice();
            combat.ResetActiveItemEffects();
            combat.SetRoomBattle(false);
            roomTookDamage = false;
            combat.SetIndependentClears(WholeRunCombatClears);
            current = room;
            frame.Encounter = room;
            frame.Bedroom = Floor?.Current?.Kind == RoomKind.Start && !room.TrackPlayerWithCamera;
            roomCombatViewReady = false;
            RecordEncounteredBoss(room.Boss);
            // Give the catalog the boss introduction and fight to stream, even if
            // the exit is used on the first frame after the reward appears.
            if (room.Boss != null)
                PrepareNextFloor();
            bossProfileSeconds = 0f;
            if (Floor?.Current != null)
            {
                var special = Floor.CurrentSpecialRoom;
                ProfileProgress.Visited(special == ChildhoodIISpecialRoomKind.None
                    ? Floor.Current.Kind.ToString().ToLowerInvariant() : Floor.SpecialProfileId(special));
                if (special == ChildhoodIISpecialRoomKind.None && (Floor.Current.Kind is RoomKind.Secret or RoomKind.Abandoned) &&
                    Floor.Current.Id != Floor.Layout.Routes.PostBossRoomId)
                {
                    ProfileProgress.SecretFound(Floor.Current.Template.Identifier);
                    RecordRunSecret(Floor.Current.Template.Identifier);
                }
            }
            room.Boss?.SetCameraFeedback(frame);
            room.Boss?.SetHardPatterns(DifficultyRules.ExtraBossPatterns);
            if (Floor?.TacticalEncounter == true)
                room.Boss?.SetTacticalBalance(DifficultyRules);
            room.Enter(player.transform);
            Floor?.StartRouteTrial(room);
            Floor?.ArmSecretPassages(room);
            EnterStoryAnchors(room);
            combat.SetRoomBattle(room.State == Stage02Room.Progress.Active);
            Stage02Audio.Active?.SetCombat(room.Boss == null && room.State == Stage02Room.Progress.Active);
            UpdateBossMusic(room.Boss);
            if (room.Boss?.IntroActive == true)
            {
                combat.SetControlEnabled(false);
                stageAudio?.CutScream();
                frame.FrameRoom(room.Boss.IntroFrame, .2f, false, true, room.Boss.IntroPitch);
                return;
            }
            FrameCurrentRoom();
        }

        private void FrameCurrentRoom()
        {
            Bounds bounds = current.GameplayCameraBounds;
            if (Floor?.Current?.Kind == RoomKind.Start && !current.TrackPlayerWithCamera)
                bounds.min = new Vector3(Floor.BedroomThreshold, bounds.min.y, bounds.min.z);
            // The boss introduction may use its own shot, but fighting and
            // exploring the arena use exactly the regular gameplay camera.
            frame.FrameTemplateGameplayRoom(bounds, current.CameraPadding, current.TrackPlayerWithCamera,
                Floor?.Current?.Template?.Identifier);
        }

        internal bool TryActivateEquippedItem()
        {
            if (!started || leaving || Paused || Dead || Completed || Floor == null || !combat.CanControl)
                return false;
            var item = combat.ActiveItem;
            if (item == null)
                return false;
            if (!combat.TrySpendActiveCharge(current))
            {
                if (item.IsExpansion)
                    hud?.ShowActiveItemNotice(item, ExpansionItemRefusal(item.Kind, combat.ActiveCharges, item.UseCost,
                        current?.State == Stage02Room.Progress.Active, Floor.MemoryLossUsedHere));
                return false;
            }
            hud?.ClearActiveItemNotice();
            if (item.Kind == ActiveItemKind.PanicButton)
                GameControls.Rumble(.42f, .62f, .19f);
            var effects = stageAudio ?? Stage02Audio.Active;
            if (item.IsExpansion)
                effects?.TryPlayItemAccent(item.Cue, player.transform.position, .52f);
            else
                effects?.PlayPropCue(item.Cue, player.transform.position);
            if (item.Kind == ActiveItemKind.OldPhotograph && Floor.RemoveCurse(out var lifted))
                hud.Announce(item.Title, $"+2 ОЗ. Снято: {lifted.Title}", 3.8f, item.Icon);
            MarkCheckpointDirty();
            SaveStableCheckpoint();
            return true;
        }

        internal static string ExpansionItemRefusal(ActiveItemKind kind, int charges, int cost, bool fighting, bool usedHere)
        {
            if (kind == ActiveItemKind.MemoryLoss && usedHere)
                return "Уже использовано";
            if (charges < cost)
                return "Мало зарядов";
            if (kind == ActiveItemKind.DeadPixels)
                return "Нет летящих снарядов";
            return fighting ? "Сначала зачисти" : "Нет награды для замены";
        }

        private void UpdateBossMusic(BossEncounter encounter) =>
            Stage02Audio.Active?.SetBossEncounterMix(encounter?.MusicPhase ?? 0, encounter?.VictorySilence == true,
                encounter?.IntroActive == true, encounter == null || encounter is BigMouthEncounter,
                encounter?.AlternateTheme);

        private void Update()
        {
            if (!started || leaving || storyLocked || ChildhoodIIStoryPlayer.BlocksInput)
                return;
            if (waitForChapterReveal || revealControlAt > 0f)
            {
                if ((waitForChapterReveal && transition != null && !transition.GameplayRevealed) ||
                    Time.unscaledTime < revealControlAt)
                    return;
                waitForChapterReveal = false;
                revealControlAt = 0f;
                if (!Paused && !Dead)
                    combat.SetControlEnabled(true);
            }
            if (storyThresholdPending && !Paused && !Completed && !Dead)
            {
                storyThresholdPending = false;
                if (TryPresentStory(StoryThresholdId))
                    return;
            }
            if (Completed || Dead)
            {
                if (RankedDaily && !dailyTerminalSaved && Time.unscaledTime >= nextDailyTerminalSave)
                    PersistDailyTerminal();
                return;
            }

            pauseReady |= !GameControls.Held(ControlAction.Pause);
            bool unplugged = GameControls.ConsumeDisconnect();
            if (Dead)
                return;
            if (unplugged && !Paused)
            {
                SetPaused(true);
                hud.Announce("Геймпад отключён", "Подключи его снова или продолжи с клавиатуры.", 3f);
                return;
            }

            // Menus and key capture own input while open. A remapped Back still works in pause.
            bool pausePressed = GameControls.Pressed(ControlAction.Pause) &&
                (!Paused || !GameControls.Pressed(ControlAction.Confirm));
            bool cancelPressed = Paused && GameControls.Pressed(ControlAction.Back);
            if (!ControlSettingsPanel.IsCapturing && pauseReady && (pausePressed || cancelPressed))
            {
                if (!hud.CloseSettings())
                    SetPaused(!Paused);
                return;
            }

            if (Paused || ControlSettingsPanel.IsOpen)
                return;

            if (!combat.IsScreamHeld)
                stageAudio?.EndScream();

            if (Floor != null)
                floor.Tick();
            else
                UpdateFixedRoom();
            RefreshStoryAnchors();
            TickProfileLedger();
            TickRunCheckpoint();
            if (!TickChallenge())
                return;

            if (current.Boss != null)
            {
                if (current.Boss.FinishIntro())
                {
                    combat.SetControlEnabled(true);
                    FrameCurrentRoom();
                }
                UpdateBossMusic(current.Boss);
            }

            if (GameControls.Pressed(ControlAction.ActiveItem))
                TryActivateEquippedItem();

            bool interact = GameControls.Pressed(ControlAction.Interact);
            if (!interact)
                return;
            RunPickup item = CurrentPickup;
            int passivePrice = Floor?.PassiveShopPrice(item) ?? 0;
            if (CanTakeItem && combat.Coins >= passivePrice && item.Take(combat))
            {
                if (passivePrice > 0) combat.AddCoins(-passivePrice);
                // The actual model transfer replaces, rather than stacks with,
                // the older pickup flash/decorative marks.
                if (!item.TransferredVisual && CombatVisuals.Density > .01f)
                {
                    if (item is CatalogPickup rare && Floor?.IsRareRoomReward(rare) == true)
                        RoomInteractionAccent.Emit(item.transform.parent, item.transform.position + Vector3.up * .06f,
                            RoomInteractionAccent.Kind.RarePickup);
                    else
                        projectiles?.PlayPickupSurge(player.transform.position);
                }
                frame.Shake(.087f);
                string body = item switch
                {
                    CatalogPickup catalogItem => combat.PickupEffect(catalogItem.ItemId, item.Effect),
                    BrokenMicrophone => combat.PickupEffect("broken_microphone", item.Effect),
                    SilencedPickup => combat.PickupEffect("silenced", item.Effect),
                    _ => item.Effect
                };
                if (Floor == null)
                    body += "\nФрагмент CHILDHOOD I пройден";
                hud.Pickup(item, body, item is CatalogPickup reward && Floor?.IsRareRoomReward(reward) == true);
                Floor?.TookRoomReward(item);
                if (RecordsDifficulty)
                {
                    string difficultyItem = item switch
                    {
                        CatalogPickup named => named.ItemId,
                        BrokenMicrophone => "broken_microphone",
                        SilencedPickup => "silenced",
                        _ => null
                    };
                    if (!string.IsNullOrEmpty(difficultyItem))
                        ProfileProgress.DifficultyItemPickedUp(Difficulty, difficultyItem);
                }
                MarkCheckpointDirty();
                SaveStableCheckpoint();
                switch (item)
                {
                    case CatalogPickup known:
                        ProfileProgress.PickedUp(known.ItemId);
                        if (known.ItemId == RunItemLoadout.ChildhoodPhotograph)
                        {
                            ProfileProgress.FoundMemory("childhood-photograph");
                            RecordRunSecret("childhood-photograph");
                        }
                        break;
                    case BrokenMicrophone _: ProfileProgress.PickedUp("broken_microphone"); break;
                    case SilencedPickup _: ProfileProgress.PickedUp("silenced"); break;
                }
                return;
            }
            if (Floor != null && floor.TryTakeActive(out ActiveItemDefinition taken))
            {
                RecordRunActiveItem(taken.Id);
                if (RecordsDifficulty)
                    ProfileProgress.DifficultyItemPickedUp(Difficulty, taken.Id);
                if (!floor.ActiveVisualTransferred && CombatVisuals.Density > .01f)
                    projectiles?.PlayPickupSurge(player.transform.position);
                stageAudio?.PlayPickup(player.transform.position);
                hud.Reward(taken.Title, combat.PickupEffect(taken.Id, taken.Description) + (combat.BuildRecipeEnabled ? $" · Q{Resources.Load<ItemRewardCatalog>(ItemRewardCatalog.ResourcePath)?.Quality(taken.Id) ?? 0}" : ""), 3.8f, taken.Icon,
                    taken.Kind == ActiveItemKind.OldPhotograph ? Stage02Hud.Mood.Memory : Stage02Hud.Mood.Everyday, taken.Id);
                MarkCheckpointDirty();
                SaveStableCheckpoint();
                return;
            }
            if (Floor != null && Floor.TrySpecialRoomInteraction(out string specialResponse, out bool specialChanged))
            {
                if (!string.IsNullOrEmpty(specialResponse))
                    hud.Announce(specialResponse, string.Empty, 2.5f);
                if (specialChanged)
                {
                    Stage02Audio.Active?.PlayUi();
                    MarkCheckpointDirty();
                    SaveStableCheckpoint();
                }
                return;
            }
            if (Floor != null && Floor.TryRouteInteraction(out string routeResponse))
            {
                if (routeResponse != null)
                    hud.Announce(routeResponse, string.Empty, 1.8f);
                else
                    SaveStableCheckpoint();
                return;
            }
            if (TryFinishFloor())
                return;
            if (Floor?.CanStartChallenge == true)
            {
                if (!Floor.TryStartChallenge() && Floor.CurrentSpecialRoom == ChildhoodIISpecialRoomKind.DoubleTrouble)
                    hud.Announce("Подойди к колокольчику с другой стороны", string.Empty, 2f);
                return;
            }
            if (Floor?.TryAcceptBargain() == true)
            {
                ProfileProgress.MirrorAccepted();
                if (Floor.TakeMirrorCurse(out var gained))
                    hud.Reward(gained.Title, gained.Description, 4.2f, FloorModifierIcons.Icon(gained.Id), Stage02Hud.Mood.Curse);
                MarkCheckpointDirty();
                SaveStableCheckpoint();
                Stage02Audio.Active?.PlayUi();
                return;
            }
            if (Floor?.TryAnswerTelephone() == true)
            {
                ProfileProgress.FoundMemory(ChildhoodTelephone.MemoryId);
                MarkCheckpointDirty();
                SaveStableCheckpoint();
                hud.Reward(ChildhoodTelephone.Title, ChildhoodTelephone.Line, 3.8f, AlbumKit.Mark(33), Stage02Hud.Mood.Memory);
                return;
            }
            if (Floor != null && Floor.TryUseQuietProp(out string foundTitle, out string foundBody))
            {
                Stage02Audio.Active?.PlayUi();
                switch (Floor.Current.Kind)
                {
                    case RoomKind.Event:
                        ProfileProgress.FoundMemory("photo-event");
                        if (Floor.ApplyRouteEvent() is string routeEvent)
                            foundBody += "\n" + routeEvent;
                        if (Floor.RemoveCurse(out var liftedByMemory))
                            foundBody += $"\nСнято: {liftedByMemory.Title}";
                        break;
                    case FamilyPortrait.Floors.RoomKind.Sonya: ProfileProgress.FoundMemory("sonya-note"); break;
                    case FamilyPortrait.Floors.RoomKind.Abandoned: ProfileProgress.FoundMemory("height-marks"); break;
                    case FamilyPortrait.Floors.RoomKind.Secret: ProfileProgress.FoundMemory("plaster-note"); break;
                    case FamilyPortrait.Floors.RoomKind.Shop: ProfileProgress.ExchangeCompleted(); break;
                }
                MarkCheckpointDirty();
                SaveStableCheckpoint();
                int illustration = Floor.Current.Kind switch
                {
                    RoomKind.Event => 35, RoomKind.Sonya => 36, RoomKind.Abandoned => 7,
                    RoomKind.Secret => 24, RoomKind.Shop => 2, _ => -1
                };
                hud.Reward(foundTitle, foundBody, 4.8f, illustration >= 0 ? AlbumKit.Mark(illustration) : null,
                    Floor.Current.Kind == RoomKind.Shop ? Stage02Hud.Mood.Everyday : Stage02Hud.Mood.Memory);
                return;
            }
            float recovered = Floor?.TakeWardrobeStash() ?? 0f;
            if (recovered > 0f)
            {
                MarkCheckpointDirty();
                SaveStableCheckpoint();
                hud.Announce("Бинт из шкафа", $"+{recovered:0.##} ОЗ", 2.8f, AlbumKit.Mark(0));
                return;
            }
            if (Floor != null && Floor.TryPowerCassette(out Vector3 cassettePosition))
            {
                Stage02Audio.Active?.PlayCassetteLatch(cassettePosition);
                hud.Announce("Магнитофон", "+1 отражение крика от стен до конца боя", 3.2f, AlbumKit.Mark(30));
                return;
            }
            if (Floor != null && Floor.TryHearCassette(out Vector3 tapePosition))
            {
                ProfileProgress.FoundMemory(CassetteAmplifier.MemoryId);
                Stage02Audio.Active?.PlayPropCue(Resources.Load<AudioClip>(CassetteAmplifier.MemoryAudio), tapePosition);
                hud.Reward(CassetteAmplifier.MemoryTitle, CassetteAmplifier.MemoryBody, 4.8f, AlbumKit.Mark(30), Stage02Hud.Mood.Memory);
                MarkCheckpointDirty();
                SaveStableCheckpoint();
                return;
            }
            if (Floor?.TryReadPhotoAlbum() == true)
            {
                ProfileProgress.FoundMemory(OldPhotoAlbum.MemoryId);
                Stage02Audio.Active?.PlayUi();
                hud.Reward(OldPhotoAlbum.Title, OldPhotoAlbum.Body, 4.2f,
                    Resources.Load<Sprite>(OldPhotoAlbum.ImageResource), Stage02Hud.Mood.Memory);
                MarkCheckpointDirty();
                SaveStableCheckpoint();
                return;
            }
            if (Floor != null)
            {
                ToyChest.Outcome opened = Floor.TryOpenToyChest(out float healed);
                if (opened != ToyChest.Outcome.None)
                {
                    switch (opened)
                    {
                        case ToyChest.Outcome.Warning:
                            hud.Announce("Пружина взвелась", "Отойди за круг", 1.25f);
                            break;
                        case ToyChest.Outcome.Medicine:
                            hud.Announce("Пластырь", "Останется в сундуке", 2.45f);
                            break;
                        case ToyChest.Outcome.Healed:
                            hud.Announce("Пластырь из сундука", $"+{healed:0.##} ОЗ", 2.45f, AlbumKit.Mark(0));
                            break;
                    }
                    MarkCheckpointDirty();
                    SaveStableCheckpoint();
                    return;
                }
            }
            if (Floor?.TryInteractHazard() == true)
                return;
            if (NearbyTelevision is ChildhoodTelevision television)
            {
                television.Toggle();
                MarkCheckpointDirty();
                SaveStableCheckpoint();
                return;
            }
            TryInspectStoryAnchor();
        }

        internal void ShowRouteTrial(string condition) => hud.Announce("Доп. испытание", condition, 2.8f);

        internal void OnSecretPassageOpened(bool subtle = false)
        {
            if (!subtle)
                hud.Announce("За простенком", "На карте появился проход", 2.45f);
            MarkCheckpointDirty();
            SaveStableCheckpoint();
        }

        internal int OnPiggyBankBroken(int reward, Vector3 position)
        {
            int added = combat.AddCoinsForPhysicalDrop(reward);
            hud.Announce("Копилка", added > 0 ? $"+{added} мон. · всего {combat.Coins}" :
                reward > 0 ? "Карман уже полон" : "Пусто", 2f);
            MarkCheckpointDirty();
            return added;
        }

        internal void OnChallengeWaveStarted(int wave)
        {
            combat.SetRoomBattle(true);
            Stage02Audio.Active?.SetCombat(true);
            Stage02Audio.Active?.PlayUi();
            if (Floor?.CurrentSpecialRoom != ChildhoodIISpecialRoomKind.DoubleTrouble)
                hud.Announce($"Волна {wave} из 2", string.Empty, 1.65f);
        }

        private bool TryFinishFloor()
        {
            if (!CanFinishFloor)
                return false;
            if (AdvancesToSecondFloor)
                return TryAdvanceCampaign();
            if (IsSecondFloor && !IsDemoCampaign &&
                TryPresentStory(StoryEpilogueId, () =>
                {
                    if (AdvancesToThirdFloor)
                        TryAdvanceCampaign();
                    else
                        FinishCurrentFloor();
                }))
                return true;
            if (AdvancesToThirdFloor)
                return TryAdvanceCampaign();
            return FinishCurrentFloor();
        }

        private bool FinishCurrentFloor()
        {
            if (!CanFinishFloor)
                return false;
            if (Challenge?.NoHit == true && tookDamage)
            {
                EndFailedChallenge("Адам получил урон", "damage-rule");
                return true;
            }
            if (Challenge?.TimeLimitSeconds > 0f && (challengeBossTime < 0f || challengeBossTime > Challenge.TimeLimitSeconds))
            {
                EndFailedChallenge("Время вышло", "time-limit");
                return true;
            }
            if (DailyRecipe == null && !TryDeleteRunCheckpoint())
            {
                hud.Announce("ЗАБЕГ НЕ ЗАКРЫТ", "Не удалось обновить сохранение. Попробуй выйти ещё раз.", 3f);
                return true; // Consume the accepted interaction; the exit can be retried.
            }
            if (!Floor.CompleteCurrentFloor())
                return false;

            Completed = true;
            if (history != null)
            {
                if (IsThirdFloor)
                    history.completedFloorIds = new[] { ChildhoodCampaign.FirstFloorId, ChildhoodCampaign.SecondFloorId, ChildhoodCampaign.ThirdFloorId };
                else if (IsSecondFloor)
                    history.completedFloorIds = new[] { ChildhoodCampaign.FirstFloorId, ChildhoodCampaign.SecondFloorId };
            }
            CloseRunJournal(RunOutcome.Victory);
            GameControls.StopRumble();
            completedAt = Time.unscaledTime;
            int seconds = Mathf.Max(0, Mathf.FloorToInt(checkpointSeconds));
            string time = seconds >= 3600
                ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}"
                : $"{seconds / 60:00}:{seconds % 60:00}";
            string boss = current.Boss.EncounterName;
            string condition = tookDamage ? string.Empty : "\nБез полученного урона";
            completionSummary = $"{boss} · {time}\nЗачищено комнат: {WholeRunCombatClears} · Сид: {CampaignSeed}{condition}";
            if (Challenge != null)
                RecordChallengeVictory();
            else
            {
                ProfileProgress.CompletedRun(checkpointSeconds);
                if (IsThirdFloor)
                    ProfileProgress.CompletedSchoolFirstFloor();
                else if (IsSecondFloor)
                    ProfileProgress.CompletedChildhoodSecondFloor();
                else
                    ProfileProgress.FloorCompleted(!tookDamage);
                if (RecordsDifficulty && !IsSecondFloor && !IsThirdFloor)
                {
                    bool alreadyAwarded = ProfileProgress.HardRewardsUnlocked;
                    ProfileProgress.DifficultyFloorCompleted(Difficulty, !tookDamage, health.Current <= 1f);
                    if (Difficulty == RunDifficulty.Hard && !alreadyAwarded && ProfileProgress.HardRewardsUnlocked)
                        ResultReward = "Жестяной знак";
                }
            }
            FlushProfileLedger();
            combat.SetControlEnabled(false);
            combat.SetRoomBattle(false);
            projectiles?.Clear();
            stageAudio?.FadeOut();
            return true;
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
            if (!started || storyLocked || Dead || leaving || Completed || Paused == value)
                return;
            if (!value)
                hud.CloseSettings();
            Paused = value;
            if (value) GameControls.StopRumble();
            if (value)
            {
                SaveStableCheckpoint();
                FlushProfileLedger();
                stageAudio?.CutPausedCues();
            }
            combat.SetControlEnabled(!value && current?.Boss?.IntroActive != true);
            Time.timeScale = value ? 0f : 1f;
            AudioListener.pause = value;
        }

        public void Restart() => Leave(Floor != null ? gameObject.scene.path : StartScene, true);

        public void ReturnToMenu() => Leave(Menu);

        private void Leave(string path, bool restart = false)
        {
            if (restart && RankedDaily && !Dead && !Completed)
                return;
            if ((Completed || Dead) && DailyRecipe != null)
                PersistDailyTerminal();
            System.Func<bool> prepare = !restart ? null : DailyRecipe != null
                ? () => DailyRunLaunch.PreparePractice(DailyRecipe)
                : ReplayRecipe != null
                ? () => RunHistoryReplay.Prepare(ReplayRecipe)
                : Challenge != null ? () => ChallengeLaunch.PrepareRestart(Challenge.Id) : ContinueDifficultyOnRestart;
            if (storyLocked || leaving || transition == null || !transition.LoadPrepared(path, prepare))
                return;

            if (restart)
            {
                bool reset = Challenge != null || TryDeleteRunCheckpoint();
                if (reset && !Dead && !Completed)
                    CloseRunJournal(RunOutcome.Abandoned);
            }
            else
                SaveStableCheckpoint();
            FlushProfileLedger();
            leaving = true;
            GameControls.StopRumble();
            combat.SetControlEnabled(false);
            Time.timeScale = 0f;
            stageAudio?.FadeOut();
            // The outgoing score must be audible long enough to fade even if
            // the player selected this action while AudioListener was paused.
            AudioListener.pause = false;
            // Keep the existing transition canvas above the pause or death overlay.
            hud.gameObject.SetActive(false);
        }

        private bool ContinueDifficultyOnRestart()
        {
            PendingRunDifficulty.Set(Difficulty);
            return true;
        }

        private void Fired(bool overloaded)
        {
            if (!combat.HasDeepBreath)
                Stage02Audio.Active?.PlayItemScream(combat.LastShotOrigin, overloaded, 1f / combat.Stats.FireRate,
                    combat.RoomAmplifierOn || combat.OwnsItem(RunItemLoadout.Chorus),
                    combat.OwnsItem(RunItemLoadout.Distortion) || combat.OwnsItem(RunItemLoadout.Fuzz),
                    combat.LastShotCharged || combat.LastShotAfterSilence || combat.LastShotStoredScream >= .2f,
                    combat.OwnsItem(RunItemLoadout.Octaver));
            if (combat.LastShotWhiteNoise)
                Stage02Audio.Active?.PlayWhiteNoiseBurst(combat.LastShotOrigin);
            if (combat.LastShotCharged || combat.LastShotWhiteNoise)
                GameControls.Rumble(.22f, .52f, .12f);
            else if (combat.LastShotStoredScream >= .2f || combat.LastShotAfterSilence)
                GameControls.Rumble(.15f, .37f, .09f);
            float recoil = combat.LastShotCharged ? 2.8f :
                combat.LastShotAfterSilence || combat.LastShotStoredScream >= .2f ? 2f :
                overloaded ? 1.6f : .65f;
            frame.Kick(-combat.LastPrimaryHeading, recoil);
        }

        private void Echoed(Vector3 origin) => Stage02Audio.Active?.PlayScreamEcho(origin);

        private void Hit(DamageHit hit)
        {
            tookDamage = true;
            roomTookDamage = true;
            MarkCheckpointDirty();
            if (!health.IsDead)
                Stage02Audio.Active?.PlayHurt(player.transform.position);
            frame.Kick(hit.Knockback, 3.6f);
            frame.Shake(.055f);
            GameControls.Rumble(.65f, .42f, .20f);
            if (Challenge?.NoHit == true)
                EndFailedChallenge("Адам получил урон");
        }

        private void Healed(Health sender) => Stage02Audio.Active?.PlayHeal(sender.transform.position);

        private void Step() => Stage02Audio.Active?.PlayStep(player.transform.position);
        internal void OnFloorRoomCleared(Stage02Room room)
        {
            bool firstClear = floor.Cleared(room);
            if (firstClear)
                floor.ResolveRouteClear(roomTookDamage);
            if (firstClear && (floor.Current?.Kind == RoomKind.Combat || room.Boss != null || room.IsChallenge ||
                floor.CurrentSpecialRoom == ChildhoodIISpecialRoomKind.WrongDoor))
                combat.RechargeActive(floor.Current?.Kind == RoomKind.Combat, roomTookDamage);
            if (firstClear && floor.Current?.Kind == RoomKind.Combat)
            {
                combat.SetIndependentClears(WholeRunCombatClears);
                int premium = floor.GrantPressurePremium();
                if (premium > 0)
                    hud.Announce("Семейное давление", $"+{premium} мон. за глубокую комнату", 2.2f);
                ResupplyFromBackpack();
                if (!roomTookDamage && combat.GrantPerfectClear())
                    hud.Announce("Без царапин", "+20% к темпу атаки на 12 с", 2.4f);
                if (floor.ResolvePsycheRoom(roomTookDamage))
                    hud.Announce(roomTookDamage ? "Срыв" : "Утешение",
                        roomTookDamage ? "За дверью заело плёнку. За силу придётся заплатить." :
                        "Ни царапины. Под одеялом ещё горит ночник.", 3f);
            }
            MarkCheckpointDirty();
            if (room.Boss != null)
            {
                OnChallengeBossDefeated();
                ProfileProgress.DefeatedBoss(room.Boss.EncounterId, bossProfileSeconds);
                if (firstClear && RecordsDifficulty)
                    ProfileProgress.DifficultyBossDefeated(Difficulty, room.Boss.EncounterId);
                GameControls.Rumble(.76f, .44f, .42f);
            }
            if (room.IsChallenge && room.ChallengeWave == 2)
                ProfileProgress.ChallengeCleared();
            RoomCleared(room);
        }

        internal void ShowTacticalResourceReward(string value)
        {
            hud.Announce("Награда за комнату", value, 1.6f);
            MarkCheckpointDirty();
            SaveStableCheckpoint();
        }

        private void ResupplyFromBackpack()
        {
            if (Dead || health.IsDead || !combat.OwnsItem(RunItemLoadout.OldBackpack))
                return;
            int every = Floor.TacticalEncounter ? DifficultyRules.TacticalBackpackEvery : DifficultyRules.BackpackEvery;
            if (Floor.CountRegularClears() % every != 0)
                return;
            float before = health.Current;
            health.Heal(.5f);
            float recovered = health.Current - before;
            if (recovered <= 0f)
                return;
            var catalog = Resources.Load<ItemRewardCatalog>(ItemRewardCatalog.ResourcePath);
            string amount = recovered.ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));
            hud.Announce("Старый рюкзак", $"+{amount} ОЗ", 1.8f, catalog?.OldBackpackIcon);
        }

        private void RoomCleared(Stage02Room room)
        {
            if (room == current)
            {
                combat.SetRoomBattle(false);
                if (room.HasRangedThreats) FrameCurrentRoom();
            }
            projectiles?.Clear(hostileOnly: true);
            if (Stage02Audio.Active != null)
            {
                Stage02Audio.Active.SetCombat(false);
                if (room.Boss == null)
                    Stage02Audio.Active.PlayRoomClear(player.transform.position);
            }
            if (Floor == null)
                hud.Announce("ДВЕРИ ОТКРЫТЫ", string.Empty, 1.8f);
        }

        private void SavedFromDeath(Health sender)
        {
            projectiles?.PlayPickupSurge(player.transform.position);
            Stage02Audio.Active?.PlayPickup(player.transform.position);
            var catalog = Resources.Load<ItemRewardCatalog>(ItemRewardCatalog.ResourcePath);
            hud.Announce("Подарок Сони", "Спас от смертельного удара. Подарок потрачен.", 4f, catalog?.SisterGiftIcon);
        }

        private void Die(Health sender)
        {
            if (deathStarted || Completed)
                return;
            deathStarted = true;
            CloseRunJournal(RunOutcome.Defeat);
            GameControls.StopRumble();
            if (Challenge != null)
                ReportChallengeFailure();
            else
                ProfileProgress.RunDied(current?.State == Stage02Room.Progress.Active ? current.Boss?.EncounterId : null);
            FlushProfileLedger();
            if (DailyRecipe == null)
                TryDeleteRunCheckpoint();
            timeOfDeath = Time.unscaledTime;
            combat.SetControlEnabled(false);
            current?.Boss?.Abort();
            combat.SetRoomBattle(false);
            Floor?.SilenceCassette();
            projectiles?.Clear();
            stageAudio?.CutScream();
            Stage02Audio.Active?.PlayDeath(player.transform.position);
            stageAudio?.FadeOut();
        }

        private void OnApplicationFocus(bool focused)
        {
#if UNITY_EDITOR
            if (EditorCombatPreviewOpen)
                return;
#endif
            if (!focused)
            {
                if (storyLocked)
                    storyPauseOnReturn = true;
                else
                    SetPaused(true);
            }
        }

        private void OnDestroy()
        {
            if (!started)
                return;
            ReleaseStoryControl(false);
            ClearStoryArt();
            GameControls.StopRumble();
            FlushProfileLedger();
            historyCombat?.Dispose();
            if (DailyRecipe != null && Challenge != null)
                Destroy(Challenge);
            else if (Challenge != null)
                ChallengeProgress.ResetAttempt();
            if (Challenge != null || HistoryPractice)
                ProfileProgress.SuppressOrdinaryRunStats = false;
            foreach (var room in rooms)
                if (room != null)
                    room.Cleared -= RoomCleared;
            if (health != null)
            {
                health.Died -= Die;
                health.Hit -= Hit;
                health.Healed -= Healed;
                health.SavedFromDeath -= SavedFromDeath;
            }
            if (combat != null)
            {
                combat.Fired -= Fired;
                combat.Echoed -= Echoed;
            }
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
