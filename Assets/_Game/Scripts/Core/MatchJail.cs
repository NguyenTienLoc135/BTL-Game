using System;
using BtlGame.Board;
using BtlGame.Properties;
using BtlGame.Skills;


namespace BtlGame.Core
{
    /// <summary>Nhà tù: gieo thử, trả tiền, dùng thẻ Ra tù.</summary>
    public sealed partial class MatchCoordinator
    {
        public DiceRoll ChooseJailRoll(int playerId, bool lawyerUltimateCouldMitigateForcedFee)
        {
            EnsureRunning();
            PlayerState player = RequireJailTurn(playerId);
            if (State.Phase != TurnPhase.AwaitingJailChoice) throw new InvalidOperationException("Không ở lượt chọn hành động trong tù.");
            if (player.JailTurnsStarted > 3) throw new InvalidOperationException("Số lượt tù không hợp lệ.");
            DiceRoll roll = _diceSource.Roll();
            roll = new DiceRoll(roll.First, roll.Second);
            ResolveJailRoll(playerId, roll, lawyerUltimateCouldMitigateForcedFee);
            return roll;
        }

        public void PayToLeaveJail(int playerId)
        {
            PlayerState player = RequireJailTurn(playerId);
            if (State.Phase != TurnPhase.AwaitingJailChoice) throw new InvalidOperationException("Chưa đến bước chọn cách ra tù.");
            if (player.Cash < 200_000) throw new InvalidOperationException("Không đủ 200.000 để ra tù.");
            player.Cash -= 200_000;
            player.IsJailed = false;
            player.JailTurnsStarted = 0;
            State.Phase = TurnPhase.AwaitingRoll;
            State.Revision++;
        }

        public void ReleaseFromJailWithCard(int playerId)
        {
            PlayerState player = RequireJailTurn(playerId);
            if (State.Phase != TurnPhase.AwaitingJailChoice) throw new InvalidOperationException("Chưa đến bước chọn cách ra tù.");
            if (!player.HasHeldCard(8)) throw new InvalidOperationException("Người chơi không có thẻ Ra tù.");
            player.ConsumeHeldCard(8);
            player.IsJailed = false;
            player.JailTurnsStarted = 0;
            State.Phase = TurnPhase.AwaitingRoll;
            State.Revision++;
        }

        private PlayerState RequireJailTurn(int playerId)
        {
            EnsureRunning();
            EnsureCurrentPlayer(playerId);
            PlayerState player = GetActivePlayer(playerId);
            if (!player.IsJailed) throw new InvalidOperationException("Người chơi không ở tù.");
            return player;
        }
    }
}
