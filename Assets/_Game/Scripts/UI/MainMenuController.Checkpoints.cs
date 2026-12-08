using System.Linq;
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
        private Text newRunLabel;
        private string originalNewRunLabel;
        private float confirmNewRunUntil = -1f;
        private RunSaveStatus confirmedStatus;

        private Selectable PrepareContinueButton()
        {
            if (!RunSaveStore.RuntimeEnabled)
                return firstHomeControl;
            checkpointStore = RunSaveStore.ForCurrentProfile();
            RunSaveResult result = checkpointStore.Load();
            Button original = firstHomeControl as Button;
            if (original == null)
                return firstHomeControl;

            newRunLabel = original.GetComponentInChildren<Text>(true);
            originalNewRunLabel = newRunLabel?.text;
            if (newRunLabel != null)
            {
                newRunLabel.resizeTextForBestFit = true;
                newRunLabel.resizeTextMinSize = Mathf.Min(23, newRunLabel.fontSize);
                newRunLabel.resizeTextMaxSize = newRunLabel.fontSize;
            }
            if (result.Status == RunSaveStatus.NotFound)
                return firstHomeControl;

            bool usable = CanContinue(result);
            var originalRect = (RectTransform)original.transform;
            // Six rows must fit on the album cover, including Continue and Archive.
            const float rowGap = 46f;
            const float rowHeight = 42f;
            var group = originalRect.parent;
            var animation = home.GetComponent<MenuPanel>();
            Vector2 Rest(RectTransform rect) =>
                animation != null ? animation.RestPosition(rect) : rect.anchoredPosition;
            Vector2 originalPosition = Rest(originalRect);
            var menuActions = group.GetComponentsInChildren<Button>(true)
                .Where(button => button.transform.parent == group)
                .Select(button => (RectTransform)button.transform)
                .OrderByDescending(rect => Rest(rect).y).ToArray();

            continueRun = Instantiate(original, group, false);
            continueRun.name = "Continue run button";
            continueRun.transform.SetSiblingIndex(original.transform.GetSiblingIndex());
            var continueRect = (RectTransform)continueRun.transform;

            void Place(RectTransform rect, Vector2 position, RectTransform before = null)
            {
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rowHeight);
                if (animation != null)
                    animation.PlaceRow(rect, position, before);
                else
                    rect.anchoredPosition = position;
            }

            Place(continueRect, originalPosition, before: originalRect);
            for (int i = 0; i < menuActions.Length; i++)
            {
                RectTransform rect = menuActions[i];
                Place(rect, new Vector2(Rest(rect).x, originalPosition.y - (i + 1) * rowGap));
            }
            var caption = continueRun.GetComponentInChildren<Text>(true);
            if (caption != null)
            {
                caption.text = CheckpointLabel(result.Status);
                caption.resizeTextForBestFit = true;
                caption.resizeTextMinSize = Mathf.Min(17, caption.fontSize);
                caption.resizeTextMaxSize = caption.fontSize;
            }
            continueRun.interactable = usable;
            continueRun.onClick = new Button.ButtonClickedEvent();
            continueRun.onClick.AddListener(ContinueCheckpoint);

            var vertical = original.navigation;
            var continuation = vertical;
            continuation.mode = Navigation.Mode.Explicit;
            continuation.selectOnUp = null;
            continuation.selectOnDown = original;
            continueRun.navigation = continuation;
            vertical.mode = Navigation.Mode.Explicit;
            vertical.selectOnUp = usable ? continueRun : null;
            original.navigation = vertical;
            return usable ? continueRun : firstHomeControl;
        }

        private static bool CanContinue(RunSaveResult result) =>
            result.Status == RunSaveStatus.Loaded || result.Status == RunSaveStatus.RecoveredBackup;

        private static string CheckpointLabel(RunSaveStatus status) => status switch
        {
            RunSaveStatus.Loaded => "Продолжить",
            RunSaveStatus.RecoveredBackup => "Из резервной копии",
            RunSaveStatus.UnsupportedVersion or RunSaveStatus.LayoutMismatch => "Сейв несовместим",
            RunSaveStatus.StorageError => "Нет доступа к сейву",
            RunSaveStatus.InvalidSnapshot => "Сейв повреждён",
            _ => "Нет сохранения"
        };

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
                    caption.text = CheckpointLabel(result.Status);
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

        private bool ConfirmNewCheckpointRun()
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
            if (Time.unscaledTime <= confirmNewRunUntil && confirmedStatus == status)
                return true;

            confirmedStatus = status;
            ShowNewRunMessage(RunSaveStore.NeedsArchive(status) ? "В архив и начать?" : "Стереть забег?");
            navigationSound?.Play();
            return false;
        }

        private void ShowNewRunMessage(string text)
        {
            confirmNewRunUntil = Time.unscaledTime + 3f;
            if (newRunLabel != null)
                newRunLabel.text = text;
        }

        private void TickCheckpointMenu()
        {
            if (confirmNewRunUntil < 0f || Time.unscaledTime <= confirmNewRunUntil || starting)
                return;
            confirmNewRunUntil = -1f;
            if (newRunLabel != null)
                newRunLabel.text = originalNewRunLabel;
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
