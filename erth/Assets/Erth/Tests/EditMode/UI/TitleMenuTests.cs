using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    public class TitleMenuTests {
        [Test]
        public void 끝내기는_오른쪽_아래로_옮기고_로그인_버튼은_한_번만_더한다() {
            var root = new GameObject("root", typeof(RectTransform));
            var menu = new GameObject("menu", typeof(RectTransform));
            var go = new GameObject("title");
            try {
                menu.transform.SetParent(root.transform, false);
                var title = go.AddComponent<TitleScreen>();
                title.soloButton = UiKit.MakeButton(menu.transform, "Solo", Vector2.zero, Vector2.zero, Vector2.one, "a", null);
                title.continueButton = UiKit.MakeButton(menu.transform, "Continue", Vector2.zero, Vector2.zero, Vector2.one, "b", null);
                title.quitButton = UiKit.MakeButton(menu.transform, "Quit", Vector2.zero, Vector2.zero, Vector2.one, "c", null);

                Assert.IsTrue(title.EnsureMenu());

                var quit = (RectTransform)title.quitButton.transform;
                Assert.AreSame(root.transform, quit.parent);
                Assert.AreEqual(new Vector2(1f, 0f), quit.anchorMin);
                Assert.AreEqual(((RectTransform)title.soloButton.transform).sizeDelta, ((RectTransform)title.loginButton.transform).sizeDelta);
                Assert.IsFalse(title.loginNotice.activeSelf);
                Assert.IsFalse(title.EnsureMenu(), "두 번 옮기지 않는다");

                Assert.IsTrue(title.EnsureSimpleMenu());
                Assert.IsFalse(title.continueButton.gameObject.activeSelf);
                Assert.AreSame(root.transform, title.volumeButton.transform.parent);
                Assert.IsFalse(title.volumePanel.activeSelf);
                Assert.IsFalse(title.EnsureSimpleMenu(), "두 번 옮기지 않는다");
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void 음량_창은_설정_창과_같은_줄_카드와_눈금_열_칸을_쓴다() {
            var root = new GameObject("root", typeof(RectTransform));
            var go = new GameObject("title");
            try {
                var menu = new GameObject("menu", typeof(RectTransform));
                menu.transform.SetParent(root.transform, false);
                var title = go.AddComponent<TitleScreen>();
                title.soloButton = UiKit.MakeButton(menu.transform, "Solo", Vector2.zero, Vector2.zero, Vector2.one, "a", null);
                title.continueButton = UiKit.MakeButton(menu.transform, "Continue", Vector2.zero, Vector2.zero, Vector2.one, "b", null);
                title.quitButton = UiKit.MakeButton(menu.transform, "Quit", Vector2.zero, Vector2.zero, Vector2.one, "c", null);
                title.EnsureMenu();
                title.EnsureSimpleMenu();

                Assert.IsTrue(title.EnsureVolumeLayout());

                foreach (var rowName in new[] { "음악 Row", "효과음 Row" }) {
                    var row = title.volumePanel.transform.Find("Box/" + rowName);
                    Assert.IsNotNull(row, rowName);
                    Assert.AreEqual(SettingsLayout.PipCount, VolumeRow.PipsOf(row).Length);
                }
                Assert.AreSame(title.volumePanel.transform.Find("Box/음악 Row"), title.musicUp.transform.parent);
                Assert.AreSame(title.volumePanel.transform.Find("Box/효과음 Row"), title.sfxDown.transform.parent);
                Assert.AreEqual("◀", title.musicDown.GetComponentInChildren<Text>().text);
                Assert.AreEqual("▶", title.musicUp.GetComponentInChildren<Text>().text);
                Assert.IsFalse(title.EnsureVolumeLayout(), "두 번 옮기지 않는다");
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void 꺼져_있던_둘이서_버튼은_게스트_아래_로그인_위로_한_번만_켠다() {
            var root = new GameObject("root", typeof(RectTransform));
            var go = new GameObject("title");
            try {
                var menu = new GameObject("menu", typeof(RectTransform));
                menu.transform.SetParent(root.transform, false);
                var title = go.AddComponent<TitleScreen>();
                title.soloButton = UiKit.MakeButton(menu.transform, "Solo", Vector2.zero, Vector2.zero, Vector2.one, "a", null);
                title.continueButton = UiKit.MakeButton(menu.transform, "Continue", Vector2.zero, Vector2.zero, Vector2.one, "b", null);
                title.quitButton = UiKit.MakeButton(menu.transform, "Quit", Vector2.zero, Vector2.zero, Vector2.one, "c", null);
                title.coopButton = UiKit.MakeButton(menu.transform, "Coop", Vector2.zero, Vector2.zero, Vector2.one, "d", null);
                title.coopButton.gameObject.SetActive(false);
                title.EnsureMenu();
                title.EnsureSimpleMenu();

                Assert.IsTrue(title.EnsureCoopButton());

                float y(Button b) => ((RectTransform)b.transform).anchoredPosition.y;
                Assert.IsTrue(title.coopButton.gameObject.activeSelf);
                Assert.Greater(y(title.soloButton), y(title.coopButton));
                Assert.Greater(y(title.coopButton), y(title.loginButton));
                Assert.AreEqual("둘이서", title.coopButton.GetComponentInChildren<Text>().text);
                Assert.IsFalse(title.EnsureCoopButton(), "두 번 옮기지 않는다");
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(root);
            }
        }
    }
}
