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
    /// <summary>Chụp trạng thái trận để vẽ HUD, màn Tài sản, màn Thẻ và trạng thái; nhận nút bấm trên HUD.</summary>
    public sealed partial class UnityMatchHost : MonoBehaviour
    {
        private void Refresh()
        {
            GameSnapshot snapshot = Match.QuerySnapshot();
            if (!_board.IsAnimating)
            {
                _board.ApplySnapshot(new BoardPresentationSnapshot(
                    snapshot.Players.Select(p => new BoardPlayerVisualState(p.Id, p.SeatIndex, p.Position,
                        p.Status == PlayerStatus.Active, (int)p.Role)).ToArray(),
                    snapshot.Properties.Select(p => new BoardPropertyVisualState(p.TileId, p.OwnerId,
                        p.Level.HasValue ? (PropertyVisualLevel?)(int)p.Level.Value : null, CurrentRent(p))).ToArray()));
            }
            RenderHud(snapshot);
            if (snapshot.Status == MatchStatus.Finished && !_resultShown)
            {
                _resultShown = true;
                if (_resultUi != null)
                {
                    _popupId = ++_nextPopupId; // chặn thao tác HUD sau khi hết trận
                    _resultUi.ShowMatchResult(MatchResultBuilder.Build(snapshot));
                    return;
                }
                _popupId = ++_nextPopupId;
                _ui.ShowDecision(new DecisionPrompt(_popupId, snapshot.CurrentPlayerId, snapshot.Revision,
                    DecisionPromptKind.Result, "Kết thúc trận", "Người thắng: " + string.Join(", ",
                        snapshot.Players.Where(p => snapshot.WinnerPlayerIds.Contains(p.Id)).Select(p => p.DisplayName)) +
                        "\nKết quả: " + MatchResultBuilder.ReasonLabel(snapshot.Result),
                    new[] { new DecisionOption("menu", "Về màn hình chính") }));
            }
        }

        /// <summary>Tiền thuê theo đúng công thức Core đang dùng, để ghi lên ô; -1 nếu ô chưa có chủ.</summary>
        private long CurrentRent(PropertySnapshot property)
        {
            if (!property.OwnerId.HasValue) return -1;
            if (BoardCatalog.Get(property.TileId).Kind == TileKind.Beach)
            {
                // Đủ 4 bãi biển là thắng ngay, không còn tiền thuê (Core từ chối tính).
                int beaches = Match.QuerySnapshot().Properties.Count(p => p.OwnerId == property.OwnerId &&
                    BoardCatalog.Get(p.TileId).Kind == TileKind.Beach);
                return beaches >= 4 ? -1 : Match.QuoteBeachRent(property.TileId).FinalRent;
            }
            return property.Level.HasValue ? Match.QuoteCityRent(property.TileId).FinalRent : -1;
        }

        private void RenderHud(GameSnapshot snapshot)
        {
            int actor = DecisionActor(snapshot);
            PlayerSnapshot player = snapshot.Players.First(p => p.Id == actor);
            bool human = player.Controller == ControllerKind.Human && snapshot.Status == MatchStatus.Running && _popupId == 0;
            IReadOnlyList<LegalAction> legal = Match.QueryLegalActions(actor);
            RoleDefinition role = RoleCatalog.Get(player.Role);
            int? preview = Match.QueryNextCard(actor);
            bool reopenJail = human && _jailMinimized && snapshot.Phase == TurnPhase.AwaitingJailChoice;
            bool reopenSale = human && _saleMinimized && snapshot.PendingObligations.Count > 0;
            var dice = snapshot.PendingDiceRoll ?? snapshot.LastDiceRoll;
            _ui.Render(new GameHUDSnapshot(actor, snapshot.Revision, player.DisplayName, player.Cash,
                reopenSale || reopenJail || (human && legal.Any(a => a.Kind == GameActionKind.RollDice || a.Kind == GameActionKind.EndTurn)),
                reopenSale || reopenJail || (human && legal.Any(IsSkill)), human && legal.Any(a => a.Kind == GameActionKind.SellProperty))
                .WithDetails(snapshot.Players.Select(p => new HudPlayerInfo(p.Id, p.SeatIndex, p.DisplayName, p.Cash,
                        RoleCatalog.Get(p.Role).DisplayName, p.Status == PlayerStatus.Bankrupt)).ToArray(),
                    snapshot.CurrentPlayerId, snapshot.CompletedRounds + 1,
                    snapshot.ClockRemainingTicks == long.MaxValue ? (long?)null : snapshot.ClockRemainingTicks / TimeSpan.TicksPerSecond,
                    dice.HasValue ? (int?)dice.Value.First : null, dice.HasValue ? (int?)dice.Value.Second : null,
                    snapshot.Status == MatchStatus.Finished,
                    snapshot.Properties.Where(p => p.OwnerId.HasValue).Select(p => new HudProperty(p.TileId, p.OwnerId.Value)).ToArray(),
                    snapshot.PendingDiceRoll.HasValue ? (int?)snapshot.CurrentPlayerId : snapshot.LastDicePlayerId)
                .WithStatus(BuildStatus(snapshot, player, role, preview).WithUsableCard(!human ? 0 :
                    legal.Any(a => a.Kind == GameActionKind.UseRentCard) ? 4 : legal.Any(a => a.Kind == GameActionKind.UseTaxCard) ? 3 : 0))
                .WithAssets(BuildAssets(snapshot)));
            _ui.SetRollLabel(reopenSale ? _reopenPaymentLabel : reopenJail ? DecisionOptionIds.ReopenJailLabel :
                snapshot.Phase != TurnPhase.EndTurn ? "TUNG XÚC XẮC" :
                _endTurnAt > Time.unscaledTime ? "KẾT THÚC LƯỢT (" + Mathf.CeilToInt(_endTurnAt - Time.unscaledTime) + ")" : "KẾT THÚC LƯỢT");
        }

        // Giá niêm yết hiện tại theo EconomyRules (cùng công thức Core dùng), chỉ để hiển thị.
        private static HudAsset[] BuildAssets(GameSnapshot snapshot) => snapshot.Properties.Where(p => p.OwnerId.HasValue).Select(p =>
        {
            TileDefinition tile = BoardCatalog.Get(p.TileId);
            bool beach = tile.Kind == TileKind.Beach;
            long price = beach ? tile.BeachPrice : p.Level.HasValue ? EconomyRules.ListedPrice(p.TileId, p.Level.Value) : 0;
            return new HudAsset(p.TileId, p.OwnerId.Value, tile.Name, beach, beach || !p.Level.HasValue ? 0 : (int)p.Level.Value,
                tile.Country.HasValue ? (int)tile.Country.Value : -1, price);
        }).ToArray();

        private HudStatusDetail BuildStatus(GameSnapshot snapshot, PlayerSnapshot player, RoleDefinition role, int? nextCard)
        {
            var effects = new List<string>();
            if (player.IsJailed) effects.Add("Đang ở tù — lượt " + player.JailTurnsStarted + "/3");
            foreach (TurnEffectSnapshot effect in snapshot.ActiveEffects)
            {
                bool onMyTile = effect.TargetTileId.HasValue && snapshot.Properties.Any(p => p.TileId == effect.TargetTileId && p.OwnerId == player.Id);
                if (effect.SourcePlayerId != player.Id && effect.TargetPlayerId != player.Id && !onMyTile) continue;
                string tile = effect.TargetTileId.HasValue ? BoardCatalog.Get(effect.TargetTileId.Value).Name : string.Empty;
                int percent = Math.Abs(effect.ModifierBasisPoints) / 100;
                switch (effect.Kind)
                {
                    case EffectKind.RentDouble: effects.Add("Nhân đôi tiền thuê nhận được"); break;
                    case EffectKind.RentBonus: effects.Add("Tiền thuê +" + percent + "%"); break;
                    case EffectKind.TemporaryFestival: effects.Add("Lễ hội tại " + tile + " +" + percent + "%"); break;
                    case EffectKind.PowerOutage: effects.Add("Cúp điện tại " + tile + " (không thu thuê)"); break;
                    case EffectKind.PurchaseDiscount: effects.Add("Giảm " + percent + "% lần mua tới từ ngân hàng"); break;
                    case EffectKind.PaymentImmunity: effects.Add("Miễn các khoản bắt buộc trong lượt"); break;
                    case EffectKind.CancelRent: effects.Add("Hủy một lần trả thuê"); break;
                }
            }

            if (player.BankerDebtDueAtTurnOrdinal.HasValue) effects.Add("Nợ ngân hàng " + Money(player.BankerDebtAmount));
            if (nextCard.HasValue) effects.Add("Thẻ sự kiện kế tiếp: số " + nextCard.Value);
            if (snapshot.PendingRuleDecisionId != null) effects.Add("Bị chặn: " + snapshot.PendingRuleDecisionId);

            return new HudStatusDetail(player.DisplayName, (int)player.Role, role.DisplayName, player.Position,
                BoardCatalog.Get(player.Position).Name,
                Math.Max(0, player.ActiveReadyAfterCompletedTurns - player.CompletedPersonalTurns), role.ActiveCooldownTurns,
                player.UltimateUsed, player.HeldCards.ToArray(), role.PassiveDescription, role.ActiveDescription,
                role.UltimateDescription, role.WeaknessDescription, effects);
        }

        private void OnHudAction(GameplayUiAction request)
        {
            if (_popupId != 0 || request.ExpectedRevision != Match.QuerySnapshot().Revision) return;
            var actions = Match.QueryLegalActions(request.ActorId);
            if (request.Kind == GameplayUiActionKind.Roll && _saleMinimized)
            {
                _saleMinimized = false;   // Update sẽ mở lại màn thanh lý
                Refresh();
            }
            else if (request.Kind == GameplayUiActionKind.Roll && _jailMinimized)
            {
                _jailMinimized = false;   // Update sẽ mở lại màn ở tù
                Refresh();
            }
            else if (request.Kind == GameplayUiActionKind.Roll)
            {
                LegalAction action = actions.FirstOrDefault(a => a.Kind == GameActionKind.RollDice || a.Kind == GameActionKind.EndTurn);
                if (action != null) HandleResult(Match.SubmitAction(action.ToCommand()));
            }
            else if (request.Kind == GameplayUiActionKind.UseHeldCard)
            {
                LegalAction card = actions.FirstOrDefault(a => a.Kind == GameActionKind.UseRentCard || a.Kind == GameActionKind.UseTaxCard);
                if (card != null) Submit(card);
            }
            else if (request.Kind == GameplayUiActionKind.UseActiveSkill && _skillUi != null)
                ShowSkillScreen(request.ActorId, actions);
            else ShowOptions(actions.Where(a => request.Kind == GameplayUiActionKind.UseActiveSkill ? IsSkill(a) :
                a.Kind == GameActionKind.SellProperty).ToArray(), true);
        }
    }
}
