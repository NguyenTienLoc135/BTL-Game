#if UNITY_EDITOR
using BTLGame.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BTLGame.EditorTools.UiKit;

namespace BTLGame.EditorTools
{
    /// <summary>Dựng màn "Thẻ &amp; trạng thái" cân đối hai cột, dùng sprite UIPack + icon BoardGameIcons của Kenney.</summary>
    internal static class StatusPanelBuilder
    {
        internal static StatusPanelView Build(Transform canvas)
        {
            // Khung 1400x920 → bảng kem 1320x820. Mọi toạ độ dưới đây tính từ tâm bảng kem, chừa lề 24.
            var parts = Popup(canvas, "Popup_Status", "Thẻ & trạng thái", new Vector2(1400f, 920f), Icon("cards_fan"));
            var inner = parts.Inner;
            var view = parts.Root.AddComponent<StatusPanelView>();
            var so = new SerializedObject(view);
            so.FindProperty("_popup").objectReferenceValue = parts.Popup;

            BuildHeader(inner, so);
            BuildCards(inner, so);
            BuildSkills(inner, so);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ------------------------------------------------------------ hàng trên: người chơi + hai chỉ số
        private static void BuildHeader(Transform inner, SerializedObject so)
        {
            var card = Panel("Header", inner, new Vector2(0f, 292f), new Vector2(1272f, 170f), new Color(0.86f, 0.89f, 1f));

            var iconBox = Panel("IconBox", card, new Vector2(-545f, 4f), new Vector2(128f, 128f), NavyDeep);
            var roleIcon = Img("RoleIcon", iconBox, Icon("crown_b"), Color.white, new Vector2(0f, 4f), new Vector2(84f, 84f));

            var roleName = Txt("RoleName", card, Black, 46, TextDark, TextAnchor.MiddleLeft, new Vector2(-240f, 28f), new Vector2(440f, 62f), 24);
            var pin = Img("Pin", card, Icon("flag_triangle"), NavyDeep, new Vector2(-445f, -34f), new Vector2(34f, 34f));
            pin.raycastTarget = false;
            var location = Txt("Location", card, Regular, 28, TextDark, TextAnchor.MiddleLeft, new Vector2(-205f, -34f), new Vector2(430f, 44f), 18);

            Stat(card, "Hồi chiêu", new Vector2(195f, 2f), "arrow_rotate", out var cooldownValue, out var cooldownNote);
            Stat(card, "Tuyệt kỹ", new Vector2(480f, 2f), "crown_a", out var ultimateValue, out var ultimateNote);

            so.FindProperty("_roleIcon").objectReferenceValue = roleIcon;
            var icons = so.FindProperty("_roleIcons");
            string[] files = { "dollar", "crown_b", "structure_house", "book_open", "pouch", "chess_pawn" };
            icons.arraySize = 6;
            for (int i = 0; i < 6; i++) icons.GetArrayElementAtIndex(i).objectReferenceValue = Icon(files[i]);
            so.FindProperty("_roleName").objectReferenceValue = roleName;
            so.FindProperty("_location").objectReferenceValue = location;
            so.FindProperty("_cooldownValue").objectReferenceValue = cooldownValue;
            so.FindProperty("_cooldownNote").objectReferenceValue = cooldownNote;
            so.FindProperty("_ultimateValue").objectReferenceValue = ultimateValue;
            so.FindProperty("_ultimateNote").objectReferenceValue = ultimateNote;
        }

        private static void Stat(Transform parent, string caption, Vector2 pos, string icon, out Text value, out Text note)
        {
            var box = Panel("Stat_" + icon, parent, pos, new Vector2(266f, 134f), Color.white);
            Img("Icon", box, Icon(icon), NavyDeep, new Vector2(-98f, 36f), new Vector2(34f, 34f));
            var title = Txt("Caption", box, Bold, 23, TextDark, TextAnchor.MiddleLeft, new Vector2(24f, 36f), new Vector2(196f, 34f), 15);
            title.text = caption;
            value = Txt("Value", box, Black, 36, TextDark, TextAnchor.MiddleCenter, new Vector2(0f, -6f), new Vector2(244f, 46f), 20);
            note = Txt("Note", box, Regular, 21, TextDark, TextAnchor.MiddleCenter, new Vector2(0f, -42f), new Vector2(244f, 30f), 14);
        }

        // ------------------------------------------------------------ cột trái: hai khung riêng (thẻ đang giữ / hiệu ứng)
        private static void BuildCards(Transform inner, SerializedObject so)
        {
            var column = Panel("CardsColumn", inner, new Vector2(-421f, -4f), new Vector2(430f, 384f), new Color(0.93f, 0.92f, 1f));
            Section(column, "THẺ ĐANG GIỮ", new Vector2(0f, 162f), 390f);
            // Chỉ hiện khi đang phải trả tiền và thẻ giảm/miễn dùng được.
            var use = PrimaryButton(column, "Btn_UseCard", "Dùng thẻ", new Vector2(112f, 162f), new Vector2(190f, 46f), 20);
            so.FindProperty("_useCardButton").objectReferenceValue = use;
            so.FindProperty("_useCardLabel").objectReferenceValue = use.GetComponentInChildren<Text>();
            use.gameObject.SetActive(false);

            string[] icons = { "dollar", "card_subtract", "shield", "lock_open" };
            var slots = so.FindProperty("_cardSlots");
            var slotIcons = so.FindProperty("_cardSlotIcons");
            var slotNames = so.FindProperty("_cardSlotNames");
            var sprites = so.FindProperty("_cardIcons");
            slots.arraySize = slotIcons.arraySize = slotNames.arraySize = sprites.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                var pos = new Vector2(i % 2 == 0 ? -100f : 100f, i < 2 ? 56f : -102f);
                var slot = Panel("Slot" + i, column, pos, new Vector2(188f, 150f), Color.white);
                var icon = Img("Icon", slot, Icon(icons[i]), NavyDeep, new Vector2(0f, 32f), new Vector2(62f, 62f));
                var name = Txt("Name", slot, Bold, 17, TextDark, TextAnchor.MiddleCenter, new Vector2(0f, -38f), new Vector2(180f, 60f), 17);
                name.resizeTextForBestFit = false;   // bốn thẻ cùng cỡ chữ
                slots.GetArrayElementAtIndex(i).objectReferenceValue = slot.GetComponent<Image>();
                slotIcons.GetArrayElementAtIndex(i).objectReferenceValue = icon;
                slotNames.GetArrayElementAtIndex(i).objectReferenceValue = name;
                sprites.GetArrayElementAtIndex(i).objectReferenceValue = Icon(icons[i]);
            }

            var effectsColumn = Panel("EffectsColumn", inner, new Vector2(-421f, -298f), new Vector2(430f, 180f), new Color(1f, 0.93f, 0.8f));
            Section(effectsColumn, "HIỆU ỨNG HIỆN TẠI", new Vector2(0f, 60f), 390f);
            var box = Panel("EffectsBox", effectsColumn, new Vector2(0f, -22f), new Vector2(392f, 108f), Color.white);
            var effects = Txt("Effects", box, Regular, 23, TextDark, TextAnchor.MiddleCenter, new Vector2(0f, 2f), new Vector2(364f, 94f), 13);
            effects.horizontalOverflow = HorizontalWrapMode.Wrap;
            so.FindProperty("_effects").objectReferenceValue = effects;
        }

