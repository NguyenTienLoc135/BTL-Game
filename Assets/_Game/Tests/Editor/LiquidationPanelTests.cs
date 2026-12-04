using System.Collections.Generic;
using System.Linq;
using BTLGame.Presentation;
using BTLGame.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BtlGame.Tests
{
    /// <summary>Màn thanh lý: cộng tiền theo ô tích, chỉ cho bán khi đủ trả (hoặc đã chọn hết), không bán dư.</summary>
    public sealed class LiquidationPanelTests
    {
        private static readonly LiquidationItem[] Items =
        {
            new LiquidationItem(1, "Hà Nội", "Cọc", 20000),
            new LiquidationItem(5, "Kyoto", "Nhà 3", 80000),
            new LiquidationItem(4, "Bãi biển", "Bãi biển", 50000)
        };

        [Test]
        public void Plan_SellsLargestFirst_AndStopsWhenEnough()
        {
            CollectionAssert.AreEqual(new[] { 5 }, LiquidationPanelView.Plan(10000, 90000, Items));
            CollectionAssert.AreEqual(new[] { 5, 4 }, LiquidationPanelView.Plan(0, 100000, Items));
            CollectionAssert.AreEqual(new[] { 5, 4, 1 }, LiquidationPanelView.Plan(0, 500000, Items));
        }

        [Test]
        public void Panel_EnablesSaleOnlyWhenSelectionCoversTheDebt()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Gameplay.unity");
            var view = Object.FindObjectsByType<LiquidationPanelView>(FindObjectsInactive.Include).Single();
            Button confirm = view.GetComponentsInChildren<Button>(true).Single(b => b.name == "Btn_Liquidate");
            IReadOnlyList<int> sold = null;
            view.LiquidationConfirmed += tiles => sold = tiles;

            view.ShowLiquidation("Phải trả", 10000, 100000, Items);
            Assert.IsFalse(confirm.interactable);
            view.Toggle(0);
            Assert.IsFalse(confirm.interactable, "30.000 chưa đủ 100.000.");
            view.Toggle(1);
            Assert.IsTrue(confirm.interactable);
            view.Confirm();
            CollectionAssert.AreEqual(new[] { 5, 1 }, sold);

            // Ẩn rồi mở lại cùng khoản phải trả: các ô đã tích còn nguyên.
            bool hidden = false;
            view.LiquidationMinimized += () => hidden = true;
            view.GetComponentsInChildren<Button>(true).Single(b => b.name == "Btn_LiquidationMinimize").onClick.Invoke();
            Assert.IsTrue(hidden);
            view.HideLiquidation();
            view.ShowLiquidation("Phải trả", 10000, 100000, Items);
            Assert.IsTrue(confirm.interactable);

            view.ShowLiquidation("Phải trả", 0, 900000, Items);
            view.Toggle(0);
            view.Toggle(1);
            Assert.IsFalse(confirm.interactable);
            view.Toggle(2);
            Assert.IsTrue(confirm.interactable, "Chọn hết mà vẫn thiếu thì được bán hết để xử lý phá sản.");
        }
    }
}
