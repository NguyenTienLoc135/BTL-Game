using System;
using BtlGame.Board;
using BtlGame.Properties;
using BtlGame.Skills;


namespace BtlGame.Core
{
    /// <summary>
    /// Bộ điều phối trận: NƠI DUY NHẤT được sửa trạng thái trận (GameState). Giao diện và AI chỉ gửi lệnh vào đây.
    /// File này: khởi tạo và đọc trạng thái. Luật được chia theo các file Match*.cs.
    /// </summary>
    public sealed partial class MatchCoordinator
    {
        private const long StartTileReward = 200_000;
        private const long TeleportFee = 100_000;
        private long _nextObligationId = 1;
        private long _nextEffectId = 1;
        private readonly IDiceSource _diceSource;
        private readonly ICardActionProvider _cardProvider;

        public GameState State { get; }

        public MatchCoordinator(GameState state, IDiceSource diceSource = null, ICardActionProvider cardProvider = null)
        {
            State = state ?? throw new ArgumentNullException(nameof(state));
            _diceSource = diceSource ?? new RandomDiceSource();
            _cardProvider = cardProvider;
        }

        public GameSnapshot QuerySnapshot() => State.CreateSnapshot();

        public GameSnapshot QuerySnapshot(int playerId)
        {
            State.GetPlayer(playerId);
            return new GameSnapshot(State, playerId);
        }

        private PlayerState GetActivePlayer(int playerId)
        {
            PlayerState player = State.GetPlayer(playerId);
            if (player.Status != PlayerStatus.Active) throw new InvalidOperationException("Người chơi đã phá sản.");
            return player;
        }

        private void EnsureCurrentPlayer(int playerId)
        {
            if (State.CurrentPlayerId != playerId) throw new InvalidOperationException("Chưa đến lượt người chơi.");
        }

        private void EnsureRunning()
        {
            if (State.Status != MatchStatus.Running) throw new InvalidOperationException("Trận đã kết thúc.");
        }
    }
}
