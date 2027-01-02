using FamilyPortrait.UI;
using UnityEngine;
using UnityEngine.UI;

namespace FamilyPortrait.Childhood
{
    public sealed partial class Stage02Hud
    {
        internal enum Mood { Everyday, Rare, Curse, Memory }

        private MarginNotes margin;
        private Image bossStamp, reaction, rewardLine, rewardSeal, endingSketch;
        private Sprite expression;
        private Text aside;
        private RectTransform toast, vitalStrip;
        private float mapPressedAt;
        private bool heldMap;
        private GameObject difficultyBadge;

        private void UpdateMap()
        {
            if (map == null) return;
            if (Controls.GameControls.Pressed(Controls.ControlAction.Map))
            {
                map.ToggleSize();
                mapPressedAt = Time.unscaledTime;
                heldMap = map.Expanded;
            }
            if (heldMap && !Controls.GameControls.Held(Controls.ControlAction.Map))
            {
                if (map.Expanded && Time.unscaledTime - mapPressedAt >= .32f) map.ToggleSize();
                heldMap = false;
            }
            if (difficultyBadge && difficultyBadge.activeSelf != map.Expanded)
                difficultyBadge.SetActive(map.Expanded);
            map.RefreshBindingHint();
        }
        private static int BossIndex(string id) => id switch
        {
            "mr_cuddles" => 17, "no_signal" => 18, "puppet_master" => 19,
            "other_me" => 20, "uninvited" => 21, _ => 16
        };

