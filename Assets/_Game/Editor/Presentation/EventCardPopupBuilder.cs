#if UNITY_EDITOR
using BTLGame.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BTLGame.EditorTools.UiKit;

namespace BTLGame.EditorTools
{
    /// <summary>Dựng màn "Thẻ sự kiện" bằng UIPack + BoardGameIcons.</summary>
    internal static class EventCardPopupBuilder
    {
        private const int MaxChoices = 24;

        internal static EventCardPopupView Build(Transform canvas)
        {
            // Khung 1180x940 → bảng kem 1100x840; toạ độ tính từ tâm bảng kem.
            var parts = Popup(canvas, "Popup_EventCard", "Thẻ sự kiện: Tổ chức lễ hội", new Vector2(1180f, 940f), Icon("cards_fan"), false);
            var inner = parts.Inner;
            var view = parts.Root.AddComponent<EventCardPopupView>();
            var so = new SerializedObject(view);
            so.FindProperty("_popup").objectReferenceValue = parts.Popup;
            so.FindProperty("_title").objectReferenceValue = parts.TitleText;

            // Hình thẻ + mô tả
            var artBox = Panel("ArtBox", inner, new Vector2(-380f, 240f), new Vector2(300f, 310f), new Color(1f, 0.8f, 0.25f));
            var art = Img("Art", artBox, Icon("dollar"), Color.white, new Vector2(0f, 4f), new Vector2(210f, 210f));
            AddShadow(art.gameObject);
            so.FindProperty("_art").objectReferenceValue = art;
            string[] arts = { "dollar", "exploding", "award", "card_subtract", "shield", "pouch", "lock_closed", "lock_open", "skull",
                "hand_token", "arrow_right", "campfire", "fire", "hand_card" };
            var artList = so.FindProperty("_arts");
            artList.arraySize = arts.Length;
            for (int i = 0; i < arts.Length; i++) artList.GetArrayElementAtIndex(i).objectReferenceValue = Icon(arts[i]);

            var descBox = Panel("DescriptionBox", inner, new Vector2(165f, 308f), new Vector2(740f, 176f), new Color(1f, 0.96f, 0.85f));
            var description = Txt("Description", descBox, Bold, 32, TextDark, TextAnchor.MiddleCenter, new Vector2(0f, 3f), new Vector2(692f, 150f), 18);
            description.supportRichText = true;
            so.FindProperty("_description").objectReferenceValue = description;

            var ownerBox = Panel("OwnerBox", inner, new Vector2(-21f, 148f), new Vector2(368f, 118f), Color.white);
            Img("Icon", ownerBox, Icon("character"), NavyDeep, new Vector2(-138f, 3f), new Vector2(60f, 60f));
            var ownerCaption = Txt("Caption", ownerBox, Regular, 22, TextDark, TextAnchor.MiddleLeft, new Vector2(40f, 28f), new Vector2(260f, 32f), 14);
            ownerCaption.text = "Người rút thẻ";
            so.FindProperty("_owner").objectReferenceValue =
                Txt("Owner", ownerBox, Black, 28, TextDark, TextAnchor.MiddleLeft, new Vector2(40f, -14f), new Vector2(260f, 52f), 15);

            var cashBox = Panel("CashBox", inner, new Vector2(352f, 148f), new Vector2(368f, 118f), Color.white);
            Img("Icon", cashBox, Icon("dollar"), new Color(0.9f, 0.62f, 0.05f), new Vector2(-138f, 3f), new Vector2(60f, 60f));
            var cashCaption = Txt("Caption", cashBox, Regular, 22, TextDark, TextAnchor.MiddleLeft, new Vector2(40f, 28f), new Vector2(260f, 32f), 14);
            cashCaption.text = "Tiền mặt hiện tại";
            so.FindProperty("_cash").objectReferenceValue =
                Txt("Cash", cashBox, Black, 34, TextDark, TextAnchor.MiddleLeft, new Vector2(40f, -14f), new Vector2(260f, 52f), 18);

            // Chi tiết thẻ
            var panel = Panel("Details", inner, new Vector2(0f, -60f), new Vector2(1060f, 262f), new Color(0.88f, 0.9f, 1f));
            Img("Gear", panel, IconGear, NavyDeep, new Vector2(-490f, 96f), new Vector2(40f, 40f));
            var header = Txt("Header", panel, Black, 30, TextDark, TextAnchor.MiddleLeft, new Vector2(-250f, 96f), new Vector2(420f, 44f), 20);
            header.text = "Chi tiết thẻ";
            var rows = so.FindProperty("_detailRows");
            var texts = so.FindProperty("_details");
            rows.arraySize = texts.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                var row = Panel("Detail" + i, panel, new Vector2(0f, 38f - i * 64f), new Vector2(1020f, 58f), Color.white);
                Img("Check", row, IconCheck, Color.white, new Vector2(-475f, 3f), new Vector2(36f, 36f));
                var text = Txt("Text", row, Regular, 26, TextDark, TextAnchor.MiddleLeft, new Vector2(25f, 3f), new Vector2(930f, 46f), 15);
                rows.GetArrayElementAtIndex(i).objectReferenceValue = row.gameObject;
                texts.GetArrayElementAtIndex(i).objectReferenceValue = text;
            }

