using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BtlGame.AI;
using BtlGame.Characters;
using BtlGame.Properties;
using BTLGame.Board;
using BTLGame.Cards;
using BTLGame.UI;
using UnityEngine;
using UnityEngine.SceneManagement;


namespace BtlGame.Core
{
    /// <summary>Tạo trận từ lựa chọn ở MainMenu, chơi lại, về màn hình chính.</summary>
    public sealed partial class UnityMatchHost : MonoBehaviour
    {
        private static MatchSetupRequest _nextSetup;

        private static MatchSetupRequest _lastSetup;   // cấu hình trận đang/đã chơi, dùng cho "Chơi lại"

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSetup() { _nextSetup = null; _lastSetup = null; }

        /// <summary>
        /// Điểm vào cho màn thiết lập (bất kỳ giao diện nào): kiểm tra cấu hình bằng đúng luật Setup rồi xếp vào hàng đợi
        /// cho Scene Gameplay. Ném ArgumentException nếu cấu hình không hợp lệ (không chuyển Scene). Gọi LoadScene("Gameplay") sau đó.
        /// </summary>
        public static void QueueMatch(MatchSetupRequest request)
        {
            CreateMatch(request); // chỉ để kiểm tra; trận thật được tạo trong Gameplay
            _nextSetup = request;
        }

        public static MatchCoordinator CreateMatch(MatchSetupRequest request, int? seed = null)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (!Enum.IsDefined(typeof(MatchControllerMode), request.Mode) ||
                !Enum.IsDefined(typeof(MatchTimeLimit), request.TimeLimit) ||
                request.RoleIds.Count != request.PlayerCount)
                throw new ArgumentException("Cấu hình UI không hợp lệ.", nameof(request));
            var roster = new List<PlayerSetup>();
            for (int i = 0; i < request.PlayerCount; i++)
            {
                if (!Enum.TryParse(request.RoleIds[i], out RoleId role) || !Enum.IsDefined(typeof(RoleId), role) || role == RoleId.None)
                    throw new ArgumentException("Nghề không có trong RoleCatalog.", nameof(request));
                bool ai = request.Mode == MatchControllerMode.VersusAI && i > 0;
                // Chơi với Bot: ghế 0 là "Bạn", các ghế còn lại "Bot n". Chơi với người: "Người chơi n".
                string name = ai ? "Máy " + i : request.Mode == MatchControllerMode.VersusAI ? "Bạn" : "Người chơi " + (i + 1);
                roster.Add(new PlayerSetup(i, name, role, ai ? ControllerKind.AI : ControllerKind.Human));
            }
            MatchDuration duration = request.TimeLimit switch
            {
                MatchTimeLimit.Minutes30 => MatchDuration.Minutes30,
                MatchTimeLimit.Minutes45 => MatchDuration.Minutes45,
                MatchTimeLimit.Minutes60 => MatchDuration.Minutes60,
                _ => MatchDuration.Unlimited
            };
            var random = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
            return MatchFactory.Create(roster, duration, random: random,
                dice: new BtlGame.Board.RandomDiceSource(new System.Random(random.Next())),
                cards: new RandomEventCardProvider(random.Next()));
        }

        // "Chơi lại": dựng lại đúng cấu hình trận vừa chơi (cùng chế độ, số người, nghề, thời gian) rồi nạp lại Scene Gameplay.
        private void OnRestartRequested()
        {
            if (_lastSetup == null) { SceneManager.LoadScene("MainMenu"); return; }
            QueueMatch(_lastSetup);
            SceneManager.LoadScene("Gameplay");
        }

        private void OnMenuRequested() => SceneManager.LoadScene("MainMenu");
    }
}
