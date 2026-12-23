using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    public class InvasionTests {
        private static readonly InvasionSpec Spec = new InvasionSpec(30f, 10f, 2, 0.2f, 3f, new[] {
            new ThreatSpec(3, 6, 0, 20), new ThreatSpec(4, 8, 1, 35), new ThreatSpec(5, 10, 2, 55) }, PracticeSpec.Default);

        private static Invasion Started(ThreatLevel level) {
            var i = new Invasion(Spec);
            i.Start(level);
            return i;
        }

        [Test]
        public void 밤_시작_30초_뒤에_1웨이브가_나온다() {
            var i = Started(ThreatLevel.Calm);
            Assert.IsNull(i.Tick(29f, 0));
            Assert.IsFalse(i.HasStarted);
            Assert.AreEqual(new Wave(6, false), i.Tick(1f, 0));
            Assert.IsTrue(i.HasStarted);
        }

        [Test]
        public void 다음_웨이브는_모두_처치한_10초_뒤에_나온다() {
            var i = Started(ThreatLevel.Calm);
            i.Tick(30f, 0);
            Assert.IsNull(i.Tick(100f, 2));
            Assert.IsNull(i.Tick(0.1f, 0));
            Assert.IsNull(i.Tick(9f, 0));
            Assert.AreEqual(new Wave(6, false), i.Tick(1f, 0));
            Assert.AreEqual(2, i.WaveNumber);
        }

        [Test]
        public void 마지막_웨이브를_처치하면_성공이다() {
            var i = Started(ThreatLevel.Calm);
            for (int w = 0; w < 3; w++) {
                i.Tick(30f, 0);
                i.Tick(0.1f, 0);
            }
            Assert.AreEqual(InvasionState.Won, i.State);
            Assert.IsFalse(i.IsActive);
        }

        [Test]
        public void 거셈은_마지막_두_웨이브에_엘리트가_있다() {
            var i = Started(ThreatLevel.Fierce);
            var elites = "";
            for (int w = 0; w < 5; w++) {
                elites += i.Tick(30f, 0).HasElite ? "O" : "x";
                i.Tick(0.1f, 0);
            }
            Assert.AreEqual("xxxOO", elites);
        }

        [Test]
        public void 실패나_취소_뒤에는_웨이브가_없다() {
            var i = Started(ThreatLevel.Calm);
            i.Fail();
            Assert.AreEqual(InvasionState.Lost, i.State);
            Assert.IsNull(i.Tick(100f, 0));
            i.Start(ThreatLevel.Calm);
            i.Abort();
            Assert.AreEqual(InvasionState.Idle, i.State);
        }

        [TestCase(0, ThreatLevel.Calm)]
        [TestCase(7, ThreatLevel.Calm)]
        [TestCase(8, ThreatLevel.Normal)]
        [TestCase(11, ThreatLevel.Normal)]
        [TestCase(12, ThreatLevel.Fierce)]
        [TestCase(16, ThreatLevel.Fierce)]
        public void 위협도는_끝낸_페이지_수로_정해진다(int pages, ThreatLevel expected) {
            Assert.AreEqual(expected, ThreatRules.ForCompletedPages(pages));
        }
    }

    public class BuildingDamageTests {
        private static VillageService Village(params PlacedBuildingState[] placed) {
            var v = new VillageService(TestConfig.Load());
            v.Restore(placed);
            return v;
        }

        private static readonly GridPoint[] East = { new GridPoint(30f, 10f) };

        [Test]
        public void 꾸미기가_아닌_균열에_가까운_2채가_파손된다() {
            var v = Village(new PlacedBuildingState("house", 3, 8, 1), new PlacedBuildingState("flower", 16, 10, 1),
                new PlacedBuildingState("smith", 14, 10, 1), new PlacedBuildingState("mill", 10, 10, 1));
            Assert.AreEqual(2, v.DamageNearest(East, 2).Count);
            Assert.IsTrue(v.Find("smith").IsDamaged);
            Assert.IsTrue(v.Find("mill").IsDamaged);
            Assert.IsFalse(v.Find("house").IsDamaged);
            Assert.IsFalse(v.Find("flower").IsDamaged);
        }

        [Test]
        public void 파손되면_효과_레벨이_절반이고_마을_레벨은_그대로다() {
            var v = Village(new PlacedBuildingState("smith", 14, 10, 3));
            v.DamageNearest(East, 2);
            Assert.AreEqual(1, v.PowerOf("smith"));
            Assert.AreEqual(3, v.LevelOf("smith"));
            Assert.AreEqual(3, v.VillageLevel);
        }

        [Test]
        public void 파손된_건물에_설치하면_건설비_20퍼센트로_수리한다() {
            var v = Village(new PlacedBuildingState("house", 3, 8, 1));
            v.DamageNearest(East, 2);
            var wallet = new WalletService();
            wallet.Set("wood", 5);
            v.Build("house", 3, 8, wallet);
            Assert.IsFalse(v.Find("house").IsDamaged);
            Assert.AreEqual(1, v.Find("house").Level);
            Assert.AreEqual(3, wallet.Get("wood"));
        }

        [Test]
        public void 재료가_모자라면_수리되지_않는다() {
            var v = Village(new PlacedBuildingState("house", 3, 8, 1));
            v.DamageNearest(East, 2);
            v.Build("house", 3, 8, new WalletService());
            Assert.IsTrue(v.Find("house").IsDamaged);
        }

        [Test]
        public void 파손_상태는_저장된다() {
            var v = Village(new PlacedBuildingState("house", 3, 8, 1));
            v.DamageNearest(East, 2);
            Assert.IsTrue(v.Snapshot()[0].IsDamaged);
            Assert.IsTrue(Village(v.Snapshot()[0]).Find("house").IsDamaged);
        }
    }
}
