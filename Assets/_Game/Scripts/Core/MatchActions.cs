using System;
using System.Collections.Generic;
using BtlGame.Board;
using BtlGame.Properties;
using BtlGame.Skills;

namespace BtlGame.Core
{
    /// <summary>Sinh danh sách hành động hợp lệ và thực thi lệnh gửi vào.</summary>
    public sealed partial class MatchCoordinator
    {
        // ================================================================ DANH SÁCH LỰA CHỌN HỢP LỆ
        // Mọi thứ người chơi hoặc máy được phép làm ở một thời điểm đều sinh ra ở đây. Giao diện và AI chỉ được chọn trong danh sách này.

        /// <summary>Trả về các hành động hợp lệ của một người chơi ở trạng thái hiện tại (rỗng nếu chưa tới lượt).</summary>
        public IReadOnlyList<LegalAction> QueryLegalActions(int playerId)
        {
            var options = new List<LegalAction>();
            if (State.Status != MatchStatus.Running || State.Phase == TurnPhase.Moving ||
                State.Phase == TurnPhase.AwaitingRuleDecision) return options.AsReadOnly();
            PlayerState player;
            try { player = State.GetPlayer(playerId); }
            catch (ArgumentException) { return options.AsReadOnly(); }
            if (player.Status != PlayerStatus.Active) return options.AsReadOnly();

            // 1. Đang nợ một khoản bắt buộc thì chỉ được làm những việc liên quan khoản đó (kể cả ngoài lượt).
            MandatoryObligation obligation = State.GiftBatchActive ? State.FindPendingForPayer(playerId) : State.PendingObligation;
            if (obligation != null)
            {
                if (obligation.PayerId == playerId) AddObligationOptions(player, obligation, options);
                return options.AsReadOnly();
            }

            if (State.GiftBatchActive || State.CurrentPlayerId != playerId) return options.AsReadOnly();

            // 2. Vừa gieo xong, chờ chốt kết quả.
            if (State.Phase == TurnPhase.AwaitingRollConfirmation)
            {
                Add(options, player, GameActionKind.ConfirmRoll);
                if (!State.TimeExpired && player.Role == RoleId.Strategist && player.IsActiveReady)
                    Add(options, player, GameActionKind.RerollDice);
                return options.AsReadOnly();
            }

            // 3. Đang xử lý ô vừa đến.
            if (State.Phase == TurnPhase.ResolvingLanding)
            {
                if (!State.LandingResolutionStarted) return options.AsReadOnly();
                TileDefinition tile = BoardCatalog.Get(player.Position);
                if (tile.Kind == TileKind.EventCard && !State.CardLandingResolved) return QueryCardActions(player);
                AddLandingOptions(player, tile, options);
                return options.AsReadOnly();
            }

            // 4. Điểm dừng tự do: trước khi gieo, trong tù, hoặc cuối lượt.
            AddTurnOptions(player, options);
            return options.AsReadOnly();
        }

        private void Add(List<LegalAction> options, PlayerState player, GameActionKind kind, int? tile = null,
            PropertyLevel? level = null, long cost = 0, string label = null)
        {
            options.Add(new LegalAction(kind, player.Id, tile, level, cost, State.Revision, State.DecisionId,
                label ?? ActionLabels.Describe(kind, tile, level)));
        }

        /// <summary>Đủ tiền thì trả; thiếu thì bán tài sản, hết tài sản thì phá sản. Kèm một lần giảm/miễn nếu có.</summary>
        private void AddObligationOptions(PlayerState player, MandatoryObligation obligation, List<LegalAction> options)
        {
            if (player.Cash >= obligation.PayableAmount)
                Add(options, player, GameActionKind.SettleObligation, cost: obligation.PayableAmount);
            else
            {
                foreach (PropertyState property in State.Properties)
                    if (property.OwnerId == player.Id && CanChangeOwnership(property.TileId))
                        Add(options, player, GameActionKind.LiquidateProperty, property.TileId);
                if (!HasProperty(player.Id) && CanResolveSourceBankruptcy(player.Id))
                    Add(options, player, GameActionKind.DeclareBankruptcy);
            }

            if (obligation.PayableAmount <= 0 || obligation.ActiveMitigationUsed) return;
            if (obligation.Kind == ObligationKind.Rent)
            {
                if (player.Role == RoleId.Lawyer && player.IsActiveReady) Add(options, player, GameActionKind.ActivateSkill);
                if (player.HasHeldCard(4)) Add(options, player, GameActionKind.UseRentCard);
            }

            bool isTax = obligation.Kind == ObligationKind.TaxTile || obligation.Kind == ObligationKind.TaxCard;
            if (isTax && player.HasHeldCard(3)) Add(options, player, GameActionKind.UseTaxCard);
        }

