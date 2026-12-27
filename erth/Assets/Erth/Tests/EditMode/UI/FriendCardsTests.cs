using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.UI;
using NUnit.Framework;

namespace Erth.Tests.UI {
    /// <summary>이웃 카드 한 칸의 내용: 이름 · 호감 단계 · 최근 소식 · 좋아하는 것 · 생일.</summary>
    public class FriendCardsTests {
        private static readonly NeighborSpec Grandma = new NeighborSpec("grandma", "할머니", 0, 3, ItemId.Potato,
            new[] { "첫째", "둘째", "셋째" }, 5, new WardrobeGift(LookPart.Top, 2));
        private static readonly NeighborSpec Bori = new NeighborSpec("bori", "보리", 0, 5, ItemId.Strawberry,
            new[] { "빵 냄새" }, 5, new WardrobeGift(LookPart.Hat, 1));

        [Test]
        public void 만난_이웃은_이름_단계_좋아하는_것_생일을_보여_준다() {
            var state = NeighborState.None.With(new Friend("grandma", 45));

            var card = FriendCards.Of(Grandma, true, state, 10);

            Assert.AreEqual("할머니", card.Name);
            Assert.IsTrue(card.IsMet);
            Assert.AreEqual(2, card.Stage);
            Assert.AreEqual("가까운 친구", card.StageText);
            StringAssert.Contains("감자", card.LikesLine);
            Assert.AreEqual("생일: 봄 3일", card.BirthdayLine);
        }

        [Test]
        public void 오늘이_생일이면_생일_글에_오늘이_붙는다() {
            var card = FriendCards.Of(Grandma, true, NeighborState.None, 3);

            Assert.AreEqual("생일: 봄 3일 · 오늘!", card.BirthdayLine);
        }

        [Test]
        public void 오늘의_소식을_들었으면_그_소식이_보이고_못_들었으면_새_소식_안내다() {
            var heard = new NeighborState(7, "grandma", true, new Friend[0]);
            var unheard = new NeighborState(7, "grandma", false, new Friend[0]);
            var other = new NeighborState(7, "bori", false, new Friend[0]);

            StringAssert.Contains(Grandma.News[7 % 3], FriendCards.Of(Grandma, true, heard, 7).NewsLine);
            StringAssert.Contains("새 소식", FriendCards.Of(Grandma, true, unheard, 7).NewsLine);
            StringAssert.Contains("없", FriendCards.Of(Grandma, true, other, 7).NewsLine);
        }

        [Test]
        public void 아직_못_만난_이웃은_이름을_가리고_만나는_방법_한_줄만_있다() {
            var card = FriendCards.Of(Bori, false, NeighborState.None, 1);

            Assert.IsFalse(card.IsMet);
            Assert.AreEqual("???", card.Name);
            Assert.AreEqual("아직 만나지 못했어요", card.LockedLine);
            Assert.IsNull(card.LikesLine);
        }

        [Test]
        public void 소식이_없는_주민도_오류_없이_소식_글이_있다() {
            var quiet = new NeighborSpec("q", "조용이", 1, 1, ItemId.Corn, new string[0], 0, null);
            var state = new NeighborState(2, "q", true, new Friend[0]);

            Assert.DoesNotThrow(() => FriendCards.Of(quiet, true, state, 2));
            Assert.IsNotEmpty(FriendCards.Of(quiet, true, state, 2).NewsLine);
        }

        [Test]
        public void 하트는_단계_수만큼_채워진다() {
            Assert.AreEqual("♥♥♥", FriendCards.Hearts(3));
            Assert.AreEqual("♥♡♡", FriendCards.Hearts(1));
            Assert.AreEqual("♡♡♡", FriendCards.Hearts(0));
        }

        [Test]
        public void 카드_칸_수는_이웃_수와_같고_열_수로_줄이_나뉜다() {
            Assert.AreEqual(4, FriendsLayout.Rows(11));
            Assert.AreEqual(1, FriendsLayout.Rows(3));
            Assert.AreEqual(1, FriendsLayout.Rows(0));
        }
    }
}
