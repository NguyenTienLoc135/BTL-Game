#if UNITY_EDITOR
using BTLGame.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BTLGame.EditorTools.UiKit;

namespace BTLGame.EditorTools
{
    /// <summary>Dựng màn "Tài sản" bằng UIPack + BoardGameIcons + FlagPack: tiền người chơi, danh sách sở hữu cuộn được, tổng quan, nút bán.</summary>
    internal static class AssetsPanelBuilder
    {
        private static readonly Color Lilac = new Color(0.93f, 0.92f, 1f);

        internal static AssetsPanelView Build(Transform canvas)
        {
            // Khung 1440x940 → bảng kem 1360x840; toạ độ tính từ tâm bảng kem.
            var parts = Popup(canvas, "Popup_Assets", "Tài sản", new Vector2(1440f, 940f), Icon("pouch"));
            var inner = parts.Inner;
            var view = parts.Root.AddComponent<AssetsPanelView>();
            var so = new SerializedObject(view);
            so.FindProperty("_popup").objectReferenceValue = parts.Popup;
            so.FindProperty("_humanIcon").objectReferenceValue = Icon("character");
            so.FindProperty("_botIcon").objectReferenceValue = IconRobot;

            BuildPlayers(inner, so);
            BuildOwned(inner, so);
            BuildSummary(inner, so);

            var sell = NewImage("Btn_Sell", inner, BtnYellow, Color.white, new Vector2(0f, -364f), new Vector2(500f, 88f));
            var button = sell.gameObject.AddComponent<Button>();
            button.targetGraphic = sell;
            StyleButton(button);
            var label = NewText("Label", sell.transform, "Bán tài sản", Black, 36, TextDark, TextAnchor.MiddleCenter, new Vector2(0f, 4f), new Vector2(460f, 60f));
            label.raycastTarget = false;
            so.FindProperty("_sellButton").objectReferenceValue = button;

            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static void BuildPlayers(Transform inner, SerializedObject so)
        {
            var column = Panel("Players", inner, new Vector2(-454f, 98f), new Vector2(420f, 610f), Lilac);
            Img("TitleIcon", column, IconPeople, NavyDeep, new Vector2(-170f, 268f), new Vector2(44f, 44f));
            var title = Txt("Title", column, Black, 30, TextDark, TextAnchor.MiddleLeft, new Vector2(30f, 268f), new Vector2(320f, 46f), 20);
            title.text = "Tiền hiện có";

            var rows = so.FindProperty("_playerRows");
            var frames = so.FindProperty("_playerFrames");
            var icons = so.FindProperty("_playerIcons");
            var names = so.FindProperty("_playerNames");
            var cash = so.FindProperty("_playerCash");
            rows.arraySize = frames.arraySize = icons.arraySize = names.arraySize = cash.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                var frame = NewImage("Player" + i, column, BtnGrey, Color.white, new Vector2(0f, 168f - i * 132f), new Vector2(392f, 122f));
                var button = frame.gameObject.AddComponent<Button>();
                button.targetGraphic = frame;
                button.transition = Selectable.Transition.None;
                var box = Panel("IconBox", frame.transform, new Vector2(-138f, 4f), new Vector2(84f, 84f), NavyDeep);
                var icon = Img("Icon", box, Icon("character"), Color.white, new Vector2(0f, 3f), new Vector2(54f, 54f));
                var name = Txt("Name", frame.transform, Bold, 25, TextDark, TextAnchor.MiddleLeft, new Vector2(48f, 28f), new Vector2(260f, 40f), 15);
                Img("Coin", frame.transform, Icon("dollar"), new Color(0.9f, 0.62f, 0.05f), new Vector2(-66f, -22f), new Vector2(36f, 36f));
                var money = Txt("Cash", frame.transform, Black, 34, TextDark, TextAnchor.MiddleLeft, new Vector2(68f, -22f), new Vector2(220f, 46f), 18);

                rows.GetArrayElementAtIndex(i).objectReferenceValue = button;
                frames.GetArrayElementAtIndex(i).objectReferenceValue = frame;
                icons.GetArrayElementAtIndex(i).objectReferenceValue = icon;
                names.GetArrayElementAtIndex(i).objectReferenceValue = name;
                cash.GetArrayElementAtIndex(i).objectReferenceValue = money;
            }
        }

