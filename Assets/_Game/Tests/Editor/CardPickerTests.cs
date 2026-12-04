using System.Linq;
using BTLGame.Board;
using BTLGame.Cards;
using BTLGame.Presentation;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BtlGame.Tests
{
    /// <summary>Thẻ gây hại: chọn mục tiêu trên bàn, kèm lá thẻ cho biết vừa rút gì; chỉ ô được phép mới chọn được.</summary>
    public sealed class CardPickerTests
    {
        [Test]
        public void HarmfulCard_ShowsCardInfo_AndOnlyTargetTilesAreSelectable()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Gameplay.unity");
            var picker = Object.FindObjectsByType<TeleportPicker>(FindObjectsInactive.Include).Single();
            var tiles = Object.FindObjectsByType<BoardTileView>(FindObjectsInactive.Include).ToDictionary(t => t.TileId);
            var texts = Object.FindObjectsByType<Text>(FindObjectsInactive.Include);

            picker.ShowCardPicker((EventCardId)13, new[] { 9, 17 }, new[] { "Cúp điện ở Incheon", "Cúp điện ở Milan" }, false);

            Assert.That(picker.IsPicking, Is.True);
            Assert.AreEqual(9, picker.TileAt(tiles[9].transform.position));
            Assert.AreEqual(17, picker.TileAt(tiles[17].transform.position));
            Assert.IsNull(picker.TileAt(tiles[10].transform.position), "Ô không phải mục tiêu thì không chọn được.");
            var title = texts.Single(t => t.name == "CardTitle");
            StringAssert.Contains("CÚP ĐIỆN", title.text);
            Assert.That(title.gameObject.activeInHierarchy, Is.True);
            Assert.IsNotEmpty(texts.Single(t => t.name == "CardText").text);

            picker.HideTilePicker();
            Assert.That(title.gameObject.activeInHierarchy, Is.False);
        }
    }
}
