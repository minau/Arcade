using System.Collections;
using System.Linq;
using Arcade.Multiplayer;
using Arcade.Shared;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Arcade.Tests
{
    public sealed partial class RoomFlowTests
    {
#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator BothBasketballChallengesAreReachableAndCanBeDismissed()
        {
            var hud = Object.FindAnyObjectByType<Arcade.UI.RoomHud>();
            hud.PreviewChallenges();
            yield return null;
            Assert.IsTrue(hud.LanModal);
            foreach (var caption in new[] { Copy.TimeTrial, Copy.Endless })
            {
                var text = Object.FindObjectsByType<Text>().Single(t => t.text == caption);
                Assert.IsTrue(text.GetComponentInParent<Button>().interactable);
            }
            yield return Press(Copy.Cancel);
            Assert.IsFalse(hud.LanModal);
            Assert.AreEqual(LinkState.Offline, LanHub.Instance.State);
        }
#endif

        [UnityTest]
        public IEnumerator DiagnosticsPreservesTheUnderlyingMenu()
        {
            yield return Press(LanText.Title);
            for (int i = 0; i < 16; i++) LanHub.Instance.Report.Add("Événement de test " + i);
            yield return Press(LanText.Diagnostics);
            var view = Object.FindAnyObjectByType<ScrollRect>();
            Assert.IsNotNull(view);
            var report = view.content.GetComponent<Text>().text;
            Assert.That(report, Does.Contain("Paquets UTP").And.Contain("Interfaces").And.Contain("Journal local"));
            Assert.That(view.content.rect.height, Is.GreaterThan(view.viewport.rect.height));
            yield return Press(Copy.Back);
            Assert.IsTrue(Object.FindObjectsByType<Text>().Any(t => t.text == LanText.Host));
            Assert.AreEqual(LinkState.Offline, LanHub.Instance.State);
            yield return Press(Copy.Back);
        }

        [UnityTest]
        public IEnumerator RoomBrowserRejectsInvalidAddressAndReturnsOffline()
        {
            const string key = "arcade.lan.nickname";
            bool saved = PlayerPrefs.HasKey(key);
            string original = PlayerPrefs.GetString(key);
            var lan = LanHub.Instance;
            try
            {
                yield return Press(LanText.Title);
                Assert.AreEqual(lan.Name, Object.FindAnyObjectByType<InputField>().text);
                yield return Press(LanText.Join);
                var fields = Object.FindObjectsByType<InputField>();
                Assert.AreEqual(2, fields.Length);
                fields.Single(f => f.characterLimit == 15).text = "0.0.0.0";
                yield return Press(LanText.Connect);
                Assert.IsTrue(Object.FindObjectsByType<Text>().Any(t => t.text == LanText.Invalid));
                yield return Press(Copy.Back);
                yield return Press(Copy.Back);
                Assert.AreEqual(LinkState.Offline, lan.State);
                Assert.IsFalse(Object.FindAnyObjectByType<Arcade.UI.RoomHud>().LanModal);
            }
            finally
            {
                lan.Discovery.Dispose();
                if (saved) PlayerPrefs.SetString(key, original);
                else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }
    }
}
