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
    /// <summary>Popup thẻ sự kiện chỉ xem khi máy rút thẻ, và báo thẻ có hiệu lực ngay.</summary>
    public sealed partial class UnityMatchHost : MonoBehaviour
    {
        private const float BotCardPopupSeconds = 4f;

        private float _botPopupUntil;       // > 0: đang chiếu popup chỉ xem (không nút) cho bot

        private AiController _botPending;   // bot sẽ thực hiện lựa chọn khi popup đóng

        private long _seenCardDraw;

        /// <summary>Chỉ báo khi bot đứng ô Thẻ sự kiện; các việc khác của bot không bật popup để đỡ rối mắt.</summary>
        private bool TryShowBotPopup(int actor, AiController ai)
        {
            GameSnapshot snapshot = Match.QuerySnapshot();
            if (!snapshot.PendingCardId.HasValue) return false;
            LegalAction choice = ai.Peek();
            if (choice == null || choice.Kind != GameActionKind.CardChoice) return false;

            PlayerSnapshot player = snapshot.Players.First(p => p.Id == actor);
            _botPending = ai;
            ShowBotPrompt(actor, DecisionPromptKind.EventCard, "Thẻ sự kiện", player.DisplayName + " chọn: " + choice.Label +
                (choice.Cost > 0 ? " — " + Money(choice.Cost) : ""), (EventCardId)snapshot.PendingCardId.Value);
            return true;
        }

        private void ShowBotPrompt(int actor, DecisionPromptKind kind, string title, string message, EventCardId card)
        {
            GameSnapshot snapshot = Match.QuerySnapshot();
            _offered.Clear();
            _localChoicePaused = true;   // Q20: popup quyết định tạm dừng đồng hồ cho cả bot
            _popupId = ++_nextPopupId;
            _botPopupUntil = Time.unscaledTime + BotCardPopupSeconds;
            var prompt = new DecisionPrompt(_popupId, actor, snapshot.Revision, kind, title, message, new DecisionOption[0],
                snapshot.CurrentActionId, canMinimize: true);
            _ui.ShowCard(card, prompt);
        }

        private void CloseBotPopup()
        {
            _ui.CompleteDecision(_popupId);
            _popupId = 0;
            _botPopupUntil = 0f;
            _localChoicePaused = false;
            AiController ai = _botPending;
            _botPending = null;
            ActionResult result = ai?.Step();
            _nextAiAt = Time.unscaledTime + 0.55f;
            if (result != null) HandleResult(result);
            else Refresh();
        }

        /// <summary>Thẻ 10 được Core xử lý ngay khi rút (không có lựa chọn) nên phải tự báo cho người chơi.</summary>
        private bool TryAnnounceInstantCard(GameSnapshot snapshot)
        {
            if (snapshot.CardDrawOrdinal <= _seenCardDraw) return false;
            _seenCardDraw = snapshot.CardDrawOrdinal;
            if (snapshot.LastDrawnCardId != (int)EventCardId.OpponentGift) return false;

            PlayerSnapshot player = snapshot.Players.First(p => p.Id == snapshot.CurrentPlayerId);
            string message = "Các đối thủ chuyển 100.000đ cho " + player.DisplayName + "." +
                (snapshot.PendingObligations.Count > 0 ? " Còn người thiếu tiền, đang chờ thanh toán." : "");
            if (_ais.ContainsKey(player.Id))
            {
                ShowBotPrompt(player.Id, DecisionPromptKind.EventCard, "Thẻ sự kiện", message, EventCardId.OpponentGift);
                return true;
            }

            _offered.Clear();
            _localChoicePaused = true;
            _popupId = ++_nextPopupId;
            _ui.ShowCard(EventCardId.OpponentGift, new DecisionPrompt(_popupId, player.Id, snapshot.Revision, DecisionPromptKind.EventCard,
                "Thẻ sự kiện", message, new[] { new DecisionOption("cancel", "Đã rõ") }, snapshot.CurrentActionId));
            return true;
        }
    }
}
