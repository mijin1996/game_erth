using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    public sealed class MarketVolumeTests {
        private static readonly GameConfig Config = TestConfig.Load();
        private static readonly IReadOnlyList<VolumeSpec> Specs = Config.Volumes;
        private const string Market = "market";
        private const string Sea = "sea";

        private static VolumeState Run(VolumeState state, RegionState regions, bool bookOneDone = true) {
            return VolumeService.Tick(Specs, state, bookOneDone, regions).State;
        }

        private static int Done(VolumeState s) => VolumeService.Of(s, Market).Pages.Count(p => p);

        private static VolumeState Sell(VolumeState s, int n) {
            for (int i = 0; i < n; i++) {
                s = VolumeService.RecordSale(Specs, s, true);
            }
            return s;
        }

        // 1장을 끝내고 2장(도리)까지 끝낸 상태
        private static VolumeState AfterRescue() {
            var regions = RegionState.Start.Clear("dori");
            return Run(Run(Sell(Run(VolumeState.None, regions), 5), regions), regions);
        }

        [Test]
        public void 데이터에_시장의_이야기가_네_장으로_있다() {
            var market = Specs.First(v => v.Id == Market);

            Assert.AreEqual("시장의 이야기", market.Name);
            Assert.AreEqual(VolumeService.FirstId, market.OpensAfter);
            CollectionAssert.AreEqual(
                new[] { PageType.SellCount, PageType.RescueNpc, PageType.CookKinds, PageType.PurifyBoss },
                market.Pages.Select(p => p.Type).ToArray());
            Assert.AreEqual(Sea, Specs[0].Id, "바다가 먼저 놓인다");
        }

        [Test]
        public void 숲을_끝내면_바다와_상관없이_3권이_열린다() {
            Assert.IsTrue(VolumeService.IsOpen(Specs, VolumeState.None, Market, true));
            Assert.IsFalse(VolumeService.IsOpen(Specs, VolumeState.None, Market, false));
            Assert.IsFalse(VolumeService.IsComplete(Specs.First(v => v.Id == Sea), VolumeState.None));
        }

        [Test]
        public void 판_수는_1장_차례일_때만_세고_다섯_개면_끝난다() {
            var before = VolumeService.RecordSale(Specs, VolumeState.None, false);
            Assert.AreEqual(0, VolumeService.Of(before, Market).Sold, "숲을 끝내 열리기 전에는 세지 않는다");

            var state = Run(VolumeState.None, RegionState.Start);
            state = Sell(state, 4);
            Assert.AreEqual(0, Done(Run(state, RegionState.Start)));

            state = Run(Sell(state, 3), RegionState.Start);

            Assert.AreEqual(1, Done(state));
            Assert.AreEqual(5, VolumeService.Of(state, Market).Sold, "넘치게 세지 않는다");
        }

        [Test]
        public void 도리를_구출하면_2장이_끝난다() {
            var state = AfterRescue();

            Assert.AreEqual(2, Done(state));
            Assert.AreEqual(1, Done(Run(Sell(Run(VolumeState.None, RegionState.Start), 5), RegionState.Start)), "도리가 없으면 1장에서 멈춘다");
        }

        [Test]
        public void 요리는_종류를_세고_같은_요리는_한_번만_센다() {
            var state = AfterRescue();
            state = VolumeService.RecordDish(Specs, state, ItemId.Jam);
            state = VolumeService.RecordDish(Specs, state, ItemId.Jam);
            state = VolumeService.RecordDish(Specs, state, ItemId.Soup);
            state = VolumeService.RecordDish(Specs, state, ItemId.Bread);
            Assert.AreEqual(3, VolumeService.DishKinds(VolumeService.Of(state, Market)));
            Assert.AreEqual(2, Done(Run(state, RegionState.Start.Clear("dori"))));

            state = VolumeService.RecordDish(Specs, state, ItemId.Pie);
            state = Run(state, RegionState.Start.Clear("dori"));

            Assert.AreEqual(4, VolumeService.DishKinds(VolumeService.Of(state, Market)));
            Assert.AreEqual(3, Done(state));
        }

        [Test]
        public void 요리는_3장_차례_전에는_세지_않는다() {
            var state = VolumeService.RecordDish(Specs, Run(VolumeState.None, RegionState.Start), ItemId.Jam);

            Assert.AreEqual(0, VolumeService.DishKinds(VolumeService.Of(state, Market)));
        }

        [Test]
        public void 요리가_아닌_것은_세지_않는다() {
            var state = VolumeService.RecordDish(Specs, AfterRescue(), ItemId.Strawberry);

            Assert.AreEqual(0, VolumeService.DishKinds(VolumeService.Of(state, Market)));
        }

        [Test]
        public void 저울_도깨비를_정화하면_3권이_완성된다() {
            var regions = RegionState.Start.Clear("dori");
            var state = AfterRescue();
            foreach (var dish in new[] { ItemId.Jam, ItemId.Soup, ItemId.Bread, ItemId.Stirfry }) {
                state = VolumeService.RecordDish(Specs, state, dish);
            }
            state = Run(state, regions);
            Assert.IsFalse(VolumeService.IsComplete(Specs.First(v => v.Id == Market), state));

            state = Run(state, regions.Clear(Market));

            Assert.IsTrue(VolumeService.IsComplete(Specs.First(v => v.Id == Market), state));
            CollectionAssert.Contains(VolumeService.CompletedIds(Specs, state), Market);
        }

        [Test]
        public void 안내_글에_센_수가_붙는다() {
            var market = Specs.First(v => v.Id == Market);
            var state = Run(VolumeState.None, RegionState.Start);
            state = Sell(state, 2);

            Assert.AreEqual(market.Pages[0].Objective + " 2/5", VolumeService.Objective(market.Pages[0], VolumeService.Of(state, Market)));
            var cooking = AfterRescue();
            cooking = VolumeService.RecordDish(Specs, cooking, ItemId.Pie);
            Assert.AreEqual(market.Pages[2].Objective + " 1/4", VolumeService.Objective(market.Pages[2], VolumeService.Of(cooking, Market)));
        }

        [Test]
        public void 시장은_바다와_따로_진행된다() {
            var state = Run(VolumeState.None, RegionState.Start.Unlock(Sea));

            Assert.AreEqual(1, VolumeService.Of(state, Sea).Pages.Count(p => p));
            Assert.AreEqual(0, Done(state));
            Assert.AreEqual(1, VolumeService.CompletedPages(Specs, state));
        }

        [Test]
        public void 섬에서는_지역마다_다른_나루터를_쓰고_바다에서는_자기_나루터로_돌아온다() {
            var regions = Config.Regions;
            var home = regions.Home;
            var sea = regions.Find(Sea);
            var market = regions.Find(Market);

            Assert.AreEqual(home.Dock, RegionService.DockFor(regions, home, sea), "홈 나루터가 없으면 기본 나루터");
            Assert.AreEqual(market.HomeDock, RegionService.DockFor(regions, home, market));
            Assert.AreEqual(market.Dock, RegionService.DockFor(regions, market, home));
        }

        [Test]
        public void 시장_지역과_섬의_배_타는_곳이_데이터에_있다() {
            var market = Config.Regions.Find(Market);

            Assert.IsNotNull(market);
            Assert.AreEqual(0f, market.TideHours);
            Assert.Greater(market.RepairWood, 0);
            Assert.IsNotNull(market.Dock);
            Assert.IsNotNull(market.HomeDock);
            Assert.AreNotEqual(Config.Regions.Home.Dock, market.HomeDock, "바다 나루터와 겹치지 않는다");
            Assert.IsTrue(TideService.IsWalkable(market, false, market.Landing.X, market.Landing.Y));
            Assert.IsFalse(TideService.IsWalkable(market, false, 0.2f, 0.2f), "바깥은 막힌다");
        }
    }
}
