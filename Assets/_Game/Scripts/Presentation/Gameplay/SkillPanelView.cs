using System;
using BTLGame.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BTLGame.Presentation
{
    /// <summary>
    /// Màn "Chọn kỹ năng": ba lá chọn (Chủ động, Tuyệt kỹ, Không sử dụng) và nút Xác nhận. Kỹ năng chưa dùng được thì mờ đi
    /// và ghi lý do. Chỉ phát ý định; host kiểm tra hợp lệ và gửi lệnh cho Core.
    /// </summary>
    public sealed class SkillPanelView : MonoBehaviour, ISkillPickerUi
    {
        private const int SkipIndex = 2;

        [SerializeField] private UiPopup _popup;
        [SerializeField] private Text _title;
        [SerializeField] private Button[] _cards = new Button[3];
        [SerializeField] private Image[] _frames = new Image[3];
        [SerializeField] private Text[] _descriptions = new Text[2];
        [SerializeField] private Text[] _statuses = new Text[2];
        [SerializeField] private Button _confirm;

        public event Action<int> SkillConfirmed;
        public event Action SkillCancelled;

        private static readonly Color[] Tints = { new Color(0.84f, 0.9f, 1f), new Color(1f, 0.92f, 0.7f), new Color(0.9f, 0.9f, 0.94f) };
        private static readonly Color Selected = new Color(0.62f, 0.95f, 0.62f);
        private static readonly Color Disabled = new Color(0.82f, 0.82f, 0.85f);

        private readonly bool[] _usable = new bool[3];
        private int _selected = SkipIndex;
        private bool _bound;
        private bool _closingByCode;

        public int SelectedIndex => _selected;

        private void Bind()
        {
            if (_bound) return;
            _bound = true;
            for (int i = 0; i < _cards.Length; i++)
            {
                int index = i;
                if (_cards[i] != null) _cards[i].onClick.AddListener(() => Select(index));
            }

            if (_confirm != null) _confirm.onClick.AddListener(Confirm);
            if (_popup != null) _popup.Closed += OnClosed;
        }

        public void ShowSkills(string roleName, SkillChoiceInfo active, SkillChoiceInfo ultimate)
        {
            Bind();
            if (_title != null) _title.text = "Chọn kỹ năng — " + roleName;
            var infos = new[] { active, ultimate };
            for (int i = 0; i < 2; i++)
            {
                _usable[i] = infos[i].Usable;
                if (_descriptions[i] != null) _descriptions[i].text = infos[i].Description;
                if (_statuses[i] != null)
                {
                    _statuses[i].text = infos[i].Status;
                    _statuses[i].color = infos[i].Usable ? new Color(0.1f, 0.5f, 0.22f) : new Color(0.62f, 0.3f, 0.1f);
                }
            }

            _usable[SkipIndex] = true;
            Select(_usable[0] ? 0 : _usable[1] ? 1 : SkipIndex);
            if (_popup != null) _popup.Open();
        }

        public void Select(int index)
        {
            if (index < 0 || index >= 3 || !_usable[index]) return;
            _selected = index;
            for (int i = 0; i < 3; i++)
            {
                if (_frames[i] != null) _frames[i].color = i == index ? Selected : _usable[i] ? Tints[i] : Disabled;
                if (_cards[i] != null) _cards[i].interactable = _usable[i];
            }
        }

        public void Confirm()
        {
            int choice = _selected;
            CloseSilently();
            if (choice == SkipIndex) SkillCancelled?.Invoke();
            else SkillConfirmed?.Invoke(choice);
        }

        private void CloseSilently()
        {
            _closingByCode = true;
            if (_popup != null) _popup.Close();
            _closingByCode = false;
        }

        private void OnClosed()
        {
            if (!_closingByCode) SkillCancelled?.Invoke();   // nút X / bấm ra ngoài
        }
    }
}
