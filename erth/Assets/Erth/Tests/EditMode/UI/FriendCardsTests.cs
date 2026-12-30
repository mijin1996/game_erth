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

        private static readonly NeighborSpec Dori = new NeighborSpec("dori", "도리", 1, 4, ItemId.Pumpkin,
            new[] { "소식" }, 5, null, "상인", "씨앗 · 가구 사기");

        [Test]
        public void 하는_일이_있으면_이름_옆에_붙고_이사한_뒤_새_소식이_없는_날엔_쓸_수_있는_것을_보여_준다() {
            var housed = NeighborState.None.With(new Friend("dori", 0, IsHoused: true));
            var card = FriendCards.Of(Dori, true, housed, 7);

            Assert.AreEqual("도리 · 상인", card.Name);
            StringAssert.Contains("씨앗 · 가구 사기", card.NewsLine);
        }

        [Test]
        public void 집이_없는_이웃은_소식이_없는_날_이웃집을_지어_달라고_한다() {
            var card = FriendCards.Of(Dori, true, NeighborState.None, 7);

            StringAssert.Contains("이웃집", card.NewsLine);
        }

        [Test]
        public void 하는_일이_없는_이웃은_집_안내가_없다() {
            StringAssert.DoesNotContain("이웃집", FriendCards.Of(Grandma, true, NeighborState.None, 7).NewsLine);
        }

        [Test]
        public void 하는_일이_없으면_이름만_보인다() {
            Assert.AreEqual("할머니", FriendCards.Of(Grandma, true, NeighborState.None, 7).Name);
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
        public void 아직_못_만난_이웃은_물음표_없이_어디서_만나는지_힌트_한_줄만_있다() {
            var card = FriendCards.Of(Bori, false, NeighborState.None, 1, id => id == "market" ? "시장" : id);

            Assert.IsFalse(card.IsMet);
            Assert.IsEmpty(card.Name, "이름 자리에 ??? 를 두지 않는다");
            Assert.IsNotEmpty(card.LockedLine);
            StringAssert.DoesNotContain("?", card.LockedLine);
            Assert.IsNull(card.LikesLine);
        }

        [TestCase("bori", "보리")]
        [TestCase("mori", "시장")]
        [TestCase("ruru", "시장")]
        [TestCase("con", "축제")]
        [TestCase("dudu", "축제")]
        [TestCase("byeol", "축제")]
        [TestCase("sora", "바다")]
        public void 만나는_곳_힌트는_권_장소_이름을_말한다(string id, string place) {
            var hint = FriendCards.MeetHint(id, r => r == "market" ? "시장" : r == "festival" ? "축제" : r == "sea" ? "바다" : r);

            StringAssert.Contains(place, hint);
            StringAssert.DoesNotContain("?", hint);
        }

        [Test]
        public void 모르는_주민이나_지역_이름을_모르면_이야기를_진행하면_만나요() {
            Assert.AreEqual(FriendCards.DefaultHint, FriendCards.MeetHint("unknown", r => r));
            Assert.AreEqual(FriendCards.DefaultHint, FriendCards.MeetHint("sue", r => r));
            Assert.AreEqual(FriendCards.DefaultHint, FriendCards.MeetHint("mori", null), "지역 이름을 못 구하면");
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
            Assert.AreEqual(4, FriendsLayout.Rows(12));
            Assert.AreEqual(1, FriendsLayout.Rows(3));
            Assert.AreEqual(1, FriendsLayout.Rows(0));
        }

        [TestCase(0, "답례 30에서", "가구 80에서")]
        [TestCase(35, "답례 받을 수 있음", "가구 80에서")]
        [TestCase(80, "답례 받을 수 있음", "가구 받을 수 있음")]
        public void 카드는_답례와_가구_보상_칸을_보여_준다(int affinity, string thanks, string furniture) {
            var card = FriendCards.Of(Grandma, true, NeighborState.None.With(new Friend("grandma", affinity)), 10);

            Assert.AreEqual(thanks, card.ThanksText);
            Assert.AreEqual(furniture, card.FurnitureText);
            Assert.AreEqual(affinity, card.Affinity);
            StringAssert.DoesNotContain("?", card.ThanksText + card.FurnitureText);
        }

        [Test]
        public void 받은_보상은_받음이다() {
            var state = NeighborState.None.With(new Friend("grandma", 90, 0, 0, false, true, true));

            var card = FriendCards.Of(Grandma, true, state, 10);

            Assert.AreEqual("답례 받음", card.ThanksText);
            Assert.AreEqual("가구 받음", card.FurnitureText);
        }

        [Test]
        public void 전용_가구가_없는_주민은_가구_칸이_없다() {
            var card = FriendCards.Of(Grandma, true, NeighborState.None, 10, null, false);

            Assert.IsEmpty(card.FurnitureText);
        }

        [Test]
        public void 못_만난_주민은_보상_칸이_없다() {
            var card = FriendCards.Of(Grandma, false, NeighborState.None, 10);

            Assert.IsNull(card.ThanksText);
            Assert.IsNull(card.FurnitureText);
        }
    }
}
