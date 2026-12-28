using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    public class ForgeScreenTests {
        private GameObject host;

        [TearDown]
        public void TearDown() {
            if (host != null) {
                Object.DestroyImmediate(host);
            }
        }

        private ForgeScreen Screen() {
            host = new GameObject("test");
            return host.AddComponent<ForgeScreen>();
        }

        [Test]
        public void 창_조각을_만들고_이미_있으면_더_만들지_않는다() {
            var s = Screen();

            Assert.IsTrue(s.EnsurePieces());
            var panel = host.transform.Find(ForgeScreen.CanvasName + "/" + ForgeScreen.PanelName);
            Assert.IsNotNull(panel.Find("Card/Order"));
            Assert.IsNotNull(panel.Find("Card/Close"));
            Assert.IsFalse(s.EnsurePieces(), "두 번째는 만들 것이 없다");
        }

        [Test]
        public void 씬에서_옮겨_둔_창_자리와_크기는_덮어쓰지_않는다() {
            var s = Screen();
            s.EnsurePieces();
            var panel = (RectTransform)host.transform.Find(ForgeScreen.CanvasName + "/" + ForgeScreen.PanelName);
            var card = (RectTransform)panel.Find("Card");
            panel.anchoredPosition = new Vector2(1600f, 40f);
            card.sizeDelta = new Vector2(300f, 200f);

            s.EnsurePieces();

            Assert.AreEqual(new Vector2(1600f, 40f), panel.anchoredPosition);
            Assert.AreEqual(new Vector2(300f, 200f), card.sizeDelta);
        }

        [Test]
        public void 열면_내용이_채워지고_모자란_값은_주문을_끈다() {
            var s = Screen();
            s.Open(ForgeSheet.For("검", 2, false, "", 0, 100, 5, 0));

            var panel = host.transform.Find(ForgeScreen.CanvasName + "/" + ForgeScreen.PanelName);
            Assert.IsTrue(s.IsOpen);
            Assert.AreEqual("검 +2 → +3", panel.Find("Card/Title").GetComponent<Text>().text);
            Assert.AreEqual(2, panel.Find("Card/Rows").childCount);
            Assert.IsFalse(panel.Find("Card/Order").GetComponent<Button>().interactable);

            s.Close();
            Assert.IsFalse(s.IsOpen);
        }

        [Test]
        public void 노란_틀_이미지가_없다() {
            var s = Screen();
            s.EnsurePieces();
            foreach (var t in host.GetComponentsInChildren<Transform>(true)) {
                StringAssert.DoesNotContain("Frame", t.name);
                StringAssert.DoesNotContain("Border", t.name);
            }
        }
    }
}
