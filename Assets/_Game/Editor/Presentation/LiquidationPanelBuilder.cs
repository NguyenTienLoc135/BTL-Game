#if UNITY_EDITOR
using BTLGame.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BTLGame.EditorTools.UiKit;

namespace BTLGame.EditorTools
{
    /// <summary>Dựng màn "Thanh lý tài sản": danh sách ô tích, dòng cộng tiền và nút xác nhận.</summary>
    internal static class LiquidationPanelBuilder
    {
        private const int MaxRows = 24;

        internal static LiquidationPanelView Build(Transform canvas)
        {
            // Khung 1100x900 → bảng kem 1020x800.
            var parts = Popup(canvas, "Popup_Liquidation", "Thanh lý tài sản", new Vector2(1100f, 900f), Icon("pouch"), false);
            var inner = parts.Inner;
            var view = parts.Root.AddComponent<LiquidationPanelView>();
            var so = new SerializedObject(view);
            so.FindProperty("_popup").objectReferenceValue = parts.Popup;

            so.FindProperty("_header").objectReferenceValue =
                Txt("Header", inner, Bold, 28, TextDark, TextAnchor.MiddleCenter, new Vector2(0f, 345f), new Vector2(970f, 76f), 17);

            var scrollRt = NewRect("Items", inner, new Vector2(0f, 74f), new Vector2(980f, 446f));
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            var viewport = NewRect("Viewport", scrollRt, Vector2.zero, Vector2.zero);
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
            so.FindProperty("_scroll").objectReferenceValue = scroll;

            var rows = so.FindProperty("_rows");
            var checks = so.FindProperty("_checks");
            var names = so.FindProperty("_names");
            var levels = so.FindProperty("_levels");
            var values = so.FindProperty("_values");
            rows.arraySize = checks.arraySize = names.arraySize = levels.arraySize = values.arraySize = MaxRows;
            for (int i = 0; i < MaxRows; i++)
            {
                var row = NewImage("Asset_" + i, content, BtnGrey, Color.white, Vector2.zero, new Vector2(950f, 76f));
                var button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = row;
                button.transition = Selectable.Transition.None;
                var box = NewImage("Box", row.transform, BtnGrey, new Color(0.82f, 0.84f, 0.92f), new Vector2(-428f, 3f), new Vector2(54f, 54f));
                box.raycastTarget = false;
                var check = NewImage("Check", box.transform, IconCheck, Color.white, new Vector2(0f, 3f), new Vector2(40f, 40f));
                check.raycastTarget = false;
                check.preserveAspect = true;

                rows.GetArrayElementAtIndex(i).objectReferenceValue = button;
                checks.GetArrayElementAtIndex(i).objectReferenceValue = check.gameObject;
                names.GetArrayElementAtIndex(i).objectReferenceValue =
                    Txt("Name", row.transform, Black, 30, TextDark, TextAnchor.MiddleLeft, new Vector2(-188f, 3f), new Vector2(390f, 48f), 18);
                levels.GetArrayElementAtIndex(i).objectReferenceValue =
                    Txt("Level", row.transform, Bold, 26, TextDark, TextAnchor.MiddleCenter, new Vector2(110f, 3f), new Vector2(180f, 44f), 16);
                values.GetArrayElementAtIndex(i).objectReferenceValue =
                    Txt("Value", row.transform, Black, 30, new Color(0.1f, 0.5f, 0.22f), TextAnchor.MiddleRight, new Vector2(325f, 3f), new Vector2(240f, 48f), 18);
                row.gameObject.SetActive(false);
            }

            var summary = Txt("Summary", inner, Regular, 27, TextDark, TextAnchor.MiddleCenter, new Vector2(0f, -193f), new Vector2(980f, 80f), 16);
            summary.supportRichText = true;
            so.FindProperty("_summary").objectReferenceValue = summary;

            var confirm = PrimaryButton(inner, "Btn_Liquidate", "Bán và thanh toán", new Vector2(0f, -272f), new Vector2(560f, 84f), 32);
            so.FindProperty("_confirm").objectReferenceValue = confirm;
            so.FindProperty("_confirmLabel").objectReferenceValue = confirm.GetComponentInChildren<Text>();

            // X chỉ để tạm ẩn (xem bàn cờ); khoản phải trả vẫn chờ, mở lại bằng nút chính của HUD.
            var closeImg = NewImage("Btn_LiquidationMinimize", inner.parent, RoundRed, Color.white, new Vector2(500f, 440f), new Vector2(92f, 92f));
            var close = closeImg.gameObject.AddComponent<Button>();
            close.targetGraphic = closeImg;
            StyleButton(close);
            var cross = NewImage("Cross", closeImg.transform, IconCross, Color.white, new Vector2(0f, 4f), new Vector2(46f, 46f));
            cross.raycastTarget = false;
            so.FindProperty("_minimizeButton").objectReferenceValue = close;

            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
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
