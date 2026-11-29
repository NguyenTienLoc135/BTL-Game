using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BtlGame.AI;
using BtlGame.Characters;
using BtlGame.Properties;
using BTLGame.Board;
using BTLGame.Cards;
using BTLGame.UI;
using UnityEngine;
using UnityEngine.SceneManagement;


namespace BtlGame.Core
{
    /// <summary>Popup quyết định: hiện các lựa chọn hợp lệ do Core cấp và gửi lựa chọn của người chơi về Core.</summary>
    public sealed partial class UnityMatchHost : MonoBehaviour
    {
        private readonly Dictionary<string, LegalAction> _offered = new Dictionary<string, LegalAction>();

        /// <summary>Hiện lựa chọn cho người chơi: ưu tiên màn riêng (chọn ô, thanh lý, tù), còn lại dùng popup chung.</summary>
        private void ShowOptions(IReadOnlyList<LegalAction> actions, bool localSelection = false)
        {
            // Bán tài sản tự nguyện chỉ đi qua nút "Bán" của HUD (Q04), không chèn vào popup tự hiện của lượt.
            if (!localSelection) actions = actions.Where(a => a.Kind != GameActionKind.SellProperty).ToArray();
            if (_popupId != 0 || actions.Count == 0) return;
            if (!localSelection && TryShowSpecialScreen(actions)) return;

            // Popup trả tiền luôn có nút X để ra xem bàn cờ, tài sản, thẻ, kỹ năng rồi quay lại.
            bool paying = !localSelection && Match.QuerySnapshot().PendingObligations.Count > 0;
            if (paying) HideMitigations(ref actions);
            ShowDecisionPopup(actions, localSelection, paying);
        }

        private bool TryShowSpecialScreen(IReadOnlyList<LegalAction> actions)
        {
            if (_tilePicker != null && IsHarmfulCardTargeting(actions)) ShowHarmfulCardPicker(actions);
            else if (_tilePicker != null && actions.Any(a => a.Kind == GameActionKind.Teleport)) ShowTeleportPicker(actions);
            else if (_tilePicker != null && IsFestivalTargeting(actions)) ShowFestivalPicker(actions);
            else if (_liquidationUi != null && actions.Any(a => a.Kind == GameActionKind.LiquidateProperty)) ShowLiquidation(actions);
            else if (Match.QuerySnapshot().Phase == TurnPhase.AwaitingJailChoice) ShowJailChoice(actions);
            else return false;
            return true;
        }

        /// <summary>Popup trả tiền chỉ để thanh toán: thẻ giảm/miễn dùng ở nút "Thẻ", kỹ năng dùng ở nút "Kỹ năng".</summary>
        private static void HideMitigations(ref IReadOnlyList<LegalAction> actions)
        {
            LegalAction[] payment = actions.Where(a => !IsMitigation(a)).ToArray();
            if (payment.Length > 0) actions = payment;
        }

        private void ShowDecisionPopup(IReadOnlyList<LegalAction> actions, bool localSelection, bool canMinimize)
        {
            List<DecisionOption> options = BuildOptions(actions, localSelection);
            _localChoicePaused = localSelection;
            GameSnapshot snapshot = Match.QuerySnapshot();
            int actor = actions[0].ActorId;
            PlayerSnapshot player = snapshot.Players.First(p => p.Id == actor);
            ObligationSnapshot obligation = snapshot.PendingObligations.FirstOrDefault(o => o.PayerId == actor);
            _popupId = ++_nextPopupId;

            bool card = snapshot.PendingCardId.HasValue && actions.Any(a => a.Kind == GameActionKind.CardChoice);
            DecisionPromptKind kind = card ? DecisionPromptKind.EventCard : DecisionPromptKind.General;
            string title = obligation != null ? "Thanh toán " + ObligationName(obligation.Kind) : "Chọn hành động";
            var prompt = new DecisionPrompt(_popupId, actor, snapshot.Revision, kind, title,
                BuildMessage(player, obligation, localSelection), options, snapshot.CurrentActionId,
                snapshot.PendingCardId?.ToString(), compact: obligation != null, canMinimize: canMinimize);
            if (card) _ui.ShowCard((EventCardId)snapshot.PendingCardId.Value, prompt);
            else _ui.ShowDecision(prompt);
        }

