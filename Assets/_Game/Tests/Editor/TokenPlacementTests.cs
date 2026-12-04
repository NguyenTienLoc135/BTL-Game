using System.Linq;
using BTLGame.Board;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BtlGame.Tests
{
    /// <summary>Quân đứng giữa ô, hơi tụt về phía đáy; nhiều quân cùng ô tách nhau và vẫn trong ô.</summary>
    public sealed class TokenPlacementTests
    {
        private static BoardView Board()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Gameplay.unity");
            return Object.FindFirstObjectByType<BoardView>();
        }

        private static Vector3 Position(int playerId)
            => Object.FindObjectsByType<PlayerTokenView>(FindObjectsInactive.Include).Single(t => t.PlayerId == playerId).transform.position;

        private static Vector3 Tile(int id)
            => Object.FindObjectsByType<BoardTileView>(FindObjectsInactive.Include).Single(t => t.TileId == id).transform.position;

        private static void Place(BoardView board, params int[] tiles)
            => board.ApplySnapshot(new BoardPresentationSnapshot(
                tiles.Select((tile, i) => new BoardPlayerVisualState(i, i, tile, true)).ToArray(),
                new BoardPropertyVisualState[0]));

        [Test]
        public void SingleToken_IsCentredAndSlightlyLower()
        {
            var board = Board();
            Place(board, 5, 20);
            foreach (var pair in new[] { (player: 0, tile: 5), (player: 1, tile: 20) })
            {
                Assert.AreEqual(Tile(pair.tile).x, Position(pair.player).x, 0.001f, "Giữa ô theo chiều ngang.");
                float down = Tile(pair.tile).z - Position(pair.player).z;
                Assert.That(down, Is.InRange(0.05f, 0.4f), "Hơi tụt xuống đáy nhưng không ra khỏi ô.");
            }
        }

        [Test]
        public void FlightFollowsTheRoute_InsteadOfCuttingAcross()
        {
            // Đi vòng hai cạnh vuông góc: giữa chặng phải ở góc, không phải trên đường chéo nối điểm đầu và cuối.
            var route = new[] { Vector3.zero, new Vector3(10f, 0f, 0f), new Vector3(10f, 0f, 10f) };
            Assert.AreEqual(Vector3.zero, BoardView.PointAlong(route, 0f));
            Assert.AreEqual(new Vector3(10f, 0f, 0f), BoardView.PointAlong(route, 0.5f));
            Assert.AreEqual(new Vector3(10f, 0f, 10f), BoardView.PointAlong(route, 1f));
        }

        [Test]
        public void OwnedTile_ShowsRent_AndHidesItWhenUnowned()
        {
            var board = Board();
            var tile = Object.FindObjectsByType<BoardTileView>(FindObjectsInactive.Include).Single(t => t.TileId == 5);
            var players = new[] { new BoardPlayerVisualState(0, 0, 1) };
            GameObject Badge() => (GameObject)new UnityEditor.SerializedObject(tile).FindProperty("_rentBadge").objectReferenceValue;

            board.ApplySnapshot(new BoardPresentationSnapshot(players,
                new[] { new BoardPropertyVisualState(5, 0, PropertyVisualLevel.House2, 32000) }));
            Assert.IsTrue(Badge().activeSelf);
            Assert.AreEqual("32.000đ", Badge().GetComponentInChildren<UnityEngine.UI.Text>().text);

            board.ApplySnapshot(new BoardPresentationSnapshot(players, new[] { new BoardPropertyVisualState(5, null, null) }));
            Assert.IsFalse(Badge().activeSelf);
        }

        [Test]
        public void EachRoleHasItsOwnCharacter_AndDuplicatesShareIt()
        {
            var board = Board();
            board.ApplySnapshot(new BoardPresentationSnapshot(
                new[]
                {
                    new BoardPlayerVisualState(0, 0, 1, true, 3), new BoardPlayerVisualState(1, 1, 2, true, 3),
                    new BoardPlayerVisualState(2, 2, 3, true, 5)
                }, new BoardPropertyVisualState[0]));
            string Shown(int playerId)
                => Object.FindObjectsByType<PlayerTokenView>(FindObjectsInactive.Include).Single(t => t.PlayerId == playerId)
                    .transform.Find("VisualRoot").Cast<Transform>().Single(m => m.gameObject.activeSelf).name;

            Assert.AreEqual(Shown(0), Shown(1), "Trùng nghề dùng cùng hình.");
            Assert.AreNotEqual(Shown(0), Shown(2));
            StringAssert.StartsWith("Role3_", Shown(0));
        }

        [Test]
        public void AllCharacters_HaveTheSameHeight()
        {
            var board = Board();
            Place(board, 1, 2, 3, 5);
            float[] heights = Object.FindObjectsByType<PlayerTokenView>(FindObjectsInactive.Include).Select(token =>
            {
                Renderer[] renderers = token.transform.Find("VisualRoot").GetComponentsInChildren<Renderer>(true);
                Bounds bounds = renderers[0].bounds;
                foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
                return bounds.size.y;
            }).ToArray();
            Assert.AreEqual(4, heights.Length);
            Assert.That(heights.Max() - heights.Min(), Is.LessThan(heights.Max() * 0.03f), string.Join(", ", heights));
        }

        [Test]
        public void SharedTile_TokensSeparateButStayInside()
        {
            var board = Board();
            Place(board, 11, 11, 11, 11);   // ô cạnh bên (hẹp theo chiều dọc: rộng 3 x cao 2)
            var all = Enumerable.Range(0, 4).Select(Position).ToArray();
            for (int i = 0; i < 4; i++)
            {
                Assert.That(Mathf.Abs(all[i].x - Tile(11).x), Is.LessThanOrEqualTo(0.5f));
                Assert.That(Mathf.Abs(all[i].z - Tile(11).z), Is.LessThanOrEqualTo(0.5f));
                for (int j = i + 1; j < 4; j++) Assert.That(Vector3.Distance(all[i], all[j]), Is.GreaterThan(0.4f));
            }
        }
    }
}
