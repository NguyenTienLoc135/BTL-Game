#if UNITY_EDITOR
namespace BTLGame.EditorTools
{
    /// <summary>
    /// Nội dung mục "Về trò chơi" ở MainMenu: lời giới thiệu game theo giọng của một trang giới thiệu trò chơi,
    /// đúng theo docs/GAME_RULES.md. Sửa ở đây rồi chạy Tools > CoTyPhu > Build All Screens.
    /// </summary>
    internal static class AboutText
    {
        private static string H(string title) => "\n<color=#E0A100><size=36>● </size></color><color=#2B3A9E><size=36><b>" + title + "</b></size></color>\n";

        internal static string Body =>
            "<size=40><b>Cờ Tỷ Phú RPG</b></size>\n" +
            "<b>Tung xúc xắc, thâu tóm thành phố, trở thành tỷ phú!</b>\n\n" +
            "Bạn bắt đầu với 300.000đ và một nghề nghiệp. Đi vòng quanh thế giới thu nhỏ, mua đất, dựng nhà, xây khách sạn " +
            "và thu tiền thuê từ đối thủ. Tính toán khéo để giàu lên, nhưng chỉ một nước đi liều cũng có thể khiến bạn phá sản.\n" +

            H("Điểm nổi bật") +
            "• <b>Vòng quanh thế giới</b>: 20 thành phố của 8 quốc gia cùng 4 bãi biển.\n" +
            "• <b>Xây dựng đế chế</b>: từ Cọc, Nhà 1, Nhà 2, Nhà 3 đến Khách sạn, công trình mang màu của chủ.\n" +
            "• <b>6 nghề nghiệp</b>: mỗi nghề có nội tại, kỹ năng chủ động, tuyệt kỹ và cả điểm yếu riêng.\n" +
            "• <b>14 thẻ sự kiện</b>: tiền thưởng, động đất, cúp điện, lễ hội, vào tù và nhiều bất ngờ khác.\n" +
            "• <b>Mua lại</b> thành phố của đối thủ ngay khi bạn ghé thăm.\n" +

            H("Chọn phong cách của bạn") +
            "• <b>Nhà Đầu Tư</b>: săn giá hời, mua rẻ hơn người khác.\n" +
            "• <b>Doanh Nhân</b>: tiền thuê thu về cao hơn.\n" +
            "• <b>Kỹ Sư</b>: bậc thầy nâng cấp công trình.\n" +
            "• <b>Luật Sư</b>: né bớt thuế phạt và rủi ro.\n" +
            "• <b>Banker</b>: xoay vòng vốn bằng khoản vay và tiền lãi.\n" +
            "• <b>Nhà Chiến Lược</b>: biết trước thẻ, làm chủ xúc xắc.\n" +

            H("Đường đến chiến thắng") +
            "• Làm chủ trọn <b>3 quốc gia</b>.\n" +
            "• Sở hữu cả <b>4 bãi biển</b>.\n" +
            "• Là người duy nhất <b>chưa phá sản</b>.\n" +
            "• Giàu tiền mặt nhất khi <b>hết giờ</b>.\n" +

            H("Chơi theo cách bạn thích") +
            "• Đấu với máy hoặc cùng bạn bè trên một máy, tối đa 4 người.\n" +
            "• Trận 30, 45, 60 phút hoặc không giới hạn thời gian.\n\n" +
            "<size=22>Mô hình, giao diện và hiệu ứng âm thanh: Kenney (CC0) · Phông chữ: Be Vietnam Pro (SIL OFL)</size>\n";
    }
}
#endif
