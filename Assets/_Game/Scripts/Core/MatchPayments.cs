using System;
using BtlGame.Board;
using BtlGame.Properties;
using BtlGame.Skills;


namespace BtlGame.Core
{
    /// <summary>Nghĩa vụ phải trả: tiền thuê, thuế, giảm/miễn, thanh lý tài sản và phá sản.</summary>
    public sealed partial class MatchCoordinator
    {
        public RentQuote QuoteCityRent(int tileId, int additionalModifierBasisPoints = 0)
        {
            PropertyState property = State.GetProperty(tileId);
            TileDefinition tile = BoardCatalog.Get(tileId);
            if (tile.Kind != TileKind.City || !property.OwnerId.HasValue || !property.Level.HasValue)
                throw new InvalidOperationException("Chưa có thành phố cho thuê.");

            int modifiers = additionalModifierBasisPoints + SkillRules.RentModifierBasisPoints(State.GetPlayer(property.OwnerId.Value).Role);
            foreach (int festivalCityId in State.FixedFestivalCityIds)
                if (festivalCityId == tileId) { modifiers += 5_000; break; }
            bool exclusive = OwnsAllCitiesOfCountry(property.OwnerId.Value, tile.Country.Value);
            if (exclusive) modifiers += 2_000;
            bool doubled = IsRentDoubleActive(property.OwnerId.Value);
            bool outage = false;
            foreach (TurnEffectState effect in State.ActiveEffects)
            {
                if (effect.Kind == EffectKind.RentBonus && effect.SourcePlayerId == property.OwnerId &&
                    (!effect.TargetPlayerId.HasValue || effect.TargetPlayerId == property.OwnerId) &&
                    (!effect.TargetTileId.HasValue || effect.TargetTileId == tileId))
                    modifiers = checked(modifiers + effect.ModifierBasisPoints);
                if (effect.TargetTileId != tileId) continue;
                if (effect.Kind == EffectKind.PowerOutage) outage = true;
                if (effect.Kind == EffectKind.TemporaryFestival) modifiers = checked(modifiers + effect.ModifierBasisPoints);
            }
            return EconomyRules.CityRent(tileId, property.Level.Value, modifiers, doubled,
                false, false, false, false, false, outage);
        }

        public RentQuote QuoteBeachRent(int tileId, int additionalModifierBasisPoints = 0)
        {
            PropertyState property = State.GetProperty(tileId);
            if (BoardCatalog.Get(tileId).Kind != TileKind.Beach || !property.OwnerId.HasValue)
                throw new InvalidOperationException("Chưa có bãi biển cho thuê.");
            int ownedBeachCount = 0;
            foreach (PropertyState candidate in State.Properties)
                if (BoardCatalog.Get(candidate.TileId).Kind == TileKind.Beach && candidate.OwnerId == property.OwnerId)
                    ownedBeachCount++;
            int modifiers = additionalModifierBasisPoints + SkillRules.RentModifierBasisPoints(State.GetPlayer(property.OwnerId.Value).Role);
            foreach (TurnEffectState effect in State.ActiveEffects)
                if (effect.SourcePlayerId == property.OwnerId && effect.Kind == EffectKind.RentBonus &&
                    (!effect.TargetPlayerId.HasValue || effect.TargetPlayerId == property.OwnerId) &&
                    (!effect.TargetTileId.HasValue || effect.TargetTileId == tileId))
                    modifiers += effect.ModifierBasisPoints;
            return EconomyRules.BeachRent(ownedBeachCount, modifiers, IsRentDoubleActive(property.OwnerId.Value));
        }

