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
    /// <summary>Màn chọn kỹ năng, thông báo sau khi dùng kỹ năng.</summary>
    public sealed partial class UnityMatchHost : MonoBehaviour
    {
        private ISkillPickerUi _skillUi;

        private LegalAction[] _skillActions;   // kỹ năng hợp lệ lúc mở màn chọn

        private static ISkillPickerUi FindSkillPicker()
        {
            foreach (MonoBehaviour behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
                if (behaviour is ISkillPickerUi ui) return ui;
            return null;
        }

        private void ShowSkillScreen(int actor, IReadOnlyList<LegalAction> legal)
        {
            GameSnapshot snapshot = Match.QuerySnapshot();
            PlayerSnapshot player = snapshot.Players.First(p => p.Id == actor);
            RoleDefinition role = RoleCatalog.Get(player.Role);
            _skillActions = legal.Where(IsSkill).ToArray();
            _popupId = ++_nextPopupId;
            _localChoicePaused = true;   // đồng hồ dừng khi đang chọn, như popup chọn kỹ năng trước đây

            bool activeUsable = SkillSlot(0).Length > 0;
            long wait = Math.Max(0, player.ActiveReadyAfterCompletedTurns - player.CompletedPersonalTurns);
            string activeStatus = activeUsable ? "Sẵn sàng" : wait > 0 ? "Còn " + wait + " lượt hồi" : "Chưa dùng được lúc này";
            bool ultimateUsable = SkillSlot(1).Length > 0;
            string ultimateStatus = ultimateUsable ? "Sẵn sàng (1 lần/trận)" : player.UltimateUsed ? "Đã dùng" : "Chưa dùng được lúc này";

            _skillUi.ShowSkills(role.DisplayName,
                new SkillChoiceInfo(role.ActiveDescription + " Hồi " + role.ActiveCooldownTurns + " lượt riêng.", activeStatus, activeUsable),
                new SkillChoiceInfo(role.UltimateDescription, ultimateStatus, ultimateUsable));
        }

        private LegalAction[] SkillSlot(int slot) => _skillActions.Where(a => slot == 0
            ? a.Kind == GameActionKind.ActivateSkill || a.Kind == GameActionKind.RerollDice
            : a.Kind == GameActionKind.UseUltimate).ToArray();

        private void OnSkillConfirmed(int slot)
        {
            if (_skillActions == null) return;
            LegalAction[] chosen = SkillSlot(slot);
            _skillActions = null;
            _popupId = 0;
            _localChoicePaused = false;
            if (chosen.Length == 0) { Refresh(); return; }
            if (chosen.Length == 1 && (_tilePicker == null || !chosen[0].TargetTileId.HasValue)) { Submit(chosen[0]); return; }

            // Nhiều mục tiêu là ô trên bàn: chọn thẳng trên bàn cờ như dịch chuyển.
            if (_tilePicker != null && chosen.All(a => a.TargetTileId.HasValue))
            {
                _popupId = ++_nextPopupId;
                _localChoicePaused = true;
                _picking = chosen;
                _tilePicker.ShowTilePicker(SkillPickMessage(chosen[0]) + SkillPrices(chosen),
                    chosen.Select(a => a.TargetTileId.Value).ToArray(), true, false);
                return;
            }

            ShowOptions(chosen, true);
        }

        private void OnSkillCancelled()
        {
            if (_skillActions == null) return;
            _skillActions = null;
            _popupId = 0;
            _localChoicePaused = false;
            Refresh();
        }

        private void ShowSkillNotice(LegalAction action, ActionResult result)
        {
            GameSnapshot snapshot = Match.QuerySnapshot();
            if (_popupId != 0 || snapshot.Status != MatchStatus.Running) return;
            PlayerSnapshot player = snapshot.Players.First(p => p.Id == action.ActorId);
            RoleDefinition role = RoleCatalog.Get(player.Role);
            bool failed = result.Status == ActionStatus.Rejected;
            string message = failed ? result.Message
                : (action.Kind == GameActionKind.UseUltimate ? "Tuyệt kỹ: " + role.UltimateDescription : "Chủ động: " + role.ActiveDescription) +
                  (action.TargetTileId.HasValue ? "\nMục tiêu: " + BoardCatalog.Get(action.TargetTileId.Value).Name : string.Empty) +
                  (action.Cost > 0 ? "\nĐã trả: " + Money(action.Cost) : string.Empty) +
                  "\nTiền mặt còn: " + Money(player.Cash);
            _offered.Clear();
            _localChoicePaused = true;
            _popupId = ++_nextPopupId;
            _ui.ShowDecision(new DecisionPrompt(_popupId, action.ActorId, snapshot.Revision, DecisionPromptKind.General,
                failed ? "Chưa dùng được kỹ năng" : "Đã dùng kỹ năng", message,
                new[] { new DecisionOption("cancel", "Đã hiểu") }));
        }

        /// <summary>Câu chỉ dẫn theo đúng việc kỹ năng sẽ làm (Kỹ Sư nâng từ xa, đứng ở đâu cũng được).</summary>
        private string SkillPickMessage(LegalAction action)
        {
            RoleId role = Match.QuerySnapshot().Players.First(p => p.Id == action.ActorId).Role;
            bool ultimate = action.Kind == GameActionKind.UseUltimate;
            switch (role)
            {
                case RoleId.Engineer:
                    return ultimate ? "Bấm vào thành phố của bạn muốn xây thẳng Khách sạn." : "Bấm vào thành phố của bạn muốn nâng thêm 1 cấp.";
                case RoleId.Investor: return "Bấm vào thành phố của đối thủ bạn muốn mua lại.";
                case RoleId.Strategist: return "Bấm vào ô bạn muốn đi tới.";
                default: return "Bấm vào ô bạn muốn chọn.";
            }
        }

        private static string SkillPrices(IReadOnlyList<LegalAction> actions)
        {
            LegalAction[] paid = actions.Where(a => a.Cost > 0 && a.TargetTileId.HasValue).ToArray();
            if (paid.Length == 0) return string.Empty;
            if (paid.Length <= 3)
                return "\n" + string.Join(" · ", paid.Select(a => BoardCatalog.Get(a.TargetTileId.Value).Name + " " + Money(a.Cost)));
            return "\nPhí từ " + Money(paid.Min(a => a.Cost)) + " đến " + Money(paid.Max(a => a.Cost));
        }

        private static bool IsSkill(LegalAction a) => a.Kind == GameActionKind.ActivateSkill ||
            a.Kind == GameActionKind.UseUltimate || a.Kind == GameActionKind.RerollDice;
    }
}
