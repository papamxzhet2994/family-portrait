using FamilyPortrait.Saving;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FamilyPortrait.UI
{
    public sealed partial class MainMenuController
    {
        private RunSaveStore checkpointStore;
        private Button continueRun;
        private GameObject checkpointSlip;
        private float confirmNewRunUntil = -1f;
        private RunSaveStatus confirmedStatus;
        private RunDifficulty confirmedDifficulty;

        private Selectable PrepareContinueButton()
        {
            if (!RunSaveStore.RuntimeEnabled)
                return firstHomeControl;
            checkpointStore = RunSaveStore.ForCurrentProfile();
            RunSaveResult result = checkpointStore.Load();
            if (result.Status == RunSaveStatus.NotFound)
                return firstHomeControl;

            bool usable = CanContinue(result);
            continueRun = MenuPaper.Action(home.transform, "Continue run button", CheckpointLabel(result),
                Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), ContinueCheckpoint, usable);
            continueRun.interactable = usable;
            if (usable && result.Snapshot?.player != null)
            {
                var state = result.Snapshot;
                var sheet = AlbumKit.Scrap(home.transform, "Current save", -498, -269, 456, 134, 5);
                checkpointSlip = sheet.gameObject;
                AlbumKit.Paste(sheet.transform, "Remember", AlbumKit.Mark(30), -157, 2, 89, 85, -8);
                var chapter = IsThirdFloorSlot(state) ? "SCHOOL I" : IsSecondFloorSlot(state) ? "CHILDHOOD II" : "CHILDHOOD I";
                MenuPaper.Text(sheet.transform, "Chapter", chapter, AlbumKit.Art.hand, 33, 134, 9, 300, 41);
                var elapsed = System.TimeSpan.FromSeconds(Mathf.Clamp(state.elapsedSeconds, 0, 864000));
                string time = $"{(int)elapsed.TotalMinutes}:{elapsed.Seconds:00}";
                MenuPaper.Text(sheet.transform, "Time", $"Адам  ·  {time}  ·  {state.player.itemIds?.Length ?? 0} предм.",
                    AlbumKit.Art.hand, 26, 134, 48, 304, 36);
                MenuPaper.Text(sheet.transform, "Life", $"Здоровье  {state.player.health:0.#} / {state.player.maxHealth:0.#}",
                    AlbumKit.Art.hand, 25, 134, 81, 290, 36).color = MenuPaper.Accent;
            }
            return usable ? continueRun : firstHomeControl;
        }

        private static bool CanContinue(RunSaveResult result)
        {
#if FAMILY_PORTRAIT_CHILDHOOD_DEMO
            if (IsSecondFloorSlot(result.Snapshot) || IsThirdFloorSlot(result.Snapshot))
                return false;
#endif
            return result.Status == RunSaveStatus.Loaded || result.Status == RunSaveStatus.RecoveredBackup;
        }

        private static bool IsSecondFloorSlot(RunSnapshot snapshot) =>
            snapshot != null && (snapshot.floorId == RunSnapshot.ChildhoodSecondFloor || snapshot.advanceToSecondFloor);

        private static bool IsThirdFloorSlot(RunSnapshot snapshot) =>
            snapshot != null && (snapshot.IsThirdFloor || snapshot.advanceToThirdFloor);

        private static string CheckpointMode(RunSnapshot snapshot) =>
            DifficultyMenuView.Name(snapshot.difficulty) +
            (IsThirdFloorSlot(snapshot) ? " · SCHOOL I" : IsSecondFloorSlot(snapshot) ? " · CHILDHOOD II" : "");

        private static string CheckpointLabel(RunSaveResult result)
        {
#if FAMILY_PORTRAIT_CHILDHOOD_DEMO
            if (IsSecondFloorSlot(result.Snapshot) || IsThirdFloorSlot(result.Snapshot))
                return "Сейв полной версии";
#endif
            return result.Status switch
            {
                RunSaveStatus.Loaded => "Продолжить · " + CheckpointMode(result.Snapshot),
                RunSaveStatus.RecoveredBackup => "Из копии · " + CheckpointMode(result.Snapshot),
                RunSaveStatus.UnsupportedVersion or RunSaveStatus.LayoutMismatch => "Сейв несовместим",
                RunSaveStatus.StorageError => "Нет доступа к сейву",
                RunSaveStatus.InvalidSnapshot => "Сейв повреждён",
                _ => "Нет сохранения"
            };
        }

        private void ContinueCheckpoint()
        {
            if (starting)
                return;
            RunSaveResult result = checkpointStore.Load();
            if (!CanContinue(result))
            {
                continueRun.interactable = false;
                var caption = continueRun.GetComponentInChildren<Text>(true);
                if (caption != null)
                    caption.text = CheckpointLabel(result);
                LayoutCover();
                EventSystem.current?.SetSelectedGameObject(firstHomeControl.gameObject);
                return;
            }

            if (!transition.Load(PendingRunCheckpoint.ChildhoodScene))
                return;
            PendingRunCheckpoint.Set(result.Snapshot);
            starting = true;
            EventSystem.current.SetSelectedGameObject(null);
            navigationSound.Play();
        }

        private bool ConfirmNewCheckpointRun(RunDifficulty difficulty)
        {
            if (!RunSaveStore.RuntimeEnabled)
                return true;
            checkpointStore ??= RunSaveStore.ForCurrentProfile();
            RunSaveStatus status = checkpointStore.Load().Status;
            if (status == RunSaveStatus.NotFound)
                return true;
            if (status == RunSaveStatus.StorageError)
            {
                ShowNewRunMessage("Нет доступа к сейву");
                return false;
            }
            if (Time.unscaledTime <= confirmNewRunUntil && confirmedStatus == status && confirmedDifficulty == difficulty)
                return true;

            confirmedStatus = status;
            confirmedDifficulty = difficulty;
            string mode = DifficultyMenuView.Name(difficulty);
            ShowNewRunMessage(RunSaveStore.NeedsArchive(status)
                ? $"Сохранение уйдёт в архив. Нажми {mode} ещё раз."
                : $"Текущий забег будет заменён. Нажми {mode} ещё раз.");
            navigationSound?.Play();
            return false;
        }

        private void ShowNewRunMessage(string text)
        {
            confirmNewRunUntil = Time.unscaledTime + 3f;
            difficultyMenu?.Say(text);
        }

        private void TickCheckpointMenu()
        {
            if (checkpointSlip && currentPanel == home)
            {
                bool show = EventSystem.current && EventSystem.current.currentSelectedGameObject == continueRun.gameObject;
                if (show != checkpointSlip.activeSelf) checkpointSlip.SetActive(show);
            }
            if (confirmNewRunUntil < 0f || starting)
                return;
            bool lostFocus = difficultyMenu != null && currentPanel == difficultyMenu.Panel && EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject != difficultyMenu.ModeTarget(confirmedDifficulty)?.gameObject;
            if (Time.unscaledTime > confirmNewRunUntil || lostFocus)
                ResetNewRunConfirmation();
        }

        private void ResetNewRunConfirmation()
        {
            confirmNewRunUntil = -1f;
            difficultyMenu?.Say(null);
        }

        private bool PrepareNewCheckpointRun()
        {
            if (RunSaveStore.RuntimeEnabled)
            {
                RunSaveStore store = checkpointStore ?? RunSaveStore.ForCurrentProfile();
                RunSnapshot previous = store.Load().Snapshot;
                var result = store.PrepareNewRun();
                if (result.Status != RunSaveStatus.Cleared)
                {
                    // A retry is a new confirmation, not permission to force a failing write.
                    confirmedStatus = RunSaveStatus.StorageError;
                    ShowNewRunMessage("Не удалось начать");
                    Debug.LogWarning($"CHILDHOOD I: could not prepare a new run ({result.Status}).", this);
                    return false;
                }
                FamilyPortrait.Childhood.Stage02Run.ArchiveAbandonedCheckpoint(previous);
            }

            PendingRunCheckpoint.Set(null);
            return true;
        }
    }
}