        /// <summary>Lựa chọn theo loại ô đang đứng: mua/nâng/mua lại, dịch chuyển, lễ hội, và luôn có "Bỏ qua".</summary>
        private void AddLandingOptions(PlayerState player, TileDefinition tile, List<LegalAction> options)
        {
            bool isProperty = tile.Kind == TileKind.City || tile.Kind == TileKind.Beach;
            if (isProperty && !State.CurrentLandingDecisionUsed)
            {
                PropertyState property = State.GetProperty(tile.Id);
                if (!property.OwnerId.HasValue) AddBuyOptions(player, tile, options);
                else if (property.OwnerId == player.Id) AddUpgradeOptions(player, tile, property, options);
                else AddForcedPurchaseOption(player, tile, property, options);
            }

            bool teleportAvailable = !State.TeleportUsedInCurrentChain || State.Decisions.TeleportOncePerChain == false;
            if (tile.Kind == TileKind.Teleport && teleportAvailable && player.Cash >= TeleportFee)
                foreach (TileDefinition target in BoardCatalog.Tiles)
                    if (target.Id != 24) Add(options, player, GameActionKind.Teleport, target.Id, cost: TeleportFee);

            if (tile.Kind == TileKind.Festival && player.Cash >= 200000)
                foreach (PropertyState target in State.Properties)
                    if (BoardCatalog.Get(target.TileId).Kind == TileKind.City && target.OwnerId == player.Id)
                        Add(options, player, GameActionKind.OrganizeFestival, target.TileId, cost: 200000);

            Add(options, player, GameActionKind.SkipLanding, label: "Hoàn tất ô / Bỏ qua");
        }

        /// <summary>Đất chưa có chủ: bãi biển một giá; thành phố được mua Cọc đến Nhà 3 (không mua thẳng Khách sạn).</summary>
        private void AddBuyOptions(PlayerState player, TileDefinition tile, List<LegalAction> options)
        {
            if (tile.Kind == TileKind.Beach)
            {
                long beachCost = EconomyRules.RentToPay(tile.BeachPrice, PurchaseDiscount(player));
                if (player.Cash >= beachCost) Add(options, player, GameActionKind.BuyBeach, tile.Id, cost: beachCost);
                return;
            }

            for (int i = 1; i <= 4; i++)
            {
                var level = (PropertyLevel)i;
                long cost = EconomyRules.RentToPay(EconomyRules.ListedPrice(tile.Id, level), PurchaseDiscount(player));
                if (player.Cash >= cost && CanAllocate(cost, level)) Add(options, player, GameActionKind.BuyCity, tile.Id, level, cost);
            }
        }

        /// <summary>Thành phố của mình: nâng lên cấp cao hơn, trả phần chênh lệch. Khách sạn phải ghé lại lần sau khi đã Nhà 3.</summary>
        private void AddUpgradeOptions(PlayerState player, TileDefinition tile, PropertyState property, List<LegalAction> options)
        {
            if (tile.Kind != TileKind.City) return;
            for (int i = (int)property.Level.Value + 1; i <= 5; i++)
            {
                var level = (PropertyLevel)i;
                if (level == PropertyLevel.Hotel && (property.Level != PropertyLevel.House3 ||
                    property.House3ReachedLandingId == State.CurrentLandingId)) continue;
                long difference = EconomyRules.ListedPrice(tile.Id, level) - EconomyRules.ListedPrice(tile.Id, property.Level.Value);
                long cost = EconomyRules.RentToPay(difference, SkillRules.NormalUpgradeDiscountBasisPoints(player.Role));
                if (player.Cash >= cost && CanAllocateUpgrade(cost, property.Level.Value, level))
                    Add(options, player, GameActionKind.UpgradeCity, tile.Id, level, cost);
            }
        }

