using Erth.UI;
using NUnit.Framework;

namespace Erth.Tests.UI {
    public class RecordLayoutTests {
        [Test]
        public void 탭_이름과_순서는_이야기_목표_마법_수집_재능이다() {
            Assert.AreEqual(new[] { "이야기", "목표", "마법", "수집", "재능" }, RecordLayout.TabNames);
            Assert.AreEqual(RecordTab.Story, RecordLayout.FirstTab);
            Assert.AreEqual(RecordLayout.TabCount, RecordLayout.TabNames.Length);
        }

        [Test]
        public void 오른쪽으로_가면_다음_탭이고_끝에서는_처음으로_돌아온다() {
            Assert.AreEqual(RecordTab.Goal, RecordLayout.Step(RecordTab.Story, 1));
            Assert.AreEqual(RecordTab.Story, RecordLayout.Step(RecordTab.Talent, 1));
        }

        [Test]
        public void 왼쪽으로_가면_앞_탭이고_처음에서는_끝으로_돌아온다() {
            Assert.AreEqual(RecordTab.Collection, RecordLayout.Step(RecordTab.Talent, -1));
            Assert.AreEqual(RecordTab.Story, RecordLayout.Step(RecordTab.Goal, -1));
            Assert.AreEqual(RecordTab.Talent, RecordLayout.Step(RecordTab.Story, -1));
        }

        [Test]
        public void 탭_칸은_서로_겹치지_않고_줄_폭_안에_들어간다() {
            for (int i = 0; i < RecordLayout.TabCount; i++) {
                float left = RecordLayout.TabCenterX(i) - RecordLayout.TabWidth * 0.5f;
                float right = RecordLayout.TabCenterX(i) + RecordLayout.TabWidth * 0.5f;
                Assert.GreaterOrEqual(left, 0f);
                Assert.LessOrEqual(right, RecordLayout.StripWidth + 0.01f);
                if (i > 0) {
                    Assert.GreaterOrEqual(left - (RecordLayout.TabCenterX(i - 1) + RecordLayout.TabWidth * 0.5f), RecordLayout.TabGap - 0.01f);
                }
            }
        }

        [Test]
        public void 좁은_화면에서는_탭_줄을_줄여_안_잘리게_한다() {
            Assert.AreEqual(1f, RecordLayout.FitScale(640f));
            float narrow = RecordLayout.FitScale(200f);
            Assert.Less(narrow, 1f);
            Assert.LessOrEqual(RecordLayout.StripWidth * narrow, 200f);
        }

        [Test]
        public void 오른쪽_단추는_탭_줄과_겹치지_않고_기준_화면_안에_들어간다() {
            float stripRight = RecordLayout.StripWidth * 0.5f;
            float extraLeft = RecordLayout.ExtraCenterX - RecordLayout.ExtraWidth * 0.5f;
            float extraRight = RecordLayout.ExtraCenterX + RecordLayout.ExtraWidth * 0.5f;

            Assert.GreaterOrEqual(extraLeft - stripRight, RecordLayout.TabGap - 0.01f);
            Assert.LessOrEqual(extraRight, 320f);
        }
    }
}
