using System.Text;
using BTLGame.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BTLGame.Presentation
{
    /// <summary>
    /// Màn "Thẻ &amp; trạng thái": thẻ thông tin người chơi (nghề, ô đang đứng, hồi chiêu, Ultimate), bốn ô thẻ đang giữ,
    /// hiệu ứng hiện tại và bốn kỹ năng nghề. Chỉ hiển thị HudStatusDetail do host dựng; không ghi trạng thái trận.
    /// </summary>
    public sealed class StatusPanelView : MonoBehaviour
    {
        private static readonly int[] HoldableCards = { 3, 4, 5, 8 };
        private static readonly string[] HoldableNames = { "Miễn thuế", "Giảm tiền thuê", "Bảo vệ công trình", "Ra tù" };

        // Số nổi bật của từng kỹ năng theo nghề (đúng bảng nghề trong GAME_RULES §9): Nội tại, Chủ động, Tuyệt kỹ, Điểm yếu.
        private static readonly string[][] Badges =
        {
            new[] { "−10%", "−15%", "150%", "+10%" },          // Nhà Đầu Tư
            new[] { "+10%", "+30%", "×2", "+5%" },             // Doanh Nhân
            new[] { "−15%", "+1 cấp", "50%", "−10%" },         // Kỹ Sư
            new[] { "−25%", "Hủy thuê", "Miễn phí", "—" },     // Luật Sư
            new[] { "+1%", "Vay 100k", "+200k", "—" },         // Banker
            new[] { "Xem thẻ", "Tung lại", "1–6 ô", "—" }      // Nhà Chiến Lược
        };

        [SerializeField] private UiPopup _popup;
        [SerializeField] private Image _roleIcon;
        [SerializeField] private Sprite[] _roleIcons = new Sprite[6];
        [SerializeField] private Text _roleName;
        [SerializeField] private Text _location;
        [SerializeField] private Text _cooldownValue;
        [SerializeField] private Text _cooldownNote;
        [SerializeField] private Text _ultimateValue;
        [SerializeField] private Text _ultimateNote;
        [SerializeField] private Image[] _cardSlots = new Image[4];
        [SerializeField] private Image[] _cardSlotIcons = new Image[4];
        [SerializeField] private Text[] _cardSlotNames = new Text[4];
        [SerializeField] private Sprite[] _cardIcons = new Sprite[4];   // theo thứ tự HoldableCards
        [SerializeField] private Text _effects;
        [SerializeField] private Button _useCardButton;
        [SerializeField] private Text _useCardLabel;

        /// <summary>Phát khi bấm dùng thẻ giảm/miễn đang hợp lệ (host kiểm tra lại và gửi lệnh cho Core).</summary>
        public event System.Action UseCardRequested;

        private bool _bound;
        [SerializeField] private Text[] _skillTexts = new Text[4];
        [SerializeField] private Text[] _skillBadges = new Text[4];

        private static readonly Color Ready = new Color(0.1f, 0.55f, 0.25f);
        private static readonly Color Waiting = new Color(0.8f, 0.45f, 0.05f);
        private static readonly Color SlotHeld = new Color(1f, 0.9f, 0.55f);
        private static readonly Color SlotEmpty = new Color(0.9f, 0.9f, 0.94f);
        private static readonly Color Muted = new Color(0.55f, 0.55f, 0.66f);
        private static readonly Color Ink = new Color(0.2f, 0.2f, 0.42f);

        /// <summary>Cách dùng theo GAME_RULES §8: Bảo vệ công trình tự chặn khi bị tấn công, không có nút bấm.</summary>
        private static string HowToUse(int cardId)
            => cardId == 5 ? "tự kích hoạt" : cardId == 8 ? "dùng khi ở tù" : "dùng khi trả tiền";

        public void UseCard()
        {
            if (_popup != null) _popup.Close();
            UseCardRequested?.Invoke();
        }

        public void Show(HudStatusDetail detail)
        {
            if (detail == null) return;
            int role = Mathf.Clamp(detail.RoleId - 1, 0, 5);

            if (_roleIcon != null && role < _roleIcons.Length && _roleIcons[role] != null) _roleIcon.sprite = _roleIcons[role];
            if (_roleName != null) _roleName.text = detail.RoleName.ToUpperInvariant();
            if (_location != null) _location.text = detail.PlayerName + "  •  Ô " + detail.TileId + " — " + detail.TileName;

            bool ready = detail.CooldownRemaining <= 0;
            if (_cooldownValue != null)
            {
                _cooldownValue.text = detail.CooldownRemaining + " / " + detail.CooldownTotal + " lượt";
                _cooldownValue.color = ready ? Ready : Waiting;
            }

            if (_cooldownNote != null) _cooldownNote.text = ready ? "Đã hồi xong" : "Đang hồi chiêu";
            if (_ultimateValue != null)
            {
                _ultimateValue.text = detail.UltimateUsed ? "0 / 1" : "1 / 1";
                _ultimateValue.color = detail.UltimateUsed ? Muted : Waiting;
            }

            if (_ultimateNote != null) _ultimateNote.text = detail.UltimateUsed ? "Đã dùng" : "Chưa sử dụng";

            // Bốn loại thẻ GIỮ LẠI được (GAME_RULES §8). Thẻ đang sở hữu xếp lên trước, chưa có thì xám mờ ở sau.
            var order = new System.Collections.Generic.List<int>();
            var missing = new System.Collections.Generic.List<int>();
            for (int i = 0; i < HoldableCards.Length; i++)
            {
                bool owned = false;
                foreach (int id in detail.HeldCardIds) owned |= id == HoldableCards[i];
                (owned ? order : missing).Add(i);
            }

            int heldCount = order.Count;
            order.AddRange(missing);
            for (int slot = 0; slot < order.Count; slot++)
            {
                int card = order[slot];
                bool held = slot < heldCount;
                if (_cardSlots[slot] != null) _cardSlots[slot].color = held ? SlotHeld : SlotEmpty;
                if (_cardSlotIcons[slot] != null)
                {
                    if (card < _cardIcons.Length && _cardIcons[card] != null) _cardSlotIcons[slot].sprite = _cardIcons[card];
                    _cardSlotIcons[slot].color = held ? Ink : new Color(Muted.r, Muted.g, Muted.b, 0.45f);
                }

                if (_cardSlotNames[slot] != null)
                {
                    // Ghi luôn thẻ đang giữ được dùng thế nào: các ô này chỉ để xem, không bấm.
                    _cardSlotNames[slot].text = HoldableNames[card] + "\n" + (held ? "(" + HowToUse(HoldableCards[card]) + ")" : "(chưa có)");
                    _cardSlotNames[slot].color = held ? Ink : Muted;
                }
            }

            if (_effects != null)
            {
                var sb = new StringBuilder();
                foreach (string effect in detail.Effects) sb.Append("• ").AppendLine(effect);
                _effects.text = sb.Length == 0 ? "Không có hiệu ứng nào." : sb.ToString().TrimEnd();
                _effects.color = sb.Length == 0 ? Muted : Ink;
            }

            string[] texts = { detail.Passive, detail.Active + " Hồi " + detail.CooldownTotal + " lượt riêng.", detail.Ultimate, detail.Weakness };
            for (int i = 0; i < 4; i++)
            {
                if (_skillTexts[i] != null) _skillTexts[i].text = texts[i];
                if (_skillBadges[i] != null) _skillBadges[i].text = Badges[role][i];
            }

            if (_useCardButton != null)
            {
                if (!_bound)
                {
                    _bound = true;
                    _useCardButton.onClick.AddListener(UseCard);
                }

                _useCardButton.gameObject.SetActive(detail.UsableCardId == 3 || detail.UsableCardId == 4);
                if (_useCardLabel != null) _useCardLabel.text = detail.UsableCardId == 3 ? "Dùng Miễn thuế" : "Dùng Giảm thuê";
            }

            if (_popup != null) _popup.Open();
        }
    }
}
