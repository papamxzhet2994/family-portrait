using UnityEngine;
using UnityEngine.UI;
using static FamilyPortrait.Editor.ApartmentSet;
using static FamilyPortrait.Editor.PrototypeUI;

namespace FamilyPortrait.Editor
{
    internal static class IntroV4Phone
    {
        internal static readonly Vector3 FamilyPosition = new(.60f, 1.05f, 1.29f);
        internal static readonly Vector3 ChatPosition = new(10.985f, .635f, -.51f);
        private static readonly Color ScreenInk = PrototypeArt.Hex("#E1D8C7");
        private static readonly Color ScreenBackground = PrototypeArt.Hex("#24262B");

        internal const string SonyaText = "Скинь трек. Мне правда интересно.";
        internal const string DraftStart = "Почему ты";
        internal const string DraftText = "Почему ты всегда…";

        internal static void Stage(IntroTimelineAuthoring edit, Transform apartment, Transform bedroomActor)
        {
            edit.Section("Телефон");
            var art = new PrototypeArt();
            Transform familyPhone = Phone(apartment, "Elena's timer", FamilyPosition,
                Quaternion.Euler(4f, -9f, 0), art, out RectTransform timer);
            Label(timer, "Camera", "КАМЕРА", 30, new(0, 174), new(232, 46), TextAnchor.MiddleCenter);
            var digits = new[] { "3", "2", "1" };
            for (int i = 0; i < digits.Length; i++)
            {
                var digit = Label(timer, "Timer " + digits[i], digits[i], 114, new(0, 34), new(188, 140),
                    TextAnchor.MiddleCenter);
                edit.Show(digit.gameObject, "Таймер · " + digits[i], (32.65 + i, 33.65 + i));
            }
            Box(familyPhone, "Small stand", 0, -.154f, .025f, .083f, .154f, .075f, art.Charcoal);
            edit.Show(familyPhone.gameObject, "Телефон Елены", (25, IntroV4.Photo), (37.25, 38.5));

            Transform chatPhone = Phone(bedroomActor, "Adam's messages", ChatPosition,
                Quaternion.Euler(48f, -13f, -8f), art, out RectTransform chat);
            Label(chat, "Conversation", "Соня", 31, new(0, 173), new(215, 54), TextAnchor.MiddleLeft);
            Panel(chat, "Header border", new(0, 142), new(240, 2), PrototypeArt.Hex("#5F624F"));
            RectTransform message = Panel(chat, "Message from Sonya", new(-5, 65), new(225, 133),
                PrototypeArt.Hex("#383B38"));
            Label(message, "Body", SonyaText,
                24, Vector2.zero, new(201, 111), TextAnchor.MiddleLeft);
            RectTransform input = Panel(chat, "Input line", new(0, -50), new(224, 52), PrototypeArt.Hex("#353439"));
            var caret = Label(input, "Cursor", "│", 26, Vector2.zero, new(198, 37), TextAnchor.MiddleLeft);
            var shortDraft = Label(input, "Draft begins", DraftStart, 25, Vector2.zero, new(198, 37), TextAnchor.MiddleLeft);
            var draft = Label(input, "Unsent draft", DraftText, 25, Vector2.zero, new(198, 37), TextAnchor.MiddleLeft);
            edit.Show(caret.gameObject, "Пустая строка", (49.0, 50.55), (52.25, 53.1));
            edit.Show(shortDraft.gameObject, "Адам начинает печатать", (50.55, 51.05), (52.05, 52.25));
            edit.Show(draft.gameObject, "Черновик", (51.05, 52.05));
            edit.Show(chatPhone.gameObject, "Телефон Адама", (48.72, 53.1));
            edit.Drive(chatPhone, "Вибрация телефона", curves => curves.Positions("",
                (0, chatPhone.localPosition), (48.82, chatPhone.localPosition), (48.88, chatPhone.localPosition + new Vector3(.003f, 0, 0)),
                (48.94, chatPhone.localPosition - new Vector3(.003f, 0, 0)), (49.01, chatPhone.localPosition)));
        }

        internal static void BuildPhotoFrame(RectTransform frame)
        {
            Color graphite = PrototypeArt.Hex("#222326");
            foreach (Transform edge in frame)
                edge.GetComponent<Image>().color = graphite;
            RectTransform slot = Panel(frame, "Camera slot", Vector2.zero, new(62, 5), PrototypeArt.Hex("#111215"));
            slot.anchorMin = slot.anchorMax = new Vector2(.5f, .95f);
            RectTransform gallery = Label(frame, "Gallery", "Фото", 19, Vector2.zero, new(226, 31), TextAnchor.MiddleCenter).rectTransform;
            gallery.anchorMin = gallery.anchorMax = new Vector2(.5f, .065f);
        }

        internal static Text Label(Transform parent, string name, string text, int size, Vector2 position,
            Vector2 dimensions, TextAnchor alignment)
        {
            var view = Region(parent, name, new(.5f, .5f), position, dimensions).gameObject.AddComponent<Text>();
            view.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            view.text = text;
            view.fontSize = size;
            view.color = ScreenInk;
            view.alignment = alignment;
            view.raycastTarget = false;
            return view;
        }

        private static Transform Phone(Transform parent, string name, Vector3 position, Quaternion rotation,
            PrototypeArt art, out RectTransform face)
        {
            Transform body = Group(parent, name);
            body.SetPositionAndRotation(position, rotation);
            Box(body, "Dark casing", 0, 0, 0, .118f, .213f, .013f, art.Charcoal);
            Box(body, "Camera lens", .035f, .08f, .008f, .021f, .021f, .009f, art.Black);
            Box(body, "Earpiece", 0, .098f, -.0065f, .024f, .002f, .002f, art.Black);

            face = Region(body, "Phone screen", new(.5f, .5f), Vector2.zero, new(240, 420));
            face.localPosition = new Vector3(0, 0, -.0072f);
            face.localScale = Vector3.one * .00045f;
            face.gameObject.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            face.gameObject.AddComponent<Image>().color = ScreenBackground;
            return body;
        }

        private static RectTransform Panel(Transform parent, string name, Vector2 position, Vector2 dimensions, Color color)
        {
            RectTransform rect = Region(parent, name, new(.5f, .5f), position, dimensions);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }
    }
}
