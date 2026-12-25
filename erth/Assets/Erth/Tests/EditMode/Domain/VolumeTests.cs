using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    public sealed class VolumeTests {
        private static readonly GameConfig Config = TestConfig.Load();
        private static readonly IReadOnlyList<VolumeSpec> Specs = Config.Volumes;
        private const string Sea = "sea";

        private static VolumeState Run(VolumeState state, RegionState regions, bool bookOneDone = true) {
            return VolumeService.Tick(Specs, state, bookOneDone, regions).State;
        }

        private static int Done(VolumeState s) => VolumeService.Of(s, Sea).Pages.Count(p => p);

        [Test]
        public void 데이터에_바다의_이야기가_네_장으로_있다() {
            var sea = Specs.First(v => v.Id == Sea);

            Assert.AreEqual(3, Specs.Count, "바다 · 시장 · 축제");
            Assert.AreEqual("바다의 이야기", sea.Name);
            Assert.AreEqual(VolumeService.FirstId, sea.OpensAfter);
            CollectionAssert.AreEqual(
                new[] { PageType.RepairRegion, PageType.RescueNpc, PageType.NightCatch, PageType.PurifyBoss },
                sea.Pages.Select(p => p.Type).ToArray());
        }

        [Test]
        public void 숲의_이야기를_끝내야_2권이_열린다() {
            Assert.IsFalse(VolumeService.IsOpen(Specs, VolumeState.None, Sea, false));
            Assert.IsTrue(VolumeService.IsOpen(Specs, VolumeState.None, Sea, true));
            Assert.IsFalse(VolumeService.IsOpen(Specs, VolumeState.None, "ghost", true));
        }

        [Test]
        public void 닫힌_권은_조건을_채워도_진행되지_않는다() {
            var state = Run(VolumeState.None, RegionState.Start.Unlock(Sea), bookOneDone: false);

            Assert.AreEqual(0, Done(state));
        }

        [Test]
        public void 나루터를_고치면_1장이_끝난다() {
            var state = Run(VolumeState.None, RegionState.Start.Unlock(Sea));

            Assert.AreEqual(1, Done(state));
            Assert.AreEqual(0, Done(Run(VolumeState.None, RegionState.Start)));
        }

        [Test]
        public void 앞_장을_끝내야_다음_장이_진행된다() {
            var rescuedFirst = Run(VolumeState.None, RegionState.Start.Clear("sue"));
            var after = Run(rescuedFirst, RegionState.Start.Clear("sue").Unlock(Sea));

            Assert.AreEqual(0, Done(rescuedFirst), "나루터를 안 고쳤다");
            Assert.AreEqual(2, Done(after), "고친 뒤 한 번에 이어서 끝난다");
        }

        [Test]
        public void 이번에_끝난_장을_알려_준다() {
            var step = VolumeService.Tick(Specs, VolumeState.None, true, RegionState.Start.Unlock(Sea).Clear("sue"));

            CollectionAssert.AreEqual(new[] { 0, 1 }, step.Completed.Select(c => c.Page).ToArray());
            Assert.AreEqual(Sea, step.Completed[0].Volume);
            Assert.AreEqual(0, VolumeService.Tick(Specs, step.State, true, RegionState.Start.Unlock(Sea).Clear("sue")).Completed.Count);
        }

        [Test]
        public void 밤_물고기는_3장_차례일_때만_세고_두_마리면_끝난다() {
            var regions = RegionState.Start.Unlock(Sea);
            var early = VolumeService.RecordNightCatch(Specs, Run(VolumeState.None, regions));
            Assert.AreEqual(0, VolumeService.Of(early, Sea).Catch, "수를 구하기 전에는 세지 않는다");

            var state = Run(VolumeState.None, regions.Clear("sue"));
            state = VolumeService.RecordNightCatch(Specs, state);
            Assert.AreEqual(2, Done(Run(state, regions.Clear("sue"))));
            state = Run(VolumeService.RecordNightCatch(Specs, state), regions.Clear("sue"));

            Assert.AreEqual(3, Done(state));
            Assert.AreEqual(2, VolumeService.Of(VolumeService.RecordNightCatch(Specs, state), Sea).Catch, "넘치게 세지 않는다");
        }

        [Test]
        public void 거북을_정화하면_2권이_완성되고_쪽_수가_위협도에_더해진다() {
            var regions = RegionState.Start.Unlock(Sea).Clear("sue");
            var state = Run(VolumeState.None, regions);
            state = VolumeService.RecordNightCatch(Specs, VolumeService.RecordNightCatch(Specs, state));
            state = Run(state, regions);
            Assert.IsFalse(VolumeService.IsComplete(Specs.First(), state));

            state = Run(state, regions.Clear(Sea));

            Assert.IsTrue(VolumeService.IsComplete(Specs.First(), state));
            Assert.AreEqual(4, VolumeService.CompletedPages(Specs, state));
            CollectionAssert.AreEqual(new[] { Sea }, VolumeService.CompletedIds(Specs, state));
        }

        [Test]
        public void 다음_장과_안내_글이_나온다() {
            var sea = Specs.First();
            var state = Run(VolumeState.None, RegionState.Start.Unlock(Sea).Clear("sue"));

            Assert.AreEqual(2, VolumeService.NextPage(sea, state));
            Assert.AreEqual("밤 물고기 낚기 0/2", VolumeService.Objective(sea.Pages[2], VolumeService.Of(state, Sea)));
            Assert.AreEqual(sea.Pages[0].Objective, VolumeService.Objective(sea.Pages[0], VolumeService.Of(state, Sea)));
        }

        [Test]
        public void 열림_연출은_한_번만_한다() {
            var opened = VolumeService.MarkOpened(Specs, VolumeState.None, Sea);

            Assert.IsFalse(VolumeService.Of(VolumeState.None, Sea).IsOpened);
            Assert.IsTrue(VolumeService.Of(opened, Sea).IsOpened);
            Assert.IsTrue(VolumeService.Of(Run(opened, RegionState.Start.Unlock(Sea)), Sea).IsOpened, "진행해도 남는다");
        }

        [Test]
        public void 쌍단검은_바다의_이야기를_완성해야_쓴다() {
            var before = CombatService.UnlockedWeapons(Config, id => 99, true, new string[0]);
            var after = CombatService.UnlockedWeapons(Config, id => 99, true, new[] { Sea });

            Assert.IsFalse(before.Contains("dagger"));
            Assert.IsTrue(after.Contains("dagger"));
            Assert.AreEqual(Sea, Config.FindWeapon("dagger").UnlockVolume);
        }
    }
}
