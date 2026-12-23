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
            Assert.AreEqual(GuideStep.Forest, state.Step);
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
        public void 집을_지으면_숲을_찾고_하루를_만나면_연습_침공이다() {
            var forest = GuideService.Advance(new GuideState(GuideStep.House, 1), Nothing with { Houses = 1 }).state;
            var raid = GuideService.Advance(forest, Nothing with { MetHaru = true }).state;

            Assert.AreEqual(GuideStep.Forest, forest.Step);
            Assert.AreEqual(GuideStep.Raid, raid.Step);
        }

        [Test]
        public void 연습_침공을_막으면_밭을_만든다() {
            var raid = new GuideState(GuideStep.Raid, 1);

            Assert.AreEqual(GuideStep.Raid, GuideService.Advance(raid, Nothing).state.Step);
            Assert.AreEqual(GuideStep.Fields, GuideService.Advance(raid, Nothing with { PracticeDone = true }).state.Step);
        }

        [Test]
        public void 목표_번호는_나오는_순서다() {
            Assert.AreEqual(14, GuideService.Count);
            Assert.AreEqual(4, GuideService.NumberOf(GuideStep.Forest));
            Assert.AreEqual(5, GuideService.NumberOf(GuideStep.Raid));
            Assert.AreEqual(15, GuideService.NumberOf(GuideStep.Done));
            Assert.AreEqual(0, GuideService.NumberOf(GuideStep.Off));
        }

        [Test]
        public void 저장한_단계를_그대로_읽고_모르는_값은_안전하게_읽는다() {
            Assert.AreEqual(GuideStep.Raid, GuideService.Restore((int)GuideStep.Raid, 1, true).Step);
            Assert.AreEqual(GuideStep.Done, GuideService.Restore((int)GuideStep.Done, 1, false).Step);
            Assert.AreEqual(GuideStep.Off, GuideService.Restore(99, 1, false).Step);
            Assert.AreEqual(GuideStep.Off, GuideService.Restore(-1, 1, false).Step);
        }

        [Test]
        public void 하루를_못_만난_예전_저장은_숲_찾기부터_잇는다() {
            Assert.AreEqual(GuideStep.Forest, GuideService.Restore((int)GuideStep.Plant, 2, false).Step);
            Assert.AreEqual(GuideStep.Plant, GuideService.Restore((int)GuideStep.Plant, 2, true).Step);
            Assert.AreEqual(GuideStep.House, GuideService.Restore((int)GuideStep.House, 1, false).Step);
        }

        [Test]
        public void 예전_저장은_안내하지_않는다() {
            Assert.AreEqual(GuideStep.Off, GuideService.Advance(new GuideState(GuideStep.Off, 1), Nothing with { Talked = true }).state.Step);
        }
    }
}
