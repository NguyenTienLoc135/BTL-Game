using System;

namespace BTLGame.UI
{
    /// <summary>Một kỹ năng trên màn chọn: mô tả, nhãn tình trạng và có dùng được ngay lúc này không.</summary>
    public readonly struct SkillChoiceInfo
    {
        public string Description { get; }
        public string Status { get; }
        public bool Usable { get; }

        public SkillChoiceInfo(string description, string status, bool usable)
        {
            Description = description ?? string.Empty;
            Status = status ?? string.Empty;
            Usable = usable;
        }
    }

    /// <summary>
    /// Màn "Chọn kỹ năng": chỉ phục vụ việc DÙNG kỹ năng (chủ động, tuyệt kỹ). Thông tin tra cứu đầy đủ (nội tại, điểm yếu,
    /// thẻ, hiệu ứng) nằm ở màn "Thẻ &amp; trạng thái" để không lặp lại. View chỉ phát ý định cho host.
    /// </summary>
    public interface ISkillPickerUi
    {
        /// <summary>0 = kỹ năng chủ động, 1 = tuyệt kỹ.</summary>
        event Action<int> SkillConfirmed;

        /// <summary>Đóng màn mà không dùng kỹ năng (nút X, bấm ngoài, hoặc chọn "Không sử dụng").</summary>
        event Action SkillCancelled;

        void ShowSkills(string roleName, SkillChoiceInfo active, SkillChoiceInfo ultimate);
    }
}