        /// <summary>Mua lại thành phố đối thủ (200% giá niêm yết): phải trả thuê trước, không áp dụng với Khách sạn và bãi biển.</summary>
        private void AddForcedPurchaseOption(PlayerState player, TileDefinition tile, PropertyState property, List<LegalAction> options)
        {
            bool priceDecided = player.Role != RoleId.Entrepreneur || State.Decisions.EntrepreneurForcedPurchaseBasisPoints.HasValue;
            if (tile.Kind != TileKind.City || property.Level == PropertyLevel.Hotel || !priceDecided ||
                State.RentSettledAtCurrentLandingTileId != tile.Id || !CanChangeOwnership(tile.Id)) return;

            long cost = checked(EconomyRules.ListedPrice(property) * NormalForcedPurchaseBasisPoints(player)) / 10000;
            if (player.Cash >= cost && CanAllocate(cost, property.Level.Value))
                Add(options, player, GameActionKind.ForceBuyCity, tile.Id, cost: cost);
        }

        /// <summary>Gieo xúc xắc, cách ra tù, kết thúc lượt, bán tự nguyện và kỹ năng.</summary>
        private void AddTurnOptions(PlayerState player, List<LegalAction> options)
        {
            bool checkpoint = State.Phase == TurnPhase.AwaitingRoll || State.Phase == TurnPhase.EndTurn ||
                State.Phase == TurnPhase.AwaitingJailChoice;
            if (!checkpoint || (State.ClockPaused && !State.DecisionAllowsSkills)) return;
            if (State.Phase == TurnPhase.EndTurn) Add(options, player, GameActionKind.EndTurn);
            if (State.PersonalTurnMustClose || State.TimeExpired) return;

            if (State.Phase == TurnPhase.AwaitingRoll && !player.IsJailed) Add(options, player, GameActionKind.RollDice);
            if (State.Phase == TurnPhase.AwaitingJailChoice)
            {
                Add(options, player, GameActionKind.JailRoll);
                if (player.Cash >= 200000) Add(options, player, GameActionKind.JailPay, cost: 200000);
                if (player.HasHeldCard(8)) Add(options, player, GameActionKind.JailCard);
            }

            foreach (PropertyState property in State.Properties)
                if (property.OwnerId == player.Id && CanChangeOwnership(property.TileId))
                    Add(options, player, GameActionKind.SellProperty, property.TileId);
            AddSkillOptions(player, options);
        }

        /// <summary>Kỹ năng chủ động (khi đã hồi xong) và tuyệt kỹ (một lần/trận) theo từng nghề.</summary>
        private void AddSkillOptions(PlayerState player, List<LegalAction> options)
        {
            void Add(GameActionKind kind, int? tile = null, long cost = 0) => options.Add(new LegalAction(kind,
                player.Id, tile, null, cost, State.Revision, State.DecisionId, ActionLabels.Describe(kind, tile, null)));
            if (player.Role == RoleId.None) return;
            if (player.IsActiveReady)
            {
                if (player.Role == RoleId.Investor && (!HasPurchaseCoupon(player.Id) || State.Decisions.ReplaceUnusedInvestorCoupon == true))
                    Add(GameActionKind.ActivateSkill);
                if (player.Role == RoleId.Entrepreneur && !HasEffect(EffectKind.RentBonus, player.Id)) Add(GameActionKind.ActivateSkill);
                if (player.Role == RoleId.Banker && !player.BankerDebtDueAtTurnOrdinal.HasValue) Add(GameActionKind.ActivateSkill);
                if (player.Role == RoleId.Engineer)
                    foreach (PropertyState property in State.Properties)
                        if (TryEngineerCost(player, property.TileId, false, out long cost)) Add(GameActionKind.ActivateSkill, property.TileId, cost);
            }
            if (player.UltimateUsed) return;
            switch (player.Role)
            {
                case RoleId.Entrepreneur:
                case RoleId.Lawyer:
                case RoleId.Banker:
                    Add(GameActionKind.UseUltimate);
                    break;
                case RoleId.Investor:
                    foreach (PropertyState property in State.Properties)
                    {
                        if (BoardCatalog.Get(property.TileId).Kind != TileKind.City || !property.OwnerId.HasValue ||
                            property.OwnerId == player.Id || property.Level == PropertyLevel.Hotel || !CanChangeOwnership(property.TileId)) continue;
                        long cost = EconomyRules.ListedPrice(property) * 3 / 2;
                        if (player.Cash >= cost && CanAllocate(cost, property.Level.Value)) Add(GameActionKind.UseUltimate, property.TileId, cost);
                    }
                    break;
                case RoleId.Engineer:
                    foreach (PropertyState property in State.Properties)
                        if (TryEngineerCost(player, property.TileId, true, out long cost)) Add(GameActionKind.UseUltimate, property.TileId, cost);
                    break;
                case RoleId.Strategist:
                    if (State.Phase == TurnPhase.AwaitingRoll && !player.IsJailed)
                        for (int steps = 1; steps <= 6; steps++) Add(GameActionKind.UseUltimate, (player.Position + steps) % 32);
                    break;
            }
        }

