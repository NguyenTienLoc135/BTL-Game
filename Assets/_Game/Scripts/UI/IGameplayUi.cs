using System;
using BTLGame.Cards;

namespace BTLGame.UI
{
    /// <summary>Giao diện cho biết người chơi đang mở một màn xem (tài sản, trạng thái, tạm dừng...).</summary>
    public interface IPanelViewingState
    {
        bool IsViewingPanel { get; }
    }

    /// <summary>
    /// Hợp đồng giữa UnityMatchHost (Core) và giao diện trận đấu; bản cài đặt đang dùng là PresentationGameplayUi.
    /// Host chỉ biết interface này nên đổi giao diện không phải sửa luật.
    /// </summary>
    public interface IGameplayUi
    {
        event Action<GameplayUiAction> ActionRequested;
        event Action<DecisionSubmission> DecisionRequested;

        void Render(GameHUDSnapshot snapshot);
        void SetRollLabel(string label);
        void ShowDecision(DecisionPrompt prompt);
        void ShowCard(EventCardId id, DecisionPrompt prompt);

        /// <summary>Đóng popup quyết định có id này; trả về false nếu không còn popup tương ứng.</summary>
        bool CompleteDecision(long decisionId);
    }
}
