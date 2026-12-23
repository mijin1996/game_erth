using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests.Domain {
    public class GuideServiceTests {
        private static readonly GuideFacts Nothing = new GuideFacts(false, 0, 0, 0, 0, 0, false, 0, 0, 0, false, 1);

        [Test]
        public void 조건을_못_채우면_그대로다() {
            var (state, done) = GuideService.Advance(new GuideState(GuideStep.Grandma, 1), Nothing);
            Assert.AreEqual(GuideStep.Grandma, state.Step);
            Assert.AreEqual(0, done.Count);
        }

        [Test]
        public void 이미_채운_목표는_이어서_넘긴다() {
            var (state, done) = GuideService.Advance(new GuideState(GuideStep.Grandma, 1), Nothing with { Talked = true, Flowers = 1, Houses = 1 });
            Assert.AreEqual(GuideStep.Fields, state.Step);
            Assert.AreEqual(3, done.Count);
        }

        [Test]
        public void 잠_목표는_날이_바뀌어야_끝난다() {
            var sleep = new GuideState(GuideStep.Sleep1, 1);
            Assert.AreEqual(GuideStep.Sleep1, GuideService.Advance(sleep, Nothing with { DryPlots = 4 }).state.Step);
            var next = GuideService.Advance(sleep, Nothing with { Day = 2, DryPlots = 4 }).state;
            Assert.AreEqual(new GuideState(GuideStep.Water, 2), next);
        }

        [Test]
        public void 팔면_마지막_목표까지_끝난다() {
            var (state, _) = GuideService.Advance(new GuideState(GuideStep.Harvest, 3), Nothing with { Sold = true, Shops = 1 });
            Assert.AreEqual(GuideStep.Done, state.Step);
        }

        [Test]
        public void 예전_저장은_안내하지_않는다() {
            Assert.AreEqual(GuideStep.Off, GuideService.Advance(new GuideState(GuideStep.Off, 1), Nothing with { Talked = true }).state.Step);
        }
    }
}
