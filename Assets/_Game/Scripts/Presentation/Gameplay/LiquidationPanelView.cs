using System;
using System.Collections.Generic;
using System.Linq;
using BTLGame.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BTLGame.Presentation
{
    /// <summary>
    /// Màn "Thanh lý tài sản": tích chọn nhà muốn bán, cộng dồn tiền nhận lại và so với khoản phải trả. Chỉ bán đến khi đủ trả
    /// (bán món lớn trước), món chọn dư được giữ lại. Chọn hết mà vẫn thiếu thì cho bán hết (luật: phá sản).
    /// </summary>
    public sealed class LiquidationPanelView : MonoBehaviour, ILiquidationUi
    {
        [SerializeField] private UiPopup _popup;
        [SerializeField] private Text _header;
        [SerializeField] private Text _summary;
        [SerializeField] private Button[] _rows = new Button[0];
        [SerializeField] private GameObject[] _checks = new GameObject[0];
        [SerializeField] private Text[] _names = new Text[0];
        [SerializeField] private Text[] _levels = new Text[0];
        [SerializeField] private Text[] _values = new Text[0];
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private Button _confirm;
        [SerializeField] private Text _confirmLabel;
        [SerializeField] private Button _minimizeButton;

        public event Action<IReadOnlyList<int>> LiquidationConfirmed;
        public event Action LiquidationMinimized;

        private static readonly Color Picked = new Color(0.78f, 0.95f, 0.78f);
        private static readonly Color Plain = Color.white;

        private LiquidationItem[] _items = new LiquidationItem[0];
        private readonly HashSet<int> _selected = new HashSet<int>();
        private long _cash, _due;
        private bool _bound;

        /// <summary>Những ô thật sự sẽ bán: món giá trị lớn trước, dừng ngay khi đủ trả.</summary>
        public static List<int> Plan(long cash, long due, IEnumerable<LiquidationItem> selected)
        {
            var result = new List<int>();
            foreach (LiquidationItem item in selected.OrderByDescending(i => i.Value).ThenBy(i => i.TileId))
            {
                if (cash >= due) break;
                result.Add(item.TileId);
                cash += item.Value;
            }
            return result;
        }

        private void Bind()
        {
            if (_bound) return;
            _bound = true;
            for (int i = 0; i < _rows.Length; i++)
            {
                int index = i;
                _rows[i].onClick.AddListener(() => Toggle(index));
            }
            if (_confirm != null) _confirm.onClick.AddListener(Confirm);
            if (_minimizeButton != null) _minimizeButton.onClick.AddListener(() => LiquidationMinimized?.Invoke());
        }

        public void ShowLiquidation(string header, long cash, long due, IReadOnlyList<LiquidationItem> items)
        {
            Bind();
            LiquidationItem[] next = items.Take(_rows.Length).ToArray();
            // Mở lại đúng khoản đang trả thì giữ các ô đã tích.
            if (cash != _cash || due != _due || !next.Select(i => i.TileId).SequenceEqual(_items.Select(i => i.TileId))) _selected.Clear();
            _cash = cash;
            _due = due;
            _items = next;
            if (_header != null) _header.text = header;

            for (int i = 0; i < _rows.Length; i++)
            {
                bool used = i < _items.Length;
                _rows[i].gameObject.SetActive(used);
                if (!used) continue;
                _names[i].text = _items[i].Name;
                _levels[i].text = _items[i].Level;
                _values[i].text = "+" + GameplayHudView.FormatMoney(_items[i].Value);
            }

            Refresh();
            if (_popup != null) _popup.Open();
            if (_scroll != null) _scroll.verticalNormalizedPosition = 1f;
        }

        public void HideLiquidation()
        {
            if (_popup != null) _popup.Close();
        }

        public void Toggle(int index)
        {
            if (index < 0 || index >= _items.Length) return;
            if (!_selected.Remove(index)) _selected.Add(index);
            Refresh();
        }

        public void Confirm()
        {
            if (_confirm == null || !_confirm.interactable) return;
            List<int> plan = Plan(_cash, _due, _selected.Select(i => _items[i]));
            LiquidationConfirmed?.Invoke(plan);
        }

        private void Refresh()
        {
            for (int i = 0; i < _items.Length; i++)
            {
                bool picked = _selected.Contains(i);
                _checks[i].SetActive(picked);
                _rows[i].image.color = picked ? Picked : Plain;
            }

            long selected = _selected.Sum(i => _items[i].Value);
            long total = _cash + selected;
            bool enough = total >= _due;
            bool everything = _items.Length > 0 && _selected.Count == _items.Length;
            int sold = Plan(_cash, _due, _selected.Select(i => _items[i])).Count;
            string Money(long amount) => GameplayHudView.FormatMoney(amount);

            string line = "Tiền mặt " + Money(_cash) + " + đã chọn " + Money(selected) + " = " + Money(total) +
                " / cần trả " + Money(_due) + "\n";
            if (enough)
                line += "<color=#1B7F3B><b>Đủ trả, còn dư " + Money(total - _due) + "</b></color>" +
                    (sold < _selected.Count ? "  (chỉ cần bán " + sold + " món, phần còn lại được giữ)" : "");
            else line += "<color=#C8202A><b>Còn thiếu " + Money(_due - total) + "</b></color>";
            if (_summary != null) _summary.text = line;

            if (_confirm != null) _confirm.interactable = _selected.Count > 0 && (enough || everything);
            if (_confirmLabel != null)
                _confirmLabel.text = enough ? "Bán và thanh toán" : everything ? "Bán hết (không đủ, phá sản)" : "Chọn thêm tài sản";
        }
    }
}
