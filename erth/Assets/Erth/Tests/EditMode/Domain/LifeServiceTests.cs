using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests.Domain {
    public class LifeServiceTests {
        private static LifeState Grown() {
            var s = LifeService.Plant(LifeService.Empty, 3, 4, ItemId.Strawberry);
            for (int day = 0; day < 2; day++) {
                s = LifeService.NextDay(LifeService.Water(s, 3, 4), 0, false).state;
            }
            return s;
        }

        [Test]
        public void 물을_준_날만_자라고_다_자라면_거둔다() {
            var s = LifeService.Plant(LifeService.Empty, 3, 4, ItemId.Strawberry);
            s = LifeService.NextDay(s, 0, false).state;
            Assert.AreEqual(0, LifeService.PlotAt(s, 3, 4).Days);

            s = LifeService.Harvest(Grown(), 3, 4);

            Assert.AreEqual(1, LifeService.CountOf(s, ItemId.Strawberry));
            Assert.IsNull(LifeService.PlotAt(s, 3, 4));
        }

        [Test]
        public void 자동_물주기면_물을_안_줘도_자란다() {
            var s = LifeService.Plant(LifeService.Empty, 1, 1, ItemId.Potato);

            s = LifeService.NextDay(s, 0, true).state;

            Assert.AreEqual(1, LifeService.PlotAt(s, 1, 1).Days);
        }

        [Test]
        public void 작물_둘로_요리를_만들고_먹으면_버프가_생긴다() {
            var s = LifeService.Restore(null, new[] { 2 }, null, -1);

            s = LifeService.Cook(s, ItemId.Jam);
            s = LifeService.Eat(s, ItemId.Jam);

            Assert.AreEqual(0, LifeService.CountOf(s, ItemId.Strawberry));
            Assert.AreEqual(0, LifeService.CountOf(s, ItemId.Jam));
            Assert.AreEqual((int)ItemId.Jam, s.Buff);
            Assert.AreEqual(-1, LifeService.NextDay(s, 0, false).state.Buff);
        }

        [Test]
        public void 진열한_것은_다음_날_상점_레벨만큼_더_받고_팔린다() {
            var s = LifeService.Restore(null, new[] { 7 }, null, -1);
            for (int i = 0; i < 7; i++) {
                s = LifeService.Display(s, ItemId.Strawberry);
            }
            Assert.AreEqual(LifeService.StallSlots, s.Stall.Count);
            Assert.AreEqual(1, LifeService.CountOf(s, ItemId.Strawberry));

            var (after, gold) = LifeService.NextDay(s, 3, false);

            Assert.AreEqual(9 * 6, gold);   // 7G + 30% = 9G
            Assert.IsEmpty(after.Stall);
        }

        [Test]
        public void 밭을_옮기면_작물도_따라간다() {
            var s = LifeService.MovePlot(Grown(), 3, 4, 8, 9);

            Assert.IsNull(LifeService.PlotAt(s, 3, 4));
            Assert.IsTrue(LifeService.IsRipe(LifeService.PlotAt(s, 8, 9)));
        }
    
        [Test]
        public void 바다_물고기는_물고기이고_이름과_값이_있다() {
            // Arrange · Act · Assert
            Assert.IsTrue(LifeService.IsFish(ItemId.Seafish));
            Assert.AreEqual("도미", LifeService.NameOf(ItemId.Seafish));
            Assert.Greater(LifeService.SellPrice(ItemId.Seafish, 0), LifeService.SellPrice(ItemId.Cherrysalmon, 0) - 5);
        }

        [Test]
        public void 바다_물고기를_얻으면_개수가_는다() {
            // Arrange
            var s = LifeService.Empty;
            // Act
            s = LifeService.Gain(s, ItemId.Seafish);
            // Assert
            Assert.AreEqual(1, LifeService.CountOf(s, ItemId.Seafish));
        }

        [Test]
        public void 물고기가_하나_모자란_옛_저장도_읽고_바다_물고기는_0이다() {
            // Arrange: 옛 저장은 아이템이 21종
            var old = new System.Collections.Generic.List<int>(new int[21]);
            old[(int)ItemId.Minnow] = 3;
            // Act
            var s = LifeService.Restore(new FarmPlot[0], old, new int[0], -1);
            // Assert
            Assert.AreEqual(3, LifeService.CountOf(s, ItemId.Minnow));
            Assert.AreEqual(0, LifeService.CountOf(s, ItemId.Seafish));
        }
    }
}
