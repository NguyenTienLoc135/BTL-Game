using System;
using System.Collections.Generic;

namespace BtlGame.Core
{
    /// <summary>Dữ liệu một ô: loại, tên, quốc gia, giá tham chiếu Nhà 3 hoặc giá bãi biển.</summary>
    public sealed class TileDefinition
    {
        public int Id { get; }
        public TileKind Kind { get; }
        public string Name { get; }
        public CountryId? Country { get; }
        public long ReferencePrice { get; }
        public long BeachPrice { get; }

        public TileDefinition(int id, TileKind kind, string name, CountryId? country = null,
            long referencePrice = 0, long beachPrice = 0)
        {
            Id = id;
            Kind = kind;
            Name = name;
            Country = country;
            ReferencePrice = referencePrice;
            BeachPrice = beachPrice;
        }
    }

    /// <summary>Bảng 32 ô cố định của bàn cờ (ID 0-31).</summary>
    public static class BoardCatalog
    {
        private static readonly TileDefinition[] Definitions =
        {
            new TileDefinition(0, TileKind.Start, "Xuất phát"),
            new TileDefinition(1, TileKind.City, "Hà Nội", CountryId.Vietnam, 100_000),
            new TileDefinition(2, TileKind.City, "Đà Nẵng", CountryId.Vietnam, 120_000),
            new TileDefinition(3, TileKind.City, "TP. Hồ Chí Minh", CountryId.Vietnam, 140_000),
            new TileDefinition(4, TileKind.Beach, "Bãi biển", beachPrice: 100_000),
            new TileDefinition(5, TileKind.City, "Kyoto", CountryId.Japan, 160_000),
            new TileDefinition(6, TileKind.City, "Osaka", CountryId.Japan, 180_000),
            new TileDefinition(7, TileKind.City, "Tokyo", CountryId.Japan, 200_000),
            new TileDefinition(8, TileKind.Jail, "Nhà tù"),
            new TileDefinition(9, TileKind.City, "Incheon", CountryId.Korea, 230_000),
            new TileDefinition(10, TileKind.City, "Busan", CountryId.Korea, 260_000),
            new TileDefinition(11, TileKind.City, "Seoul", CountryId.Korea, 290_000),
            new TileDefinition(12, TileKind.EventCard, "Thẻ sự kiện"),
            new TileDefinition(13, TileKind.City, "Lyon", CountryId.France, 330_000),
            new TileDefinition(14, TileKind.Beach, "Bãi biển", beachPrice: 130_000),
            new TileDefinition(15, TileKind.City, "Paris", CountryId.France, 370_000),
            new TileDefinition(16, TileKind.Festival, "Tổ chức sự kiện"),
            new TileDefinition(17, TileKind.City, "Milan", CountryId.Italy, 410_000),
            new TileDefinition(18, TileKind.Beach, "Bãi biển", beachPrice: 160_000),
            new TileDefinition(19, TileKind.City, "Rome", CountryId.Italy, 450_000),
            new TileDefinition(20, TileKind.EventCard, "Thẻ sự kiện"),
            new TileDefinition(21, TileKind.City, "Chicago", CountryId.Usa, 500_000),
            new TileDefinition(22, TileKind.City, "Los Angeles", CountryId.Usa, 550_000),
            new TileDefinition(23, TileKind.City, "New York", CountryId.Usa, 600_000),
            new TileDefinition(24, TileKind.Teleport, "Dịch chuyển"),
            new TileDefinition(25, TileKind.Beach, "Bãi biển", beachPrice: 190_000),
            new TileDefinition(26, TileKind.City, "Manchester", CountryId.UnitedKingdom, 650_000),
            new TileDefinition(27, TileKind.City, "London", CountryId.UnitedKingdom, 700_000),
            new TileDefinition(28, TileKind.EventCard, "Thẻ sự kiện"),
            new TileDefinition(29, TileKind.City, "Melbourne", CountryId.Australia, 750_000),
            new TileDefinition(30, TileKind.Tax, "Thuế"),
            new TileDefinition(31, TileKind.City, "Sydney", CountryId.Australia, 800_000)
        };

        private static readonly IReadOnlyList<TileDefinition> ReadOnlyDefinitions = Array.AsReadOnly(Definitions);
        public static IReadOnlyList<TileDefinition> Tiles => ReadOnlyDefinitions;
        public static TileDefinition Get(int tileId)
        {
            if (tileId < 0 || tileId >= Definitions.Length)
                throw new ArgumentOutOfRangeException(nameof(tileId));
            return Definitions[tileId];
        }
    }
}
