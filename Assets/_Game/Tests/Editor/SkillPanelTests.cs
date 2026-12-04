using System.Linq;
using BTLGame.Presentation;
using BTLGame.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BtlGame.Tests
{
    /// <summary>Màn chọn kỹ năng: chọn sẵn kỹ năng dùng được, không chọn được kỹ năng đang khóa, không có nút Quay lại.</summary>
    public sealed class SkillPanelTests
    {
        private static SkillPanelView Open()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Gameplay.unity");
            return Object.FindObjectsByType<SkillPanelView>(FindObjectsInactive.Include).Single();
        }

        [Test]
        public void SkillPanel_PreselectsUsableSkill_AndIgnoresLockedOne()
        {
            var view = Open();
            int confirmed = -1;
            bool cancelled = false;
            view.SkillConfirmed += slot => confirmed = slot;
            view.SkillCancelled += () => cancelled = true;

            view.ShowSkills("Nhà Đầu Tư", new SkillChoiceInfo("Mô tả chủ động", "Còn 3 lượt hồi", false),
                new SkillChoiceInfo("Mô tả tuyệt kỹ", "Sẵn sàng", true));
            Assert.AreEqual(1, view.SelectedIndex, "Chọn sẵn kỹ năng dùng được.");
            view.Select(0);
            Assert.AreEqual(1, view.SelectedIndex, "Kỹ năng đang hồi không chọn được.");
            Assert.IsFalse(view.GetComponentsInChildren<Button>(true).Any(b => b.GetComponentInChildren<Text>(true)?.text == "Quay lại"));

            view.Confirm();
            Assert.AreEqual(1, confirmed);
            Assert.IsFalse(cancelled);
        }

        [Test]
        public void SkillPanel_SkipChoice_Cancels()
        {
            var view = Open();
            int confirmed = -1;
            bool cancelled = false;
            view.SkillConfirmed += slot => confirmed = slot;
            view.SkillCancelled += () => cancelled = true;

            view.ShowSkills("Banker", new SkillChoiceInfo("a", "Sẵn sàng", true), new SkillChoiceInfo("b", "Đã dùng", false));
            view.Select(2);
            view.Confirm();
            Assert.IsTrue(cancelled);
            Assert.AreEqual(-1, confirmed);
        }
    }
}
