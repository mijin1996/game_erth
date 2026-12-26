using Erth.Domain.Model;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    public class SummaryCardTests {
        [Test]
        public void 얻은_수와_한_일에_켜진_별이_보인다() {
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var card = SummaryCard.Create(canvas.transform);

                card.Show(DayTally.Empty, 81, 75, "없음", "0칸 (거둘 수 있음 0칸)", "");

                Assert.AreEqual("+81", card.wood.text);
                Assert.AreEqual("+75", card.stone.text);
                Assert.AreEqual(UiKit.Gold, card.stars[0].GetComponentInChildren<Image>().color);
                Assert.AreNotEqual(UiKit.Gold, card.stars[1].GetComponentInChildren<Image>().color);
                Assert.AreNotEqual(UiKit.Gold, card.stars[2].GetComponentInChildren<Image>().color);
            } finally {
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 아침_시작_버튼은_카드_틀_안쪽_아래에_들어가고_내일_할_일_칸과_겹치지_않으며_카드는_화면_안이다() {
            float half = SummaryCard.CardSize.y * 0.5f;
            float cardTop = SummaryCard.CardY + half, cardBottom = SummaryCard.CardY - half;
            float buttonBottom = cardBottom + SummaryCard.MorningBottom;
            float buttonTop = buttonBottom + SummaryCard.MorningSize.y;
            float nextBottom = cardTop - SummaryCard.NextTop - SummaryCard.NextHeight;

            Assert.GreaterOrEqual(buttonBottom, cardBottom + 1f, "틀 아래 끝에 걸치지 않는다");
            Assert.LessOrEqual(buttonTop, nextBottom, "내일 할 일 칸 아래");
            Assert.GreaterOrEqual(SummaryCard.MorningSize.y, 32f, "더 크게");
            Assert.GreaterOrEqual(SummaryCard.MorningSize.x, 180f);
            Assert.GreaterOrEqual(cardBottom, -PauseLayout.HalfHeight);
            Assert.LessOrEqual(cardTop + SummaryCard.RibbonRise, PauseLayout.HalfHeight, "제목 띠도 화면 안");
        }

        [Test]
        public void 옛_기본_크기_카드만_새_크기로_키우고_직접_고친_카드는_그대로다() {
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var old = (RectTransform)UiKit.Box(canvas.transform, "Old", new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(440f, 290f), Color.black).transform;
                var custom = (RectTransform)UiKit.Box(canvas.transform, "Custom", new Vector2(0.5f, 0.5f), new Vector2(7f, 3f), new Vector2(400f, 270f), Color.black).transform;

                Assert.IsTrue(SummaryCard.UpgradeOldSize(old));
                Assert.AreEqual(SummaryCard.CardSize, old.sizeDelta);
                Assert.AreEqual(SummaryCard.CardY, old.anchoredPosition.y);
                Assert.IsFalse(SummaryCard.UpgradeOldSize(old), "두 번 키우지 않는다");
                Assert.IsFalse(SummaryCard.UpgradeOldSize(custom));
                Assert.AreEqual(new Vector2(400f, 270f), custom.sizeDelta);
                Assert.AreEqual(new Vector2(7f, 3f), custom.anchoredPosition);
            } finally {
                Object.DestroyImmediate(canvas);
            }
        }
    }
}
