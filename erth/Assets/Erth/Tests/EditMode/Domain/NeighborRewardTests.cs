using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    /// <summary>호감 30 · 80 보상 (명세 add-neighbor-rewards).</summary>
    public sealed class NeighborRewardTests {
        private static readonly NeighborSpec Grandma = new NeighborSpec("grandma", "할머니", 0, 3, ItemId.Potato,
            new[] { "소식" }, 5, new WardrobeGift(LookPart.Top, 2));
        private static readonly FurnitureSpec Basket = new FurnitureSpec("basket", "뜨개 바구니", 1, 1, new Cost[0], "grandma");
        private static readonly FurnitureSpec Table = new FurnitureSpec("table", "탁자", 2, 1, new[] { new Cost("wood", 6) });
        private static readonly IReadOnlyList<FurnitureSpec> Furniture = new[] { Table, Basket };

        private static NeighborState With(int affinity, bool thanks = false, bool furniture = false) {
            return NeighborState.None.With(new Friend("grandma", affinity, 0, 0, false, thanks, furniture));
        }

        private static RewardClaim Claimed(Result<RewardClaim, NeighborError> r) {
            Assert.IsInstanceOf<Result<RewardClaim, NeighborError>.Success>(r);
            return ((Result<RewardClaim, NeighborError>.Success)r).Data;
        }

        [TestCase(0, RewardStatus.Locked)]
        [TestCase(29, RewardStatus.Locked)]
        [TestCase(30, RewardStatus.Ready)]
        [TestCase(100, RewardStatus.Ready)]
        public void 답례는_호감_삼십부터_받을_수_있다(int affinity, RewardStatus expected) {
            Assert.AreEqual(expected, NeighborService.ThanksStatus(With(affinity).Of("grandma")));
        }

        [TestCase(79, RewardStatus.Locked)]
        [TestCase(80, RewardStatus.Ready)]
        public void 가구는_호감_팔십부터_받을_수_있다(int affinity, RewardStatus expected) {
            Assert.AreEqual(expected, NeighborService.FurnitureStatus(With(affinity).Of("grandma")));
        }

        [Test]
        public void 받은_것은_받음이다() {
            var friend = With(90, true, true).Of("grandma");
            Assert.AreEqual(RewardStatus.Got, NeighborService.ThanksStatus(friend));
            Assert.AreEqual(RewardStatus.Got, NeighborService.FurnitureStatus(friend));
        }

        [Test]
        public void 호감_삼십이면_좋아하는_것_세_개를_답례로_받고_한_번뿐이다() {
            var first = Claimed(NeighborService.ClaimReward(With(30), Grandma, Furniture));
            var again = NeighborService.ClaimReward(first.State, Grandma, Furniture);

            Assert.AreEqual(RewardKind.Thanks, first.Kind);
            Assert.AreEqual(ItemId.Potato, first.Item);
            Assert.AreEqual(NeighborService.ThanksCount, first.Count);
            Assert.AreEqual(RewardStatus.Got, NeighborService.ThanksStatus(first.State.Of("grandma")));
            Assert.AreEqual(30, first.State.Of("grandma").Affinity);
            Assert.AreEqual(NeighborError.NoReward, ((Result<RewardClaim, NeighborError>.Failure)again).Error);
        }

        [Test]
        public void 호감_팔십이면_전용_가구를_받는다() {
            var claim = Claimed(NeighborService.ClaimReward(With(80, thanks: true), Grandma, Furniture));

            Assert.AreEqual(RewardKind.Furniture, claim.Kind);
            Assert.AreEqual("basket", claim.FurnitureId);
            Assert.AreEqual(RewardStatus.Got, NeighborService.FurnitureStatus(claim.State.Of("grandma")));
        }

        [Test]
        public void 둘_다_받을_수_있으면_답례를_먼저_준다() {
            var first = Claimed(NeighborService.ClaimReward(With(85), Grandma, Furniture));
            var second = Claimed(NeighborService.ClaimReward(first.State, Grandma, Furniture));

            Assert.AreEqual(RewardKind.Thanks, first.Kind);
            Assert.AreEqual(RewardKind.Furniture, second.Kind);
            Assert.IsTrue(NeighborService.HasPendingReward(With(85), Grandma, Furniture));
            Assert.IsFalse(NeighborService.HasPendingReward(second.State, Grandma, Furniture));
        }

        [Test]
        public void 호감이_모자라면_받을_것이_없다() {
            var result = NeighborService.ClaimReward(With(29), Grandma, Furniture);

            Assert.AreEqual(NeighborError.NoReward, ((Result<RewardClaim, NeighborError>.Failure)result).Error);
            Assert.IsFalse(NeighborService.HasPendingReward(With(29), Grandma, Furniture));
        }

        [Test]
        public void 전용_가구가_없는_주민은_팔십이어도_가구를_못_받는다() {
            var result = NeighborService.ClaimReward(With(100, thanks: true), Grandma, new[] { Table });

            Assert.AreEqual(NeighborError.NoReward, ((Result<RewardClaim, NeighborError>.Failure)result).Error);
        }

        [Test]
        public void 다른_주민의_보상_표시는_바뀌지_않는다() {
            var both = With(30).With(new Friend("bori", 30));

            var claim = Claimed(NeighborService.ClaimReward(both, Grandma, Furniture));

            Assert.AreEqual(RewardStatus.Ready, NeighborService.ThanksStatus(claim.State.Of("bori")));
        }

        [Test]
        public void 전용_가구는_만들_수_없고_받기로만_내_가구가_된다() {
            var craft = HomeService.Craft(Furniture, HomeState.Empty, "basket");
            var grant = HomeService.Grant(Furniture, HomeState.Empty, "basket");

            Assert.AreEqual(HomeError.GiftOnly, ((Result<HomeState, HomeError>.Failure)craft).Error);
            Assert.AreEqual(1, ((Result<HomeState, HomeError>.Success)grant).Data.StockOf("basket"));
            Assert.IsInstanceOf<Result<HomeState, HomeError>.Success>(HomeService.Craft(Furniture, HomeState.Empty, "table"));
        }

        [Test]
        public void 주민의_전용_가구를_찾는다() {
            Assert.AreEqual("basket", HomeService.GiftFor(Furniture, "grandma")?.Id);
            Assert.IsNull(HomeService.GiftFor(Furniture, "bori"));
        }
    }
}
