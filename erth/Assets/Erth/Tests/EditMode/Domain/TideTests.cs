using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    public sealed class TideTests {
        private const float Period = 6f;
        private static readonly DayClockSpec Clock = TestConfig.Load().DayNight.Clock;

        // 뭍 두 곳(0~10, 20~30)과 그 사이 갯벌(10~20). 칸 좌표는 위에서 아래로
        private static readonly RegionSpec Sea = new RegionSpec("sea", "바다", 48, 32, new GridPoint(3f, 16f),
            Period, new[] { new GridArea(1, 8, 10, 24), new GridArea(20, 8, 30, 24) }, new[] { new GridArea(10, 14, 20, 18) });

        [Test]
        public void 게임_시각_6시간마다_밀물과_썰물이_바뀐다() {
            Assert.IsFalse(TideService.IsHighAt(5.9f, Period));
            Assert.IsTrue(TideService.IsHighAt(6f, Period));
            Assert.IsTrue(TideService.IsHighAt(11.9f, Period));
            Assert.IsFalse(TideService.IsHighAt(12f, Period));
            Assert.IsTrue(TideService.IsHighAt(30f, Period));
        }

        [Test]
        public void 물때_길이가_0이면_물때가_없다() {
            Assert.IsFalse(TideService.IsHighAt(7f, 0f));
        }

        [Test]
        public void 절대_시각은_하루가_넘어도_이어진다() {
            var start = TideService.AbsoluteHour(new ClockState(1, 0f), Clock);
            var nextMorning = TideService.AbsoluteHour(new ClockState(2, 0f), Clock);
            var beforeMidnight = TideService.AbsoluteHour(new ClockState(1, Clock.DaySeconds - 0.01f), Clock);

            Assert.AreEqual(Clock.MorningHour, start, 0.01f);
            Assert.AreEqual(start + 24f, nextMorning, 0.01f);
            Assert.AreEqual(nextMorning, beforeMidnight, 0.05f);
        }

        [Test]
        public void 다음_바뀜까지_실제_초를_알려_준다() {
            // 아침 5시에서 6시까지 1게임시간: 아침 구간이 5시간 = 240초
            var tide = TideService.Evaluate(new ClockState(1, 0f), Clock, Period);

            Assert.IsFalse(tide.IsHigh);
            Assert.AreEqual(Clock.MorningSeconds / (Clock.NoonHour - Clock.MorningHour), tide.SecondsToChange, 0.5f);
        }

        [Test]
        public void 하루에_낮_썰물이_한_번_이상_온다() {
            for (int day = 1; day <= 14; day++) {
                bool sawLow = false;
                for (float s = 0f; s < Clock.MorningSeconds + Clock.NoonSeconds + Clock.DuskSeconds; s += 5f) {
                    sawLow |= !TideService.Evaluate(new ClockState(day, s), Clock, Period).IsHigh;
                }
                Assert.IsTrue(sawLow, "낮 썰물 없음: " + day + "일차");
            }
        }

        [Test]
        public void 갯벌은_썰물에만_걸을_수_있고_물_위는_늘_막혀_있다() {
            Assert.IsTrue(TideService.IsWalkable(Sea, false, 15f, 16f));
            Assert.IsFalse(TideService.IsWalkable(Sea, true, 15f, 16f));
            Assert.IsTrue(TideService.IsWalkable(Sea, true, 5f, 16f));
            Assert.IsFalse(TideService.IsWalkable(Sea, false, 15f, 5f));
        }

        [Test]
        public void 뭍_표시가_없는_지역은_어디든_걸을_수_있다() {
            var plain = new RegionSpec("island", "숲 섬", 48, 32, new GridPoint(1f, 1f));

            Assert.IsTrue(TideService.IsWalkable(plain, true, 30f, 30f));
        }

        [Test]
        public void 밀물에_갯벌_위에_있으면_가까운_뭍으로_옮긴다() {
            var left = TideService.NearestDry(Sea, 11f, 16f);
            var right = TideService.NearestDry(Sea, 19f, 16f);

            Assert.IsTrue(TideService.IsWalkable(Sea, true, left.X, left.Y));
            Assert.Less(left.X, 10.5f);
            Assert.Greater(right.X, 19.5f);
            Assert.IsTrue(TideService.IsWalkable(Sea, true, right.X, right.Y));
        }
    }
}
