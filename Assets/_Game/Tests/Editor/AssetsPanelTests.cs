using System.Linq;
using BTLGame.Presentation;
using BTLGame.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BtlGame.Tests
{
    /// <summary>Màn Tài sản: liệt kê đủ thứ đang sở hữu (kể cả Cọc và bãi biển), xem được của từng người, chỉ bán của người đang quyết định.</summary>
    public sealed class AssetsPanelTests
    {
        [Test]
        public void GameplayUi_ReportsOpenPanel_SoTheTurnDoesNotEndUnderIt()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Gameplay.unity");
            var ui = Object.FindFirstObjectByType<PresentationGameplayUi>();
            Assert.IsFalse(ui.IsViewingPanel);
            Object.FindObjectsByType<UiPopup>(FindObjectsInactive.Include).Single(p => p.name == "Popup_Assets").Open();
            Assert.IsTrue(ui.IsViewingPanel);
        }

        [Test]
        public void AssetsPanel_ListsEverythingOwned_AndOnlySellsForActor()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Gameplay.unity");
            var view = Object.FindObjectsByType<AssetsPanelView>(FindObjectsInactive.Include).Single();
            var players = new[]
            {
                new HudPlayerInfo(0, 0, "Bạn", 37200, "Nhà Đầu Tư", false),
                new HudPlayerInfo(1, 1, "Máy 1", 58000, "Doanh Nhân", false)
            };
            var snapshot = new GameHUDSnapshot(0, 1, "Bạn", 37200, false, false, true)
                .WithDetails(players, 0, 1, null, null, null, false)
                .WithAssets(new[]
                {
                    new HudAsset(5, 0, "Kyoto", false, 4, 1, 160000),
                    new HudAsset(1, 0, "Hà Nội", false, 1, 0, 40000),
                    new HudAsset(4, 0, "Bãi biển", true, 0, -1, 100000),
                    new HudAsset(6, 1, "Osaka", false, 2, 1, 108000)
                });

            view.Show(snapshot);
            string[] names = view.GetComponentsInChildren<Text>(true)
                .Where(t => t.name == "Name" && t.transform.parent.gameObject.activeSelf && (t.transform.parent.name.StartsWith("City") || t.transform.parent.name.StartsWith("Beach")))
                .Select(t => t.text).ToArray();
            CollectionAssert.AreEqual(new[] { "Hà Nội", "Kyoto", "Bãi biển (ô 4)" }, names);
            Assert.IsTrue(view.GetComponentsInChildren<Text>(true).Any(t => t.text == "Cọc"));
            Button sell = view.GetComponentsInChildren<Button>(true).Single(b => b.name == "Btn_Sell");
            Assert.IsTrue(sell.interactable);

            view.ViewRow(1);
            Assert.AreEqual(1, view.ViewedPlayerId);
            Assert.IsFalse(sell.interactable, "Không bán được tài sản của người khác.");
        }
    }
}
