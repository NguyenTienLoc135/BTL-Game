using System.Collections.Generic;
using System.Linq;
using BtlGame.Core;
using BTLGame.Presentation;
using BTLGame.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BtlGame.Tests
{
    /// <summary>Màn ở tù: đúng ba cách ra tù (bật/tắt theo điều kiện) và có nút X để tạm ẩn.</summary>
    public sealed class JailChoiceTests
    {
        [Test]
        public void JailOptions_ShowsAllThreeWays_AndDisablesUnavailableOnes()
        {
            var offered = new Dictionary<string, LegalAction>();
            List<DecisionOption> options = UnityMatchHost.JailOptions(new LegalAction[0], offered);

            Assert.AreEqual(3, options.Count);
            Assert.IsTrue(options.All(o => !o.IsLegal));
            StringAssert.Contains("chưa có thẻ", options[2].Label);
            Assert.AreEqual(0, offered.Count);
        }

        [Test]
        public void DecisionPopup_ShowsCloseButton_OnlyWhenPromptCanBeMinimized()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Gameplay.unity");
            var view = Object.FindObjectsByType<DecisionPopupView>(FindObjectsInactive.Include).Single();
            Button close = view.GetComponentsInChildren<Button>(true).Single(b => b.name == "Btn_Minimize");
            var options = new[] { new DecisionOption("a", "A") };
            string submitted = null;
            view.Submitted += s => submitted = s.OptionId;

            view.Show(new DecisionPrompt(1, 0, 0, DecisionPromptKind.General, "t", "m", options));
            Assert.IsFalse(close.gameObject.activeSelf);
            view.Minimize();
            Assert.IsNull(submitted);

            view.Show(new DecisionPrompt(2, 0, 0, DecisionPromptKind.Jail, "t", "m", options, canMinimize: true));
            Assert.IsTrue(close.gameObject.activeSelf);
            close.onClick.Invoke();
            Assert.AreEqual(DecisionOptionIds.Minimize, submitted);
        }
    }
}
