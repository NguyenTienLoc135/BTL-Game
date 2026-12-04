using System;
using System.Collections.Generic;

namespace BTLGame.UI
{
    /// <summary>Một tài sản có thể bán cho ngân hàng khi thiếu tiền: ô, tên, cấp và số tiền nhận lại.</summary>
    public readonly struct LiquidationItem
    {
        public int TileId { get; }
        public string Name { get; }
        public string Level { get; }
        public long Value { get; }

        public LiquidationItem(int tileId, string name, string level, long value)
        {
            TileId = tileId;
            Name = name ?? string.Empty;
            Level = level ?? string.Empty;
            Value = value;
        }
    }

    /// <summary>Màn thanh lý: tích chọn nhiều tài sản, xem tổng tiền so với khoản phải trả. View chỉ phát ý định cho host.</summary>
    public interface ILiquidationUi
    {
        /// <summary>Các ô cần bán, theo đúng thứ tự bán.</summary>
        event Action<IReadOnlyList<int>> LiquidationConfirmed;

        /// <summary>Bấm X: tạm ẩn để xem bàn cờ; nghĩa vụ vẫn chờ, host mở lại khi được yêu cầu.</summary>
        event Action LiquidationMinimized;

        void ShowLiquidation(string header, long cash, long due, IReadOnlyList<LiquidationItem> items);
        void HideLiquidation();
    }
}