        private bool CanAllocate(long cost, PropertyLevel level)
        {
            try { EconomyRules.AllocateInvestment(cost, level, State.Decisions.InvestmentTieBreak); return true; }
            catch (InvalidOperationException) { return false; }
        }

        private bool CanAllocateUpgrade(long cost, PropertyLevel from, PropertyLevel to)
        {
            try { EconomyRules.AllocateUpgradeInvestment(cost, from, to, State.Decisions.InvestmentTieBreak); return true; }
            catch (InvalidOperationException) { return false; }
        }

        private bool TryEngineerCost(PlayerState player, int tileId, bool ultimate, out long cost)
        {
            try { cost = EngineerUpgradeCost(player, tileId, ultimate); return true; }
            catch (InvalidOperationException) { cost = 0; return false; }
        }

        private bool CanChangeOwnership(int tileId)
        {
            foreach (TurnEffectState effect in State.ActiveEffects)
                if (effect.Kind == EffectKind.TemporaryFestival && effect.TargetTileId == tileId &&
                    !State.Decisions.RemoveFestivalOnOwnershipChange.HasValue) return false;
            return true;
        }

        public ActionResult SubmitDecision(GameCommand command) => SubmitAction(command);

        // ================================================================ THỰC HIỆN LỆNH
        // Một lệnh đi qua 3 bước: (1) kiểm tra còn hợp lệ, (2) thực hiện theo nhóm, (3) chốt trạng thái và trả kết quả.

        /// <summary>Cửa duy nhất để người chơi và máy thay đổi trận đấu.</summary>
        public ActionResult SubmitAction(GameCommand command)
        {
            if (command == null) return Rejected("Thiếu lệnh.");
            if (command.ExpectedRevision != State.Revision || command.DecisionId != State.DecisionId)
                return Rejected("Lựa chọn đã cũ; hãy lấy lại trạng thái và lựa chọn hợp lệ.");
            if (!IsStillOffered(command)) return Rejected("Hành động/đích/cấp không hợp lệ tại trạng thái hiện tại.");

            PlayerState player = State.GetPlayer(command.ActorId);
            if (State.GiftBatchActive) State.PendingObligation = State.FindPendingForPayer(player.Id);

            CardEffectPlan cardPlan = null;
            if (command.Kind == GameActionKind.CardChoice)
            {
                string cardError = PrepareCardPlan(player, command, out cardPlan);
                if (cardError != null) return Rejected(cardError);
            }

            MovementResult movement = null;
            switch (command.Kind)
            {
                case GameActionKind.RollDice: StartRoll(); break;
                case GameActionKind.RerollDice: RerollDice(player); break;
                case GameActionKind.ConfirmRoll: movement = ConfirmRoll(player); break;

                case GameActionKind.SkipLanding:
                    State.ClockPaused = false;
                    CompleteLanding(State.CurrentActionId);
                    break;
                case GameActionKind.EndTurn:
                    State.ClockPaused = false;
                    CompletePersonalTurn();
                    break;

                case GameActionKind.BuyCity: BuyCity(player.Id, command.TargetTileId.Value, command.TargetLevel.Value); break;
                case GameActionKind.BuyBeach: BuyBeach(player.Id, command.TargetTileId.Value); break;
                case GameActionKind.UpgradeCity:
                    UpgradeCity(player.Id, command.TargetTileId.Value, command.TargetLevel.Value, State.CurrentLandingId);
                    break;
                case GameActionKind.ForceBuyCity:
                    ForceBuyCity(player.Id, command.TargetTileId.Value, NormalForcedPurchaseBasisPoints(player));
                    break;
                case GameActionKind.SellProperty: SellToBank(player.Id, command.TargetTileId.Value); break;
                case GameActionKind.OrganizeFestival: OrganizeFestival(player.Id, command.TargetTileId.Value); break;

                case GameActionKind.SettleObligation: SettlePendingObligation(); break;
                case GameActionKind.LiquidateProperty: LiquidatePropertyForPendingObligation(player.Id, command.TargetTileId.Value); break;
                case GameActionKind.DeclareBankruptcy: DeclareBankruptcy(player.Id); break;
                case GameActionKind.UseTaxCard: UseTaxCard(player); break;
                case GameActionKind.UseRentCard: UseRentCard(player); break;

                case GameActionKind.JailPay: PayToLeaveJail(player.Id); break;
                case GameActionKind.JailCard: ReleaseFromJailWithCard(player.Id); break;
                case GameActionKind.JailRoll: movement = RollInJail(player); break;

                case GameActionKind.ActivateSkill: ExecuteActiveSkill(player, command.TargetTileId); break;
                case GameActionKind.UseUltimate: movement = UseUltimate(player, command.TargetTileId); break;
                case GameActionKind.Teleport:
                    movement = TeleportFromCurrentLanding(player.Id, command.TargetTileId.Value);
                    QueuePresentation(movement);
                    break;
                case GameActionKind.CardChoice: movement = ExecuteCardChoice(player, cardPlan); break;

                default: return Rejected("Chưa hỗ trợ lệnh này.");
            }

            return FinishAction(movement);
        }

