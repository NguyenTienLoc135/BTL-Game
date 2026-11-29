using System;
using System.Collections.Generic;
using BTLGame.Cards;

namespace BTLGame.UI
{
    /// <summary>
    /// Chọn ô trực tiếp trên bàn cờ (dịch chuyển, thẻ gây hại): không popup che bàn, người chơi nhìn bàn rồi bấm vào ô.
    /// View chỉ phát ý định; host kiểm tra hợp lệ và gửi lệnh cho Core.
    /// </summary>
    public interface ITilePickerUi
    {
        event Action<int> TileChosen;
        event Action SkipRequested;
        event Action OtherActionsRequested;

        void ShowTilePicker(string message, IReadOnlyList<int> tileIds, bool canSkip, bool hasOtherActions);

        /// <summary>Như trên nhưng kèm "lá thẻ" cho biết vừa rút thẻ gì; targetLabels theo cùng thứ tự với tileIds.</summary>
        void ShowCardPicker(EventCardId card, IReadOnlyList<int> tileIds, IReadOnlyList<string> targetLabels, bool hasOtherActions);

        void HideTilePicker();
    }
}
