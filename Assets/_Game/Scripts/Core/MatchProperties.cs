using System;
using BtlGame.Board;
using BtlGame.Properties;
using BtlGame.Skills;


namespace BtlGame.Core
{
    /// <summary>Bất động sản: mua, mua lại, nâng cấp, bán, tác động của thẻ phá hoại.</summary>
    public sealed partial class MatchCoordinator
    {
        public long BuyCity(int playerId, int tileId, PropertyLevel level, int discountBasisPoints = 0)
        {
            EnsureRunning();
            PlayerState buyer = GetActivePlayer(playerId);
            EnsureCurrentPlayer(playerId);
            EnsureStandingOn(playerId, tileId);
            PropertyState property = State.GetProperty(tileId);
            TileDefinition tile = BoardCatalog.Get(tileId);
            if (tile.Kind != TileKind.City || property.OwnerId != null)
                throw new InvalidOperationException("Thành phố không thể mua từ ngân hàng.");
            EnsureLandingDecisionAvailable();
            if (level == PropertyLevel.Hotel) throw new InvalidOperationException("Không thể mua Khách sạn lần đầu.");
            discountBasisPoints += PurchaseDiscount(buyer);
            ValidateDiscount(discountBasisPoints);
            long listedPrice = EconomyRules.ListedPrice(tileId, level);
            long cost = EconomyRules.RentToPay(listedPrice, discountBasisPoints);
            if (buyer.Cash < cost) throw new InvalidOperationException("Không đủ tiền mua.");
            System.Collections.Generic.IReadOnlyList<long> investment = EconomyRules.AllocateInvestment(cost, level, State.Decisions.InvestmentTieBreak);

            buyer.Cash -= cost;
            ConsumePurchaseCoupon(buyer.Id);
            property.OwnerId = buyer.Id;
            property.AcquiredOnLandingId = State.CurrentLandingId;
            property.Level = level;
            for (int i = 0; i < investment.Count; i++) property.MutableInvestedByLevel[i] = investment[i];
            if (level == PropertyLevel.House3) property.House3ReachedLandingId = State.CurrentLandingId;
            State.CurrentLandingDecisionUsed = true;
            State.Revision++;
            CheckImmediateWin(buyer.Id);
            return cost;
        }

        public long BuyBeach(int playerId, int tileId, int discountBasisPoints = 0)
        {
            EnsureRunning();
            PlayerState buyer = GetActivePlayer(playerId);
            EnsureCurrentPlayer(playerId);
            EnsureStandingOn(playerId, tileId);
            PropertyState property = State.GetProperty(tileId);
            TileDefinition tile = BoardCatalog.Get(tileId);
            if (tile.Kind != TileKind.Beach || property.OwnerId != null)
                throw new InvalidOperationException("Bãi biển không thể mua từ ngân hàng.");
            EnsureLandingDecisionAvailable();
            discountBasisPoints += PurchaseDiscount(buyer);
            ValidateDiscount(discountBasisPoints);
            long cost = EconomyRules.RentToPay(tile.BeachPrice, discountBasisPoints);
            if (buyer.Cash < cost) throw new InvalidOperationException("Không đủ tiền mua.");

            buyer.Cash -= cost;
            ConsumePurchaseCoupon(buyer.Id);
            property.OwnerId = buyer.Id;
            property.AcquiredOnLandingId = State.CurrentLandingId;
            property.BeachInvestment = cost;
            State.CurrentLandingDecisionUsed = true;
            State.Revision++;
            CheckImmediateWin(buyer.Id);
            return cost;
        }

