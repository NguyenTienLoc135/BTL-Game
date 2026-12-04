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
    /// <summary>Màn chọn cách ra tù.</summary>
    public sealed partial class UnityMatchHost : MonoBehaviour
    {
        private bool _jailMinimized;   // người chơi tạm ẩn màn ở tù để xem bàn cờ/kỹ năng

        /// <summary>Đúng 3 cách ra tù, luôn hiện đủ và bật/tắt theo điều kiện (GAME_RULES). Kỹ năng dùng qua nút HUD.</summary>
        internal static List<DecisionOption> JailOptions(IReadOnlyList<LegalAction> actions, IDictionary<string, LegalAction> offered)
        {
            var options = new List<DecisionOption>();
            void Add(GameActionKind kind, string label, string disabledLabel)
            {
                LegalAction action = actions.FirstOrDefault(a => a.Kind == kind);
                string key = kind.ToString();
                if (action != null) offered[key] = action;
                options.Add(new DecisionOption(key, action != null ? label : disabledLabel, action != null));
            }

            Add(GameActionKind.JailRoll, "Tung xúc xắc thử ra tù (miễn phí)", "Tung xúc xắc thử ra tù");
            Add(GameActionKind.JailPay, "Trả 200.000đ để ra tù", "Trả 200.000đ để ra tù (không đủ tiền)");
            Add(GameActionKind.JailCard, "Dùng thẻ Ra tù", "Dùng thẻ Ra tù (bạn chưa có thẻ)");
            return options;
        }

        private void ShowJailChoice(IReadOnlyList<LegalAction> actions)
        {
            GameSnapshot snapshot = Match.QuerySnapshot();
            int actor = actions[0].ActorId;
            PlayerSnapshot player = snapshot.Players.First(p => p.Id == actor);
            _offered.Clear();
            List<DecisionOption> options = JailOptions(actions, _offered);
            string message = player.DisplayName + " — " + RoleCatalog.Get(player.Role).DisplayName + " · Tiền mặt: " + Money(player.Cash) +
                "\nTung: ra đôi thì thoát tù và đi luôn, không đôi thì ở lại" +
                (player.JailTurnsStarted >= 3 ? " và phải trả 200.000đ (lượt tù cuối)." : ".") +
                "\nTrả tiền hoặc dùng thẻ: thoát ngay rồi tung xúc xắc đi như thường." +
                "\nBấm X để xem bàn cờ, kỹ năng, thẻ; bấm \"" + DecisionOptionIds.ReopenJailLabel + "\" để quay lại.";
            if (snapshot.ActiveEffects.Any(e => e.Kind == EffectKind.PurchaseDiscount && e.SourcePlayerId == actor))
                message += "\nBạn đang có phiếu giảm 15% cho lần mua tiếp theo.";
            _localChoicePaused = false;
            _popupId = ++_nextPopupId;
            _ui.ShowDecision(new DecisionPrompt(_popupId, actor, snapshot.Revision, DecisionPromptKind.Jail,
                "Bạn đang ở tù — lượt " + player.JailTurnsStarted + "/3", message, options, snapshot.CurrentActionId,
                canMinimize: true));
        }
    }
}
