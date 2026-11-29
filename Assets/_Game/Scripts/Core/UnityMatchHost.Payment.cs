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
    /// <summary>Trả tiền khi thiếu: màn thanh lý tài sản, tạm ẩn màn trả tiền.</summary>
    public sealed partial class UnityMatchHost : MonoBehaviour
    {
        private ILiquidationUi _liquidationUi;
        private int _liquidationActor;

        private bool _saleMinimized;          // đang tạm ẩn màn thanh lý hoặc popup thanh toán

        private string _reopenPaymentLabel = DecisionOptionIds.ReopenSaleLabel;

        private void ShowLiquidation(IReadOnlyList<LegalAction> actions)
        {
            GameSnapshot snapshot = Match.QuerySnapshot();
            int actor = actions[0].ActorId;
            PlayerSnapshot player = snapshot.Players.First(p => p.Id == actor);
            ObligationSnapshot obligation = snapshot.PendingObligations.First(o => o.PayerId == actor);

            var items = new List<LiquidationItem>();
            foreach (LegalAction action in actions.Where(a => a.Kind == GameActionKind.LiquidateProperty))
            {
                PropertySnapshot property = snapshot.Properties.First(p => p.TileId == action.TargetTileId);
                TileDefinition tile = BoardCatalog.Get(property.TileId);
                long invested = property.InvestedByLevel.Sum() + property.BeachInvestment;
                items.Add(new LiquidationItem(property.TileId, tile.Name,
                    property.Level.HasValue ? LevelName(property.Level.Value) : "Bãi biển", EconomyRules.BankSaleValue(invested)));
            }

            _liquidationActor = actor;
            _popupId = ++_nextPopupId;
            _liquidationUi.ShowLiquidation(player.DisplayName + " — " + RoleCatalog.Get(player.Role).DisplayName +
                "\nKhông đủ tiền trả " + ObligationName(obligation.Kind) + " " + Money(obligation.PayableAmount) +
                ". Tích chọn tài sản muốn bán cho ngân hàng.", player.Cash, obligation.PayableAmount, items);
        }

        private void OnLiquidationConfirmed(IReadOnlyList<int> tileIds)
        {
            CloseLiquidation();
            ActionResult last = null;
            foreach (int tileId in tileIds)
            {
                // Mỗi lần bán đổi revision: hỏi lại Core; hết khoản phải trả thì Core không còn cho thanh lý nữa.
                LegalAction action = Match.QueryLegalActions(_liquidationActor)
                    .FirstOrDefault(a => a.Kind == GameActionKind.LiquidateProperty && a.TargetTileId == tileId);
                if (action == null) break;
                last = Match.SubmitDecision(action.ToCommand());
                if (last.Status == ActionStatus.Rejected) break;
            }

            if (last != null) HandleResult(last);
            else Refresh();
        }

        private void OnLiquidationMinimized()
        {
            CloseLiquidation();
            _saleMinimized = true;
            _reopenPaymentLabel = DecisionOptionIds.ReopenSaleLabel;
            Refresh();
        }

        private void CloseLiquidation()
        {
            _liquidationUi.HideLiquidation();
            _popupId = 0;
        }

        /// <summary>Thẻ giảm/miễn hoặc kỹ năng Luật Sư dùng được cho khoản đang phải trả (Core quyết định hợp lệ).</summary>
        private static bool IsMitigation(LegalAction a) => a.Kind == GameActionKind.UseRentCard || a.Kind == GameActionKind.UseTaxCard ||
            a.Kind == GameActionKind.ActivateSkill;

        private static string ObligationName(ObligationKind kind)
        {
            switch (kind)
            {
                case ObligationKind.Rent: return "tiền thuê";
                case ObligationKind.TaxTile: return "thuế";
                case ObligationKind.TaxCard: return "phạt thuế";
                case ObligationKind.Gift: return "tặng quà";
                case ObligationKind.BankerDebt: return "nợ ngân hàng";
                case ObligationKind.ForcedJailReleaseFee: return "phí ra tù";
                default: return "khoản bắt buộc";
            }
        }
    }
}
