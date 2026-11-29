using System;
using System.Collections.Generic;
using BTLGame.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BTLGame.Presentation
{
    /// <summary>
    /// Popup quyết định (mua/bỏ qua, thuê, thuế, tù, thẻ sự kiện, chọn mục tiêu, kết quả...). Hiển thị DecisionPrompt do Core/host tạo,
    /// phát DecisionSubmission khi bấm một lựa chọn. Không tự đóng bằng X/nền: chỉ đóng khi host gọi <see cref="Complete"/>
    /// (Q20: popup quyết định phải được hoàn tất). Danh sách lựa chọn cuộn được để chứa nhiều tài sản khi thanh lý.
    /// </summary>
    public sealed class DecisionPopupView : MonoBehaviour
    {
        /// <summary>Chiều cao tối thiểu của nút lựa chọn và lề quanh chữ (nút cao thêm khi chữ nhiều dòng).</summary>
        public const float MinOptionHeight = 72f;
        public const float LabelPaddingX = 24f;
        public const float LabelPaddingTop = 8f;
        public const float LabelPaddingBottom = 14f;   // nút Kenney có viền đáy dày hơn

        [SerializeField] private UiPopup _popup;
        [SerializeField] private Text _title;
        [SerializeField] private Text _message;
        [SerializeField] private Button[] _optionButtons = new Button[0];
        [SerializeField] private Text[] _optionLabels = new Text[0];
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private Button _minimizeButton;

        public event Action<DecisionSubmission> Submitted;

        private DecisionPrompt _current;
        private readonly List<Button> _dynamicButtons = new List<Button>();
        private readonly List<Text> _dynamicLabels = new List<Text>();
        private int _serializedButtonCount = -1;
        private int _serializedLabelCount = -1;

        public long CurrentDecisionId => _current == null ? 0 : _current.DecisionId;

        public void Show(DecisionPrompt prompt)
        {
            if (prompt == null)
            {
                throw new ArgumentNullException(nameof(prompt));
            }

            _current = prompt;
            ApplyLayout(prompt.Compact, prompt.Options.Count);   // trước FitTitle: tab tiêu đề giãn theo khung đã chỉnh
            if (_title != null) { _title.text = prompt.Title; FitTitle(); }
            if (_message != null) _message.text = prompt.Message;

            if (_minimizeButton != null)
            {
                _minimizeButton.gameObject.SetActive(prompt.CanMinimize);
                _minimizeButton.onClick.RemoveAllListeners();
                _minimizeButton.onClick.AddListener(Minimize);
            }

            ClearDynamicOptions();
            EnsureOptionSlots(prompt.Options.Count);
            int count = Mathf.Min(prompt.Options.Count, _optionButtons.Length);

            for (int i = 0; i < _optionButtons.Length; i++)
            {
                var button = _optionButtons[i];
                bool used = i < count;
                button.gameObject.SetActive(used);
                if (!used)
                {
                    continue;
                }

                var option = prompt.Options[i];
                if (i < _optionLabels.Length && _optionLabels[i] != null)
                {
                    _optionLabels[i].text = option.Label;
                }

                button.interactable = option.IsLegal;
                button.onClick.RemoveAllListeners();
                string optionId = option.Id;
                button.onClick.AddListener(() => Submit(optionId));
            }

            if (_popup != null)
            {
                _popup.Open();
            }

            FitOptionHeights(count);   // đo sau khi mở popup để bề rộng nút đã được layout tính

            if (_scroll != null)
            {
                _scroll.verticalNormalizedPosition = 1f;
            }

        }

        private struct Box
        {
            public Vector2 Position, Size;
        }

        private Box[] _fullLayout;

        /// <summary>Kích thước gọn: rộng 760, cao vừa đủ theo số lựa chọn (tối đa 4 rồi cuộn), đặt giữa màn.</summary>
        private void ApplyLayout(bool compact, int optionCount)
        {
            if (_title == null || _message == null || _scroll == null) return;
            var header = _title.transform.parent as RectTransform;
            var frame = header != null ? header.parent as RectTransform : null;
            var inner = _message.rectTransform.parent as RectTransform;
            if (frame == null || inner == null) return;
            var options = (RectTransform)_scroll.transform;
            var close = _minimizeButton != null ? (RectTransform)_minimizeButton.transform : options;
            RectTransform[] parts = { frame, inner, header, _message.rectTransform, options, close };
            if (_fullLayout == null)
            {
                _fullLayout = new Box[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                    _fullLayout[i] = new Box { Position = parts[i].anchoredPosition, Size = parts[i].sizeDelta };
            }

            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].anchoredPosition = _fullLayout[i].Position;
                parts[i].sizeDelta = _fullLayout[i].Size;
            }

            if (!compact) return;

            const float width = 760f, messageHeight = 120f, margin = 24f;
            float optionsHeight = Mathf.Clamp(optionCount, 1, 4) * (MinOptionHeight + 12f) + 12f;
            float innerHeight = margin * 2f + messageHeight + 12f + optionsHeight;
            float frameHeight = innerHeight + 100f;
            frame.sizeDelta = new Vector2(width, frameHeight);
            frame.anchoredPosition = Vector2.zero;
            if (_minimizeButton != null) close.anchoredPosition = new Vector2(width / 2f - 20f, frameHeight / 2f - 10f);
            inner.sizeDelta = new Vector2(width - 80f, innerHeight);
            header.anchoredPosition = new Vector2(0f, frameHeight / 2f - 10f);
            _message.rectTransform.sizeDelta = new Vector2(width - 140f, messageHeight);
            _message.rectTransform.anchoredPosition = new Vector2(0f, innerHeight / 2f - margin - messageHeight / 2f);
            options.sizeDelta = new Vector2(width - 120f, optionsHeight);
            options.anchoredPosition = new Vector2(0f, -innerHeight / 2f + margin + optionsHeight / 2f);
        }

        /// <summary>Tab tiêu đề giãn theo tên thẻ (tối đa gần bằng khung popup); dài hơn nữa thì best-fit co chữ.</summary>
        private void FitTitle()
        {
            var header = _title.transform.parent as RectTransform;
            var frame = header != null ? header.parent as RectTransform : null;
            if (header == null || frame == null) return;

            var settings = _title.GetGenerationSettings(Vector2.zero);
            settings.resizeTextForBestFit = false;
            settings.horizontalOverflow = HorizontalWrapMode.Overflow;
            float textWidth = _title.cachedTextGeneratorForLayout.GetPreferredWidth(_title.text, settings) / _title.pixelsPerUnit;

            float maxWidth = Mathf.Max(480f, frame.sizeDelta.x - 100f);
            float headerWidth = Mathf.Clamp(textWidth + 120f, 480f, maxWidth);
            header.sizeDelta = new Vector2(headerWidth, header.sizeDelta.y);
            _title.rectTransform.sizeDelta = new Vector2(headerWidth - 60f, _title.rectTransform.sizeDelta.y);
        }

        /// <summary>Chữ dài tự xuống dòng; nút cao thêm vừa đủ để không dòng nào tràn khỏi nút (danh sách vẫn cuộn được).</summary>
        private void FitOptionHeights(int count)
        {
            Canvas.ForceUpdateCanvases();
            for (int i = 0; i < count && i < _optionLabels.Length; i++)
            {
                var label = _optionLabels[i];
                var element = _optionButtons[i].GetComponent<LayoutElement>();
                if (label == null || element == null)
                {
                    continue;
                }

                float width = label.rectTransform.rect.width;
                if (width <= 1f) width = 860f;   // chưa layout được: dùng bề rộng danh sách
                var settings = label.GetGenerationSettings(new Vector2(width, 0f));
                float textHeight = label.cachedTextGeneratorForLayout.GetPreferredHeight(label.text, settings) / label.pixelsPerUnit;
                float height = Mathf.Max(MinOptionHeight, Mathf.Ceil(textHeight) + LabelPaddingTop + LabelPaddingBottom);
                element.minHeight = height;
                element.preferredHeight = height;
            }

            if (_scroll != null && _scroll.content != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_scroll.content);
            }
        }

        /// <summary>Đóng popup nếu đúng id đang mở; trả về false nếu không khớp.</summary>
        public bool Complete(long decisionId)
        {
            if (_current == null || _current.DecisionId != decisionId)
            {
                return false;
            }

            _current = null;
            if (_popup != null)
            {
                _popup.Close();
            }

            return true;
        }

        /// <summary>Tạm ẩn popup (chỉ khi prompt cho phép); host quyết định lúc nào mở lại.</summary>
        public void Minimize()
        {
            if (_current != null && _current.CanMinimize) Submit(DecisionOptionIds.Minimize);
        }

        private void Submit(string optionId)
        {
            if (_current == null)
            {
                return;
            }

            var p = _current;
            Submitted?.Invoke(new DecisionSubmission(p.DecisionId, p.ActorId, p.ExpectedRevision, p.ActionId, p.Kind, p.ContextId, optionId));
        }

        private void EnsureOptionSlots(int requiredCount)
        {
            if (_serializedButtonCount < 0)
            {
                _serializedButtonCount = _optionButtons?.Length ?? 0;
                _serializedLabelCount = _optionLabels?.Length ?? 0;
            }
            if (requiredCount <= _optionButtons.Length || _serializedButtonCount == 0)
            {
                return;
            }

            Button template = _serializedButtonCount > 0 ? _optionButtons[0] : null;
            Transform parent = _scroll != null && _scroll.content != null
                ? _scroll.content
                : template != null ? template.transform.parent : null;
            if (template == null || parent == null)
            {
                return;
            }

            var buttons = new List<Button>(_optionButtons);
            var labels = new List<Text>(_optionLabels);
            while (buttons.Count < requiredCount)
            {
                Button clone = Instantiate(template, parent);
                clone.onClick.RemoveAllListeners();
                clone.gameObject.SetActive(false);
                Text cloneLabel = clone.GetComponentInChildren<Text>(true);
                if (cloneLabel != null)
                {
                    cloneLabel.text = string.Empty;
                }
                buttons.Add(clone);
                labels.Add(cloneLabel);
                _dynamicButtons.Add(clone);
                _dynamicLabels.Add(cloneLabel);
            }
            _optionButtons = buttons.ToArray();
            _optionLabels = labels.ToArray();
        }

        private void ClearDynamicOptions()
        {
            if (_serializedButtonCount < 0)
            {
                return;
            }
            foreach (Button button in _dynamicButtons)
            {
                if (button != null)
                {
                    Destroy(button.gameObject);
                }
            }
            _dynamicButtons.Clear();
            _dynamicLabels.Clear();
            if (_optionButtons.Length > _serializedButtonCount)
            {
                var buttons = new Button[_serializedButtonCount];
                Array.Copy(_optionButtons, buttons, _serializedButtonCount);
                _optionButtons = buttons;
            }
            if (_optionLabels.Length > _serializedLabelCount)
            {
                var labels = new Text[_serializedLabelCount];
                Array.Copy(_optionLabels, labels, _serializedLabelCount);
                _optionLabels = labels;
            }
        }
    }
}
