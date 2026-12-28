using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    /// <summary>새 이웃이 마을에 처음 올 때의 도착 장면 (명세 add-resident-arrival).</summary>
    public sealed class NeighborWelcomeTests {
        private static readonly NeighborSpec Coom = new NeighborSpec("coom", "쿰", 0, 3, ItemId.Strawberry,
            new[] { "소식" }, 5, null, "제빵사", "요리법");
        private static readonly NeighborSpec Tan = new NeighborSpec("tan", "탄", 0, 4, ItemId.Mushroom,
            new[] { "소식" }, 5, null, "대장장이");
        private static readonly NeighborSpec Plain = new NeighborSpec("plain", "무명", 0, 3, ItemId.Strawberry,
            new[] { "소식" }, 5, null);

        [Test]
        public void 처음_온_이웃은_도착_장면이_남아_있다() {
            Assert.IsTrue(NeighborService.IsWelcomePending(NeighborState.None, Coom));
        }

        [Test]
        public void 도착_장면을_보이면_다시_나오지_않는다() {
            var done = NeighborService.Welcome(NeighborState.None, Coom);
            Assert.IsFalse(NeighborService.IsWelcomePending(done, Coom));
            Assert.IsTrue(done.Of("coom").IsWelcomed);
        }

        [Test]
        public void 이미_말을_나눈_이웃은_옛_저장이어도_장면이_없다() {
            var old = NeighborState.None.With(new Friend("coom", 5, TalkedDay: 2));
            Assert.IsFalse(NeighborService.IsWelcomePending(old, Coom));
        }

        [Test]
        public void 호감이_있는_이웃은_장면이_없다() {
            var old = NeighborState.None.With(new Friend("coom", 12));
            Assert.IsFalse(NeighborService.IsWelcomePending(old, Coom));
        }

        [Test]
        public void 장면은_다른_이웃에게_번지지_않는다() {
            var done = NeighborService.Welcome(NeighborState.None, Coom);
            Assert.IsTrue(NeighborService.IsWelcomePending(done, Tan));
        }

        [Test]
        public void 하는_일이_없는_처음부터_있던_이웃은_장면이_없다() {
            Assert.IsFalse(NeighborService.IsWelcomePending(NeighborState.None, Plain));
        }

        [Test]
        public void 도착_대사는_이름과_역할과_쓸_수_있는_것을_말한다() {
            var lines = NeighborService.WelcomeLines(Coom);
            Assert.AreEqual(3, lines.Count);
            StringAssert.Contains("쿰", lines[0]);
            StringAssert.Contains("제빵사", lines[0]);
            StringAssert.Contains("요리법", lines[1]);
        }

        [Test]
        public void 쓸_수_있는_것이_없으면_그_줄은_뺀다() {
            var lines = NeighborService.WelcomeLines(Tan);
            Assert.AreEqual(2, lines.Count);
            StringAssert.Contains("탄", lines[0]);
            Assert.IsFalse(lines.Any(l => l.Contains("할 수 있는 것")));
        }

        [Test]
        public void 알림_줄은_쓸_수_있는_것이_있을_때만_만든다() {
            StringAssert.Contains("요리법", NeighborService.PerkToast(Coom));
            Assert.IsNull(NeighborService.PerkToast(Plain));
        }
    }
}