        /// <summary>Mỗi hành động hợp lệ thành một nút; _offered nhớ nút nào ứng với hành động nào.</summary>
        private List<DecisionOption> BuildOptions(IReadOnlyList<LegalAction> actions, bool localSelection)
        {
            _offered.Clear();
            var options = new List<DecisionOption>();
            for (int i = 0; i < actions.Count; i++)
            {
                LegalAction action = actions[i];
                string key = i.ToString(CultureInfo.InvariantCulture);
                _offered.Add(key, action);
                // Ô không còn gì để chọn thì nút chỉ ghi "Tiếp tục".
                string label = actions.Count == 1 && action.Kind == GameActionKind.SkipLanding ? "Tiếp tục" : action.Label;
                if (action.Kind == GameActionKind.UseUltimate) label += " (1 lần/trận)";
                if (action.Cost > 0) label += " — " + Money(action.Cost);
                options.Add(new DecisionOption(key, label));
            }

            if (localSelection) options.Add(new DecisionOption("cancel", "Quay lại"));
            return options;
        }

        private static string BuildMessage(PlayerSnapshot player, ObligationSnapshot obligation, bool showSkills)
        {
            RoleDefinition role = RoleCatalog.Get(player.Role);
            string message = player.DisplayName + " — " + role.DisplayName + "\nTiền mặt: " + Money(player.Cash);
            if (obligation != null)
            {
                message += "\nPhải trả: " + Money(obligation.PayableAmount) + " (" + ObligationName(obligation.Kind) + ")";
                if (obligation.PayableAmount < obligation.AssessedAmount) message += " — đã giảm từ " + Money(obligation.AssessedAmount);
            }

            if (showSkills)
            {
                message += "\n\nNội tại: " + role.PassiveDescription +
                    "\nChủ động: " + role.ActiveDescription + " (Hồi " + role.ActiveCooldownTurns + " lượt riêng)" +
                    "\nTuyệt kỹ: " + role.UltimateDescription +
                    "\nĐiểm yếu: " + role.WeaknessDescription;
            }

            return message;
        }

        private void OnDecision(DecisionSubmission decision)
            => SubmitOption(decision.DecisionId, decision.ActorId, decision.ExpectedRevision, decision.OptionId);

        /// <summary>Người chơi bấm một nút trên popup. Bỏ qua nếu popup đã cũ.</summary>
        private void SubmitOption(long popupId, int actor, long revision, string optionId)
        {
            if (_popupId == 0 || popupId != _popupId) return;
            if (optionId == "menu" && Match.QuerySnapshot().Status == MatchStatus.Finished)
            {
                SceneManager.LoadScene("MainMenu");
                return;
            }

            if (optionId == DecisionOptionIds.Minimize)
            {
                MinimizePopup();
                return;
            }

            LegalAction selected = null;
            if (optionId != "cancel" && (!_offered.TryGetValue(optionId, out selected) || selected.ActorId != actor ||
                selected.Revision != revision)) return;
            ClosePopup();
            _localChoicePaused = false;
            if (selected != null) Submit(selected);
            else Refresh();
        }

        /// <summary>Nút X: bỏ qua popup của máy, hoặc tạm ẩn popup trả tiền / ra tù để xem bàn cờ.</summary>
        private void MinimizePopup()
        {
            if (_botPopupUntil > 0f)
            {
                CloseBotPopup();
                return;
            }

            GameSnapshot snapshot = Match.QuerySnapshot();
            if (snapshot.PendingObligations.Count > 0)
            {
                ClosePopup();
                _localChoicePaused = false;
                _saleMinimized = true;
                _reopenPaymentLabel = DecisionOptionIds.ReopenPaymentLabel;
                Refresh();
            }
            else if (snapshot.Phase == TurnPhase.AwaitingJailChoice)
            {
                ClosePopup();
                _jailMinimized = true;
                Refresh();
            }
        }

        private void ClosePopup()
        {
            _ui.CompleteDecision(_popupId);
            _popupId = 0;
            _offered.Clear();
        }

        private void Submit(LegalAction action)
        {
            ActionResult result = Match.SubmitDecision(action.ToCommand());
            HandleResult(result, action.Kind == GameActionKind.Teleport);
            // Nhiều kỹ năng không có hoạt ảnh (phiếu giảm giá, buff thuê...): phải báo, nếu không trông như bấm mà không có gì.
            if (IsSkill(action) && action.Kind != GameActionKind.RerollDice && result.Movement == null) ShowSkillNotice(action, result);
        }
    }
}
