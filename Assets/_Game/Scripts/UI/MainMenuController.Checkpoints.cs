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

        private Selectable PrepareContinueButton()
        {
            if (!RunSaveStore.RuntimeEnabled)
                return firstHomeControl;
            checkpointStore = RunSaveStore.ForCurrentProfile();
            if (!CanContinue(checkpointStore.Load()))
                return firstHomeControl;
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
                caption.text = "Продолжить";
            continueRun.onClick = new Button.ButtonClickedEvent();
            continueRun.onClick.AddListener(ContinueCheckpoint);

            var vertical = original.navigation;
            var continuation = vertical;
            continuation.mode = Navigation.Mode.Explicit;
            continuation.selectOnUp = null;
            continuation.selectOnDown = original;
            continueRun.navigation = continuation;
            vertical.mode = Navigation.Mode.Explicit;
            vertical.selectOnUp = continueRun;
            original.navigation = vertical;
            return continueRun;
        }

        private static bool CanContinue(RunSaveResult result) =>
            result.Status == RunSaveStatus.Loaded || result.Status == RunSaveStatus.RecoveredBackup;

        private void ContinueCheckpoint()
        {
            if (starting)
                return;
            RunSaveResult result = checkpointStore.Load();
            if (!CanContinue(result))
            {
                continueRun.interactable = false;
                EventSystem.current.SetSelectedGameObject(firstHomeControl.gameObject);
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
            if (continueRun == null || !continueRun.interactable || Time.unscaledTime <= confirmNewRunUntil)
                return true;
            confirmNewRunUntil = Time.unscaledTime + 3f;
            if (newRunLabel != null)
                newRunLabel.text = "Стереть забег?";
            navigationSound.Play();
            return false;
        }

        private void TickCheckpointMenu()
        {
            if (confirmNewRunUntil < 0f || Time.unscaledTime <= confirmNewRunUntil || starting)
                return;
            confirmNewRunUntil = -1f;
            if (newRunLabel != null)
                newRunLabel.text = originalNewRunLabel;
        }

        private void ClearCheckpointForNewGame()
        {
            PendingRunCheckpoint.Set(null);
            if (!RunSaveStore.RuntimeEnabled)
                return;
            RunSaveStore store = checkpointStore ?? RunSaveStore.ForCurrentProfile();
            var result = store.Clear();
            if (result.Status != RunSaveStatus.Cleared)
                Debug.LogWarning($"CHILDHOOD I: could not clear old checkpoint ({result.Status}).", this);
        }
    }
}
