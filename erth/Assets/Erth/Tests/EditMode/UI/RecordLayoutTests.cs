using Erth.UI;
using NUnit.Framework;

namespace Erth.Tests.UI {
    public class RecordLayoutTests {
        [Test]
        public void 탭_이름과_순서는_이야기_목표_수집_마법_재능이다() {
            Assert.AreEqual(new[] { "이야기", "목표", "수집", "마법", "재능" }, RecordLayout.TabNames);
            Assert.AreEqual(RecordTab.Story, RecordLayout.FirstTab);
            Assert.AreEqual(RecordLayout.TabCount, RecordLayout.TabNames.Length);
        }

        [Test]
        public void 아래로_가면_다음_탭이고_끝에서는_처음으로_돌아온다() {
            Assert.AreEqual(RecordTab.Goal, RecordLayout.Step(RecordTab.Story, 1));
            Assert.AreEqual(RecordTab.Story, RecordLayout.Step(RecordTab.Talent, 1));
        }

        [Test]
        public void 위로_가면_앞_탭이고_처음에서는_끝으로_돌아온다() {
            Assert.AreEqual(RecordTab.Magic, RecordLayout.Step(RecordTab.Talent, -1));
            Assert.AreEqual(RecordTab.Story, RecordLayout.Step(RecordTab.Goal, -1));
            Assert.AreEqual(RecordTab.Talent, RecordLayout.Step(RecordTab.Story, -1));
        }
    }
}
