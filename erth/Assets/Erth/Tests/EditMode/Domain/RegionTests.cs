using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    public sealed class RegionTests {
        private static readonly RegionSpec Island = new RegionSpec(RegionState.HomeId, "숲 섬", 48, 32, new GridPoint(10f, 12f));
        private static readonly RegionSpec Sea = new RegionSpec("sea", "바다", 48, 32, new GridPoint(4f, 16f));
        private static readonly RegionsSpec Specs = new RegionsSpec(new[] { Island, Sea });
        private static readonly RegionState SeaOpen = RegionState.Start.Unlock("sea");

        private static Result<RegionState, TravelError> Go(RegionState from, string to, DayPhase phase, bool isInvasion = false) {
            return RegionService.Travel(Specs, from, to, phase, isInvasion);
        }

        private static TravelError ErrorOf(Result<RegionState, TravelError> r) {
            return ((Result<RegionState, TravelError>.Failure)r).Error;
        }

        [Test]
        public void 처음에는_집만_열려_있고_집에_있다() {
            Assert.AreEqual(RegionState.HomeId, RegionState.Start.CurrentId);
            Assert.IsFalse(RegionState.Start.IsAway);
            Assert.IsTrue(RegionService.IsUnlocked(Specs, RegionState.Start, RegionState.HomeId));
            Assert.IsFalse(RegionService.IsUnlocked(Specs, RegionState.Start, "sea"));
        }

        [Test]
        public void 아침과_낮에는_열린_지역으로_갈_수_있다() {
            foreach (var phase in new[] { DayPhase.Morning, DayPhase.Noon }) {
                var result = Go(SeaOpen, "sea", phase);

                Assert.IsTrue(result.IsSuccess, phase.ToString());
                Assert.AreEqual("sea", ((Result<RegionState, TravelError>.Success)result).Data.CurrentId);
            }
        }

        [Test]
        public void 닫힌_지역과_모르는_지역으로는_가지_않는다() {
            Assert.AreEqual(TravelError.Locked, ErrorOf(Go(RegionState.Start, "sea", DayPhase.Noon)));
            Assert.AreEqual(TravelError.UnknownRegion, ErrorOf(Go(SeaOpen, "market", DayPhase.Noon)));
        }

        [Test]
        public void 노을과_밤에는_집에서_떠날_수_없다() {
            Assert.AreEqual(TravelError.NotDaytime, ErrorOf(Go(SeaOpen, "sea", DayPhase.Dusk)));
            Assert.AreEqual(TravelError.NotDaytime, ErrorOf(Go(SeaOpen, "sea", DayPhase.Night)));
        }

        [Test]
        public void 침공_중에는_떠날_수_없다() {
            Assert.AreEqual(TravelError.Invasion, ErrorOf(Go(SeaOpen, "sea", DayPhase.Noon, isInvasion: true)));
        }

        [Test]
        public void 이미_있는_지역으로는_이동하지_않는다() {
            Assert.AreEqual(TravelError.AlreadyThere, ErrorOf(Go(SeaOpen, RegionState.HomeId, DayPhase.Noon)));
        }

        [Test]
        public void 집으로_돌아오는_것은_밤에도_된다() {
            var away = SeaOpen.MoveTo("sea");

            var result = Go(away, RegionState.HomeId, DayPhase.Night, isInvasion: true);

            Assert.IsTrue(result.IsSuccess);
            Assert.IsFalse(((Result<RegionState, TravelError>.Success)result).Data.IsAway);
        }

        [Test]
        public void 집_밖에서_노을이_되면_돌아와야_한다() {
            var away = SeaOpen.MoveTo("sea");

            Assert.IsFalse(RegionService.MustReturn(away, DayPhase.Morning));
            Assert.IsFalse(RegionService.MustReturn(away, DayPhase.Noon));
            Assert.IsTrue(RegionService.MustReturn(away, DayPhase.Dusk));
            Assert.IsTrue(RegionService.MustReturn(away, DayPhase.Night));
            Assert.IsFalse(RegionService.MustReturn(SeaOpen, DayPhase.Night));
        }

        [Test]
        public void 모르는_지역은_열지_않고_같은_지역을_두_번_열어도_한_번이다() {
            var opened = RegionService.Unlock(Specs, RegionState.Start, "sea");
            var again = RegionService.Unlock(Specs, opened, "sea");
            var unknown = RegionService.Unlock(Specs, opened, "ghost");

            Assert.AreEqual(1, again.Unlocked.Count);
            Assert.AreEqual(1, unknown.Unlocked.Count);
            Assert.IsTrue(RegionService.IsUnlocked(Specs, again, "sea"));
        }

        [Test]
        public void 안내_문구가_있다() {
            Assert.AreEqual("아침에 가요", RegionService.Notice(TravelError.NotDaytime));
            foreach (TravelError e in System.Enum.GetValues(typeof(TravelError))) {
                Assert.IsNotEmpty(RegionService.Notice(e), e.ToString());
            }
        }

        [Test]
        public void 데이터의_첫_지역은_집이고_숲_섬_크기다() {
            var config = TestConfig.Load();

            Assert.AreEqual(RegionState.HomeId, config.Regions.Home.Id);
            Assert.AreEqual(config.World.Width, config.Regions.Home.Width);
            Assert.AreEqual(config.World.Height, config.Regions.Home.Height);
            Assert.IsNotNull(config.Regions.Find(RegionState.HomeId));
            Assert.IsNull(config.Regions.Find("ghost"));
        }

        [Test]
        public void 데이터의_바다는_물때와_뭍과_갯벌을_갖는다() {
            var sea = TestConfig.Load().Regions.Find("sea");

            Assert.IsNotNull(sea);
            Assert.AreEqual(6f, sea.TideHours);
            Assert.Greater(sea.Land.Count, 0);
            Assert.Greater(sea.Flats.Count, 0);
            Assert.AreEqual(20, sea.RepairWood);
            Assert.IsTrue(TideService.IsWalkable(sea, false, sea.Landing.X, sea.Landing.Y));
            Assert.IsTrue(TideService.IsWalkable(sea, true, sea.Landing.X, sea.Landing.Y));
        }

        [Test]
        public void 집에도_나루터가_있다() {
            Assert.IsNotNull(TestConfig.Load().Regions.Home.Dock);
        }
    }
}