        /// <summary>Lệnh phải trùng khớp một lựa chọn Core đang đưa ra (chống gửi lệnh tự bịa).</summary>
        private bool IsStillOffered(GameCommand command)
        {
            foreach (LegalAction option in QueryLegalActions(command.ActorId))
            {
                if (option.Kind == command.Kind && option.TargetTileId == command.TargetTileId &&
                    option.TargetLevel == command.TargetLevel && option.ChoiceId == command.ChoiceId &&
                    option.TargetPlayerId == command.TargetPlayerId) return true;
            }

            return false;
        }

        /// <summary>Lấy lại kế hoạch của thẻ và kiểm tra. Trả về lý do từ chối, hoặc null nếu dùng được.</summary>
        private string PrepareCardPlan(PlayerState player, GameCommand command, out CardEffectPlan plan)
        {
            plan = null;
            try
            {
                plan = _cardProvider.Plan(QuerySnapshot(), player.Id, command.ChoiceId.Value);
                ValidateCardPlan(player, plan);
                if (plan.TargetTileId != command.TargetTileId || plan.TargetPlayerId != command.TargetPlayerId)
                    return "Ý định thẻ đã thay đổi mục tiêu; cần lấy lại lựa chọn.";
                return null;
            }
            catch (ArgumentException error) { return error.Message; }
            catch (InvalidOperationException error) { return error.Message; }
        }

        private void StartRoll()
        {
            DiceRoll roll = _diceSource.Roll();
            State.PendingDiceRoll = new DiceRoll(roll.First, roll.Second);
            State.Phase = TurnPhase.AwaitingRollConfirmation;
        }

        /// <summary>Nhà Chiến Lược gieo lại trước khi chốt; tính một lần dùng kỹ năng chủ động.</summary>
        private void RerollDice(PlayerState player)
        {
            DiceRoll roll = _diceSource.Roll();
            State.PendingDiceRoll = new DiceRoll(roll.First, roll.Second);
            CommitActiveCooldown(player, BtlGame.Characters.RoleCatalog.Get(player.Role).ActiveCooldownTurns);
        }

        private MovementResult ConfirmRoll(PlayerState player)
        {
            if (State.PendingJailTrial) return ConfirmJailTrial(player.Id);

            DiceRoll confirmed = State.PendingDiceRoll.Value;
            State.Phase = TurnPhase.AwaitingRoll;
            State.PendingDiceRoll = null;
            MovementResult movement = MoveByDiceAllowCommittedRoll(player.Id, confirmed);
            QueuePresentation(movement);
            return movement;
        }

