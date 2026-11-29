using System;
using System.Collections.Generic;
using BTLGame.Cards;
using BTLGame.UI;
using UnityEngine;

namespace BTLGame.Presentation
{
    /// <summary>
    /// Cài đặt <see cref="IGameplayUi"/> bằng giao diện mới: HUD (GameplayHudView), popup quyết định và popup thông tin.
    /// Là cầu nối presentation: nhận GameHUDSnapshot từ UnityMatchHost, phát ý định (GameplayUiAction / DecisionSubmission) về host;
    /// KHÔNG ghi trạng thái trận và không tính luật. Gắn vào object "GameplayUi" (do GameplaySceneBuilder tạo và gán field).
    /// </summary>
    public sealed class PresentationGameplayUi : MonoBehaviour, IGameplayUi, IPanelViewingState
    {
        /// <summary>Có bất kỳ popup nào đang mở (chỉ popup đang bật mới được tìm thấy).</summary>
        public bool IsViewingPanel => FindObjectsByType<UiPopup>().Length > 0;

        [SerializeField] private GameplayHudView _hud;
        [SerializeField] private DecisionPopupView _decision;
        [SerializeField] private AssetsPanelView _assetsPanel;
        [SerializeField] private EventCardCatalog _cardCatalog;

        [SerializeField] private StatusPanelView _statusPanel;
        [SerializeField] private EventCardPopupView _cardPanel;

        public event Action<GameplayUiAction> ActionRequested;
        public event Action<DecisionSubmission> DecisionRequested;

        // Sự kiện cho lớp hiệu ứng âm thanh (GameplaySfx); không ảnh hưởng luật.
        public event Action RollClicked;
        public event Action<DecisionPrompt> DecisionShown;
        public event Action<GameHUDSnapshot> SnapshotRendered;

        private GameHUDSnapshot _last;

        private void OnEnable()
        {
            if (_hud != null)
            {
                _hud.RollRequested += OnRoll;
                _hud.SkillsRequested += OnSkill;
                _hud.AssetsRequested += OnAssets;
                _hud.CardsRequested += OnStatus;
            }

            if (_decision != null) _decision.Submitted += OnDecisionSubmitted;
            if (_cardPanel != null) _cardPanel.Submitted += OnDecisionSubmitted;
            if (_assetsPanel != null) _assetsPanel.SellClicked += OnSell;
            if (_statusPanel != null) _statusPanel.UseCardRequested += OnUseCard;
        }

        private void OnDisable()
        {
            if (_hud != null)
            {
                _hud.RollRequested -= OnRoll;
                _hud.SkillsRequested -= OnSkill;
                _hud.AssetsRequested -= OnAssets;
                _hud.CardsRequested -= OnStatus;
            }

            if (_decision != null) _decision.Submitted -= OnDecisionSubmitted;
            if (_cardPanel != null) _cardPanel.Submitted -= OnDecisionSubmitted;
            if (_assetsPanel != null) _assetsPanel.SellClicked -= OnSell;
            if (_statusPanel != null) _statusPanel.UseCardRequested -= OnUseCard;
        }

        public void Render(GameHUDSnapshot snapshot)
        {
            _last = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
            if (_hud != null) _hud.Apply(snapshot);
            SnapshotRendered?.Invoke(snapshot);
        }

        private bool _rollReopensJail;

        public void SetRollLabel(string label)
        {
            _rollReopensJail = label == DecisionOptionIds.ReopenJailLabel || label == DecisionOptionIds.ReopenSaleLabel ||
                label == DecisionOptionIds.ReopenPaymentLabel;
            if (_hud != null) _hud.SetRollLabel(label);
        }

        public void ShowDecision(DecisionPrompt prompt)
        {
            if (_decision == null) throw new InvalidOperationException("DecisionPopupView chưa được gán.");
            _decision.Show(prompt);
            DecisionShown?.Invoke(prompt);
        }

        public void ShowCard(EventCardId id, DecisionPrompt prompt)
        {
            if (prompt == null) throw new ArgumentNullException(nameof(prompt));
            if (_decision == null) throw new InvalidOperationException("DecisionPopupView chưa được gán.");

            if (_cardPanel != null && _cardCatalog != null && _cardCatalog.TryGet(id, out EventCardData data))
            {
                string owner = _last?.PlayerName ?? string.Empty;
                long cash = _last?.Cash ?? 0;
                if (_last != null)
                    foreach (HudPlayerInfo player in _last.Players)
                        if (player.Id == prompt.ActorId)
                        {
                            owner = player.Name + " – " + player.RoleName;
                            cash = player.Cash;
                        }

                _cardPanel.Show(prompt, id, data.Title, data.Description, owner, cash);
                DecisionShown?.Invoke(prompt);
                return;
            }

            // Thẻ sự kiện dùng cùng popup quyết định; tiêu đề/mô tả lấy từ EventCardCatalog (dữ liệu của nhóm C).
            if (_cardCatalog != null && _cardCatalog.TryGet(id, out EventCardData card))
            {
                prompt = new DecisionPrompt(prompt.DecisionId, prompt.ActorId, prompt.ExpectedRevision, prompt.Kind,
                    "Thẻ sự kiện: " + card.Title, card.Description + "\n\n" + prompt.Message, prompt.Options,
                    prompt.ActionId, prompt.ContextId);
            }

            _decision.Show(prompt);
            DecisionShown?.Invoke(prompt);
        }

        public bool CompleteDecision(long decisionId)
        {
            if (_cardPanel != null && _cardPanel.Complete(decisionId)) return true;
            return _decision != null && _decision.Complete(decisionId);
        }

        // ---------------------------------------------------------------- ý định từ HUD

        private void OnRoll()
        {
            if (!_rollReopensJail) RollClicked?.Invoke();   // mở lại màn ở tù thì không phát tiếng xúc xắc
            Request(GameplayUiActionKind.Roll);
        }
        private void OnSkill() => Request(GameplayUiActionKind.UseActiveSkill);
        private void OnSell() => Request(GameplayUiActionKind.OpenSellSelection);
        private void OnUseCard() => Request(GameplayUiActionKind.UseHeldCard);

        private void Request(GameplayUiActionKind kind)
        {
            if (_last == null)
            {
                return;
            }

            ActionRequested?.Invoke(new GameplayUiAction(kind, _last.ActorId, _last.Revision));
        }

        private void OnAssets()
        {
            if (_assetsPanel != null && _last != null) _assetsPanel.Show(_last);
        }

        private void OnStatus()
        {
            if (_statusPanel != null && _last?.StatusDetail != null) _statusPanel.Show(_last.StatusDetail);
        }

        // Thẻ sự kiện cũng đi qua popup quyết định chung; host nhận qua DecisionRequested như mọi lựa chọn khác.
        private void OnDecisionSubmitted(DecisionSubmission submission) => DecisionRequested?.Invoke(submission);
    }
}
