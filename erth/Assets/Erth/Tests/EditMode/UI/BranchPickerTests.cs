using Erth.UI;
using NUnit.Framework;

namespace Erth.Tests.UI {
    public class BranchPickerTests {
        [Test]
        public void 탭_세_개는_같은_폭으로_카드_폭을_나눠_가진다() {
            var first = BranchPicker.TabSpan(3, 0);
            var second = BranchPicker.TabSpan(3, 1);
            var third = BranchPicker.TabSpan(3, 2);

            Assert.AreEqual(0f, first.min, 0.0001f);
            Assert.AreEqual(1f, third.max, 0.0001f);
            Assert.AreEqual(first.max - first.min, second.max - second.min, 0.0001f);
            Assert.AreEqual(second.max - second.min, third.max - third.min, 0.0001f);
            Assert.AreEqual(first.max, second.min, 0.0001f);
            Assert.AreEqual(second.max, third.min, 0.0001f);
        }

        [TestCase(0, 8, 0f)]
        [TestCase(4, 8, 0.5f)]
        [TestCase(8, 8, 1f)]
        [TestCase(12, 8, 1f)]
        [TestCase(3, 0, 0f)]
        public void 진행_막대_비율은_0과_1_사이다(int done, int count, float expected) {
            Assert.AreEqual(expected, BranchPicker.Ratio(done, count), 0.0001f);
        }

        [Test]
        public void 카드_폭이_좁아도_탭이_읽히는_최소_폭을_지킨다() {
            Assert.GreaterOrEqual(BranchPicker.MinWidth, 3 * 48f);
            Assert.AreEqual(BranchPicker.MinWidth, BranchPicker.PanelWidth(100f));
            Assert.AreEqual(230f, BranchPicker.PanelWidth(230f));
        }
    }
}
