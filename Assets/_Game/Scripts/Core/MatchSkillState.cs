using System;
using BtlGame.Board;
using BtlGame.Properties;
using BtlGame.Skills;


namespace BtlGame.Core
{
    /// <summary>Ghi nhận việc dùng kỹ năng: hồi chiêu, tuyệt kỹ một lần, hiệu ứng theo lượt, khoản vay Banker.</summary>
    public sealed partial class MatchCoordinator
    {
        public void IssueBankerLoan(int playerId, int activeCooldownTurns)
        {
            EnsureRunning();
            PlayerState banker = GetActivePlayer(playerId);
            EnsureCurrentPlayer(playerId);
            if (!banker.HasBankerPassive) throw new InvalidOperationException("Chỉ Banker được yêu cầu khoản vay này.");
            EnsureActiveActionWindow(playerId);
            if (!banker.IsActiveReady) throw new InvalidOperationException("Kỹ năng Banker đang hồi.");
            if (activeCooldownTurns <= 0) throw new ArgumentOutOfRangeException(nameof(activeCooldownTurns));
            if (banker.BankerDebtDueAtTurnOrdinal.HasValue)
                throw new InvalidOperationException("Đang có khoản vay Banker chưa trả.");
            long newCash = checked(banker.Cash + 100_000);
            banker.Cash = newCash;
            banker.BankerDebtAmount = 110_000;
            banker.BankerDebtDueAtTurnOrdinal = checked(banker.CompletedPersonalTurns + 6);
            CommitActiveCooldown(banker, activeCooldownTurns);
            State.Revision++;
        }

        public void CommitActiveSkillUse(int playerId, int cooldownTurns)
        {
            EnsureRunning();
            PlayerState player = GetActivePlayer(playerId);
            EnsureActiveActionWindow(playerId, allowRentReaction: true);
            if (!player.IsActiveReady) throw new InvalidOperationException("Kỹ năng đang hồi.");
            if (cooldownTurns <= 0) throw new ArgumentOutOfRangeException(nameof(cooldownTurns));
            bool rentReaction = State.Phase == TurnPhase.AwaitingObligation &&
                State.PendingObligation != null && State.PendingObligation.Kind == ObligationKind.Rent &&
                State.PendingObligation.PayerId == playerId;
            if (rentReaction && (State.PendingObligation.PayableAmount == 0 || State.PendingObligation.ActiveMitigationUsed))
                throw new InvalidOperationException("Không tiêu thêm kỹ năng cho nghĩa vụ đã được miễn/giảm.");
            CommitActiveCooldown(player, cooldownTurns, rentReaction && State.CurrentPlayerId != playerId);
            State.Revision++;
        }

        public void CommitUltimateUse(int playerId)
        {
            EnsureRunning();
            PlayerState player = GetActivePlayer(playerId);
            EnsureActiveActionWindow(playerId);
            if (player.UltimateUsed) throw new InvalidOperationException("Tuyệt kỹ đã được dùng trong trận này.");
            player.UltimateUsed = true;
            State.Revision++;
        }

        public void ActivateRentDoubleUltimate(int playerId)
        {
            EnsureRunning();
            PlayerState player = GetActivePlayer(playerId);
            EnsureCurrentPlayer(playerId);
            EnsureActiveActionWindow(playerId);
            if (player.UltimateUsed) throw new InvalidOperationException("Tuyệt kỹ đã được dùng trong trận này.");
            var effect = new TurnEffectState(_nextEffectId++, EffectKind.RentDouble, playerId, null, null,
                0, null, checked(player.CompletedPersonalTurns + 2), player.CompletedPersonalTurns + 1);
            State.AddEffect(effect);
            player.UltimateUsed = true;
            State.Revision++;
        }

