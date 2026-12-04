using System;
using System.Collections.Generic;

namespace BTLGame.UI
{
    public enum DecisionPromptKind
    {
        Property,
        Rent,
        Tax,
        Liquidation,
        Jail,
        EventCard,
        EventCardTargetSelection,
        TargetSelection,
        Result,
        General
    }

    /// <summary>Id lựa chọn do giao diện tự xử lý (không gửi về host/Core).</summary>
    public static class DecisionOptionIds
    {
        /// <summary>Nút X của popup cho phép tạm ẩn (xem bàn cờ, kỹ năng...); quyết định vẫn chờ.</summary>
        public const string Minimize = "ui.minimize";

        /// <summary>Nhãn nút chính của HUD khi màn ở tù đang ẩn: bấm để mở lại.</summary>
        public const string ReopenJailLabel = "CHỌN RA TÙ";

        /// <summary>Nhãn nút chính của HUD khi màn thanh lý đang ẩn.</summary>
        public const string ReopenSaleLabel = "CHỌN BÁN NHÀ";

        /// <summary>Nhãn nút chính của HUD khi popup thanh toán đang ẩn.</summary>
        public const string ReopenPaymentLabel = "THANH TOÁN";
    }

    /// <summary>Một lựa chọn trên popup: mã, nhãn, có bấm được không.</summary>
    public readonly struct DecisionOption
    {
        public string Id { get; }
        public string Label { get; }
        public bool IsLegal { get; }
        public string DisabledReason { get; }

        public DecisionOption(string id, string label, bool isLegal = true, string disabledReason = null)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Label = label ?? string.Empty;
            IsLegal = isLegal;
            DisabledReason = disabledReason ?? string.Empty;
        }
    }

    /// <summary>Nội dung một popup quyết định do host tạo từ danh sách hành động hợp lệ.</summary>
    public sealed class DecisionPrompt
    {
        public long DecisionId { get; }
        public int ActorId { get; }
        public long ExpectedRevision { get; }
        public long ActionId { get; }
        public DecisionPromptKind Kind { get; }
        public string ContextId { get; }
        public string Title { get; }
        public string Message { get; }
        public IReadOnlyList<DecisionOption> Options { get; }
        public bool CanMinimize { get; }
        /// <summary>Popup gọn (khung nhỏ, đặt thấp) cho việc đơn giản như thanh toán, để không che bàn cờ.</summary>
        public bool Compact { get; }

        public DecisionPrompt(long decisionId, int actorId, long expectedRevision,
            DecisionPromptKind kind, string title, string message, IReadOnlyList<DecisionOption> options,
            long actionId = 0, string contextId = null, bool canMinimize = false,
            bool compact = false)
        {
            if (decisionId <= 0) throw new ArgumentOutOfRangeException(nameof(decisionId));
            if (actorId < 0) throw new ArgumentOutOfRangeException(nameof(actorId));
            if (expectedRevision < 0) throw new ArgumentOutOfRangeException(nameof(expectedRevision));
            DecisionId = decisionId;
            ActorId = actorId;
            ExpectedRevision = expectedRevision;
            ActionId = actionId;
            Kind = kind;
            ContextId = contextId ?? string.Empty;
            Title = title ?? string.Empty;
            Message = message ?? string.Empty;
            Options = options ?? throw new ArgumentNullException(nameof(options));
            CanMinimize = canMinimize;
            Compact = compact;
        }
    }

    /// <summary>Lựa chọn người chơi vừa bấm, gửi ngược về host.</summary>
    public readonly struct DecisionSubmission
    {
        public long DecisionId { get; }
        public int ActorId { get; }
        public long ExpectedRevision { get; }
        public long ActionId { get; }
        public DecisionPromptKind Kind { get; }
        public string ContextId { get; }
        public string OptionId { get; }

        public DecisionSubmission(long decisionId, int actorId, long expectedRevision,
            long actionId, DecisionPromptKind kind, string contextId, string optionId)
        {
            DecisionId = decisionId;
            ActorId = actorId;
            ExpectedRevision = expectedRevision;
            ActionId = actionId;
            Kind = kind;
            ContextId = contextId ?? string.Empty;
            OptionId = optionId ?? string.Empty;
        }
    }
}
