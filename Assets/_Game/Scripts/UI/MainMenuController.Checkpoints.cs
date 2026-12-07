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
            var originalRect = (RectTransform)original.transform;
            // Keep the title and top button in place: move the existing stack down by one normal gap.
            var group = originalRect.parent;
            var menuActions = group.GetComponentsInChildren<Button>(true)
                .Where(button => button.transform.parent == group).ToArray();
            float top = originalRect.anchoredPosition.y;
            float next = menuActions.Select(item => ((RectTransform)item.transform).anchoredPosition.y)
                .Where(y => y < top - .5f).DefaultIfEmpty(top - 49f).Max();
            float gap = Mathf.Clamp(top - next, 30f, 85f);
            foreach (Button item in menuActions)
            {
                var rect = (RectTransform)item.transform;
                rect.anchoredPosition -= Vector2.up * gap;
            }
            continueRun = Instantiate(original, group, false);
            continueRun.name = "Continue run button";
            continueRun.transform.SetSiblingIndex(original.transform.GetSiblingIndex());
            ((RectTransform)continueRun.transform).anchoredPosition += Vector2.up * gap;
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
                newRunLabel.text = "Удалить забег и начать?";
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
