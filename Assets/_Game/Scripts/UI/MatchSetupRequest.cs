using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BTLGame.UI
{
    /// <summary>Chế độ chơi: đấu với máy hoặc nhiều người trên một máy.</summary>
    public enum MatchControllerMode { VersusAI, LocalHotSeat }

    /// <summary>Thời gian trận người chơi chọn.</summary>
    public enum MatchTimeLimit { Minutes30, Minutes45, Minutes60, Unlimited }

    /// <summary>Cấu hình trận người chơi đã chọn, gửi cho host để tạo trận.</summary>
    public sealed class MatchSetupRequest
    {
        public MatchControllerMode Mode { get; }
        public int PlayerCount { get; }
        public MatchTimeLimit TimeLimit { get; }
        public IReadOnlyList<string> RoleIds { get; }

        public MatchSetupRequest(MatchControllerMode mode, int playerCount,
            MatchTimeLimit timeLimit, IReadOnlyList<string> roleIds)
        {
            Mode = mode;
            PlayerCount = playerCount;
            TimeLimit = timeLimit;
            RoleIds = new ReadOnlyCollection<string>(new List<string>(roleIds));
        }
    }
}