        public MandatoryObligation CreateObligation(ObligationKind kind, int payerId, int? recipientId,
            long fixedAmount, int? propertyTileId = null)
        {
            EnsureRunning();
            if (State.PendingObligation != null) throw new InvalidOperationException("Một nghĩa vụ khác đang được giải quyết.");
            if (fixedAmount < 0) throw new ArgumentOutOfRangeException(nameof(fixedAmount));
            GetActivePlayer(payerId);
            if (recipientId.HasValue) GetActivePlayer(recipientId.Value);
            if (recipientId == payerId) throw new ArgumentException("Bên trả và nhận không thể là cùng người chơi.", nameof(recipientId));
            if (propertyTileId.HasValue)
            {
                TileKind propertyKind = BoardCatalog.Get(propertyTileId.Value).Kind;
                if (propertyKind != TileKind.City && propertyKind != TileKind.Beach)
                    throw new ArgumentException("Ô liên quan không phải tài sản.", nameof(propertyTileId));
            }
            if (kind == ObligationKind.Rent)
            {
                if (State.RentSettledAtCurrentLandingTileId == propertyTileId && propertyTileId.HasValue)
                    throw new InvalidOperationException("Tiền thuê của lần dừng này đã được giải quyết.");
                if (!propertyTileId.HasValue || State.Phase != TurnPhase.ResolvingLanding ||
                    payerId != State.CurrentPlayerId || State.GetPlayer(payerId).Position != propertyTileId.Value)
                    throw new InvalidOperationException("Tiền thuê chỉ được ghi nhận tại ô đang dừng của người đi lượt.");
                PropertyState rented = State.GetProperty(propertyTileId.Value);
                if (rented.OwnerId != recipientId || recipientId == payerId)
                    throw new InvalidOperationException("Bên nhận thuê không khớp chủ tài sản.");
            }
            if (kind == ObligationKind.TaxTile)
            {
                if (payerId != State.CurrentPlayerId || State.Phase != TurnPhase.ResolvingLanding ||
                    State.GetPlayer(payerId).Position != 30 || State.TaxSettledAtCurrentLanding)
                    throw new InvalidOperationException("Thuế ô30 chỉ xử lý một lần trong lần dừng hiện tại.");
            }
            if (kind == ObligationKind.ForcedJailReleaseFee)
            {
                PlayerState jailedPayer = State.GetPlayer(payerId);
                if (payerId != State.CurrentPlayerId || State.Phase != TurnPhase.AwaitingJailChoice ||
                    !jailedPayer.IsJailed || jailedPayer.JailTurnsStarted != 3)
                    throw new InvalidOperationException("Phí tù bắt buộc chỉ phát sinh sau lần thử thất bại ở lượt tù thứ ba.");
                if (HasExistingPaymentImmunity(payerId) && State.Decisions.LawyerWaivesForcedJailFee != false)
                    throw new InvalidOperationException("P02 chưa chốt tương tác miễn phí tù bắt buộc.");
            }
            MandatoryObligation obligation = new MandatoryObligation(_nextObligationId++, kind, payerId,
                recipientId, fixedAmount, propertyTileId);
            ApplyExistingPaymentEffects(obligation);
            State.PhaseBeforeObligation = State.Phase;
            State.ClockPausedBeforeObligation = State.ClockPaused;
            State.AddObligation(obligation);
            State.PendingObligation = obligation;
            State.ClockPaused = true;
            State.Phase = TurnPhase.AwaitingObligation;
            State.Revision++;
            return obligation;
        }

        public MandatoryObligation AssessTax(int payerId, ObligationKind kind, int? recipientId = null,
            int passiveReductionBasisPoints = 0)
        {
            if (kind != ObligationKind.TaxTile && kind != ObligationKind.TaxCard)
                throw new ArgumentException("Nguồn nghĩa vụ không phải thuế.", nameof(kind));
            if (kind == ObligationKind.TaxTile && passiveReductionBasisPoints != 0)
                throw new InvalidOperationException("Nội tại Luật Sư không giảm thuế ô 30.");
            if (payerId != State.CurrentPlayerId || State.Phase != TurnPhase.ResolvingLanding)
                throw new InvalidOperationException("Thuế chỉ được đánh giá trong lần dừng đang xử lý.");
            if (kind == ObligationKind.TaxTile && State.GetPlayer(payerId).Position != 30)
                throw new InvalidOperationException("Thuế ô chỉ áp dụng tại ô 30.");
            PlayerState payer = State.GetPlayer(payerId);
            if (kind == ObligationKind.TaxCard)
                passiveReductionBasisPoints += SkillRules.TaxCardReductionBasisPoints(payer.Role);
            MoneyFraction assessed = EconomyRules.TaxAssessment(payer.Cash, payerId, State.Properties, passiveReductionBasisPoints);
            return CreateObligation(kind, payerId, recipientId, assessed.FloorToLong());
        }

