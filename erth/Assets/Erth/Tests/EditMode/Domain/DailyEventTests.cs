using System.Collections.Generic;
using NUnit.Framework;
using Erth.Data.Mapper;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Tests {
    public sealed class DailyEventTests {
        private static readonly DailyEventSpec SPEC = DailyEventSpec.Default;
        private const int SUMMER_DAY = 9;
        private const int WINTER_DAY = 23;

        // 가짜 랜덤: 몇 개 가운데 고르는지 적어 두고 정해 준 순서를 돌려준다
        private static DailyEventState Roll(int day, int pick, bool hasShop = true, bool hasField = true,
            DailyEventState previous = null, List<int> counts = null) {
            return DailyEventService.Roll(previous ?? DailyEventState.None, day, SPEC, hasShop, hasField, n => {
                counts?.Add(n);
                return pick;
            });
        }

        [Test]
        public void 첫날에는_사건이_없다() {
            var state = Roll(1, 0);

            Assert.AreEqual(DailyEventKind.None, state.Kind);
            Assert.AreEqual(1, state.Day);
        }

        [Test]
        public void 둘째날부터_사건이_하나_생긴다() {
            var state = Roll(2, 0);

            Assert.AreNotEqual(DailyEventKind.None, state.Kind);
            Assert.IsFalse(state.IsClaimed);
        }

        [Test]
        public void 상점과_밭이_없으면_상인과_비는_후보가_아니다() {
            var counts = new List<int>();

            Roll(2, 0, hasShop: false, hasField: false, counts: counts);
            Roll(2, 0, counts: counts);

            CollectionAssert.AreEqual(new[] { 2, 4 }, counts);
        }

        [Test]
        public void 겨울에는_비가_오지_않는다() {
            for (int pick = 0; pick < 4; pick++) {
                Assert.AreNotEqual(DailyEventKind.Rain, Roll(WINTER_DAY, pick).Kind);
            }
        }

        [Test]
        public void 전날과_같은_사건은_나오지_않는다() {
            var yesterday = Roll(SUMMER_DAY, 0);

            for (int pick = 0; pick < 3; pick++) {
                Assert.AreNotEqual(yesterday.Kind, Roll(SUMMER_DAY + 1, pick, previous: yesterday).Kind);
            }
        }

        [Test]
        public void 같은_날은_다시_뽑지_않는다() {
            var first = Roll(3, 1).Claimed();

            var again = Roll(3, 3, hasShop: false, previous: first);

            Assert.AreEqual(first, again);
        }

        [Test]
        public void 범위를_벗어난_랜덤_값도_후보_안에서_고른다() {
            Assert.AreNotEqual(DailyEventKind.None, Roll(2, 99).Kind);
            Assert.AreNotEqual(DailyEventKind.None, Roll(2, -1).Kind);
        }

        [Test]
        public void 일차로_정한_랜덤은_같은_날_같은_값이고_범위_안이다() {
            var seen = new HashSet<int>();
            for (int day = 1; day <= 60; day++) {
                int value = DailyEventService.PickByDay(day)(4);
                Assert.AreEqual(value, DailyEventService.PickByDay(day)(4));
                Assert.That(value, Is.InRange(0, 3));
                seen.Add(value);
            }

            Assert.AreEqual(4, seen.Count);
        }

        [Test]
        public void 상인이_온_날은_판_값이_올림으로_반_더_붙는다() {
            var merchant = new DailyEventState(2, DailyEventKind.Merchant, false);

            Assert.AreEqual(11, DailyEventService.SaleGold(7, merchant, SPEC));
            Assert.AreEqual(0, DailyEventService.SaleGold(0, merchant, SPEC));
            Assert.AreEqual(7, DailyEventService.SaleGold(7, DailyEventState.None, SPEC));
        }

        [Test]
        public void 비_오는_날만_밭에_물이_든다() {
            Assert.IsTrue(DailyEventService.WatersFields(new DailyEventState(2, DailyEventKind.Rain, false)));
            Assert.IsFalse(DailyEventService.WatersFields(DailyEventState.None));
        }

        [Test]
        public void 보물은_하루에_한_번만_얻는다() {
            var today = new DailyEventState(2, DailyEventKind.RiftTreasure, false);

            var first = DailyEventService.Claim(today, DailyEventKind.RiftTreasure);
            var claimed = ((Result<DailyEventState, DailyEventError>.Success)first).Data;
            var second = DailyEventService.Claim(claimed, DailyEventKind.RiftTreasure);

            Assert.IsTrue(claimed.IsClaimed);
            Assert.AreEqual(DailyEventError.AlreadyClaimed, ((Result<DailyEventState, DailyEventError>.Failure)second).Error);
        }

        [Test]
        public void 오늘_사건이_아니면_보상이_없다() {
            var result = DailyEventService.Claim(DailyEventState.None, DailyEventKind.GoldenSlime);

            Assert.AreEqual(DailyEventError.NotToday, ((Result<DailyEventState, DailyEventError>.Failure)result).Error);
        }

        [Test]
        public void 보물이_있는_균열은_일차로_정하고_균열이_없으면_없다() {
            Assert.AreEqual(DailyEventService.RiftIndex(5, 4), DailyEventService.RiftIndex(5, 4));
            Assert.That(DailyEventService.RiftIndex(5, 4), Is.InRange(0, 3));
            Assert.AreEqual(-1, DailyEventService.RiftIndex(5, 0));
        }

        [Test]
        public void 공유_데이터에_사건_수치와_문구가_있다() {
            var spec = TestConfig.Load().Events;

            Assert.AreEqual(2, spec.FirstDay);
            Assert.AreEqual(150, spec.MerchantPricePercent);
            Assert.AreEqual(15, spec.GoldenGold);
            Assert.AreEqual(25, spec.TreasureGold);
            Assert.IsNotEmpty(spec.LineOf(DailyEventKind.Merchant));
            Assert.IsEmpty(spec.LineOf(DailyEventKind.None));
        }

        [Test]
        public void 저장한_사건은_그대로_읽힌다() {
            var state = Sample(new DailyEventState(4, DailyEventKind.RiftTreasure, true));

            var loaded = state.ToDto().ToModel();

            Assert.AreEqual(state.Event, loaded.Event);
        }

        [Test]
        public void 사건_칸이_없는_옛_저장은_사건_없음으로_읽는다() {
            var dto = Sample(null).ToDto();

            Assert.AreEqual(DailyEventState.None, dto.ToModel().Event ?? DailyEventState.None);
        }

        [Test]
        public void 모르는_사건_번호는_사건_없음으로_읽는다() {
            var dto = Sample(new DailyEventState(4, DailyEventKind.Rain, false)).ToDto();
            dto.eventKind = 99;

            Assert.AreEqual(DailyEventKind.None, dto.ToModel().Event.Kind);
        }

        private static SaveState Sample(DailyEventState today) {
            return new SaveState("나", Look.Default, 0, 0, 0, new PlacedBuildingState[0],
                new StorySnapshot(StoryStage.Book, new bool[4], 0f, false, false, false, 0f),
                false, 0f, 6, 6, 0, 0, new string[0], Event: today);
        }
    }
}
