using System;
using BtlGame.Board;
using BtlGame.Properties;
using BtlGame.Skills;


namespace BtlGame.Core
{
    /// <summary>Lượt chơi: gieo xúc xắc, di chuyển, xử lý xong ô, chuyển lượt, vòng chung, hết hạn hiệu ứng.</summary>
    public sealed partial class MatchCoordinator
    {
        public MovementResult RollAndMove(int playerId)
        {
            EnsureCanRoll(playerId);
            return MoveByDice(playerId, _diceSource.Roll());
        }

        private MovementResult MoveByDice(int playerId, DiceRoll roll, bool alreadyCommitted = false)
        {
            EnsureRunning();
            if (State.CurrentPlayerId != playerId) throw new InvalidOperationException("Chưa đến lượt người chơi.");
            if (State.Phase != TurnPhase.AwaitingRoll) throw new InvalidOperationException("Chưa có quyền gieo xúc xắc.");
            if (State.TimeExpired && !alreadyCommitted) throw new InvalidOperationException("Đã hết giờ, không thể bắt đầu lần gieo mới.");
            PlayerState player = State.GetPlayer(playerId);
            if (player.Status != PlayerStatus.Active || player.IsJailed)
                throw new InvalidOperationException("Người chơi không thể di chuyển bằng xúc xắc lúc này.");

            MovementResult movement = BoardRules.CalculateMovement(player.Position, roll);
            MovementResult applied = ApplyMovement(player, movement);
            State.LastDiceRoll = roll;
            State.LastDicePlayerId = playerId;
            State.TeleportUsedInCurrentChain = false;
            return applied;
        }

        private MovementResult ApplyMovement(PlayerState player, MovementResult movement, bool preserveDouble = false,
            long movementFee = 0)
        {
            long startBonus = checked(movement.StartCrossings * StartTileReward);
            long resultingCash = checked(player.Cash - movementFee + startBonus);
            player.Position = movement.ToTileId;
            player.Cash = resultingCash;
            State.CurrentActionId++;
            State.CurrentLandingId++;
            State.CurrentLandingDecisionUsed = false;
            State.RentSettledAtCurrentLandingTileId = null;
            State.TaxSettledAtCurrentLanding = false;
            State.PendingDoubleRoll = preserveDouble ? State.PendingDoubleRoll : movement.IsDouble;
            State.LandingResolutionStarted = false;
            State.CardLandingResolved = false;
            State.PendingRuleDecisionId = null;
            if (movement.ToTileId == 8)
            {
                player.IsJailed = true;
                player.JailTurnsStarted = 0;
                State.PendingDoubleRoll = false;
                State.PersonalTurnMustClose = true;
                State.Phase = TurnPhase.EndTurn;
            }
            else
            {
                State.Phase = TurnPhase.ResolvingLanding;
            }
            State.Revision++;
            return movement;
        }

        /// <summary>Gọi sau khi toàn bộ ô đến và các continuation trực tiếp đã được xử lý.</summary>
        public void CompleteLanding(long actionId)
        {
            EnsureRunning();
            if (State.Phase != TurnPhase.ResolvingLanding || State.ClockPaused || actionId != State.CurrentActionId)
                throw new InvalidOperationException("Callback ô đến đã cũ hoặc đã được xử lý.");
            EnsureMandatoryLandingResolved();
            State.Phase = !State.TimeExpired && State.PendingDoubleRoll
                ? TurnPhase.AwaitingRoll
                : TurnPhase.EndTurn;
            State.Revision++;
        }

        public void SendCurrentPlayerToJail()
        {
            EnsureRunning();
            if (State.Phase != TurnPhase.ResolvingLanding)
                throw new InvalidOperationException("Chỉ xử lý Vào tù trong chuỗi ô đang dừng.");
            PlayerState player = GetActivePlayer(State.CurrentPlayerId);
            player.Position = 8;
            player.IsJailed = true;
            player.JailTurnsStarted = 0;
            State.PendingDoubleRoll = false;
            State.Phase = TurnPhase.EndTurn;
            State.PersonalTurnMustClose = true;
            State.Revision++;
        }

        /// <summary>Kết thúc lượt: thu nợ đến hạn, tính vòng chung, chọn người kế tiếp (Q09).</summary>
        public void CompletePersonalTurn()
        {
            EnsureRunning();
            if (State.Phase != TurnPhase.EndTurn) throw new InvalidOperationException("Lượt chưa đến pha kết thúc.");
            if (State.ClockPaused) throw new InvalidOperationException("Còn hộp quyết định đang tạm dừng trận.");
            if (State.PendingObligation != null) throw new InvalidOperationException("Còn nghĩa vụ chưa giải quyết.");
            State.PersonalTurnMustClose = true;

            PlayerState current = State.GetPlayer(State.CurrentPlayerId);
            if (CollectBankerDebtIfDue(current)) return;   // phải trả nợ xong mới được kết thúc lượt

            CountTurnAndRound(current);
            PassTurn(current);
        }

        private bool CollectBankerDebtIfDue(PlayerState current)
        {
            long endingTurnOrdinal = current.CompletedPersonalTurns + 1;
            if (current.Status != PlayerStatus.Active || current.BankerDebtDueAtTurnOrdinal != endingTurnOrdinal) return false;

            long amount = current.BankerDebtAmount;
            current.BankerDebtAmount = 0;
            current.BankerDebtDueAtTurnOrdinal = null;
            CreateObligation(ObligationKind.BankerDebt, current.Id, null, amount);
            State.Phase = TurnPhase.AwaitingObligation;
            return true;
        }

