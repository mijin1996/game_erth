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
    }
}
