using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    public sealed class FinalChapterTests {
        private static readonly GameConfig Config = TestConfig.Load();
        private static readonly FinaleSpec Spec = Config.Finale;
        private static readonly RegionSpec Ash = Config.Regions.Find("ash");

        private static VolumeState AllDone() {
            var state = VolumeState.None;
            foreach (var v in Config.Volumes) {
                state = state.With(new VolumeProgress(v.Id, v.Pages.Select(_ => true).ToArray()));
            }
            return state;
        }

        // ---------- 데이터 ----------
        [Test]
        public void 데이터에_재의_왕국과_잿빛_왕이_있다() {
            Assert.IsNotNull(Ash);
            Assert.AreEqual("king", Ash.BossEnemy);
            Assert.IsNotNull(Ash.BossSpawn);
            Assert.IsNotNull(Ash.BossArena);
            Assert.IsNotNull(Ash.HomeDock);
            Assert.AreEqual(0, Ash.RepairWood, "열리면 바로 쓴다");
            var king = Config.Enemies.First(e => e.Id == "king");
            Assert.AreEqual(400, king.Hp);
            Assert.IsTrue(king.IsFinalBoss && king.IsBoss && king.IsRegionBoss);
        }

        [Test]
        public void 데이터의_웨이브는_셋이고_점점_늘어난다() {
            Assert.AreEqual(3, Spec.Waves.Count);
            Assert.IsTrue(Spec.Waves.Zip(Spec.Waves.Skip(1), (a, b) => b.Count > a.Count).All(x => x));
            foreach (var w in Spec.Waves) {
                Assert.IsNotNull(Config.FindEnemy(w.Enemy), w.Enemy);
                Assert.IsFalse(Config.FindEnemy(w.Enemy).IsBoss);
            }
            Assert.AreEqual(3f, Spec.StandSeconds);
            Assert.AreEqual(8f, Spec.ShieldOffSeconds);
            Assert.AreEqual(20f, Spec.WalkEvery);
            Assert.Greater(Spec.EmberHp, 0);
        }

        // ---------- 열림 ----------
        [Test]
        public void 네_이야기를_모두_끝내야_열린다() {
            Assert.IsTrue(FinalService.IsOpen(Config.Volumes, AllDone(), true));
            Assert.IsFalse(FinalService.IsOpen(Config.Volumes, AllDone(), false), "숲을 못 끝냈다");
            Assert.IsFalse(FinalService.IsOpen(Config.Volumes, VolumeState.None, true));
        }

        [Test]
        public void 한_권이라도_덜_끝나면_열리지_않는다() {
            var state = AllDone();
            var festival = Config.Volumes.First(v => v.Id == "festival");
            state = state.With(new VolumeProgress("festival", new[] { true, true, true, false }));

            Assert.IsFalse(FinalService.IsOpen(Config.Volumes, state, true));
            Assert.IsNotNull(festival);
        }

        [Test]
        public void 끝낸_표식은_재의_왕국_표식이다() {
            Assert.IsFalse(FinalService.IsCleared(RegionState.Start));
            Assert.IsTrue(FinalService.IsCleared(RegionState.Start.Clear("ash")));
        }

        [Test]
        public void 재의_왕국에서는_노을에도_돌려보내지_않는다() {
            var ash = RegionState.Start.MoveTo("ash");
            var sea = RegionState.Start.MoveTo("sea");

            Assert.IsFalse(RegionService.MustReturn(ash, DayPhase.Night));
            Assert.IsTrue(RegionService.MustReturn(sea, DayPhase.Night));
        }

        // ---------- 웨이브 ----------
        [Test]
        public void 웨이브는_다_나오고_다_쓰러뜨려야_끝난다() {
            Assert.IsFalse(FinalService.IsWaveDone(3, 4, 0), "아직 덜 나왔다");
            Assert.IsFalse(FinalService.IsWaveDone(4, 4, 1));
            Assert.IsTrue(FinalService.IsWaveDone(4, 4, 0));
        }

        [Test]
        public void 마지막_웨이브_다음은_왕이다() {
            Assert.IsFalse(FinalService.IsLastWave(Spec, 1));
            Assert.IsTrue(FinalService.IsLastWave(Spec, 2));
        }

        // ---------- 불씨 ----------
        [Test]
        public void 불씨_곁에_몬스터가_있으면_일정_간격으로_줄어든다() {
            var s = EmberService.Start(Spec);
            s = EmberService.Tick(Spec, s, 2, Spec.DrainSeconds - 0.1f);
            Assert.AreEqual(Spec.EmberHp, s.Hp);

            s = EmberService.Tick(Spec, s, 1, 0.2f);

            Assert.AreEqual(Spec.EmberHp - 1, s.Hp);
        }

        [Test]
        public void 몬스터가_없으면_세던_시간이_처음으로_돌아간다() {
            var s = EmberService.Start(Spec);
            s = EmberService.Tick(Spec, s, 1, Spec.DrainSeconds - 0.1f);
            s = EmberService.Tick(Spec, s, 0, 0.1f);
            s = EmberService.Tick(Spec, s, 1, 0.5f);

            Assert.AreEqual(Spec.EmberHp, s.Hp);
        }

        [Test]
        public void 불씨는_0_아래로_내려가지_않고_꺼진_것을_알려_준다() {
            var s = EmberService.Start(Spec) with { Hp = 1 };
            s = EmberService.Tick(Spec, s, 1, Spec.DrainSeconds * 5f);

            Assert.AreEqual(0, s.Hp);
            Assert.IsTrue(EmberService.IsOut(s));
            Assert.IsFalse(EmberService.IsOut(EmberService.Start(Spec)));
        }

        // ---------- 방어막 ----------
        [Test]
        public void 방어막은_처음에_켜져_있다() {
            Assert.IsTrue(ShieldService.IsOn(ShieldState.Start));
        }

        [Test]
        public void 세_초_끊기지_않고_서면_여덟_초_꺼진다() {
            var s = ShieldState.Start;
            s = ShieldService.Tick(Spec, s, true, 2.9f);
            Assert.IsTrue(ShieldService.IsOn(s));

            s = ShieldService.Tick(Spec, s, true, 0.2f);

            Assert.IsFalse(ShieldService.IsOn(s));
            s = ShieldService.Tick(Spec, s, false, 7.9f);
            Assert.IsFalse(ShieldService.IsOn(s));
            s = ShieldService.Tick(Spec, s, false, 0.2f);
            Assert.IsTrue(ShieldService.IsOn(s), "8초 뒤 다시 켜진다");
        }

        [Test]
        public void 서다가_벗어나면_세기는_처음부터다() {
            var s = ShieldState.Start;
            s = ShieldService.Tick(Spec, s, true, 2.5f);
            s = ShieldService.Tick(Spec, s, false, 0.1f);
            s = ShieldService.Tick(Spec, s, true, 2.5f);

            Assert.IsTrue(ShieldService.IsOn(s));
        }

        [Test]
        public void 꺼져_있는_동안_서_있어도_다시_세지_않는다() {
            var s = ShieldState.Start;
            s = ShieldService.Tick(Spec, s, true, Spec.StandSeconds);
            s = ShieldService.Tick(Spec, s, true, Spec.ShieldOffSeconds - 0.1f);

            Assert.IsFalse(ShieldService.IsOn(s));
            s = ShieldService.Tick(Spec, s, true, 0.2f);
            Assert.IsTrue(ShieldService.IsOn(s), "꺼진 시간이 끝나면 켜지고 새로 센다");
        }

        // ---------- 걸어오기 ----------
        [Test]
        public void 스무_초가_지나면_걷기_시작하고_걸어서_닿으면_알려_준다() {
            var s = KingWalkState.Start;
            var step = KingWalkService.Tick(Spec, s, true, Spec.WalkEvery - 0.1f);
            Assert.IsFalse(step.State.IsWalking);

            step = KingWalkService.Tick(Spec, step.State, true, 0.2f);
            Assert.IsTrue(step.State.IsWalking);
            Assert.IsFalse(step.Reached);

            step = KingWalkService.Tick(Spec, step.State, true, Spec.WalkSeconds + 0.1f);
            Assert.IsTrue(step.Reached);
            Assert.IsFalse(step.State.IsWalking, "닿으면 처음부터");
            Assert.AreEqual(0f, step.State.Progress);
        }

        [Test]
        public void 방어막이_꺼지면_걸음을_멈추고_다시_센다() {
            var s = KingWalkService.Tick(Spec, KingWalkState.Start, true, Spec.WalkEvery + 0.1f).State;
            Assert.IsTrue(s.IsWalking);

            var stopped = KingWalkService.Tick(Spec, s, false, 0.1f).State;

            Assert.IsFalse(stopped.IsWalking);
            Assert.AreEqual(0f, stopped.Progress);
            Assert.IsFalse(KingWalkService.Tick(Spec, stopped, true, Spec.WalkEvery - 0.5f).State.IsWalking);
        }

        [Test]
        public void 걸은_정도는_0에서_1_사이다() {
            var s = KingWalkService.Tick(Spec, KingWalkState.Start, true, Spec.WalkEvery + 0.1f).State;
            var half = KingWalkService.Tick(Spec, s, true, Spec.WalkSeconds / 2f).State;

            Assert.That(half.Progress, Is.InRange(0.4f, 0.6f));
        }

        // ---------- 공격 ----------
        [Test]
        public void 왕은_앞_네_보스의_공격을_차례로_돈다() {
            CollectionAssert.AreEqual(
                new[] { FinalAttack.Fan, FinalAttack.Ring, FinalAttack.Coins, FinalAttack.Spin, FinalAttack.Fan },
                Enumerable.Range(0, 5).Select(FinalService.AttackOf).ToArray());
        }
    }
}
