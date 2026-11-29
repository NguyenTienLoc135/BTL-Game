using System.Linq;
using BTLGame.Presentation;
using BTLGame.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BtlGame.Tests
{
    /// <summary>Màn Thẻ và trạng thái: hiện đúng dữ liệu, chữ không bị cắt, các khối nằm trong bảng.</summary>
    public sealed class StatusPanelTests
    {
        [Test]
        public void UseCardButton_ShowsOnlyWhenACardIsUsable()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Gameplay.unity");
            var view = Object.FindObjectsByType<StatusPanelView>(FindObjectsInactive.Include).Single();
            var button = view.GetComponentsInChildren<Button>(true).Single(b => b.name == "Btn_UseCard");
            HudStatusDetail Detail() => new HudStatusDetail("Bạn", 1, "Nhà Đầu Tư", 0, "Xuất phát", 0, 5, false, new[] { 4 },
                "a", "b", "c", "d", new string[0]);

            view.Show(Detail());
            Assert.IsFalse(button.gameObject.activeSelf);

            bool requested = false;
            view.UseCardRequested += () => requested = true;
            view.Show(Detail().WithUsableCard(4));
            Assert.IsTrue(button.gameObject.activeSelf);
            button.onClick.Invoke();
            Assert.IsTrue(requested);
        }

        [Test]
        public void HeldProtectionCard_SaysItWorksByItself()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Gameplay.unity");
            var view = Object.FindObjectsByType<StatusPanelView>(FindObjectsInactive.Include).Single();
            view.Show(new HudStatusDetail("Bạn", 1, "Nhà Đầu Tư", 16, "Tổ chức sự kiện", 0, 5, false, new[] { 5 },
                "a", "b", "c", "d", new string[0]));
            var first = view.GetComponentsInChildren<Transform>(true).Single(x => x.name == "Slot0").Find("Name").GetComponent<Text>();
            Assert.AreEqual("Bảo vệ công trình\n(tự kích hoạt)", first.text);
        }

        [Test]
        public void SkillDescriptions_UseOneFontSize_AndFitForEveryRole()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Gameplay.unity");
            var view = Object.FindObjectsByType<StatusPanelView>(FindObjectsInactive.Include).Single();
            foreach (var role in BtlGame.Characters.RoleCatalog.All)
            {
                view.Show(new HudStatusDetail("Bạn", (int)role.Id, role.DisplayName, 0, "Xuất phát", 0, role.ActiveCooldownTurns, false,
                    new int[0], role.PassiveDescription, role.ActiveDescription, role.UltimateDescription, role.WeaknessDescription, new string[0]));
                Canvas.ForceUpdateCanvases();
                var bodies = view.GetComponentsInChildren<Text>(true).Where(t => t.name == "Body").ToArray();
                Assert.AreEqual(4, bodies.Length);
                foreach (var body in bodies)
                {
                    Assert.IsFalse(body.resizeTextForBestFit);
                    Assert.AreEqual(bodies[0].fontSize, body.fontSize);
                    var generator = new TextGenerator();
                    generator.Populate(body.text, body.GetGenerationSettings(body.rectTransform.rect.size));
                    Assert.GreaterOrEqual(generator.characterCountVisible, body.text.TrimEnd().Length, role.DisplayName + ": " + body.text);
                }
            }
        }

        [Test]
        public void StatusPanel_ShowsData_WithoutClippingOrOverflow()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Gameplay.unity");
            var view = Object.FindObjectsByType<StatusPanelView>(FindObjectsInactive.Include).Single();
            view.Show(new HudStatusDetail("Người chơi 2", 3, "Kỹ Sư", 6, "Osaka", 3, 7, false, new[] { 3, 8 },
                "Chi phí nâng cấp thường giảm 15%.",
                "Nâng miễn phí đúng một cấp thành phố mình sở hữu từ xa, kể cả Nhà 3 lên Khách sạn ngay cùng lần đến, tại điểm hành động hợp lệ.",
                "Một lần/trận: nâng thành phố mình từ xa thẳng Khách sạn, được ngay cùng lần đến; trả 50% chênh lệch giá niêm yết còn thiếu, không cộng Passive.",
                "Tiền thuê cơ bản giảm 10%.", new[] { "Đang ở tù — lượt 1/3", "Cúp điện tại Osaka (không thu thuê)" }));
            Canvas.ForceUpdateCanvases();

            // Thẻ đang giữ (3 và 8) phải nằm ở hai ô đầu, thẻ chưa có xếp sau.
            string[] slotNames = Enumerable.Range(0, 4).Select(i => view.GetComponentsInChildren<Transform>(true)
                .Single(x => x.name == "Slot" + i).Find("Name").GetComponent<Text>().text).ToArray();
            CollectionAssert.AreEqual(new[] { "Miễn thuế\n(dùng khi trả tiền)", "Ra tù\n(dùng khi ở tù)", "Giảm tiền thuê\n(chưa có)", "Bảo vệ công trình\n(chưa có)" }, slotNames);

            var texts = view.GetComponentsInChildren<Text>(true).Where(t => t.gameObject.activeInHierarchy && t.text.Length > 0).ToArray();
            Assert.That(texts.Any(t => t.text == "KỸ SƯ"), Is.True);
            Assert.That(texts.Any(t => t.text == "3 / 7 lượt"), Is.True);
            foreach (var text in texts.Where(t => t.name != "Title" || t.transform.parent.name != "Header"))
            {
                var generator = new TextGenerator();
                generator.Populate(text.text, text.GetGenerationSettings(text.rectTransform.rect.size));
                Assert.GreaterOrEqual(generator.characterCountVisible, text.text.TrimEnd().Length, "Chữ bị cắt: " + text.name + " = " + text.text);
            }
        }
    }
}
