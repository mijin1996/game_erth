using System.Linq;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    /// <summary>선택·포커스 표시 규칙: 칠한 노란 테두리 없이 한 단계 밝은 같은 색 + 1px 연한 푸른 흰색 반투명 테두리.</summary>
    public class SelectLookTests {
        private static bool IsYellow(Color c) {
            return c.r > 0.8f && c.g > 0.65f && c.b < 0.6f;
        }

        [Test]
        public void 한_단계_밝게는_같은_색_계열이고_투명도는_그대로다() {
            var dark = new Color(0.27f, 0.29f, 0.38f, 0.96f);

            var bright = UiKit.Brighter(dark);

            Assert.Greater(bright.r, dark.r);
            Assert.Greater(bright.b, dark.b);
            Assert.AreEqual(dark.a, bright.a, 0.0001f);
            Assert.Less(bright.r, 0.6f, "노랑처럼 확 튀지 않는다");
        }

        [Test]
        public void 선택_테두리_색은_연한_푸른_흰색_알파_절반이다() {
            Assert.AreEqual(0.5f, UiKit.SelectEdge.a, 0.0001f);
            Assert.Greater(UiKit.SelectEdge.b, 0.9f);
            Assert.IsFalse(IsYellow(UiKit.SelectEdge));
        }

        [Test]
        public void 강조는_코인색_채움이_아니라_밝은_칸과_1px_테두리이고_끄면_원래대로다() {
            var go = new GameObject("host", typeof(RectTransform));
            try {
                var b = UiKit.MakeButton(go.transform, "b", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80f, 24f), "x", null);

                UiKit.Highlight(b, true);
                Assert.AreEqual(UiKit.Brighter(UiKit.Theme.ghostButton), b.image.color);
                Assert.IsFalse(IsYellow(b.image.color));
                var edges = b.transform.Cast<Transform>().Where(c => c.name == UiKit.SelectEdgeName).ToList();
                Assert.AreEqual(4, edges.Count);
                Assert.IsTrue(edges.All(e => e.gameObject.activeSelf && e.GetComponent<Image>().color == UiKit.SelectEdge));

                UiKit.Highlight(b, false);
                Assert.AreEqual(UiKit.Theme.ghostButton, b.image.color);
                Assert.IsTrue(edges.All(e => !e.gameObject.activeSelf));
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 고른_카드는_노란_테두리_없이_밝은_칸과_연한_1px_테두리다() {
            var go = new GameObject("host", typeof(RectTransform));
            try {
                var b = UiKit.MakeButton(go.transform, "card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 28f), "계속하기", null);
                var card = CardButton.Apply(b, "resume", Color.white);
                var before = b.image.color;

                card.SetSelected(true);

                Assert.AreEqual(UiKit.Brighter(before), b.image.color);
                foreach (var image in b.GetComponentsInChildren<Image>(true)) {
                    if (image != b.image && image.gameObject.activeInHierarchy && image.GetComponent<Text>() == null && image.rectTransform.sizeDelta.magnitude < 400f && image.name.Contains("Edge")) {
                        Assert.IsFalse(IsYellow(image.color), image.name);
                    }
                }
                card.SetSelected(false);
                Assert.AreEqual(before, b.image.color);
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 일시정지_설정_기록_창_어디에도_노랑_계열_Outline_이나_테두리_Image가_없다() {
            var go = new GameObject("menus");
            try {
                var menus = go.AddComponent<Overlays>();
                menus.canvas = UiKit.MakeCanvas(go.transform, "OverlayCanvas", 100);
                menus.CreateLayout(menus.canvas.transform);
                // 모든 카드를 한 번씩 골라 테두리를 만든다
                foreach (var card in menus.canvas.GetComponentsInChildren<CardButton>(true)) {
                    card.SetSelected(true);
                }
                foreach (var b in menus.canvas.GetComponentsInChildren<Button>(true)) {
                    UiKit.Highlight(b, true);
                }

                foreach (var o in menus.canvas.GetComponentsInChildren<Outline>(true)) {
                    if (o.GetComponent<Text>() == null) {
                        Assert.IsFalse(IsYellow(o.effectColor), "노랑 Outline: " + o.name);
                    }
                }
                foreach (var image in menus.canvas.GetComponentsInChildren<Image>(true)) {
                    if (image.name.Contains("Edge") || image.name.Contains("Frame") || image.name.Contains("Select")) {
                        Assert.IsFalse(IsYellow(image.color), "노랑 테두리: " + image.name);
                    }
                }
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 대화창_바깥_테두리와_캐릭터_고르기_고리도_노랑이_아니다() {
            var go = new GameObject("dlg");
            try {
                var canvas = UiKit.MakeCanvas(go.transform, "c", 10);
                var dialogue = go.AddComponent<DialogueBox>();
                dialogue.CreateLayout(canvas.transform);

                foreach (var o in canvas.GetComponentsInChildren<Outline>(true)) {
                    if (o.GetComponent<Text>() == null) {
                        Assert.IsFalse(IsYellow(o.effectColor), o.name);
                    }
                }
            } finally {
                Object.DestroyImmediate(go);
            }
        }
    }
}
