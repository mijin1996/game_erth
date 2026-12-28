using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Common;
using System.Collections.Generic;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests.Domain {
    public class SeasonEventTests {
        [TestCase(1, 6)]
        [TestCase(5, 2)]
        [TestCase(7, 0)]
        [TestCase(8, 6)]
        public void 행사까지_남은_날을_센다(int day, int expected) {
            Assert.AreEqual(expected, SeasonEventService.DaysUntilEvent(day));
        }

        [Test]
        public void 행사는_계절의_7일차다() {
            Assert.IsTrue(SeasonEventService.IsEventDay(7));
            Assert.IsTrue(SeasonEventService.IsEventDay(28));
            Assert.IsFalse(SeasonEventService.IsEventDay(6));
        }

        [Test]
        public void 기념품은_행사_날에_계절마다_한_번만_받는다() {
            var owned = new HashSet<int>();

            Assert.IsFalse(SeasonEventService.CanReceiveKeepsake(6, owned));
            Assert.IsTrue(SeasonEventService.CanReceiveKeepsake(7, owned));
            owned.Add(0);
            Assert.IsFalse(SeasonEventService.CanReceiveKeepsake(7, owned));
            Assert.IsTrue(SeasonEventService.CanReceiveKeepsake(14, owned));
        }

        [Test]
        public void 한_해가_지난_봄에도_이미_가진_기념품은_받지_않는다() {
            var owned = new HashSet<int> { 0 };

            Assert.IsFalse(SeasonEventService.CanReceiveKeepsake(35, owned));
        }

        [Test]
        public void 네_종을_모으면_사계절_모자() {
            var owned = new HashSet<int> { 0, 1, 2 };
            Assert.IsFalse(SeasonEventService.HasAllKeepsakes(owned));
            owned.Add(3);
            Assert.IsTrue(SeasonEventService.HasAllKeepsakes(owned));
        }

        [TestCase(50, 7, 40)]
        [TestCase(50, 6, 50)]
        [TestCase(33, 7, 27)]
        public void 행사_날에는_가구가_이십_퍼센트_싸다(int price, int day, int expected) {
            Assert.AreEqual(expected, SeasonEventService.FurniturePrice(price, day));
        }
    }

    public class NeighborTests {
        private static readonly NeighborSpec Grandma = new NeighborSpec("grandma", "할머니", 0, 3, ItemId.Potato,
            new[] { "첫째", "둘째", "셋째" }, 5, new WardrobeGift(LookPart.Top, 2));
        private static readonly NeighborSpec Bori = new NeighborSpec("bori", "보리", 0, 5, ItemId.Strawberry,
            new[] { "빵" }, 5, new WardrobeGift(LookPart.Hat, 1));
        private static readonly NeighborSpec[] Specs = { Grandma, Bori };
        private static readonly string[] Everyone = { "grandma", "bori" };

        private static GiftOutcome Ok(Result<GiftOutcome, NeighborError> r) => ((Result<GiftOutcome, NeighborError>.Success)r).Data;

        [TestCase(3, "grandma")]
        [TestCase(5, "bori")]
        [TestCase(31, "grandma")]
        public void 생일은_데이터의_계절과_날이다(int day, string expected) {
            Assert.AreEqual(expected, NeighborService.BirthdayOf(day, Specs, Everyone).Id);
        }

        [Test]
        public void 마을에_없는_주민과_생일이_아닌_날은_없다() {
            Assert.IsNull(NeighborService.BirthdayOf(5, Specs, new[] { "grandma" }));
            Assert.IsNull(NeighborService.BirthdayOf(2, Specs, Everyone));
        }

        [Test]
        public void 소식은_하루_한_번_정해지고_다음날은_다른_주민이다() {
            var day1 = NeighborService.Roll(NeighborState.None, 1, Everyone);
            var day2 = NeighborService.Roll(day1, 2, Everyone);

            Assert.AreSame(day1, NeighborService.Roll(day1, 1, Everyone));
            Assert.AreNotEqual(day1.News, day2.News);
        }

        [Test]
        public void 소식을_들으면_삼_다시_말하면_그대로다() {
            var state = new NeighborState(4, "grandma", false, NeighborState.None.Friends);

            var first = NeighborService.Talk(state, Grandma, 4);
            var again = NeighborService.Talk(first.State, Grandma, 4);

            Assert.AreEqual("둘째", first.News);
            Assert.AreEqual(3, first.State.Of("grandma").Affinity);
            Assert.IsNull(again.News);
            Assert.AreEqual(3, again.State.Of("grandma").Affinity);
        }

        [TestCase(0, 1)]
        [TestCase(9, 10)]
        [TestCase(10, 12)]
        [TestCase(40, 42)]
        [TestCase(99, 100)]
        [TestCase(100, 100)]
        [Test]
        public void 대화_호감은_친구_이상이면_이_아니면_일이고_백을_넘지_않는다(int current, int expected) {
            var state = NeighborState.None.With(new Friend("bori", current));

            var talk = NeighborService.Talk(state, Bori, 2);

            Assert.AreEqual(expected, talk.State.Of("bori").Affinity);
        }

        [Test]
        public void 대화만_해도_서른_날_안에_호감_사십이_된다() {
            var state = NeighborState.None;
            int day = 1;
            while (state.Of("bori").Affinity < 40) {
                state = NeighborService.Talk(state, Bori, day).State;
                day++;
            }
            Assert.LessOrEqual(day - 1, 30);
        }

        [Test]
        public void 소식이_없는_날의_첫_대화는_일이다() {
            var talk = NeighborService.Talk(NeighborState.None, Bori, 2);

            Assert.IsNull(talk.News);
            Assert.AreEqual(1, talk.State.Of("bori").Affinity);
        }

        [Test]
        public void 선물은_좋아하는_것이_먼저고_없으면_가장_많은_것이다() {
            Assert.AreEqual(ItemId.Potato, NeighborService.GiftChoice(Grandma, id => id == ItemId.Potato ? 1 : id == ItemId.Corn ? 9 : 0));
            Assert.AreEqual(ItemId.Corn, NeighborService.GiftChoice(Grandma, id => id == ItemId.Corn ? 9 : id == ItemId.Jam ? 2 : 0));
            Assert.IsNull(NeighborService.GiftChoice(Grandma, id => 0));
        }

        [Test]
        public void 선물은_하루_한_번이고_생일_첫_선물을_기억한다() {
            var birthday = Ok(NeighborService.Give(NeighborState.None, Grandma, ItemId.Corn, 3));
            var twice = NeighborService.Give(birthday.State, Grandma, ItemId.Potato, 3);
            var nextYear = Ok(NeighborService.Give(birthday.State, Grandma, ItemId.Potato, 31));

            Assert.AreEqual(20, birthday.Gain);
            Assert.IsTrue(birthday.IsFirstBirthday);
            Assert.AreEqual(NeighborError.AlreadyGifted, ((Result<GiftOutcome, NeighborError>.Failure)twice).Error);
            Assert.IsFalse(nextYear.IsFirstBirthday);
            Assert.IsTrue(nextYear.IsFavorite);
            Assert.AreEqual(40, nextYear.State.Of("grandma").Affinity);
        }

        [Test]
        public void 주민_표는_데이터에_있고_지금_마을_주민이다() {
            var list = TestConfig.Load().Neighbors;

            CollectionAssert.AreEquivalent(new[] { "grandma", "bori", "momo", "sue", "sora", "dori", "mori", "ruru", "con", "pipi", "dudu", "byeol" }, list.Select(n => n.Id).ToArray());
            Assert.AreEqual(ItemId.Potato, list.First(n => n.Id == "grandma").Likes);
        }

        [Test]
        public void 소식은_어제_그_주민을_빼고_뽑는다() {
            var who = new[] { "쿰", "탄" };
            for (int day = 1; day <= 30; day++) {
                Assert.AreNotEqual("쿰", NeighborService.PickNews(day, who, "쿰"), "day " + day);
            }
        }

        [Test]
        public void 주민이_한_명이면_어제와_같아도_그_주민이다() {
            Assert.AreEqual("쿰", NeighborService.PickNews(3, new[] { "쿰" }, "쿰"));
        }

        [Test]
        public void 주민이_없으면_소식이_없다() {
            Assert.IsNull(NeighborService.PickNews(3, new string[0], null));
        }

        [Test]
        public void 같은_날은_같은_주민이다() {
            var who = new[] { "쿰", "탄", "수" };

            Assert.AreEqual(NeighborService.PickNews(5, who, null), NeighborService.PickNews(5, who, null));
        }

        [TestCase(0, true, false, 20)]
        [TestCase(0, false, true, 8)]
        [TestCase(0, false, false, 3)]
        [TestCase(95, true, false, 100)]
        public void 선물_호감은_생일이면_이십_올라_최대_백이다(int current, bool birthday, bool favorite, int expected) {
            Assert.AreEqual(expected, NeighborService.AffinityAfterGift(current, birthday, favorite));
        }

        [Test]
        public void 소식은_호감_삼이다() {
            Assert.AreEqual(13, NeighborService.AffinityAfterNews(10));
            Assert.AreEqual(100, NeighborService.AffinityAfterNews(99));
        }
    }
}
