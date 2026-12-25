using System;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests.Domain {
    public class LivingServiceTests {
        [Test]
        public void 손님은_진열한_것_하나를_판매가로_산다() {
            var items = new int[21];
            var state = new LifeState(new FarmPlot[0], items, new[] { ItemId.Strawberry, ItemId.Jam });
            var (next, item, gold) = LivingService.SellOne(state, 0);
            Assert.AreEqual(ItemId.Strawberry, item);
            Assert.AreEqual(7, gold);
            Assert.AreEqual(1, next.Stall.Count);
        }

        [Test]
        public void 진열한_것이_없으면_팔지_않는다() {
            Assert.IsNull(LivingService.SellOne(LifeService.Empty, 0).item);
        }

        [Test]
        public void 입질_뒤_제때_당기면_낚는다() {
            var (state, happened) = LivingService.Tick(LivingService.Cast(0f), 2f);
            Assert.AreEqual(FishEvent.Bite, happened);
            Assert.AreEqual(FishEvent.Caught, LivingService.Reel(state).happened);
        }

        [Test]
        public void 일찍_당기거나_늦으면_놓친다() {
            Assert.AreEqual(FishEvent.Early, LivingService.Reel(LivingService.Cast(1f)).happened);
            var bite = LivingService.Tick(LivingService.Cast(0f), 2f).state;
            Assert.AreEqual(FishEvent.Missed, LivingService.Tick(bite, 1f).happened);
        }

        [Test]
        public void 계절과_밤낮이_물고기를_정한다() {
            Assert.AreEqual(ItemId.Minnow, LivingService.FishOf(0, false));
            Assert.AreEqual(ItemId.Cherrysalmon, LivingService.FishOf(3, true));
            Assert.IsFalse(LifeService.IsDish(ItemId.Minnow));
        }

        [Test]
        public void 마을에_없는_사람은_부탁을_건너뛴다() {
            var (who, _) = LivingService.RequestOf(2, 0, new[] { true, true, false, false });
            Assert.AreEqual(0, who);
        }

        [Test]
        public void 도감은_얻은_종류를_센다() {
            int found = LivingService.Mark(LivingService.Mark(0, ItemId.Jam), ItemId.Jam);
            Assert.AreEqual(1, LivingService.CountFound(found));
            Assert.IsTrue(LivingService.Has(found, ItemId.Jam));
        }
    
        [Test]
        public void 바다에서는_바다_물고기를_잡고_연못에서는_계절_물고기를_잡는다() {
            Assert.AreEqual(ItemId.Seafish, LivingService.Catch(true, 1, false));
            Assert.AreEqual(LivingService.FishOf(1, false), LivingService.Catch(false, 1, false));
        }

        [Test]
        public void 수집_도감은_바다_물고기까지_센다() {
            Assert.AreEqual(Enum.GetValues(typeof(ItemId)).Length, LivingService.CollectionSize);
        }
    }
}
