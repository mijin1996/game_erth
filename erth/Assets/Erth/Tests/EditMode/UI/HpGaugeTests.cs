using Erth.Art;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    /// <summary>체력 게이지: 왼쪽 위(아이콘 줄 아래)에 늘 보이고, 줄어들며, 30% 이하면 빨갛다.</summary>
    public class HpGaugeTests {
        [Test]
        public void 체력이_30퍼센트_이하면_빨갛고_그_위는_초록이다() {
            Assert.AreEqual(UiKit.Bad, Hud.HpColor(0.3f));
            Assert.AreEqual(UiKit.Bad, Hud.HpColor(0f));
            Assert.AreEqual(UiKit.Good, Hud.HpColor(0.31f));
            Assert.AreEqual(UiKit.Good, Hud.HpColor(1f));
        }

        [Test]
        public void 체력_색은_마나_파랑과_다르다() {
            Assert.AreNotEqual(Hud.HpColor(1f), Pal.Hex("#6fb0ff"));
            Assert.AreNotEqual(Hud.HpColor(0.1f), Pal.Hex("#6fb0ff"));
        }

        [Test]
        public void 체력_칸은_씬에_멀리_옮겨_둬도_실행_때_왼쪽_위_아이콘_줄_아래로_돌아온다() {
            var go = new GameObject("hud");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var hud = go.AddComponent<Hud>();
                hud.canvas = canvas.AddComponent<Canvas>();
                hud.CreateLayout(canvas.transform);
                ((RectTransform)hud.panels[0].Root.transform).anchoredPosition = new Vector2(511.8f, -35.7f);   // 펼쳐 둔 자리

                hud.PlacePlayerPanels();

                for (int i = 0; i < hud.panels.Length; i++) {
                    var r = (RectTransform)hud.panels[i].Root.transform;
                    Assert.AreEqual(new Vector2(0f, 1f), r.anchorMin);
                    Assert.AreEqual(Hud.PlayerPanelHome(i), r.anchoredPosition);
                    Assert.LessOrEqual(r.anchoredPosition.y, -Hud.IconRowBottom, "아이콘 줄 아래");
                    Assert.Less(r.anchoredPosition.x + r.sizeDelta.x, 200f, "왼쪽 위");
                    Assert.AreEqual(new Vector2(0f, 1f), r.pivot);
                }
                Assert.Greater(((RectTransform)hud.panels[0].Root.transform).anchoredPosition.y,
                    ((RectTransform)hud.panels[1].Root.transform).anchoredPosition.y);
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 체력_막대는_채움_방식이라_비율대로_줄어든다() {
            var go = new GameObject("hud");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var hud = go.AddComponent<Hud>();
                hud.canvas = canvas.AddComponent<Canvas>();
                hud.CreateLayout(canvas.transform);
                var hp = hud.panels[0].Hp;

                Assert.AreEqual(Image.Type.Filled, hp.type);
                Hud.ShowHp(hp, 5, 20);

                Assert.AreEqual(0.25f, hp.fillAmount, 0.001f);
                Assert.AreEqual(UiKit.Bad, hp.color);
                Hud.ShowHp(hp, 20, 20);
                Assert.AreEqual(1f, hp.fillAmount, 0.001f);
                Assert.AreEqual(UiKit.Good, hp.color);
                Hud.ShowHp(hp, 0, 0);
                Assert.AreEqual(0f, hp.fillAmount, 0.001f);
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }
    }
}
