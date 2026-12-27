using Erth.Art;
using System.Linq;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    /// <summary>선택·진행 중 표시 규칙: 테두리 없이 노란 채움(#ffd23f) + 어두운 글(#2a2210) + 아래 한 단계 어두운 노랑 띠(#d9a82e).</summary>
    public class SelectLookTests {
        private static bool Same(Color a, string hex) {
            return Color.Lerp(a, Pal.Hex(hex), 0f) == Pal.Hex(hex);
        }

        private static Image[] Bands(Transform host) {
            return host.Cast<Transform>().Where(c => c.name == UiKit.SelectBandName).Select(c => c.GetComponent<Image>()).ToArray();
        }

        [Test]
        public void 선택_색은_노란_채움_어두운_글_어두운_노랑_띠다() {
            Assert.IsTrue(Same(UiKit.SelectFill, "#ffd23f"));
            Assert.IsTrue(Same(UiKit.SelectText, "#2a2210"));
            Assert.IsTrue(Same(UiKit.SelectBand, "#d9a82e"));
        }

        [Test]
        public void 강조는_노란_채움과_어두운_글과_아래_띠이고_테두리는_없고_끄면_원래대로다() {
            var go = new GameObject("host", typeof(RectTransform));
            try {
                var b = UiKit.MakeButton(go.transform, "b", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80f, 24f), "x", null);
                var text = b.GetComponentInChildren<Text>();

                UiKit.Highlight(b, true);
                Assert.AreEqual(UiKit.SelectFill, b.image.color);
                Assert.AreEqual(UiKit.SelectText, text.color);
                var bands = Bands(b.transform);
                Assert.AreEqual(1, bands.Length, "띠는 하나만");
                Assert.IsTrue(bands[0].gameObject.activeSelf);
                Assert.AreEqual(UiKit.SelectBand, bands[0].color);
                var r = bands[0].rectTransform;
                Assert.AreEqual(0f, r.anchorMax.y, 0.0001f, "칸 아래쪽");
                Assert.AreEqual(UiKit.SelectBandHeight, r.offsetMax.y, 0.001f);
                Assert.AreEqual(0, b.transform.Cast<Transform>().Count(c => c.name == "Select Edge"), "테두리 줄 없음");

                UiKit.Highlight(b, false);
                Assert.AreEqual(UiKit.Theme.ghostButton, b.image.color);
                Assert.IsFalse(bands[0].gameObject.activeSelf);
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 고른_카드는_노란_채움과_어두운_글과_아래_띠이고_놓으면_돌아온다() {
            var go = new GameObject("host", typeof(RectTransform));
            try {
                var b = UiKit.MakeButton(go.transform, "card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 28f), "계속하기", null);
                var card = CardButton.Apply(b, "resume", Color.white);
                var before = b.image.color;
                var text = b.GetComponentInChildren<Text>();
                var textBefore = text.color;

                card.SetSelected(true);

                Assert.AreEqual(UiKit.SelectFill, b.image.color);
                Assert.AreEqual(UiKit.SelectText, text.color);
                Assert.AreEqual(1, Bands(b.transform).Count(x => x.gameObject.activeSelf));
                card.SetSelected(false);
                Assert.AreEqual(before, b.image.color);
                Assert.AreEqual(textBefore, text.color);
                Assert.AreEqual(0, Bands(b.transform).Count(x => x.gameObject.activeSelf));
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 일시정지_설정_기록_창에는_테두리_Outline_도_테두리_Image_도_없다() {
            var go = new GameObject("menus");
            try {
                var menus = go.AddComponent<Overlays>();
                menus.canvas = UiKit.MakeCanvas(go.transform, "OverlayCanvas", 100);
                menus.CreateLayout(menus.canvas.transform);
                foreach (var card in menus.canvas.GetComponentsInChildren<CardButton>(true)) {
                    card.SetSelected(true);
                }
                foreach (var b in menus.canvas.GetComponentsInChildren<Button>(true)) {
                    UiKit.Highlight(b, true);
                }

                foreach (var o in menus.canvas.GetComponentsInChildren<Outline>(true)) {
                    Assert.IsNotNull(o.GetComponent<Text>(), "글자 윤곽 말고는 Outline 없음: " + o.name);
                }
                foreach (var image in menus.canvas.GetComponentsInChildren<Image>(true)) {
                    Assert.IsFalse(image.name.Contains("Edge") || image.name == "Select Frame", "테두리 Image: " + image.name);
                }
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 대화창에는_바깥_테두리가_없다() {
            var go = new GameObject("dlg");
            try {
                var canvas = UiKit.MakeCanvas(go.transform, "c", 10);
                var dialogue = go.AddComponent<DialogueBox>();
                dialogue.CreateLayout(canvas.transform);

                foreach (var o in canvas.GetComponentsInChildren<Outline>(true)) {
                    Assert.IsNotNull(o.GetComponent<Text>(), "글자 윤곽 말고는 Outline 없음: " + o.name);
                }
            } finally {
                Object.DestroyImmediate(go);
            }
        }
    }
}