        public void SettlePendingObligation()
        {
            EnsureRunning();
            MandatoryObligation obligation = State.PendingObligation
                ?? throw new InvalidOperationException("Không có nghĩa vụ đang chờ.");
            PlayerState payer = State.GetPlayer(obligation.PayerId);
            if (payer.Cash < obligation.PayableAmount)
                throw new InvalidOperationException("Cần thanh lý tài sản trước khi trả nghĩa vụ.");
            TransferCash(payer, obligation.RecipientId, obligation.PayableAmount);
            obligation.Status = ObligationStatus.Settled;
            State.PendingObligation = null;
            ResumeAfterObligation(obligation);
            if (obligation.Kind == ObligationKind.Rent && obligation.PropertyTileId.HasValue &&
                obligation.PayerId == State.CurrentPlayerId)
                State.RentSettledAtCurrentLandingTileId = obligation.PropertyTileId;
            if (obligation.Kind == ObligationKind.TaxTile && obligation.PayerId == State.CurrentPlayerId)
                State.TaxSettledAtCurrentLanding = true;
            State.Revision++;
            CheckLastSolventPlayer();
        }

        public void ApplyActiveMitigation(long obligationId, long reducedPayable, Action commitResourceConsumption)
        {
            EnsureRunning();
            MandatoryObligation obligation = State.PendingObligation
                ?? throw new InvalidOperationException("Không có nghĩa vụ đang chờ.");
            if (obligation.Id != obligationId) throw new InvalidOperationException("Intent áp dụng cho nghĩa vụ cũ.");
            if (obligation.Kind == ObligationKind.ForcedJailReleaseFee)
                throw new InvalidOperationException("P02 chưa được quyết định cho miễn phí tù bắt buộc.");
            if (obligation.PayableAmount <= 0) throw new InvalidOperationException("Nghĩa vụ bằng 0 không tiêu hao tài nguyên.");
            if (obligation.ActiveMitigationUsed) throw new InvalidOperationException("Chỉ được một biện pháp chủ động cho mỗi nghĩa vụ.");
            if (reducedPayable < 0 || reducedPayable >= obligation.PayableAmount)
                throw new ArgumentOutOfRangeException(nameof(reducedPayable));
            if (commitResourceConsumption == null) throw new ArgumentNullException(nameof(commitResourceConsumption));

            commitResourceConsumption();
            obligation.PayableAmount = reducedPayable;
            obligation.ActiveMitigationUsed = true;
            State.Revision++;
        }

        public long LiquidatePropertyForPendingObligation(int payerId, int tileId)
        {
            EnsureRunning();
            MandatoryObligation obligation = State.PendingObligation
                ?? throw new InvalidOperationException("Không có nghĩa vụ đang chờ.");
            if (obligation.PayerId != payerId) throw new InvalidOperationException("Người chơi không phải bên trả nghĩa vụ.");
            PlayerState payer = GetActivePlayer(payerId);
            PropertyState property = State.GetProperty(tileId);
            if (property.OwnerId != payerId) throw new InvalidOperationException("Người chơi không sở hữu tài sản này.");
            EnsureOwnershipChangeAllowed(tileId);
            long refund = EconomyRules.BankSaleValue(property.TotalInvestment);
            payer.Cash = checked(payer.Cash + refund);
            OnPropertyOwnershipChanging(tileId);
            ResetProperty(property);
            RemovePowerOutageForTile(tileId);
            State.Revision++;

            if (payer.Cash >= obligation.PayableAmount)
            {
                SettlePendingObligation();
            }
            else if (!HasProperty(payerId) && CanResolveSourceBankruptcy(payerId))
            {
                DeclareBankruptcy(payerId);
            }
            return refund;
        }

