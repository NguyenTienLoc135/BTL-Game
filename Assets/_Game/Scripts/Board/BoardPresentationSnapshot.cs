using System;
using System.Collections.Generic;

namespace BTLGame.Board
{
    /// <summary>Dữ liệu chỉ để vẽ một quân cờ: ai, ghế nào, đứng ô nào, có hiện không.</summary>
    public readonly struct BoardPlayerVisualState
    {
        public int PlayerId { get; }
        public int SeatIndex { get; }
        /// <summary>Số thứ tự nghề 1-6 (theo RoleId) để chọn hình nhân vật; 0 = không đổi hình.</summary>
        public int RoleNumber { get; }
        public int TileId { get; }
        public bool IsVisible { get; }

        public BoardPlayerVisualState(int playerId, int seatIndex, int tileId, bool isVisible = true, int roleNumber = 0)
        {
            PlayerId = playerId;
            SeatIndex = seatIndex;
            RoleNumber = roleNumber;
            TileId = tileId;
            IsVisible = isVisible;
        }
    }

    /// <summary>Dữ liệu chỉ để vẽ một ô đất: chủ sở hữu và cấp công trình.</summary>
    public readonly struct BoardPropertyVisualState
    {
        public int TileId { get; }
        public int? OwnerId { get; }
        public PropertyVisualLevel? Level { get; }

        /// <summary>Tiền thuê người khác phải trả khi dẫm vào lúc này; -1 nếu không hiện (chưa có chủ).</summary>
        public long Rent { get; }

        public BoardPropertyVisualState(int tileId, int? ownerId, PropertyVisualLevel? level, long rent = -1)
        {
            Rent = rent;
            TileId = tileId;
            OwnerId = ownerId;
            Level = level;
        }
    }

    /// <summary>Read-only presentation payload; it is not a second source of game state.</summary>
    public sealed class BoardPresentationSnapshot
    {
        public IReadOnlyList<BoardPlayerVisualState> Players { get; }
        public IReadOnlyList<BoardPropertyVisualState> Properties { get; }

        public BoardPresentationSnapshot(IReadOnlyList<BoardPlayerVisualState> players,
            IReadOnlyList<BoardPropertyVisualState> properties)
        {
            Players = players ?? throw new ArgumentNullException(nameof(players));
            Properties = properties ?? throw new ArgumentNullException(nameof(properties));
        }
    }

    /// <summary>Một lần di chuyển cần diễn hoạt: đường đi, có bay hay nhảy từng ô.</summary>
    public sealed class MovementPresentation
    {
        public int PlayerId { get; }
        public long ActionId { get; }
        public long LandingId { get; }
        public IReadOnlyList<int> Path { get; }

        /// <summary>true: bay thẳng một vòng cung tới ô cuối (dịch chuyển) thay vì nhảy từng ô.</summary>
        public bool Fly { get; }

        public MovementPresentation(int playerId, long actionId, long landingId, IReadOnlyList<int> path, bool fly = false)
        {
            PlayerId = playerId;
            ActionId = actionId;
            LandingId = landingId;
            Path = path ?? throw new ArgumentNullException(nameof(path));
            Fly = fly;
        }
    }
}