        private static void BuildOwned(Transform inner, SerializedObject so)
        {
            var column = Panel("Owned", inner, new Vector2(220f, 98f), new Vector2(900f, 610f), Lilac);
            Img("TitleIcon", column, Icon("structure_house"), NavyDeep, new Vector2(-408f, 268f), new Vector2(44f, 44f));
            var title = Txt("Title", column, Black, 30, TextDark, TextAnchor.MiddleLeft, new Vector2(-55f, 268f), new Vector2(640f, 46f), 20);
            so.FindProperty("_ownerTitle").objectReferenceValue = title;

            var scrollRt = NewRect("Scroll", column, new Vector2(0f, -30f), new Vector2(868f, 522f));
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            var viewport = NewRect("Viewport", scrollRt, Vector2.zero, Vector2.zero);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            // Ảnh trong suốt nhận kéo/cuộn chuột trên cả vùng danh sách.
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
            layout.padding = new RectOffset(6, 6, 4, 4);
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
            so.FindProperty("_scroll").objectReferenceValue = scroll;

            var empty = Txt("Empty", content, Regular, 30, TextDark, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(840f, 120f), 20);
            empty.text = "Chưa sở hữu thành phố hay bãi biển nào.";
            so.FindProperty("_emptyText").objectReferenceValue = empty;

            // Nhóm thành phố: tiêu đề + 20 dòng
            var cityHeader = Header("CityHeader", content, new Color(0.8f, 0.87f, 1f), "structure_tower", out var cityTitle);
            var breakdown = Txt("Breakdown", cityHeader, Bold, 23, TextDark, TextAnchor.MiddleRight, new Vector2(150f, 2f), new Vector2(520f, 40f), 14);
            so.FindProperty("_cityHeader").objectReferenceValue = cityTitle;
            so.FindProperty("_cityBreakdown").objectReferenceValue = breakdown;
            var cityRows = so.FindProperty("_cityRows");
            cityRows.arraySize = 20;
            for (int i = 0; i < 20; i++)
                cityRows.GetArrayElementAtIndex(i).objectReferenceValue = Row("City" + i, content, Flag("VN"), Color.white, new Color(0.84f, 0.9f, 1f));

            // Nhóm bãi biển: tiêu đề + 4 dòng
            Header("BeachHeader", content, new Color(1f, 0.9f, 0.66f), "flag_triangle", out var beachTitle);
            so.FindProperty("_beachHeader").objectReferenceValue = beachTitle;
            var beachRows = so.FindProperty("_beachRows");
            beachRows.arraySize = 4;
            for (int i = 0; i < 4; i++)
                beachRows.GetArrayElementAtIndex(i).objectReferenceValue = Row("Beach" + i, content, Icon("flag_triangle"), new Color(0.1f, 0.55f, 0.8f), new Color(1f, 0.94f, 0.78f));

            var flags = so.FindProperty("_flags");
            string[] codes = { "VN", "JP", "KR", "FR", "IT", "US", "GB", "AU" };
            flags.arraySize = codes.Length;
            for (int i = 0; i < codes.Length; i++) flags.GetArrayElementAtIndex(i).objectReferenceValue = Flag(codes[i]);
        }

        private static Transform Header(string name, Transform parent, Color tint, string icon, out Text title)
        {
            var header = Panel(name, parent, Vector2.zero, new Vector2(848f, 58f), tint);
            Img("Icon", header, Icon(icon), NavyDeep, new Vector2(-390f, 3f), new Vector2(40f, 40f));
            title = Txt("Title", header, Black, 28, TextDark, TextAnchor.MiddleLeft, new Vector2(-232f, 2f), new Vector2(250f, 42f), 18);
            return header;
        }

        private static GameObject Row(string name, Transform parent, Sprite icon, Color iconColor, Color badgeTint)
        {
            var row = Panel(name, parent, Vector2.zero, new Vector2(848f, 66f), Color.white);
            Img("Icon", row, icon, iconColor, new Vector2(-374f, 3f), new Vector2(62f, 44f));
            Txt("Name", row, Black, 28, TextDark, TextAnchor.MiddleLeft, new Vector2(-136f, 3f), new Vector2(380f, 44f), 18);
            var badge = Panel("Level", row, new Vector2(150f, 3f), new Vector2(180f, 46f), badgeTint);
            Txt("Text", badge, Bold, 25, TextDark, TextAnchor.MiddleCenter, new Vector2(0f, 2f), new Vector2(164f, 38f), 16);
            Txt("Price", row, Bold, 26, TextDark, TextAnchor.MiddleRight, new Vector2(325f, 3f), new Vector2(160f, 40f), 16);
            row.gameObject.SetActive(false);
            return row.gameObject;
        }

        private static void BuildSummary(Transform inner, SerializedObject so)
        {
            var bar = Panel("Summary", inner, new Vector2(0f, -263f), new Vector2(1328f, 96f), new Color(1f, 0.95f, 0.82f));
            Stat(bar, "City", -498f, "structure_tower", "Thành phố", so.FindProperty("_cityCount"));
            Stat(bar, "Beach", -166f, "flag_triangle", "Bãi biển", so.FindProperty("_beachCount"));
            Stat(bar, "Value", 166f, "structure_house", "Giá trị đất & nhà", so.FindProperty("_propertyValue"));
            Stat(bar, "Net", 498f, "pouch", "Tổng tài sản (cả tiền mặt)", so.FindProperty("_netWorth"));
        }

        private static void Stat(Transform bar, string name, float x, string icon, string caption, SerializedProperty target)
        {
            var box = Panel("Stat_" + name, bar, new Vector2(x, 3f), new Vector2(318f, 80f), Color.white);
            Img("Icon", box, Icon(icon), NavyDeep, new Vector2(-120f, 2f), new Vector2(50f, 50f));
            var title = Txt("Caption", box, Regular, 21, TextDark, TextAnchor.MiddleLeft, new Vector2(36f, 20f), new Vector2(222f, 30f), 13);
            title.text = caption;
            target.objectReferenceValue = Txt("Value", box, Black, 32, TextDark, TextAnchor.MiddleLeft, new Vector2(36f, -13f), new Vector2(222f, 40f), 18);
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
            text.raycastTarget = false;
            return text;
        }
    }
}
#endif
