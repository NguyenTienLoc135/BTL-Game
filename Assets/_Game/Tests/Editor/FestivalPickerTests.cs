using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BtlGame.Core;
using BTLGame.Presentation;
using BTLGame.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BtlGame.Tests
{
    /// <summary>Ô 16 Tổ chức sự kiện: chọn thành phố của mình ngay trên bàn (nhấp nhô), bấm vào là tổ chức lễ hội.</summary>
    public sealed class FestivalPickerTests
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void FestivalTile_PicksOwnCityOnTheBoard()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Gameplay.unity");
            var ui = Object.FindFirstObjectByType<PresentationGameplayUi>();
            var picker = Object.FindObjectsByType<TeleportPicker>(FindObjectsInactive.Include).Single();
            var roster = new List<PlayerSetup>
            {
                new PlayerSetup(0, "A", RoleId.Banker, ControllerKind.Human), new PlayerSetup(1, "B", RoleId.Lawyer, ControllerKind.Human)
            };
            MatchCoordinator match = MatchFactory.Create(roster, MatchDuration.Unlimited, random: new System.Random(1),
                dice: new BtlGame.Board.RandomDiceSource(new System.Random(2)), cards: new BTLGame.Cards.RandomEventCardProvider(3));
            int actor = match.State.CurrentPlayerId;
            match.State.Phase = TurnPhase.ResolvingLanding;
            match.State.LandingResolutionStarted = true;
            match.State.GetPlayer(actor).Position = 16;
            foreach (int city in new[] { 5, 9 })
            {
                match.State.GetProperty(city).OwnerId = actor;
                match.State.GetProperty(city).Level = PropertyLevel.Stake;
            }

            var go = new GameObject("host");
            var host = go.AddComponent<UnityMatchHost>();
            typeof(UnityMatchHost).GetProperty("Match").GetSetMethod(true).Invoke(host, new object[] { match });
            typeof(UnityMatchHost).GetField("_ui", Any).SetValue(host, ui);
            typeof(UnityMatchHost).GetField("_tilePicker", Any).SetValue(host, picker);
            typeof(UnityMatchHost).GetMethod("ShowOptions", Any).Invoke(host, new object[] { match.QueryLegalActions(actor), false });

            Assert.IsTrue(picker.IsPicking, "Phải chọn trên bàn, không phải popup danh sách.");
            var offered = (LegalAction[])typeof(UnityMatchHost).GetField("_picking", Any).GetValue(host);
            CollectionAssert.AreEquivalent(new[] { 5, 9 }, offered.Where(a => a.TargetTileId.HasValue).Select(a => a.TargetTileId.Value).ToArray());
            Assert.IsTrue(offered.Any(a => a.Kind == GameActionKind.SkipLanding), "Vẫn bỏ qua được.");

            picker.HideTilePicker();
            Object.DestroyImmediate(go);
        }
    }
}