        private void PrepareAlbum()
        {
            if (view.TryGetComponent<CanvasScaler>(out var scaler))
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            // Keep moving ink off the pause and settings canvas. No raycaster is needed in play.
            if (!hudArea.TryGetComponent<Canvas>(out _)) hudArea.gameObject.AddComponent<Canvas>();
            margin = new MarginNotes(hudArea);
            view.itemSlot.SetActive(false);
            vitalStrip = (RectTransform)view.healthCount.transform.parent;
            var plate = vitalStrip;
            plate.anchoredPosition = new Vector2(17, -17);
            plate.sizeDelta = new Vector2(255, 40);
            plate.GetComponent<Image>().enabled = false;
            view.pulseAccent.enabled = false;
            plate.Find("Pulse underline")?.gameObject.SetActive(false);
            var count = view.healthCount;
            // The authored label retains its exact health text, including half-hearts,
            // but does not duplicate the visible heart strip.
            count.enabled = false;
            count.font = AlbumKit.Art.hand;
            count.fontSize = 23;
            count.color = new Color32(252, 227, 183, 255);
            count.gameObject.AddComponent<Shadow>().effectColor = Color.black;
            count.rectTransform.anchorMin = count.rectTransform.anchorMax = Vector2.one;
            count.rectTransform.pivot = new Vector2(1, .5f);
            count.rectTransform.anchoredPosition = new Vector2(-1, -20);
            count.rectTransform.sizeDelta = new Vector2(69, 34);
            for (int i = 0; i < stitches.Length; i++)
            {
                var cell = (RectTransform)stitches[i].transform.parent;
                var hollow = cell.GetComponent<Image>();
                hollow.sprite = AlbumKit.Mark(1);
                hollow.color = Color.white;
                hollow.type = Image.Type.Simple;
                cell.anchoredPosition = new Vector2(i * 30, -5 - i % 2);
                cell.sizeDelta = new Vector2(29, 29);
                cell.localRotation = Quaternion.Euler(0, 0, (i % 3 - 1) * 6);
                cell.Find("Notch")?.gameObject.SetActive(false);
                var ink = stitches[i];
                ink.sprite = AlbumKit.Mark(0);
                ink.type = Image.Type.Filled;
                ink.fillMethod = Image.FillMethod.Horizontal;
                ink.fillOrigin = 0;
                ink.color = Color.white;
                ink.rectTransform.anchorMin = Vector2.zero;
                ink.rectTransform.anchorMax = Vector2.one;
                ink.rectTransform.offsetMin = ink.rectTransform.offsetMax = Vector2.zero;
            }

            var room = view.roomName.transform.parent;
            room.GetComponent<Image>().sprite = AlbumKit.Art.strip;
            room.Find("Room accent")?.gameObject.SetActive(false);
            var pickup = view.pickupPrompt;
            ((RectTransform)pickup.transform).sizeDelta = new Vector2(296, 45);
            if (pickup.transform.Find("Action") is RectTransform action)
                action.sizeDelta = new Vector2(238, 42);
            pickup.GetComponent<Image>().sprite = AlbumKit.Art.strip;
            if (pickup.transform.Find("Key cap")?.GetComponent<Image>() is Image key)
                key.sprite = AlbumKit.Art.brush;

            var card = view.overlayCard;
            AlbumKit.Sheet(card.GetComponent<Image>());
            card.transform.Find("Divider").GetComponent<Image>().sprite = AlbumKit.Art.scratch;
            view.overlayTitle.font = AlbumKit.Art.hand;
            view.overlayTitle.color = MenuPaper.Accent;
            foreach (var button in card.GetComponentsInChildren<Button>(true))
            {
                button.transform.Find("Selection rail")?.gameObject.SetActive(false);
                var label = button.GetComponentInChildren<Text>(true);
                MenuPaper.Button(button, label);
                label.font = AlbumKit.Art.hand;
                label.fontSize = 26;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 16;
                label.resizeTextMaxSize = 26;
            }
            toast = (RectTransform)view.notice.transform;
            toast.sizeDelta = new Vector2(504, 114);
            toast.anchorMin = toast.anchorMax = toast.pivot = new Vector2(.5f, 1);
            toast.GetComponent<Image>().sprite = AlbumKit.Art.strip;
            toast.GetComponent<Image>().color = Color.white;
            toast.Find("Item marker")?.gameObject.SetActive(false);
            toast.Find("Item top rule")?.gameObject.SetActive(false);
            noticeIcon = AlbumKit.Paste(toast, "Reward ink stamp", null, -196, 1, 90, 90, 6);
            noticeIcon.preserveAspect = true;
            reaction = AlbumKit.Paste(toast, "Adam response", null, 212, 24, 64, 64, -12);
            rewardLine = AlbumKit.Paste(toast, "Reward pencil", AlbumKit.Art.scratch, 18, 7, 315, 7);
            rewardLine.type = Image.Type.Filled;
            rewardLine.fillMethod = Image.FillMethod.Horizontal;
            rewardSeal = AlbumKit.Paste(toast, "Memory seal", null, 211, -30, 45, 45, 9);
            var ribbon = AlbumKit.Paste(toast, "Adam's note", AlbumKit.Art.brush, -6, -64, 311, 35, 2);
            ribbon.color = new Color32(38, 22, 16, 236);
            aside = MenuPaper.Text(ribbon.transform, "Aside", "", AlbumKit.Art.hand, 23, 12, 0, 287, 35);
            aside.alignment = TextAnchor.MiddleCenter;
            aside.color = new Color32(255, 234, 205, 255);
            view.noticeTitle.font = AlbumKit.Art.hand;
            view.noticeDetail.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private void ResultSketch(bool completed)
        {
            if (!completed && !run.Dead) return;
            if (!endingSketch)
            {
                endingSketch = AlbumKit.Paste(view.overlayCard.transform, "Last drawing", AlbumKit.Mark(completed ? 13 : 15),
                    -156, 0, 94, 94, 11);
                endingSketch.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                endingSketch.rectTransform.anchorMin = endingSketch.rectTransform.anchorMax = new Vector2(.5f, 1);
                var evidence = run.ResultReport;
                if (evidence == null) return;
                int cause = completed ? 26 : evidence.deathReason switch
                {
                    "time-limit" => 6, "boss" => BossIndex(evidence.lastAttackerId),
                    "enemy" => 23, "hazard" => 11, "self" => 4, _ => 34
                };
                var seal = AlbumKit.Paste(view.overlayCard.transform, "Final mark", AlbumKit.Mark(cause),
                    154, -189, 73, 73, -13);
                seal.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                seal.rectTransform.anchorMin = seal.rectTransform.anchorMax = new Vector2(.5f, 1);
            }
        }

        internal void Pickup(RunPickup pickup, string effect, bool rare)
        {
            string id = pickup is CatalogPickup catalogItem ? catalogItem.ItemId :
                pickup is SilencedPickup ? "silenced" : "broken_microphone";
            var mood = id is "family_portrait" or "childhood_photograph" or "sister_gift" ? Mood.Memory :
                rare || pickup is CatalogPickup item && margin.Catalog && margin.Catalog.IsRarePassive(item) ? Mood.Rare : Mood.Everyday;
            if (run.Player.BuildRecipeEnabled && margin.Catalog != null)
                effect += $" · Q{margin.Catalog.Quality(id)}";
            Reward(pickup.ItemName, effect, 5, pickup.Icon ? pickup.Icon :
                AlbumKit.Mark(pickup is SilencedPickup ? 32 : 31), mood, id);
        }

        internal void Reward(string title, string body, float seconds, Sprite icon, Mood mood, string itemId = null)
        {
            showingPsychePreview = false;
            bool illustrated = icon != null;
            aside.text = PickupNotes.For(itemId);
            aside.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(aside.text));
            noticeIcon.sprite = icon;
            noticeIcon.gameObject.SetActive(illustrated);
            reaction.gameObject.SetActive(illustrated);
            expression = AlbumKit.Mark(mood switch { Mood.Curse => 14, Mood.Memory => 15, Mood.Rare => 13, _ => 12 });
            reaction.sprite = AccessibilitySettings.EffectsIntensity > 0 ? AlbumKit.Mark(12) : expression;
            rewardSeal.gameObject.SetActive(illustrated && mood != Mood.Everyday);
            rewardSeal.sprite = mood switch
            {
                Mood.Curse => AlbumKit.Mark(34),
                Mood.Rare => AlbumKit.Mark(26),
                Mood.Memory => AlbumKit.Mark(35),
                _ => null
            };
            rewardLine.color = view.noticeTitle.color = mood switch
            {
                Mood.Curse => new Color32(115, 20, 33, 255),
                Mood.Memory => new Color32(43, 69, 84, 255),
                Mood.Rare => new Color32(134, 72, 10, 255),
                _ => MenuPaper.Ink
            };
            rewardLine.rectTransform.localRotation = Quaternion.Euler(0, 0, mood == Mood.Curse ? -3 : 1);
            if (illustrated)
            {
                InkPulse.Play(noticeIcon.rectTransform);
                InkPulse.Play(reaction.rectTransform);
                PaperSounds.Play(true);
            }
            bool hasDetail = !string.IsNullOrEmpty(body);
            rewardLine.gameObject.SetActive(hasDetail);
            NoticeText(view.noticeTitle, title, hasDetail ? 4 : 16, hasDetail ? 45 : 82, 37, illustrated);
            NoticeText(view.noticeDetail, body, 54, 51, 17, illustrated);
            view.noticeDetail.color = MenuPaper.Ink;
            view.noticeDetail.gameObject.SetActive(hasDetail);
            noticeDuration = seconds;
            until = Time.time + seconds;
        }

