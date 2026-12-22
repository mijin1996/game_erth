using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    public class DayClockServiceTests {
        // 아침 05시 4분 · 낮 10시 7분 · 노을 17시 1분 · 밤 20시 8분
        private static readonly DayClockSpec Spec = new DayClockSpec(5f, 10f, 17f, 20f, 240f, 420f, 60f, 480f);

        private static ClockState After(float seconds) {
            return DayClockService.Advance(ClockState.Start, seconds, Spec);
        }

        [Test]
        public void 새_이야기는_1일차_05시_아침이다() {
            Assert.AreEqual(1, ClockState.Start.Day);
            Assert.AreEqual(5f, DayClockService.Hour(ClockState.Start, Spec), 1e-3);
            Assert.AreEqual(DayPhase.Morning, DayClockService.Phase(ClockState.Start, Spec));
        }

        [Test]
        public void 구간_길이가_지나면_다음_구간이다() {
            Assert.AreEqual(DayPhase.Noon, DayClockService.Phase(After(240f), Spec));
            Assert.AreEqual(DayPhase.Dusk, DayClockService.Phase(After(660f), Spec));
            Assert.AreEqual(DayPhase.Night, DayClockService.Phase(After(720f), Spec));
        }

        [Test]
        public void 게임_시각은_구간_안에서_고르게_흐른다() {
            Assert.AreEqual(7.5f, DayClockService.Hour(After(120f), Spec), 1e-3);
            Assert.AreEqual(10f, DayClockService.Hour(After(240f), Spec), 1e-3);
            Assert.AreEqual(0.5f, DayClockService.Hour(After(720f + 240f), Spec), 1e-3);
        }

        [Test]
        public void 밤이_끝나면_다음_날_아침이다() {
            var next = After(1200f);
            Assert.AreEqual(2, next.Day);
            Assert.AreEqual(0f, next.Seconds, 1e-3);
        }

        [Test]
        public void 잠자면_다음_날_아침이다() {
            var next = DayClockService.Sleep(new ClockState(3, 700f));
            Assert.AreEqual(4, next.Day);
            Assert.AreEqual(0f, next.Seconds, 1e-3);
        }

        [Test]
        public void 오늘_한_일은_번_골드만_센다() {
            var t = DayTally.Empty.AddKill().AddKill().AddBuilt().AddGold(5).AddGold(-3).AddGold(2);
            Assert.AreEqual(new DayTally(2, 7, 1), t);
        }

        [Test]
        public void 구간_이름() {
            Assert.AreEqual("아침", DayClockService.PhaseName(DayPhase.Morning));
            Assert.AreEqual("밤", DayClockService.PhaseName(DayPhase.Night));
        }

        [Test]
        public void 흐른_시간이_없거나_음수면_그대로다() {
            Assert.AreEqual(0f, After(0f).Seconds, 1e-3);
            Assert.AreEqual(0f, After(-5f).Seconds, 1e-3);
        }

        [Test]
        public void 계절은_7일마다_바뀌고_28일_뒤_봄이다() {
            Assert.AreEqual("봄", DayClockService.SeasonName(7));
            Assert.AreEqual("여름", DayClockService.SeasonName(8));
            Assert.AreEqual("겨울", DayClockService.SeasonName(28));
            Assert.AreEqual("봄", DayClockService.SeasonName(29));
            Assert.AreEqual(1, DayClockService.DayOfSeason(8));
            Assert.AreEqual(7, DayClockService.DayOfSeason(28));
        }
    }
}