        /// <summary>Gieo thử ra tù. Chiến Lược được xem rồi mới chốt; người khác ra đôi thì đi ngay.</summary>
        private MovementResult RollInJail(PlayerState player)
        {
            if (player.Role == RoleId.Strategist)
            {
                BeginJailTrial(player.Id);
                return null;
            }

            int oldPosition = player.Position;
            DiceRoll roll = ChooseJailRoll(player.Id, HasExistingPaymentImmunity(player.Id));
            if (!roll.IsDouble) return null;

            MovementResult movement = BoardRules.CalculateMovement(oldPosition, roll);
            QueuePresentation(movement);
            return movement;
        }

        /// <summary>Tuyệt kỹ. Riêng Chiến Lược là đi thẳng tới ô đã chọn nên có di chuyển.</summary>
        private MovementResult UseUltimate(PlayerState player, int? tileId)
        {
            if (player.Role != RoleId.Strategist)
            {
                ExecuteUltimate(player, tileId);
                return null;
            }

            int steps = BoardRules.CountForwardPath(player.Position, tileId.Value);
            MovementResult movement = MoveWithoutDice(player.Id, steps, false);
            State.TeleportUsedInCurrentChain = false;
            player.UltimateUsed = true;
            QueuePresentation(movement);
            return movement;
        }

        private void UseTaxCard(PlayerState player)
            => ApplyActiveMitigation(State.PendingObligation.Id, 0, () => player.ConsumeHeldCard(3));

        /// <summary>Thẻ Giảm tiền thuê: tính lại thuê với mức giảm 50%.</summary>
        private void UseRentCard(PlayerState player)
        {
            long reduced = QuoteRent(State.PendingObligation.PropertyTileId.Value, -5000).FinalRent;
            ApplyActiveMitigation(State.PendingObligation.Id, reduced, () => player.ConsumeHeldCard(4));
        }

        private ActionResult FinishAction(MovementResult movement)
        {
            AutoProgressCompletedDecision();
            State.DecisionId++;
            State.Revision++;
            RefreshDecisionPause();
            bool waiting = State.Phase == TurnPhase.Moving || State.PendingObligation != null || State.PendingRuleDecisionId != null;
            return new ActionResult(waiting ? ActionStatus.Pending : ActionStatus.Accepted, "Đã xử lý hành động.",
                QuerySnapshot(), movement);
        }

        private ActionResult Rejected(string reason) => new ActionResult(ActionStatus.Rejected, reason, QuerySnapshot());

        private void AutoProgressCompletedDecision()
        {
            if (State.Status != MatchStatus.Running) return;
            if (State.Phase == TurnPhase.ResolvingLanding && State.PendingObligation == null)
            {
                var choices = QueryLegalActions(State.CurrentPlayerId);
                if (State.CurrentLandingDecisionUsed || (choices.Count == 1 && choices[0].Kind == GameActionKind.SkipLanding))
                {
                    State.ClockPaused = false;
                    CompleteLanding(State.CurrentActionId);
                }
            }
            if (State.Status == MatchStatus.Running && State.Phase == TurnPhase.EndTurn &&
                (State.TimeExpired || State.PersonalTurnMustClose || State.GetPlayer(State.CurrentPlayerId).Status == PlayerStatus.Bankrupt))
            {
                State.ClockPaused = false;
                CompletePersonalTurn();
            }
        }

        private void RefreshDecisionPause()
        {
            State.DecisionAllowsSkills = State.Phase == TurnPhase.AwaitingJailChoice;
            State.ClockPaused = State.Status == MatchStatus.Running && (State.PendingObligation != null ||
                State.Phase == TurnPhase.ResolvingLanding || State.Phase == TurnPhase.AwaitingJailChoice ||
                State.Phase == TurnPhase.AwaitingRollConfirmation || State.Phase == TurnPhase.AwaitingRuleDecision);
        }

        private RentQuote QuoteRent(int tileId, int additional = 0) => BoardCatalog.Get(tileId).Kind == TileKind.City
            ? QuoteCityRent(tileId, additional) : QuoteBeachRent(tileId, additional);
    }
}