        private static void NoticeText(Text label, string value, float y, float height, int size, bool icon)
        {
            label.text = value;
            label.alignment = TextAnchor.MiddleCenter;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 12;
            label.fontSize = label.resizeTextMaxSize = size;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(icon ? 102 : 20, -y);
            rect.sizeDelta = new Vector2(icon ? 332 : 464, height);
        }

        private void DrawNotice()
        {
            float left = until - Time.time;
            if (view.notice.gameObject.activeSelf != (left > 0)) view.notice.gameObject.SetActive(left > 0);
            if (left <= 0) return;
            float reveal = Mathf.Clamp01(Mathf.Min((noticeDuration - left) * 6, left * 4));
            view.notice.alpha = reveal;
            float amount = AccessibilitySettings.EffectsIntensity;
            float shift = (1 - reveal) * amount;
            float width = hudArea.rect.width;
            // The accessibility scale can leave less than 1,000 canvas units between the edges.
            float resources = run.Player.IsAutoAttackArmed || activeItemHud.NoticeVisible ? 298f : 167f;
            float fromLeft = Mathf.Max(vitalStrip.anchoredPosition.x + vitalStrip.rect.width + 12f, resources);
            float fromRight = map != null && map.Expanded ? 440 : 271;
            bool belowHearts = width - fromLeft - fromRight < 333;
            if (belowHearts) fromLeft = resources;
            float scale = Mathf.Clamp((width - fromLeft - fromRight) / 504, .54f, 1);
            toast.localScale = Vector3.one * scale;
            toast.anchoredPosition = new Vector2((fromLeft - fromRight) * .5f,
                belowHearts ? -76 + 4 * shift : -21 + 51 * shift);
            toast.localRotation = Quaternion.Euler(0, 0, amount * -1 - 4 * shift);
            if (reaction.sprite != expression && noticeDuration - left >= .23f)
            {
                reaction.sprite = expression;
                InkPulse.Play(reaction.rectTransform);
            }
            rewardLine.fillAmount = reveal;
        }
    }
}