        public void DeclareBankruptcy(int playerId)
        {
            EnsureRunning();
            MandatoryObligation obligation = State.PendingObligation
                ?? throw new InvalidOperationException("Chỉ được phá sản khi còn nghĩa vụ không trả được.");
            if (obligation.PayerId != playerId) throw new InvalidOperationException("Người chơi không phải bên trả nghĩa vụ.");
            PlayerState debtor = GetActivePlayer(playerId);
            if (debtor.Cash >= obligation.PayableAmount)
                throw new InvalidOperationException("Cần thanh toán nghĩa vụ nếu còn đủ tiền.");
            if (HasProperty(playerId)) throw new InvalidOperationException("Phải thanh lý toàn bộ tài sản trước khi phá sản.");
            EnsureSourceBankruptcyEffectsDecided(playerId);

            if (obligation.RecipientId.HasValue)
            {
                PlayerState recipient = State.GetPlayer(obligation.RecipientId.Value);
                recipient.Cash = checked(recipient.Cash + debtor.Cash);
            }
            debtor.Cash = 0;
            debtor.Status = PlayerStatus.Bankrupt;
            RemoveBankruptSourceEffects(playerId);
            State.RemoveFromRound(playerId);
            foreach (PropertyState property in State.Properties)
                if (property.OwnerId == playerId)
                {
                    ResetProperty(property);
                    RemovePowerOutageForTile(property.TileId);
                }
            obligation.Status = ObligationStatus.Defaulted;
            State.PendingObligation = null;
            State.ClockPaused = State.ClockPausedBeforeObligation;
            State.Phase = playerId == State.CurrentPlayerId ? TurnPhase.EndTurn : State.PhaseBeforeObligation;
            if (State.GiftBatchActive) RefreshGiftBatchAfterPayment();
            State.Revision++;
            CheckLastSolventPlayer();
        }

        private void TransferCash(PlayerState payer, int? recipientId, long amount)
        {
            if (!recipientId.HasValue)
            {
                payer.Cash -= amount;
                return;
            }
            if (recipientId.Value == payer.Id)
            {
                return;
            }
            PlayerState recipient = State.GetPlayer(recipientId.Value);
            long newRecipientCash = checked(recipient.Cash + amount);
            payer.Cash -= amount;
            recipient.Cash = newRecipientCash;
        }

        private bool HasExistingPaymentImmunity(int payerId)
        {
            if (State.CurrentPlayerId != payerId) return false;
            foreach (TurnEffectState effect in State.ActiveEffects)
                if (effect.Kind == EffectKind.PaymentImmunity && effect.SourcePlayerId == payerId &&
                    (!effect.TargetPlayerId.HasValue || effect.TargetPlayerId == payerId)) return true;
            return false;
        }

        private void ApplyExistingPaymentEffects(MandatoryObligation obligation)
        {
            bool exemptible = obligation.Kind == ObligationKind.Rent || obligation.Kind == ObligationKind.TaxTile ||
                obligation.Kind == ObligationKind.TaxCard || obligation.Kind == ObligationKind.Gift ||
                obligation.Kind == ObligationKind.OtherMandatory;
            if (exemptible && HasExistingPaymentImmunity(obligation.PayerId))
            {
                obligation.PayableAmount = 0;
                return;
            }
            if (obligation.Kind != ObligationKind.Rent || obligation.PayableAmount == 0) return;
            foreach (TurnEffectState effect in State.ActiveEffects)
                if (effect.Kind == EffectKind.CancelRent && effect.SourcePlayerId == obligation.PayerId &&
                    (!effect.TargetPlayerId.HasValue || effect.TargetPlayerId == obligation.PayerId))
                {
                    obligation.PayableAmount = 0;
                    State.RemoveEffect(effect);
                    return;
                }
        }

        private void EnsureMandatoryLandingResolved()
        {
            PlayerState actor = State.GetPlayer(State.CurrentPlayerId);
            TileDefinition tile = BoardCatalog.Get(actor.Position);
            if (tile.Kind == TileKind.Tax && !State.TaxSettledAtCurrentLanding)
                throw new InvalidOperationException("Chưa xử lý thuế bắt buộc của ô30.");
            if (tile.Kind == TileKind.City || tile.Kind == TileKind.Beach)
            {
                PropertyState property = State.GetProperty(tile.Id);
                if (property.OwnerId.HasValue && property.OwnerId != actor.Id &&
                    State.RentSettledAtCurrentLandingTileId != tile.Id)
                    throw new InvalidOperationException("Chưa giải quyết tiền thuê bắt buộc của lần dừng.");
            }
        }
    }
}