        /// <summary>Đếm lượt riêng (cho hồi chiêu, hiệu ứng); mọi người đi đủ thì sang vòng mới.</summary>
        private void CountTurnAndRound(PlayerState current)
        {
            State.RoundCompletedAtLastTurnBoundary = false;
            if (current.Status == PlayerStatus.Active)
            {
                current.CompletedPersonalTurns++;
                State.MarkTurnCompletedThisRound(current.Id);
                ExpireAfterSourceTurn(current);
            }

            State.RoundCompletedAtLastTurnBoundary = State.IsRoundComplete();
            if (!State.RoundCompletedAtLastTurnBoundary) return;

            State.CompletedRounds++;
            ExpireAfterRoundEffects();
            ApplyBankerInterest();
            State.ResetRound();
        }

        /// <summary>Chuyển lượt, hoặc kết thúc trận nếu hết giờ hay không còn ai đi tiếp.</summary>
        private void PassTurn(PlayerState current)
        {
            PlayerState next = FindNextActivePlayer(current.SeatIndex);
            if (next == null)
            {
                if (State.TimeExpired) FinishByTime();
                else CheckLastSolventPlayer();
                return;
            }

            ExpireBeforeNextSourceTurn(next);
            if (State.TimeExpired)
            {
                FinishByTime();
                return;
            }

            State.CurrentPlayerId = next.Id;
            State.PersonalTurnMustClose = false;
            if (next.IsJailed)
            {
                next.JailTurnsStarted++;
                State.Phase = TurnPhase.AwaitingJailChoice;
            }
            else State.Phase = TurnPhase.AwaitingRoll;

            State.Revision++;
        }

        private void EnsureCanRoll(int playerId)
        {
            EnsureRunning();
            EnsureCurrentPlayer(playerId);
            if (State.Phase != TurnPhase.AwaitingRoll)
                throw new InvalidOperationException("Chưa có quyền gieo xúc xắc.");
            if (State.TimeExpired)
                throw new InvalidOperationException("Đã hết giờ, không thể bắt đầu lần gieo mới.");
            PlayerState player = GetActivePlayer(playerId);
            if (player.IsJailed) throw new InvalidOperationException("Người chơi đang ở tù.");
        }

        private void ResumeAfterObligation(MandatoryObligation obligation)
        {
            if (State.GiftBatchActive)
            {
                RefreshGiftBatchAfterPayment();
                return;
            }
            State.ClockPaused = State.ClockPausedBeforeObligation;
            if (obligation.Kind == ObligationKind.ForcedJailReleaseFee)
            {
                PlayerState player = State.GetPlayer(obligation.PayerId);
                player.IsJailed = false;
                player.JailTurnsStarted = 0;
                player.JailFeeDue = 0;
                State.Phase = TurnPhase.EndTurn;
            }
            else State.Phase = State.PhaseBeforeObligation;
        }

        private PlayerState FindNextActivePlayer(int afterSeatIndex)
        {
            PlayerState next = null;
            int shortestDistance = int.MaxValue;
            foreach (PlayerState player in State.Players)
            {
                if (player.Status != PlayerStatus.Active || player.SeatIndex == afterSeatIndex) continue;
                int distance = (player.SeatIndex - afterSeatIndex + 4) % 4;
                if (distance == 0) distance = 4;
                if (distance < shortestDistance) { next = player; shortestDistance = distance; }
            }
            return next;
        }

        private void ApplyBankerInterest()
        {
            var payments = new System.Collections.Generic.List<(PlayerState player, long resultingCash)>();
            foreach (PlayerState player in State.Players)
            {
                if (player.Status != PlayerStatus.Active || !player.HasBankerPassive || player.Cash <= 0) continue;
                long interest = new MoneyFraction(checked(player.Cash), 100).FloorToLong();
                payments.Add((player, checked(player.Cash + interest)));
            }
            foreach (var payment in payments) payment.player.Cash = payment.resultingCash;
        }

        private void ExpireAfterSourceTurn(PlayerState source)
        {
            var expired = new System.Collections.Generic.List<TurnEffectState>();
            foreach (TurnEffectState effect in State.ActiveEffects)
                if (effect.SourcePlayerId == source.Id && effect.ExpiresAfterSourceTurnOrdinal.HasValue &&
                    source.CompletedPersonalTurns >= effect.ExpiresAfterSourceTurnOrdinal.Value)
                    expired.Add(effect);
            foreach (TurnEffectState effect in expired) State.RemoveEffect(effect);
        }

        private void ExpireBeforeNextSourceTurn(PlayerState nextPlayer)
        {
            long nextOwnTurnOrdinal = nextPlayer.CompletedPersonalTurns + 1;
            var expired = new System.Collections.Generic.List<TurnEffectState>();
            foreach (TurnEffectState effect in State.ActiveEffects)
                if (effect.SourcePlayerId == nextPlayer.Id && effect.ExpiresBeforeSourceTurnOrdinal.HasValue &&
                    nextOwnTurnOrdinal >= effect.ExpiresBeforeSourceTurnOrdinal.Value)
                    expired.Add(effect);
            foreach (TurnEffectState effect in expired) State.RemoveEffect(effect);
        }
    }
}
