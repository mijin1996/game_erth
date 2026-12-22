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
        private static ISet<string> All() {
            return new HashSet<string> { "쿰", "탄", "수", "소라", "파랑", "도리", "모리", "루루", "콘", "삐삐", "두두", "별" };
        }

        [TestCase(2, "쿰")]
        [TestCase(4, "탄")]
        [TestCase(6, "수")]
        [TestCase(9, "소라")]
        [TestCase(27, "별")]
        [TestCase(34, "수")]
        public void 생일은_계절의_짝수날이다(int day, string expected) {
            Assert.AreEqual(expected, NeighborService.BirthdayOf(day, All()));
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(7)]
        public void 생일이_아닌_날은_없다(int day) {
            Assert.IsNull(NeighborService.BirthdayOf(day, All()));
        }

        [Test]
        public void 마을에_없는_주민은_생일을_쇠지_않는다() {
            var some = new HashSet<string> { "탄" };

            Assert.IsNull(NeighborService.BirthdayOf(2, some));
            Assert.AreEqual("탄", NeighborService.BirthdayOf(4, some));
        }

        [Test]
        public void 하루_전에_알린다() {
            Assert.AreEqual("쿰", NeighborService.BirthdayTomorrow(1, All()));
            Assert.IsNull(NeighborService.BirthdayTomorrow(2, All()));
        }

        [Test]
        public void 답례_가구는_주민마다_다르다() {
            var gifts = new HashSet<string>();
            foreach (var who in new[] { "쿰", "탄", "수", "소라", "파랑", "도리", "모리", "루루", "콘", "삐삐", "두두", "별" }) {
                gifts.Add(NeighborService.BirthdayGiftOf(who));
            }
            Assert.AreEqual(12, gifts.Count);
            Assert.AreEqual("빵 바구니", NeighborService.BirthdayGiftOf("쿰"));
            Assert.IsNull(NeighborService.BirthdayGiftOf("모르는 주민"));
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
