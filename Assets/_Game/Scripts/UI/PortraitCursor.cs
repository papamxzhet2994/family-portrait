using FamilyPortrait.Childhood;
using FamilyPortrait.Controls;
using FamilyPortrait.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace FamilyPortrait.UI
{
    // One native cursor across scenes. Never draws a raycastable UI element or
    // moves the actual pointer; PlayerCombat still reads Mouse.current.position.
    [DefaultExecutionOrder(500)]
    [DisallowMultipleComponent]
    internal sealed class PortraitCursor : MonoBehaviour
    {
        internal enum Style { System, Hidden, Album, Aim }

        internal const string MenuResource = "PortraitCursors/AlbumPointer";
        internal const string AimResource = "PortraitCursors/ScreamReticle";
        internal static readonly Vector2 MenuHotspot = new(3f, 2f);
        internal static readonly Vector2 AimHotspot = new(16f, 16f);

        private static PortraitCursor owner;
        private Texture2D menuTexture, aimTexture;
        private Stage02Run run;
        private Scene cachedScene;
        private bool cinematic, hasApplied;
        private Style applied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (owner != null)
                return;
            var root = new GameObject("Family Portrait · mouse cursor");
            DontDestroyOnLoad(root);
            owner = root.AddComponent<PortraitCursor>();
        }

        private void Awake()
        {
            menuTexture = Resources.Load<Texture2D>(MenuResource);
            aimTexture = Resources.Load<Texture2D>(AimResource);
        }

        private void LateUpdate()
        {
            if (!Application.isFocused)
            {
                Apply(Style.System);
                return;
            }

            // Only scan the active scene when it changes. The intro preloads
            // Childhood additively; its inactive gameplay must not win early.
            Scene scene = SceneManager.GetActiveScene();
            if (scene != cachedScene)
            {
                cachedScene = scene;
                run = null;
                cinematic = scene.name == "Intro" || scene.name == "IntroAnimatic";
                if (scene.IsValid() && scene.isLoaded)
                    foreach (GameObject root in scene.GetRootGameObjects())
                    {
                        run = root.GetComponentInChildren<Stage02Run>(true);
                        if (run != null)
                            break;
                    }
            }

            Apply(SelectStyle(true, Mouse.current != null, GameControls.UsingGamepad,
                FloorTransitionPlayer.IsPlaying || ChildhoodIIStoryPlayer.IsPlaying,
                run != null, run != null && run.PointerInMenu,
                run != null && run.PointerCanAim, cinematic));
        }

        internal static Style SelectStyle(bool focused, bool mousePresent, bool usingGamepad,
            bool interactiveFilm, bool hasRun, bool runMenu, bool canAim, bool cinematic)
        {
            if (!focused)
                return Style.System;
            if (!mousePresent || usingGamepad)
                return Style.Hidden;
            if (interactiveFilm)
                return Style.Album;
            if (hasRun)
                return runMenu ? Style.Album : canAim ? Style.Aim : Style.Hidden;
            return cinematic ? Style.Hidden : Style.Album;
        }

        private void Apply(Style style)
        {
            if (hasApplied && applied == style)
                return;
            hasApplied = true;
            applied = style;

            if (style == Style.Hidden)
            {
                Cursor.visible = false;
                return;
            }

            Texture2D texture = style == Style.Album ? menuTexture : style == Style.Aim ? aimTexture : null;
            Vector2 hotspot = texture == null ? Vector2.zero : style == Style.Album ? MenuHotspot : AimHotspot;
            // Auto uses the low-latency OS cursor where available. Missing art
            // safely falls back to the system pointer with a legal hotspot.
            Cursor.SetCursor(texture, hotspot, CursorMode.Auto);
            Cursor.visible = true;
        }

        private void OnApplicationFocus(bool focused)
        {
            hasApplied = false;
            if (!focused)
                Apply(Style.System);
        }

        private void OnApplicationQuit() => Apply(Style.System);

        private void OnDestroy()
        {
            if (owner != this)
                return;
            owner = null;
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            Cursor.visible = true;
        }
    }
}
