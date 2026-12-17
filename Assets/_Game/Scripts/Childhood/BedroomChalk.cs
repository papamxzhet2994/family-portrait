using FamilyPortrait.Controls;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    internal sealed class BedroomChalk : MonoBehaviour
    {
        private const float UnitsPerMetre = 100f;
        private const float CanvasCentreX = 9.55f;
        internal const string ObjectName = "Bedroom chalk on floor";
        private static readonly int[] Drawings = { 5, 4, 11, 2, 24 };
        private static readonly string[] Titles = {
            "Двигайся", "Целься и кричи", "Активный предмет", "Монеты: обмен", "Открой / возьми"
        };
        // Authored start-room floor. Four narrow prints sit on the flat
        // centre of the old rug; the door sketch is on the passage's bare timber.
        private static readonly Vector3[] Centres = {
            new(11.50f, .031f, .33f), new(10.16f, .031f, .32f),
            new(10.16f, .031f, -.34f), new(11.50f, .031f, -.34f),
            new(7.34f, .007f, .02f)
        };
        private static readonly float[] Slants = { -4.5f, 3f, 3.8f, -4f, -2f };
        private readonly Text[] notes = new Text[5];
        private bool populated, silent, noCoins, attackToggle;
        private int revision;
        private Gamepad pad;

        internal static void Install(Transform bedroom, Transform tutorial, bool silent, bool noCoins)
        {
            if (bedroom == null || bedroom.Find(ObjectName) != null)
                return;
            // Keep the old practice breakable: other rooms use that object as a template.
            foreach (string paper in new[] { "Paper WASD", "Paper aim", "Paper scream" })
                if (tutorial?.Find(paper) is Transform old)
                    old.gameObject.SetActive(false);

            var go = new GameObject(ObjectName, typeof(RectTransform), typeof(Canvas));
            var root = (RectTransform)go.transform;
            root.SetParent(bedroom, false);
            root.localPosition = new Vector3(CanvasCentreX, 0f, 0f);
            root.localRotation = Quaternion.Euler(90f, 0f, 0f);
            root.localScale = Vector3.one / UnitsPerMetre;
            root.sizeDelta = new Vector2(605, 188);
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            go.AddComponent<BedroomChalk>().SetUp(root, silent, noCoins);
        }

        private void SetUp(RectTransform root, bool cannotScream, bool cannotSpend)
        {
            silent = cannotScream;
            noCoins = cannotSpend;
            var style = Resources.Load<BedroomChalkStyle>(BedroomChalkStyle.ResourcePath);
            Font keyboard = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font marker = style?.Handwriting ?? keyboard;
            Color paint = style != null ? style.Chalk : (Color)new Color32(222, 201, 168, 225);

            for (int i = 0; i < Titles.Length; i++)
            {
                Vector3 centre = Centres[i];
                var position = new Vector2(centre.x - CanvasCentreX, centre.z) * UnitsPerMetre;
                var mark = Box(root, Titles[i], position, new Vector2(128f, 60f));
                mark.localPosition = new Vector3(position.x, position.y, -centre.y * UnitsPerMetre);
                mark.localRotation = Quaternion.Euler(0f, 0f, Slants[i]);
                var shape = Box(mark, "Chalk drawing", new Vector2(-45f, 1f), new Vector2(37, 37));
                var graphic = shape.gameObject.AddComponent<Image>();
                graphic.sprite = UI.AlbumKit.Mark(Drawings[i]);
                graphic.color = new Color32(255, 243, 211, 235);
                graphic.raycastTarget = false;
                var underline = UI.AlbumKit.Paste(mark, "Chalk trace", UI.AlbumKit.Art.scratch, 15, 2, 84, 5, 1);
                underline.color = paint;

                MakeText(mark, "Handwritten action", marker, Titles[i], 20, paint,
                    new Vector2(17f, 15f), new Vector2(91f, 24f));
                notes[i] = MakeText(mark, "Current binding", keyboard, "", 14, paint,
                    new Vector2(17f, -11f), new Vector2(91f, 31f));
            }

            populated = true;
            RefreshBindings(force: true);
        }

        private void Update()
        {
            if (populated)
                RefreshBindings(force: false);
        }

        private void RefreshBindings(bool force)
        {
            Gamepad active = GameControls.FloorHintPad;
            int current = GameControls.BindingRevision;
            bool toggle = AccessibilitySettings.ToggleAttack;
            if (!force && revision == current && pad == active && attackToggle == toggle)
                return;
            revision = current;
            attackToggle = toggle;
            pad = active;
            var labels = BedroomChalkBindings.Read(active, silent, noCoins);
            notes[0].text = labels.Move;
            notes[1].text = labels.Attack;
            notes[2].text = labels.Active;
            notes[3].text = labels.Spend;
            notes[4].text = labels.Interact;
        }

        private static RectTransform Box(Transform parent, string name, Vector2 at, Vector2 size)
        {
            var box = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            box.SetParent(parent, false);
            box.anchorMin = box.anchorMax = box.pivot = Vector2.one * .5f;
            box.anchoredPosition = at;
            box.sizeDelta = size;
            return box;
        }

        private static Text MakeText(Transform parent, string name, Font font, string title,
            int size, Color paint, Vector2 centre, Vector2 bounds)
        {
            var text = Box(parent, name, centre, bounds).gameObject.AddComponent<Text>();
            text.font = font;
            text.text = title;
            text.fontSize = size;
            text.color = paint;
            text.alignment = TextAnchor.MiddleLeft;
            text.lineSpacing = 1f;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = size;
            return text;
        }
    }
}
