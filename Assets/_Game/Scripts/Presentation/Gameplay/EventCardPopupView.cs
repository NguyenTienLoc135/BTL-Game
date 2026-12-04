using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BTLGame.Cards;
using BTLGame.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BTLGame.Presentation
{
    /// <summary>
    /// Màn thẻ sự kiện: hình thẻ, mô tả, người rút, tiền mặt, "Chi tiết thẻ" và nút chọn. Prompt không có lựa chọn
    /// (thẻ của bot) thì không hiện nút, chỉ ghi bot chọn gì; nút X chỉ hiện khi prompt cho phép đóng sớm.
    /// </summary>
    public sealed class EventCardPopupView : MonoBehaviour
    {
        [SerializeField] private UiPopup _popup;
        [SerializeField] private Text _title;
        [SerializeField] private Image _art;
        [SerializeField] private Sprite[] _arts = new Sprite[14];   // theo thứ tự EventCardId 1..14
        [SerializeField] private Text _description;
        [SerializeField] private Text _owner;
        [SerializeField] private Text _cash;
        [SerializeField] private GameObject[] _detailRows = new GameObject[3];
        [SerializeField] private Text[] _details = new Text[3];
        [SerializeField] private Button _mainButton;
        [SerializeField] private Text _mainLabel;
        [SerializeField] private GameObject _list;
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private Button[] _listButtons = new Button[0];
        [SerializeField] private Text[] _listLabels = new Text[0];
        [SerializeField] private Text _footnote;
        [SerializeField] private Button _closeButton;

        public event Action<DecisionSubmission> Submitted;

        private DecisionPrompt _current;

        /// <summary>Ba dòng "Chi tiết thẻ" theo GAME_RULES §8 (chỉ để đọc, luật do Core xử lý).</summary>
        public static string[] Details(EventCardId id)
        {
            switch ((int)id)
            {
                case 1: return new[] { "Nhận 300.000đ từ ngân hàng.", "Tiền được cộng ngay.", "Thẻ dùng một lần, không giữ lại." };
                case 2: return new[] { "Chọn thành phố đối thủ từ Nhà 1 đến Nhà 3.", "Công trình bị hạ 1 cấp, chủ mất vốn bậc đó.", "Không tác động Cọc, Khách sạn, bãi biển." };
                case 3: return new[] { "Miễn một lần chịu thuế.", "Giữ lại, bạn chủ động chọn lúc dùng.", "Mỗi người giữ tối đa 1 thẻ." };
                case 4: return new[] { "Giảm 50% một lần tiền thuê phải trả.", "Giữ lại, dùng khi phát sinh tiền thuê.", "Mỗi người giữ tối đa 1 thẻ." };
                case 5: return new[] { "Chặn một tác động Động đất, Phá tài sản hoặc Cúp điện.", "Giữ lại, tự kích hoạt khi bị tấn công.", "Mỗi người giữ tối đa 1 thẻ." };
                case 6: return new[] { "Nộp 20% tổng tài sản (tiền mặt và bất động sản).", "Luật Sư được giảm 25% khoản thuế thẻ này.", "Bắt buộc: thiếu tiền phải thanh lý hoặc phá sản." };
                case 7: return new[] { "Đi thẳng vào nhà tù và bị giam.", "Quyền tung thêm (nếu có) bị hủy.", "Thẻ có hiệu lực ngay." };
                case 8: return new[] { "Dùng để ra khỏi tù.", "Giữ lại đến khi bạn cần.", "Mỗi người giữ tối đa 1 thẻ." };
                case 9: return new[] { "Chọn thành phố đối thủ từ Cọc đến Nhà 3.", "Chủ cũ được hoàn 100% vốn còn lại.", "Không tác động Khách sạn, bãi biển." };
                case 10: return new[] { "Mỗi đối thủ còn chơi chuyển 100.000đ cho người rút.", "Ai đủ tiền thì chuyển ngay.", "Ai thiếu phải thanh lý hoặc phá sản." };
                case 11: return new[] { "Đi tiến đến ô Dịch chuyển.", "Qua ô Xuất phát vẫn nhận 200.000đ.", "Muốn dịch chuyển vẫn trả 100.000đ." };
                case 12: return new[] { "Trả 200.000đ tổ chức tại thành phố của mình.", "Mỗi lần cộng thêm 50% tiền thuê gốc.", "Có thể bỏ qua, không bắt buộc." };
                case 13: return new[] { "Chọn thành phố đối thủ chưa là Khách sạn.", "Không thu thuê trong 3 lượt riêng của người dùng thẻ.", "Đổi chủ hoặc lên Khách sạn thì hủy hiệu ứng." };
                case 14: return new[] { "Chọn một đối thủ để tặng 200.000đ.", "Bắt buộc thực hiện.", "Thiếu tiền phải thanh lý hoặc phá sản." };
                default: return new string[0];
            }
        }

        /// <summary>Tô đỏ số tiền và phần trăm trong mô tả.</summary>
        public static string Highlight(string text)
            => Regex.Replace(text ?? string.Empty, @"\d+([.]\d{3})*(%|đ)?", m => m.Length > 1 ? "<color=#C8202A><b>" + m.Value + "</b></color>" : m.Value);

        public void Show(DecisionPrompt prompt, EventCardId id, string cardTitle, string description, string owner, long cash)
        {
            _current = prompt ?? throw new ArgumentNullException(nameof(prompt));
            int index = (int)id - 1;
            _title.text = "Thẻ sự kiện: " + cardTitle;
            if (index >= 0 && index < _arts.Length) _art.sprite = _arts[index];
            _description.text = Highlight(description);
            _owner.text = owner;
            _cash.text = GameplayHudView.FormatMoney(cash);

            string[] lines = Details(id);
            for (int i = 0; i < _detailRows.Length; i++)
            {
                _detailRows[i].SetActive(i < lines.Length);
                if (i < lines.Length) _details[i].text = lines[i];
            }

            IReadOnlyList<DecisionOption> options = prompt.Options;
            _mainButton.gameObject.SetActive(options.Count == 1);
            _list.SetActive(options.Count > 1);
            _footnote.gameObject.SetActive(options.Count == 0);
            _footnote.text = prompt.Message;
            _mainButton.onClick.RemoveAllListeners();
            if (options.Count == 1)
            {
                _mainLabel.text = options[0].Label;
                _mainButton.interactable = options[0].IsLegal;
                string only = options[0].Id;
                _mainButton.onClick.AddListener(() => Submit(only));
            }

            for (int i = 0; i < _listButtons.Length; i++)
            {
                bool used = options.Count > 1 && i < options.Count;
                _listButtons[i].gameObject.SetActive(used);
                _listButtons[i].onClick.RemoveAllListeners();
                if (!used) continue;
                _listLabels[i].text = options[i].Label;
                _listButtons[i].interactable = options[i].IsLegal;
                string optionId = options[i].Id;
                _listButtons[i].onClick.AddListener(() => Submit(optionId));
            }

            _closeButton.gameObject.SetActive(prompt.CanMinimize);
            _closeButton.onClick.RemoveAllListeners();
            _closeButton.onClick.AddListener(() => Submit(DecisionOptionIds.Minimize));

            if (_popup != null) _popup.Open();
            if (_scroll != null) _scroll.verticalNormalizedPosition = 1f;
        }

        public bool Complete(long decisionId)
        {
            if (_current == null || _current.DecisionId != decisionId) return false;
            _current = null;
            if (_popup != null) _popup.Close();
            return true;
        }

        private void Submit(string optionId)
        {
            if (_current == null) return;
            DecisionPrompt p = _current;
            Submitted?.Invoke(new DecisionSubmission(p.DecisionId, p.ActorId, p.ExpectedRevision, p.ActionId, p.Kind, p.ContextId, optionId));
        }
    }
}