        public long ForceBuyCity(int buyerId, int tileId, int purchaseBasisPoints, bool authorizedRemote = false)
        {
            EnsureRunning();
            PlayerState buyer = GetActivePlayer(buyerId);
            EnsureCurrentPlayer(buyerId);
            PropertyState property = State.GetProperty(tileId);
            TileDefinition tile = BoardCatalog.Get(tileId);
            if (tile.Kind != TileKind.City || !property.OwnerId.HasValue || property.OwnerId == buyerId || !property.Level.HasValue)
                throw new InvalidOperationException("Ô không đủ điều kiện mua lại.");
            if (property.Level == PropertyLevel.Hotel)
                throw new InvalidOperationException("Không thể mua lại Khách sạn.");
            EnsureOwnershipChangeAllowed(tileId);
            if (purchaseBasisPoints != 15_000 && purchaseBasisPoints != NormalForcedPurchaseBasisPoints(buyer))
                throw new ArgumentOutOfRangeException(nameof(purchaseBasisPoints));
            if (authorizedRemote && State.TimeExpired)
                throw new InvalidOperationException("Không thể mở kỹ năng chủ động mới sau khi hết giờ.");
            if (!authorizedRemote) EnsureLandingDecisionAvailable();
            if (purchaseBasisPoints == 15_000 && !authorizedRemote)
                throw new InvalidOperationException("Giá mua từ xa cần yêu cầu tuyệt kỹ hợp lệ.");
            if (authorizedRemote && purchaseBasisPoints != 15_000)
                throw new InvalidOperationException("Mua lại từ xa dùng mức giá 150%.");
            if (!authorizedRemote) EnsureStandingOn(buyerId, tileId);
            if (!authorizedRemote && State.RentSettledAtCurrentLandingTileId != tileId)
                throw new InvalidOperationException("Phải giải quyết tiền thuê trước khi mua lại thường.");
            if ((!authorizedRemote && State.Phase != TurnPhase.ResolvingLanding) ||
                (authorizedRemote && State.Phase != TurnPhase.AwaitingRoll && State.Phase != TurnPhase.ResolvingLanding &&
                    State.Phase != TurnPhase.EndTurn && State.Phase != TurnPhase.AwaitingJailChoice))
                throw new InvalidOperationException("Mua lại chỉ tiếp tục trong lần dừng đang xử lý.");

            long cost = new MoneyFraction(checked(EconomyRules.ListedPrice(tileId, property.Level.Value) * purchaseBasisPoints), 10_000).FloorToLong();
            if (buyer.Cash < cost) throw new InvalidOperationException("Không đủ tiền mua lại.");
            var investments = EconomyRules.AllocateInvestment(cost, property.Level.Value, State.Decisions.InvestmentTieBreak);
            PlayerState formerOwner = State.GetPlayer(property.OwnerId.Value);
            long formerOwnerCash = checked(formerOwner.Cash + cost);

            buyer.Cash -= cost;
            formerOwner.Cash = formerOwnerCash;
            OnPropertyOwnershipChanging(tileId);
            property.OwnerId = buyerId;
            property.AcquiredOnLandingId = State.CurrentLandingId;
            property.House3ReachedLandingId = null;
            Array.Clear(property.MutableInvestedByLevel, 0, property.MutableInvestedByLevel.Length);
            for (int i = 0; i < investments.Count; i++) property.MutableInvestedByLevel[i] = investments[i];
            property.BeachInvestment = 0;
            RemovePowerOutageForTile(tileId);
            // Mua từ xa bằng Ultimate không tiêu lựa chọn mua/nâng của ô đang đứng.
            if (!authorizedRemote) State.CurrentLandingDecisionUsed = true;
            State.Revision++;
            CheckImmediateWin(buyerId);
            return cost;
        }

        public PropertyAttackResult ApplyEarthquake(int actorId, int tileId)
        {
            EnsureRunning();
            EnsureCurrentPlayer(actorId);
            if (State.Phase != TurnPhase.ResolvingLanding) throw new InvalidOperationException("Thẻ chỉ được xử lý trong chuỗi ô hiện tại.");
            PropertyState property = State.GetProperty(tileId);
            if (BoardCatalog.Get(tileId).Kind != TileKind.City || !property.OwnerId.HasValue || !property.Level.HasValue ||
                property.OwnerId == actorId || property.Level == PropertyLevel.Stake || property.Level == PropertyLevel.Hotel)
                throw new InvalidOperationException("Chỉ Cọc–Nhà3 có thể bị hạ một cấp.");
            PlayerState owner = State.GetPlayer(property.OwnerId.Value);
            if (owner.HasHeldCard(5))
            {
                owner.ConsumeHeldCard(5);
                State.Revision++;
                return new PropertyAttackResult(true, 0);
            }
            int lostTier = (int)property.Level.Value - 1;
            long lostInvestment = property.InvestedByLevel[lostTier];
            property.MutableInvestedByLevel[lostTier] = 0;
            property.Level = (PropertyLevel)((int)property.Level.Value - 1);
            property.House3ReachedLandingId = null;
            State.Revision++;
            return new PropertyAttackResult(false, lostInvestment);
        }

