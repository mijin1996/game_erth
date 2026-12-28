using System.Linq;
using Erth.UI;
using NUnit.Framework;

namespace Erth.Tests.UI {
    public class ForgeSheetTests {
        [Test]
        public void 검_2단계는_3단계로_가는_값과_공격력_변화를_보여_준다() {
            var s = ForgeSheet.For("검", 2, false, "", 0, 100, 100, 0);

            Assert.AreEqual("검 +2 → +3", s.Title);
            Assert.AreEqual("공격력 +0 → +1", s.AttackLine);
            Assert.AreEqual(2, s.Lines.Count);
            Assert.AreEqual("골드", s.Lines[0].Label);
            Assert.AreEqual(30, s.Lines[0].Need);
            Assert.AreEqual("돌", s.Lines[1].Label);
            Assert.AreEqual(6, s.Lines[1].Need);
            Assert.IsTrue(s.CanOrder);
            Assert.AreEqual("", s.Status);
        }

        [Test]
        public void 값이_딱_맞으면_주문할_수_있다() {
            var s = ForgeSheet.For("검", 2, false, "", 0, 30, 6, 0);

            Assert.IsTrue(s.CanOrder);
            Assert.IsTrue(s.Lines.All(l => l.IsEnough));
        }

        [Test]
        public void 돌이_모자라면_돌_줄만_모자람이고_주문은_꺼진다() {
            var s = ForgeSheet.For("검", 2, false, "", 0, 100, 5, 0);

            Assert.IsFalse(s.CanOrder);
            Assert.IsTrue(s.Lines[0].IsEnough);
            Assert.IsFalse(s.Lines[1].IsEnough);
            Assert.AreEqual(5, s.Lines[1].Have);
            StringAssert.Contains("모자라요", s.Status);
        }

        [Test]
        public void 여섯_단계부터는_야간_재료_줄이_더_붙는다() {
            var s = ForgeSheet.For("검", 6, false, "", 0, 1000, 1000, 1);

            Assert.AreEqual(3, s.Lines.Count);
            Assert.AreEqual("야간 재료", s.Lines[2].Label);
            Assert.AreEqual(2, s.Lines[2].Need);
            Assert.IsFalse(s.Lines[2].IsEnough);
            Assert.IsFalse(s.CanOrder);
        }

        [Test]
        public void 공격력이_오르지_않는_단계는_그대로라고_보인다() {
            var s = ForgeSheet.For("검", 0, false, "", 0, 10, 2, 0);

            Assert.AreEqual("공격력 +0 (그대로)", s.AttackLine);
        }

        [Test]
        public void 최대_단계는_줄_없이_사정만_보이고_주문은_꺼진다() {
            var s = ForgeSheet.For("검", 10, false, "", 0, 9999, 9999, 99);

            Assert.AreEqual("검 +10", s.Title);
            StringAssert.Contains("+10", s.Status);
            Assert.AreEqual(0, s.Lines.Count);
            Assert.IsFalse(s.CanOrder);
        }

        [Test]
        public void 주문_중이면_강화_중인_무기를_보이고_주문은_꺼진다() {
            var s = ForgeSheet.For("검", 2, true, "활", 4, 9999, 9999, 99);

            StringAssert.Contains("활 +5", s.Title);
            StringAssert.Contains("내일 아침", s.Status);
            Assert.AreEqual(0, s.Lines.Count);
            Assert.IsFalse(s.CanOrder);
        }
    }
}