            // Vùng chọn: một nút vàng lớn, hoặc danh sách cuộn khi nhiều lựa chọn, hoặc dòng "bot chọn".
            var main = Gold_("Btn_CardMain", inner, new Vector2(0f, -310f), new Vector2(560f, 104f), 38, out var mainLabel);
            so.FindProperty("_mainButton").objectReferenceValue = main;
            so.FindProperty("_mainLabel").objectReferenceValue = mainLabel;

            var list = NewRect("Choices", inner, new Vector2(0f, -308f), new Vector2(1060f, 212f));
            var scroll = list.gameObject.AddComponent<ScrollRect>();
            var viewport = NewRect("Viewport", list, Vector2.zero, Vector2.zero);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var catcher = viewport.gameObject.AddComponent<Image>();
            catcher.color = new Color(1f, 1f, 1f, 0.001f);
            var content = NewRect("Content", viewport, Vector2.zero, Vector2.zero);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            so.FindProperty("_list").objectReferenceValue = list.gameObject;
            so.FindProperty("_scroll").objectReferenceValue = scroll;
            var buttons = so.FindProperty("_listButtons");
            var labels = so.FindProperty("_listLabels");
            buttons.arraySize = labels.arraySize = MaxChoices;
            for (int i = 0; i < MaxChoices; i++)
            {
                var button = Gold_("CardChoice_" + i, content, Vector2.zero, new Vector2(820f, 64f), 28, out var label);
                buttons.GetArrayElementAtIndex(i).objectReferenceValue = button;
                labels.GetArrayElementAtIndex(i).objectReferenceValue = label;
                button.gameObject.SetActive(false);
            }

            var footnote = Txt("Footnote", inner, Black, 34, TextDark, TextAnchor.MiddleCenter, new Vector2(0f, -308f), new Vector2(1040f, 130f), 18);
            so.FindProperty("_footnote").objectReferenceValue = footnote;

            var closeImg = NewImage("Btn_CardClose", inner.parent, RoundRed, Color.white, new Vector2(540f, 460f), new Vector2(92f, 92f));
            var close = closeImg.gameObject.AddComponent<Button>();
            close.targetGraphic = closeImg;
            StyleButton(close);
            var cross = NewImage("Cross", closeImg.transform, IconCross, Color.white, new Vector2(0f, 4f), new Vector2(46f, 46f));
            cross.raycastTarget = false;
            so.FindProperty("_closeButton").objectReferenceValue = close;

            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static Button Gold_(string name, Transform parent, Vector2 pos, Vector2 size, int fontSize, out Text label)
        {
            var image = NewImage(name, parent, BtnYellow, Color.white, pos, size);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            StyleButton(button);
            label = Txt("Label", image.transform, Black, fontSize, TextDark, TextAnchor.MiddleCenter, new Vector2(0f, 3f), new Vector2(size.x - 40f, size.y - 16f), 14);
            return button;
        }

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
            text.raycastTarget = false;
            return text;
        }
    }
}
#endif