        public PropertyAttackResult DestroyCityForCard(int actorId, int tileId)
        {
            EnsureRunning();
            EnsureCurrentPlayer(actorId);
            if (State.Phase != TurnPhase.ResolvingLanding) throw new InvalidOperationException("Thẻ chỉ được xử lý trong chuỗi ô hiện tại.");
            PropertyState property = State.GetProperty(tileId);
            if (BoardCatalog.Get(tileId).Kind != TileKind.City || !property.OwnerId.HasValue || !property.Level.HasValue ||
                property.OwnerId == actorId || property.Level == PropertyLevel.Hotel)
                throw new InvalidOperationException("Thẻ Phá tài sản chỉ tác động TP Cọc–Nhà3.");
            PlayerState owner = State.GetPlayer(property.OwnerId.Value);
            if (owner.HasHeldCard(5))
            {
                owner.ConsumeHeldCard(5);
                State.Revision++;
                return new PropertyAttackResult(true, 0);
            }
            long refund = property.TotalInvestment;
            EnsureOwnershipChangeAllowed(tileId);
            owner.Cash = checked(owner.Cash + refund);
            OnPropertyOwnershipChanging(tileId);
            ResetProperty(property);
            RemovePowerOutageForTile(tileId);
            State.Revision++;
            return new PropertyAttackResult(false, refund);
        }

        public bool StoreHeldCard(int playerId, int cardId)
        {
            EnsureRunning();
            EnsureCurrentPlayer(playerId);
            if (State.Phase != TurnPhase.ResolvingLanding)
                throw new InvalidOperationException("Thẻ chỉ được thêm vào tay trong chuỗi ô đang xử lý.");
            if (cardId != 3 && cardId != 4 && cardId != 5 && cardId != 8)
                throw new ArgumentOutOfRangeException(nameof(cardId), "Chỉ bốn loại thẻ quy định được giữ.");
            PlayerState player = GetActivePlayer(playerId);
            bool stored = player.AddHeldCard(cardId);
            if (stored) State.Revision++;
            return stored;
        }

        public long UpgradeCity(int playerId, int tileId, long landingId, int priceModifierBasisPoints = 0)
        {
            PropertyState property = State.GetProperty(tileId);
            if (!property.Level.HasValue) throw new InvalidOperationException("Thành phố chưa có công trình.");
            return UpgradeCity(playerId, tileId, (PropertyLevel)((int)property.Level.Value + 1),
                landingId, priceModifierBasisPoints);
        }

        public long UpgradeCity(int playerId, int tileId, PropertyLevel targetLevel,
            long landingId, int priceModifierBasisPoints = 0)
        {
            EnsureRunning();
            PlayerState owner = GetActivePlayer(playerId);
            EnsureCurrentPlayer(playerId);
            EnsureStandingOn(playerId, tileId);
            EnsureLandingDecisionAvailable();
            PropertyState property = State.GetProperty(tileId);
            if (BoardCatalog.Get(tileId).Kind != TileKind.City || property.OwnerId != playerId || !property.Level.HasValue)
                throw new InvalidOperationException("Người chơi không sở hữu thành phố hợp lệ.");
            if (landingId != State.CurrentLandingId || property.NormalUpgradeUsedOnLandingId == landingId)
                throw new InvalidOperationException("Chỉ được một lần nâng cấp thường trong mỗi lần dừng.");
            if (priceModifierBasisPoints <= -10_000 || priceModifierBasisPoints > 100_000)
                throw new ArgumentOutOfRangeException(nameof(priceModifierBasisPoints));

            PropertyLevel current = property.Level.Value;
            if (current == PropertyLevel.Hotel) throw new InvalidOperationException("Khách sạn không thể nâng thêm.");
            if (!Enum.IsDefined(typeof(PropertyLevel), targetLevel) || targetLevel <= current)
                throw new ArgumentOutOfRangeException(nameof(targetLevel));
            if (targetLevel == PropertyLevel.Hotel &&
                (current != PropertyLevel.House3 || property.House3ReachedLandingId == landingId))
                throw new InvalidOperationException("Khách sạn chỉ được xây ở lần dừng sau khi đạt Nhà 3.");
            long difference = EconomyRules.ListedPrice(tileId, targetLevel) - EconomyRules.ListedPrice(tileId, current);
            priceModifierBasisPoints -= SkillRules.NormalUpgradeDiscountBasisPoints(owner.Role);
            long cost = EconomyRules.RentToPay(difference, -priceModifierBasisPoints);
            if (owner.Cash < cost) throw new InvalidOperationException("Không đủ tiền nâng cấp.");
            var newInvestment = EconomyRules.AllocateUpgradeInvestment(cost, current, targetLevel, State.Decisions.InvestmentTieBreak);

            owner.Cash -= cost;
            for (int i = (int)current; i < (int)targetLevel; i++)
                property.MutableInvestedByLevel[i] = newInvestment[i];
            property.Level = targetLevel;
            property.NormalUpgradeUsedOnLandingId = landingId;
            State.CurrentLandingDecisionUsed = true;
            if (targetLevel == PropertyLevel.House3) property.House3ReachedLandingId = landingId;
            if (targetLevel == PropertyLevel.Hotel) RemovePowerOutageForTile(tileId);
            State.Revision++;
            return cost;
        }

