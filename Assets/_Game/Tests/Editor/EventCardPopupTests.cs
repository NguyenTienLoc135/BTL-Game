using System.Linq;
using BTLGame.Cards;
using BTLGame.Presentation;
using BTLGame.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BtlGame.Tests
{
    /// <summary>Màn thẻ sự kiện: người chơi có nút chọn, bot chỉ xem; đủ chi tiết cho cả 14 thẻ.</summary>
    public sealed class EventCardPopupTests
    {
        [Test]
        public void CardPopup_HumanGetsButton_BotOnlySeesChoice()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Gameplay.unity");
            var view = Object.FindObjectsByType<EventCardPopupView>(FindObjectsInactive.Include).Single();
            Button main = view.GetComponentsInChildren<Button>(true).Single(b => b.name == "Btn_CardMain");
            Button close = view.GetComponentsInChildren<Button>(true).Single(b => b.name == "Btn_CardClose");

            view.Show(new DecisionPrompt(1, 0, 0, DecisionPromptKind.EventCard, "t", "m",
                new[] { new DecisionOption("a", "Nhận thẻ") }), (EventCardId)4, "Giảm tiền thuê", "Giảm 50%.", "Bạn", 1000);
            Assert.IsTrue(main.gameObject.activeSelf);
            Assert.IsFalse(close.gameObject.activeSelf);

            view.Show(new DecisionPrompt(2, 1, 0, DecisionPromptKind.EventCard, "t", "Bot 1 chọn: Nhận thẻ", new DecisionOption[0],
                canMinimize: true), (EventCardId)4, "Giảm tiền thuê", "Giảm 50%.", "Bot 1", 1000);
            Assert.IsFalse(main.gameObject.activeSelf);
            Assert.IsTrue(close.gameObject.activeSelf);
            Assert.IsTrue(view.GetComponentsInChildren<Text>().Any(t => t.text == "Bot 1 chọn: Nhận thẻ"));
        }

        [Test]
        public void CardDetails_ExistForAll14Cards()
        {
            for (int id = 1; id <= 14; id++) Assert.AreEqual(3, EventCardPopupView.Details((EventCardId)id).Length, "Thẻ " + id);
        }
    }
}
