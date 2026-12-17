#if UNITY_EDITOR && !FAMILY_PORTRAIT_CHILDHOOD_DEMO
using System.Collections.Generic;
using FamilyPortrait.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FamilyPortrait.UI
{
    public sealed partial class MainMenuController
    {
        private bool previewingFloorTransition;
        private int floorTransitionPreviewClosedFrame = -1;
        private GameObject focusBeforeFloorTransitionPreview;

        private bool PreviewConsumesMenuInput =>
            previewingFloorTransition || floorTransitionPreviewClosedFrame == Time.frameCount;

        /// <summary>Editor preview only: enumerate imported films without granting archive progress.</summary>
        public static IReadOnlyList<string> FloorTransitionPreviewTitles()
        {
            var entries = GetValidPreviewEntries();
            var titles = new string[entries.Count];
            for (int i = 0; i < entries.Count; i++)
                titles[i] = entries[i].Title;
            return titles;
        }

        public bool CanPreviewFloorTransitions =>
            Application.isPlaying && isActiveAndEnabled && gameObject.scene.name == "MainMenu" &&
            home != null && currentPanel == home && home.activeInHierarchy && !starting &&
            !PreviewConsumesMenuInput && !FloorTransitionPlayer.IsPlaying && !ChildhoodIIStoryPlayer.IsPlaying;

        public bool TryPreviewFloorTransition(int index, bool showFloorMarks, out string error)
        {
            if (!CanPreviewFloorTransitions)
            {
                error = "Для просмотра нужен открытый главный экран MainMenu в Play Mode.";
                return false;
            }

            var entries = GetValidPreviewEntries();
            if (index < 0 || index >= entries.Count || FloorTransitionCatalog.Music == null)
            {
                error = "Заставка или её музыка не импортирована.";
                return false;
            }

            var entry = entries[index];
            previewingFloorTransition = true;
            focusBeforeFloorTransitionPreview = EventSystem.current?.currentSelectedGameObject;
            EventSystem.current?.SetSelectedGameObject(null);
            SetTransitionReplayActive(true);
            // Do not invoke the gameplay handoff or MarkShown. No checkpoint, random selection,
            // profile discovery, floor swap, or last-shown preference changes take place here.
            if (!FloorTransitionPlayer.TryPlay(transform, entry.Clip, FloorTransitionCatalog.Music,
                showFloorMarks ? "CHILDHOOD I" : null, showFloorMarks ? "CHILDHOOD II" : null,
                replayMusicOutput, null, EndFloorTransitionPreview, EndFloorTransitionPreview,
                entry.Width, entry.Height))
            {
                EndFloorTransitionPreview();
                error = "Не удалось открыть видео. Проверь импорт ролика и окно Game.";
                return false;
            }

            error = null;
            return true;
        }

        private static IReadOnlyList<FloorTransitionCatalog.Entry> GetValidPreviewEntries()
        {
            var result = new List<FloorTransitionCatalog.Entry>();
            foreach (var entry in FloorTransitionCatalog.Entries)
                if (entry.Clip != null)
                    result.Add(entry);
            return result;
        }

        private void EndFloorTransitionPreview()
        {
            if (!previewingFloorTransition)
                return;
            previewingFloorTransition = false;
            floorTransitionPreviewClosedFrame = Time.frameCount;
            SetTransitionReplayActive(false);
            if (focusBeforeFloorTransitionPreview != null && focusBeforeFloorTransitionPreview.activeInHierarchy)
                EventSystem.current?.SetSelectedGameObject(focusBeforeFloorTransitionPreview);
            focusBeforeFloorTransitionPreview = null;
        }
    }
}
#endif