        public long SellToBank(int playerId, int tileId)
        {
            EnsureRunning();
            PlayerState seller = GetActivePlayer(playerId);
            EnsureCurrentPlayer(playerId);
            if (State.TimeExpired) throw new InvalidOperationException("Không mở bán tự nguyện mới sau khi hết giờ.");
            if ((State.ClockPaused && !State.DecisionAllowsSkills) || (State.Phase != TurnPhase.AwaitingRoll && State.Phase != TurnPhase.EndTurn &&
                State.Phase != TurnPhase.AwaitingJailChoice))
                throw new InvalidOperationException("Bán tự nguyện chỉ hợp lệ ở điểm dừng trước gieo hoặc sau khi xử lý ô.");
            PropertyState property = State.GetProperty(tileId);
            if (property.OwnerId != playerId) throw new InvalidOperationException("Người chơi không sở hữu tài sản này.");
            EnsureOwnershipChangeAllowed(tileId);
            long refund = EconomyRules.BankSaleValue(property.TotalInvestment);

            seller.Cash = checked(seller.Cash + refund);
            OnPropertyOwnershipChanging(tileId);
            ResetProperty(property);
            RemovePowerOutageForTile(tileId);
            State.Revision++;
            return refund;
        }

        private void RemovePowerOutageForTile(int tileId)
        {
            for (int i = State.ActiveEffects.Count - 1; i >= 0; i--)
            {
                TurnEffectState effect = State.ActiveEffects[i];
                if (effect.Kind == EffectKind.PowerOutage && effect.TargetTileId == tileId)
                    State.RemoveEffect(effect);
            }
        }

        private static void ResetProperty(PropertyState property)
        {
            property.OwnerId = null;
            property.Level = null;
            Array.Clear(property.MutableInvestedByLevel, 0, property.MutableInvestedByLevel.Length);
            property.BeachInvestment = 0;
            property.House3ReachedLandingId = null;
            property.NormalUpgradeUsedOnLandingId = null;
            property.AcquiredOnLandingId = null;
        }

        private static void ValidateDiscount(int discountBasisPoints)
        {
            if (discountBasisPoints < -10_000 || discountBasisPoints >= 10_000)
                throw new ArgumentOutOfRangeException(nameof(discountBasisPoints));
        }

        private void EnsureLandingDecisionAvailable()
        {
            if (State.Phase != TurnPhase.ResolvingLanding || State.CurrentLandingDecisionUsed)
                throw new InvalidOperationException("Không còn lựa chọn mua/nâng hợp lệ trong lần dừng này.");
        }

        private void EnsureStandingOn(int playerId, int tileId)
        {
            if (State.GetPlayer(playerId).Position != tileId)
                throw new InvalidOperationException("Hành động này chỉ hợp lệ khi dừng tại ô tài sản.");
        }

        private bool HasProperty(int playerId)
        {
            foreach (PropertyState property in State.Properties)
                if (property.OwnerId == playerId) return true;
            return false;
        }

        private long GetListedPropertyValue(int playerId)
        {
            long total = 0;
            foreach (PropertyState property in State.Properties)
                if (property.OwnerId == playerId) total = checked(total + EconomyRules.ListedPrice(property));
            return total;
        }
    }
}