        // ------------------------------------------------------------ cột phải: bốn kỹ năng
        private static void BuildSkills(Transform inner, SerializedObject so)
        {
            var column = Panel("SkillsColumn", inner, new Vector2(221f, -100f), new Vector2(830f, 576f), new Color(0.93f, 0.92f, 1f));
            Section(column, "KỸ NĂNG NGHỀ NGHIỆP", new Vector2(0f, 256f), 790f);

            string[] titles = { "NỘI TẠI", "KỸ NĂNG CHỦ ĐỘNG", "TUYỆT KỸ", "ĐIỂM YẾU" };
            string[] icons = { "shield", "arrow_rotate", "crown_a", "skull" };
            Color[] tints = { new Color(0.84f, 0.95f, 0.84f), new Color(0.84f, 0.9f, 1f), new Color(1f, 0.91f, 0.66f), new Color(1f, 0.85f, 0.85f) };
            Color[] accents = { new Color(0.15f, 0.55f, 0.3f), new Color(0.2f, 0.36f, 0.82f), new Color(0.72f, 0.46f, 0.02f), new Color(0.76f, 0.22f, 0.24f) };

            var texts = so.FindProperty("_skillTexts");
            var badges = so.FindProperty("_skillBadges");
            texts.arraySize = badges.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                var row = Panel("Skill" + i, column, new Vector2(0f, 160f - i * 124f), new Vector2(794f, 118f), tints[i]);
                var box = Panel("IconBox", row, new Vector2(-350f, 3f), new Vector2(70f, 70f), accents[i]);
                Img("Icon", box, Icon(icons[i]), Color.white, new Vector2(0f, 3f), new Vector2(46f, 46f));
                var title = Txt("Title", row, Black, 24, accents[i], TextAnchor.MiddleLeft, new Vector2(-92f, 36f), new Vector2(420f, 32f), 16);
                title.text = titles[i];
                var body = Txt("Body", row, Regular, 17, TextDark, TextAnchor.UpperLeft, new Vector2(-15f, -16f), new Vector2(574f, 68f), 17);
                body.resizeTextForBestFit = false;   // bốn mô tả cùng một cỡ chữ, dài ngắn gì cũng đều nhau
                body.horizontalOverflow = HorizontalWrapMode.Wrap;
                var badge = Txt("Badge", row, Black, 34, accents[i], TextAnchor.MiddleCenter, new Vector2(332f, 4f), new Vector2(112f, 60f), 18);
                texts.GetArrayElementAtIndex(i).objectReferenceValue = body;
                badges.GetArrayElementAtIndex(i).objectReferenceValue = badge;
            }
        }

        // ------------------------------------------------------------ tiện ích
        private static Transform Panel(string name, Transform parent, Vector2 pos, Vector2 size, Color tint)
        {
            var img = NewImage(name, parent, BtnGrey, tint, pos, size);
            img.raycastTarget = false;
            return img.transform;
        }

        private static Image Img(string name, Transform parent, Sprite sprite, Color color, Vector2 pos, Vector2 size)
        {
            var img = NewImage(name, parent, sprite, color, pos, size);
            img.raycastTarget = false;
            img.preserveAspect = true;
            return img;
        }

        private static Text Txt(string name, Transform parent, Font font, int size, Color color, TextAnchor anchor, Vector2 pos, Vector2 box, int minSize)
        {
            var text = NewText(name, parent, string.Empty, font, size, color, anchor, pos, box);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = minSize;
            text.resizeTextMaxSize = size;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static void Section(Transform parent, string title, Vector2 pos, float width)
        {
            var text = Txt("Section", parent, Black, 26, TextDark, TextAnchor.MiddleLeft, pos, new Vector2(width, 40f), 18);
            text.text = title;
        }
    }
}
#endif
