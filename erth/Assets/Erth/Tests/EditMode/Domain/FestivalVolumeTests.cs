using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    public sealed class FestivalVolumeTests {
        private static readonly GameConfig Config = TestConfig.Load();
        private static readonly IReadOnlyList<VolumeSpec> Specs = Config.Volumes;
        private const string Festival = "festival";

        private static VolumeState Run(VolumeState state, RegionState regions, int lamps = 0, int friends = 0) {
            var world = new VolumeWorld(regions, id => id == "lamp" ? lamps : 0, friends);
            return VolumeService.Tick(Specs, state, true, world).State;
        }

        private static int Done(VolumeState s) => VolumeService.Of(s, Festival).Pages.Count(p => p);

        [Test]
        public void 데이터에_축제의_이야기가_네_장으로_있다() {
            var festival = Specs.First(v => v.Id == Festival);

            Assert.AreEqual("축제의 이야기", festival.Name);
            Assert.AreEqual(VolumeService.FirstId, festival.OpensAfter);
            CollectionAssert.AreEqual(
                new[] { PageType.BuildCount, PageType.RescueNpc, PageType.FriendCount, PageType.PurifyBoss },
                festival.Pages.Select(p => p.Type).ToArray());
            Assert.AreEqual("lamp", festival.Pages[0].Target);
            Assert.AreEqual(5, festival.Pages[0].Count);
            Assert.AreEqual(3, festival.Pages[2].Count);
        }

        [Test]
        public void 숲을_끝내면_바다_시장과_상관없이_4권이_열린다() {
            Assert.IsTrue(VolumeService.IsOpen(Specs, VolumeState.None, Festival, true));
            Assert.IsFalse(VolumeService.IsOpen(Specs, VolumeState.None, Festival, false));
        }

        [Test]
        public void 가로등이_다섯_개면_1장이_끝나고_네_개면_멈춘다() {
            Assert.AreEqual(0, Done(Run(VolumeState.None, RegionState.Start, lamps: 4)));
            Assert.AreEqual(1, Done(Run(VolumeState.None, RegionState.Start, lamps: 5)));
        }

        [Test]
        public void 친구_세_명은_앞_장을_끝낸_뒤에만_센다() {
            var rescued = RegionState.Start.Clear("pipi");

            var two = Run(VolumeState.None, rescued, lamps: 5, friends: 2);
            Assert.AreEqual(2, Done(two), "친구 둘이면 3장에서 멈춘다");
            Assert.AreEqual(3, Done(Run(two, rescued, lamps: 5, friends: 3)));
            Assert.AreEqual(1, Done(Run(VolumeState.None, RegionState.Start, lamps: 5, friends: 3)), "삐삐를 못 구했으면 1장에서 멈춘다");
        }

        [Test]
        public void 보스를_정화해야_4장이_끝난다() {
            var cleared = RegionState.Start.Clear("pipi").Clear("festival");
            Assert.AreEqual(4, Done(Run(VolumeState.None, cleared, lamps: 5, friends: 3)));
            Assert.IsTrue(VolumeService.IsComplete(Specs.First(v => v.Id == Festival), Run(VolumeState.None, cleared, lamps: 5, friends: 3)));
        }

        [Test]
        public void 호감_열_이상인_주민만_친구로_센다() {
            var state = NeighborState.None
                .With(new Friend("a", 10)).With(new Friend("b", 9)).With(new Friend("c", 50)).With(new Friend("d", 0));

            Assert.AreEqual(2, NeighborService.FriendCount(state));
            Assert.AreEqual(0, NeighborService.FriendCount(NeighborState.None));
        }

        [Test]
        public void 쪽_조건을_넘기지_않는_옛_부름은_짓기와_친구를_0으로_본다() {
            var step = VolumeService.Tick(Specs, VolumeState.None, true, RegionState.Start);

            Assert.AreEqual(0, VolumeService.Of(step.State, Festival).Pages.Count(p => p));
        }

        [Test]
        public void 목표_글은_가로등_수와_친구_수를_보여_준다() {
            var festival = Specs.First(v => v.Id == Festival);
            var progress = new VolumeProgress(Festival, new bool[4]);

            StringAssert.EndsWith("2/5", VolumeService.Objective(festival.Pages[0], progress, new VolumeWorld(RegionState.Start, id => 2, 1)));
            StringAssert.EndsWith("1/3", VolumeService.Objective(festival.Pages[2], progress, new VolumeWorld(RegionState.Start, id => 2, 1)));
        }

        [Test]
        public void 축제_지역은_어둡고_눈_바닥이며_나루터가_다른_자리다() {
            var regions = Config.Regions;
            var festival = regions.Find(Festival);

            Assert.IsNotNull(festival);
            Assert.IsTrue(festival.IsDark);
            Assert.AreEqual("snow", festival.Ground);
            Assert.Greater(festival.RepairWood, 0);
            Assert.IsNotNull(festival.HomeDock);
            var docks = new[] { "sea", "market", Festival }.Select(id => regions.Find(id).HomeDock ?? regions.Home.Dock).ToList();
            Assert.AreEqual(3, docks.Distinct().Count(), "섬의 나루터 셋이 모두 다른 자리");
            Assert.IsFalse(regions.Find("market").IsDark);
        }

        [Test]
        public void 축제_나루터는_낮에_고친_뒤에만_갈_수_있다() {
            var locked = RegionService.Travel(Config.Regions, RegionState.Start, Festival, DayPhase.Morning, false);
            Assert.IsFalse(locked.IsSuccess);

            var open = RegionService.Travel(Config.Regions, RegionState.Start.Unlock(Festival), Festival, DayPhase.Morning, false);
            Assert.IsTrue(open.IsSuccess);
        }
    }
}