        public TurnEffectState AddSourceTurnDurationEffect(int sourcePlayerId, EffectKind kind, int durationOwnTurns,
            int? targetPlayerId = null, int? targetTileId = null, int modifierBasisPoints = 0)
        {
            EnsureRunning();
            PlayerState source = GetActivePlayer(sourcePlayerId);
            EnsureEffectActionWindow(sourcePlayerId);
            if (kind == EffectKind.TemporaryFestival)
                throw new ArgumentException("Lễ hội toàn bàn không có thời hạn lượt; phải qua hành động tổ chức lễ hội.", nameof(kind));
            if (kind == EffectKind.RentDouble) throw new ArgumentException("RentDouble dùng mốc Q05 riêng.", nameof(kind));
            if (durationOwnTurns <= 0) throw new ArgumentOutOfRangeException(nameof(durationOwnTurns));
            if (kind == EffectKind.PaymentImmunity && durationOwnTurns != 1)
                throw new ArgumentException("Miễn nghĩa vụ chỉ có hiệu lực trong lượt kích hoạt.", nameof(durationOwnTurns));
            if (targetPlayerId.HasValue) GetActivePlayer(targetPlayerId.Value);
            if (targetTileId.HasValue && BoardCatalog.Get(targetTileId.Value).Kind != TileKind.City)
                throw new ArgumentException("Hiệu ứng này cần ô thành phố.", nameof(targetTileId));

            long expiry = kind == EffectKind.PaymentImmunity
                ? checked(source.CompletedPersonalTurns + 1L)
                : checked(source.CompletedPersonalTurns + durationOwnTurns + 1L);
            var effect = new TurnEffectState(_nextEffectId++, kind, sourcePlayerId, targetPlayerId,
                targetTileId, modifierBasisPoints, expiry, null, source.CompletedPersonalTurns + 1);
            State.AddEffect(effect);
            State.Revision++;
            return effect;
        }

        public bool IsRentDoubleActive(int ownerPlayerId)
        {
            foreach (TurnEffectState effect in State.ActiveEffects)
                if (effect.Kind == EffectKind.RentDouble && effect.SourcePlayerId == ownerPlayerId) return true;
            return false;
        }

        private static void CommitActiveCooldown(PlayerState player, int cooldownTurns, bool outsideOwnTurn = false)
        {
            player.ActiveReadyAfterCompletedTurns = checked(player.CompletedPersonalTurns + cooldownTurns + (outsideOwnTurn ? 0L : 1L));
        }

        private void EnsureActiveActionWindow(int playerId, bool allowRentReaction = false)
        {
            bool regularWindow = State.CurrentPlayerId == playerId &&
                (State.Phase == TurnPhase.AwaitingRoll || State.Phase == TurnPhase.EndTurn ||
                 State.Phase == TurnPhase.AwaitingJailChoice);
            bool rentReaction = allowRentReaction && State.Phase == TurnPhase.AwaitingObligation &&
                State.PendingObligation != null && State.PendingObligation.Kind == ObligationKind.Rent &&
                State.PendingObligation.PayerId == playerId;
            if (State.TimeExpired && !rentReaction)
                throw new InvalidOperationException("Không mở kỹ năng chủ động mới sau khi hết giờ.");
            if (regularWindow && State.ClockPaused && !State.DecisionAllowsSkills)
                throw new InvalidOperationException("Còn quyết định đang chờ, chưa thể mở kỹ năng mới.");
            if (!regularWindow && !rentReaction)
                throw new InvalidOperationException("Kỹ năng chưa ở cửa sổ hành động hợp lệ.");
        }

        private void EnsureEffectActionWindow(int playerId)
        {
            EnsureCurrentPlayer(playerId);
            bool allowedPhase = State.Phase == TurnPhase.AwaitingRoll || State.Phase == TurnPhase.ResolvingLanding ||
                State.Phase == TurnPhase.EndTurn || State.Phase == TurnPhase.AwaitingJailChoice;
            if (!allowedPhase || (State.TimeExpired && State.Phase != TurnPhase.ResolvingLanding))
                throw new InvalidOperationException("Hiệu ứng không được kích hoạt ngoài cửa sổ hợp lệ.");
        }
    }
}
