#if UNITY_EDITOR
using BTLGame.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BTLGame.EditorTools.UiKit;

namespace BTLGame.EditorTools
{
    /// <summary>Dựng màn "Chọn kỹ năng" bằng UIPack + BoardGameIcons: ba lá chọn xếp dọc và nút Xác nhận (đóng bằng nút X).</summary>
    internal static class SkillPanelBuilder
    {
        internal static SkillPanelView Build(Transform canvas)
        {
            var parts = Popup(canvas, "Popup_Skills", "Chọn kỹ năng — Nhà Chiến Lược", new Vector2(1180f, 790f), Icon("sword"));
            var inner = parts.Inner;
            var view = parts.Root.AddComponent<SkillPanelView>();
            var so = new SerializedObject(view);
            so.FindProperty("_popup").objectReferenceValue = parts.Popup;
            so.FindProperty("_title").objectReferenceValue = parts.TitleText;

            var cards = so.FindProperty("_cards");
            var frames = so.FindProperty("_frames");
            var descriptions = so.FindProperty("_descriptions");
            var statuses = so.FindProperty("_statuses");
            cards.arraySize = frames.arraySize = 3;
            descriptions.arraySize = statuses.arraySize = 2;

            string[] titles = { "Kỹ năng chủ động", "Tuyệt kỹ", "Không sử dụng kỹ năng" };
            string[] icons = { "arrow_rotate", "crown_a", "hourglass" };
            Color[] accents = { new Color(0.2f, 0.36f, 0.82f), new Color(0.72f, 0.46f, 0.02f), new Color(0.45f, 0.45f, 0.55f) };
            float[] ys = { 222f, 40f, -123f };
            float[] heights = { 170f, 170f, 120f };
            for (int i = 0; i < 3; i++)
            {
                var frame = NewImage("Choice" + i, inner, BtnGrey, Color.white, new Vector2(0f, ys[i]), new Vector2(1050f, heights[i]));
                var button = frame.gameObject.AddComponent<Button>();
                button.targetGraphic = frame;
                button.transition = Selectable.Transition.None;

                var box = NewImage("IconBox", frame.transform, BtnGrey, accents[i], new Vector2(-445f, 4f), Vector2.one * (i < 2 ? 96f : 78f));
                box.raycastTarget = false;
                var icon = NewImage("Icon", box.transform, Icon(icons[i]), Color.white, new Vector2(0f, 4f), Vector2.one * (i < 2 ? 60f : 48f));
                icon.raycastTarget = false;

                bool skill = i < 2;
                var title = NewText("Title", frame.transform, titles[i], Black, 30, accents[i], TextAnchor.MiddleLeft,
                    new Vector2(-90f, skill ? 48f : 18f), new Vector2(560f, 42f));
                title.raycastTarget = false;
                var body = NewText("Body", frame.transform, skill ? string.Empty : "Bỏ qua và giữ nguyên trạng thái hiện tại.", Regular, 23, TextDark,
                    TextAnchor.UpperLeft, new Vector2(60f, skill ? -22f : -26f), new Vector2(860f, skill ? 88f : 34f));
                body.resizeTextForBestFit = true;
                body.resizeTextMinSize = 14;
                body.resizeTextMaxSize = 23;
                body.verticalOverflow = VerticalWrapMode.Truncate;
                body.raycastTarget = false;

                if (skill)
                {
                    var status = NewText("Status", frame.transform, string.Empty, Black, 26, TextDark, TextAnchor.MiddleRight,
                        new Vector2(345f, 48f), new Vector2(300f, 40f));
                    status.resizeTextForBestFit = true;
                    status.resizeTextMinSize = 15;
                    status.resizeTextMaxSize = 26;
                    status.verticalOverflow = VerticalWrapMode.Truncate;
                    status.raycastTarget = false;
                    descriptions.GetArrayElementAtIndex(i).objectReferenceValue = body;
                    statuses.GetArrayElementAtIndex(i).objectReferenceValue = status;
                }

                cards.GetArrayElementAtIndex(i).objectReferenceValue = button;
                frames.GetArrayElementAtIndex(i).objectReferenceValue = frame;
            }

            var confirm = PrimaryButton(inner, "Btn_SkillConfirm", "Xác nhận", new Vector2(0f, -268f), new Vector2(460f, 100f), 40);
            so.FindProperty("_confirm").objectReferenceValue = confirm;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }
    }
}
#endif
