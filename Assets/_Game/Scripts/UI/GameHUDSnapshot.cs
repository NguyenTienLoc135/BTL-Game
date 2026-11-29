using System.Collections.Generic;

namespace BTLGame.UI
{
    /// <summary>Immutable values for presentation; this type never owns gameplay state.</summary>
    public sealed class GameHUDSnapshot
    {
        public int ActorId { get; }
        public long Revision { get; }
        public string PlayerName { get; }
        public long Cash { get; }
        public bool CanRoll { get; }
        public bool CanUseActiveSkill { get; }
        public bool CanSell { get; }

        // Dữ liệu có cấu trúc cho HUD mới (danh sách người chơi, đồng hồ, vòng, xúc xắc). Host điền qua WithDetails.
        // Tất cả chỉ là bản chụp để hiển thị, không phải nguồn trạng thái.
        public IReadOnlyList<HudPlayerInfo> Players { get; private set; } = new HudPlayerInfo[0];
        public int CurrentPlayerId { get; private set; } = -1;
        public long Round { get; private set; } = 1;

        /// <summary>Số giây còn lại; null = vô hạn.</summary>
        public long? ClockSeconds { get; private set; }
        public int? Die1 { get; private set; }
        public int? Die2 { get; private set; }
        public bool MatchFinished { get; private set; }

        /// <summary>Người đã tung cặp xúc xắc đang hiển thị (cùng với Die1/Die2 giữ nguyên qua các lượt) — để nhận biết một lần tung MỚI.</summary>
        public int? DiceRollerId { get; private set; }

        /// <summary>Các ô đang có chủ (chỉ đọc) — dùng để hiển thị hiệu ứng độc quyền, không tính luật.</summary>
        public IReadOnlyList<HudProperty> Properties { get; private set; } = new HudProperty[0];

        /// <summary>Chi tiết cho màn "Thẻ & trạng thái" (null nếu host không cung cấp).</summary>
        public HudStatusDetail StatusDetail { get; private set; }

        /// <summary>Mọi bất động sản đang có chủ, cho màn "Tài sản".</summary>
        public IReadOnlyList<HudAsset> Assets { get; private set; } = new HudAsset[0];

        public GameHUDSnapshot WithAssets(IReadOnlyList<HudAsset> assets)
        {
            Assets = assets ?? new HudAsset[0];
            return this;
        }

        public GameHUDSnapshot WithStatus(HudStatusDetail detail)
        {
            StatusDetail = detail;
            return this;
        }

        public GameHUDSnapshot WithDetails(IReadOnlyList<HudPlayerInfo> players, int currentPlayerId, long round,
            long? clockSeconds, int? die1, int? die2, bool matchFinished, IReadOnlyList<HudProperty> properties = null, int? diceRollerId = null)
        {
            Properties = properties ?? new HudProperty[0];
            DiceRollerId = diceRollerId;
            Players = players ?? new HudPlayerInfo[0];
            CurrentPlayerId = currentPlayerId;
            Round = round;
            ClockSeconds = clockSeconds;
            Die1 = die1;
            Die2 = die2;
            MatchFinished = matchFinished;
            return this;
        }

        public GameHUDSnapshot(int actorId, long revision, string playerName, long cash,
            bool canRoll, bool canUseActiveSkill, bool canSell)
        {
            ActorId = actorId;
            Revision = revision;
            PlayerName = playerName ?? string.Empty;
            Cash = cash;
            CanRoll = canRoll;
            CanUseActiveSkill = canUseActiveSkill;
            CanSell = canSell;
        }
    }

    /// <summary>Một dòng người chơi trên HUD: ghế, tên, tiền mặt, nghề, phá sản hay chưa.</summary>
    public readonly struct HudPlayerInfo
    {
        public int Id { get; }
        public int Seat { get; }
        public string Name { get; }
        public long Cash { get; }
        public string RoleName { get; }
        public bool Bankrupt { get; }

        public HudPlayerInfo(int id, int seat, string name, long cash, string roleName, bool bankrupt)
        {
            Id = id;
            Seat = seat;
            Name = name ?? string.Empty;
            Cash = cash;
            RoleName = roleName ?? string.Empty;
            Bankrupt = bankrupt;
        }
    }

    /// <summary>Một ô đã có chủ: id ô và id người sở hữu.</summary>
    public readonly struct HudProperty
    {
        public int TileId { get; }
        public int OwnerId { get; }

        public HudProperty(int tileId, int ownerId)
        {
            TileId = tileId;
            OwnerId = ownerId;
        }
    }

    /// <summary>Một bất động sản đang sở hữu. Level: 1 Cọc … 5 Khách sạn (0 với bãi biển); Country theo CountryId (-1 nếu không có).</summary>
    public readonly struct HudAsset
    {
        public int TileId { get; }
        public int OwnerId { get; }
        public string Name { get; }
        public bool IsBeach { get; }
        public int Level { get; }
        public int Country { get; }
        public long Price { get; }

        public HudAsset(int tileId, int ownerId, string name, bool isBeach, int level, int country, long price)
        {
            TileId = tileId;
            OwnerId = ownerId;
            Name = name ?? string.Empty;
            IsBeach = isBeach;
            Level = level;
            Country = country;
            Price = price;
        }
    }

    public enum GameplayUiActionKind { Roll, UseActiveSkill, OpenSellSelection, UseHeldCard }

    /// <summary>Nút người chơi bấm trên HUD.</summary>
    public readonly struct GameplayUiAction
    {
        public GameplayUiActionKind Kind { get; }
        public int ActorId { get; }
        public long ExpectedRevision { get; }
        public string TargetId { get; }

        public GameplayUiAction(GameplayUiActionKind kind, int actorId, long expectedRevision, string targetId = null)
        {
            Kind = kind;
            ActorId = actorId;
            ExpectedRevision = expectedRevision;
            TargetId = targetId ?? string.Empty;
        }
    }
}
