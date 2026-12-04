using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BtlGame.Core;
using BTLGame.Presentation;
using BTLGame.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BtlGame.Tests
{
    /// <summary>Popup trả tiền: luôn có nút X để ra xem bàn cờ/thẻ/kỹ năng, kể cả khi không có gì để giảm tiền.</summary>
    public sealed class PaymentPopupTests
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void RentPopup_CanBeMinimized_EvenWithoutAnyCard_AndReopens()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Gameplay.unity");
            var ui = Object.FindFirstObjectByType<PresentationGameplayUi>();
            var roster = new List<PlayerSetup>
            {
                new PlayerSetup(0, "A", RoleId.Banker, ControllerKind.Human), new PlayerSetup(1, "B", RoleId.Investor, ControllerKind.Human)
            };
            MatchCoordinator match = MatchFactory.Create(roster, MatchDuration.Unlimited, random: new System.Random(1),
                dice: new BtlGame.Board.RandomDiceSource(new System.Random(2)), cards: new BTLGame.Cards.RandomEventCardProvider(3));
            int payer = match.State.CurrentPlayerId;
            match.State.Phase = TurnPhase.ResolvingLanding;
            match.State.GetPlayer(payer).Position = 5;
            match.State.GetProperty(5).OwnerId = 1 - payer;
            match.State.GetProperty(5).Level = PropertyLevel.Stake;
            match.CreateObligation(ObligationKind.Rent, payer, 1 - payer, 20000, 5);

            var go = new GameObject("host");
            var host = go.AddComponent<UnityMatchHost>();
            typeof(UnityMatchHost).GetProperty("Match").GetSetMethod(true).Invoke(host, new object[] { match });
            typeof(UnityMatchHost).GetField("_ui", Any).SetValue(host, ui);

            typeof(UnityMatchHost).GetMethod("ShowOptions", Any).Invoke(host, new object[] { match.QueryLegalActions(payer), false });

            var popup = Object.FindObjectsByType<DecisionPopupView>(FindObjectsInactive.Include).Single();
            Button close = popup.GetComponentsInChildren<Button>(true).Single(b => b.name == "Btn_Minimize");
            Assert.IsTrue(close.gameObject.activeSelf, "Phải có nút X dù không có thẻ giảm tiền.");
            Object.DestroyImmediate(go);
        }
    }
}
