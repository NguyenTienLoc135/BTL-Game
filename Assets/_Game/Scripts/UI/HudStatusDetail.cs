using System.Collections.Generic;

namespace BTLGame.UI
{
    /// <summary>Dữ liệu có cấu trúc cho màn "Thẻ &amp; trạng thái" (chỉ để hiển thị, không phải nguồn trạng thái).</summary>
    public sealed class HudStatusDetail
    {
        public string PlayerName { get; }
        public int RoleId { get; }
        public string RoleName { get; }
        public int TileId { get; }
        public string TileName { get; }
        public long CooldownRemaining { get; }
        public int CooldownTotal { get; }
        public bool UltimateUsed { get; }
        public IReadOnlyList<int> HeldCardIds { get; }
        public string Passive { get; }
        public string Active { get; }
        public string Ultimate { get; }
        public string Weakness { get; }
        public IReadOnlyList<string> Effects { get; }

        /// <summary>Thẻ giảm/miễn đang dùng được ngay lúc này (3 hoặc 4); 0 nếu không có.</summary>
        public int UsableCardId { get; private set; }

        public HudStatusDetail WithUsableCard(int cardId)
        {
            UsableCardId = cardId;
            return this;
        }

        public HudStatusDetail(string playerName, int roleId, string roleName, int tileId, string tileName, long cooldownRemaining,
            int cooldownTotal, bool ultimateUsed, IReadOnlyList<int> heldCardIds, string passive, string active, string ultimate,
            string weakness, IReadOnlyList<string> effects)
        {
            PlayerName = playerName ?? string.Empty;
            RoleId = roleId;
            RoleName = roleName ?? string.Empty;
            TileId = tileId;
            TileName = tileName ?? string.Empty;
            CooldownRemaining = cooldownRemaining;
            CooldownTotal = cooldownTotal;
            UltimateUsed = ultimateUsed;
            HeldCardIds = heldCardIds ?? new int[0];
            Passive = passive ?? string.Empty;
            Active = active ?? string.Empty;
            Ultimate = ultimate ?? string.Empty;
            Weakness = weakness ?? string.Empty;
            Effects = effects ?? new string[0];
        }
    }
}
