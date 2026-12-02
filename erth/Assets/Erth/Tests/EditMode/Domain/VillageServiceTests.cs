using NUnit.Framework;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Tests.Domain {
    public class VillageServiceTests {
        private VillageService village;
        private WalletService rich;

        [SetUp]
        public void SetUp() {
            village = new VillageService(TestConfig.Load());
            rich = new WalletService();
            rich.Add("wood", 999);
            rich.Add("stone", 999);
            rich.Add("gold", 999);
        }

        private static BuildPlan Ok(Result<BuildPlan, BuildRejection> r) {
            Assert.IsInstanceOf<Result<BuildPlan, BuildRejection>.Success>(r);
            return ((Result<BuildPlan, BuildRejection>.Success)r).Data;
        }

        private static BuildError Err(Result<BuildPlan, BuildRejection> r) {
            Assert.IsInstanceOf<Result<BuildPlan, BuildRejection>.Failure>(r);
            return ((Result<BuildPlan, BuildRejection>.Failure)r).Error.Error;
        }

        [Test]
        public void BuildsInsideVillage() {
            var plan = Ok(village.Build("flower", 4, 9, rich));
            Assert.IsFalse(plan.IsUpgrade);
            Assert.AreEqual(1, village.Count("flower"));
        }

        [Test]
        public void RejectsOutsideVillageAndOnFire() {
            Assert.AreEqual(BuildError.OutOfVillage, Err(village.Build("flower", 30, 9, rich)));
            Assert.AreEqual(BuildError.Overlap, Err(village.Build("flower", 10, 12, rich)));
            Assert.AreEqual(BuildError.Unknown, Err(village.Build("castle", 4, 9, rich)));
        }

        [Test]
        public void SameSpotOnBuildingMeansUpgradeWithDoubleCost() {
            // Arrange
            var poor = new WalletService();
            poor.Add("wood", 6);
            Ok(village.Build("house", 4, 9, poor));
            poor.Add("wood", 11);
            // Act: 11개로는 2배(12) 비용 부족
            var shortage = village.Plan("house", 5, 10, poor);
            // Assert
            Assert.AreEqual(BuildError.NotEnough, Err(shortage));
            Assert.AreEqual("house", ((Result<BuildPlan, BuildRejection>.Failure)shortage).Error.Target.Id);
            poor.Add("wood", 1);
            Assert.IsTrue(Ok(village.Build("house", 5, 10, poor)).IsUpgrade);
            Assert.AreEqual(2, village.LevelOf("house"));
            Assert.AreEqual(0, poor.Get("wood"));
        }

        [Test]
        public void StopsAtMaxLevel() {
            village.Build("house", 4, 9, rich);
            village.Build("house", 4, 9, rich);
            village.Build("house", 4, 9, rich);
            Assert.AreEqual(BuildError.MaxLevel, Err(village.Build("house", 4, 9, rich)));
        }

        [Test]
        public void UniqueBuildingCannotBeBuiltTwice() {
            village.Build("house", 4, 9, rich);
            Assert.AreEqual(BuildError.AlreadyBuilt, Err(village.Build("house", 12, 18, rich)));
        }

        [Test]
        public void DecorationsAreUnlimitedAndCountAsCharmNotLevel() {
            village.Build("flower", 4, 9, rich);
            village.Build("flower", 5, 9, rich);
            village.Build("fountain", 12, 18, rich);
            Assert.AreEqual(0, village.VillageLevel);
            Assert.AreEqual(5, village.Charm);
        }

        [Test]
        public void GateOpensAtConfiguredVillageLevelAndBuiltEventFires() {
            int events = 0;
            village.Built += (_, _) => events++;
            village.Build("house", 4, 9, rich);
            village.Build("shop", 7, 9, rich);
            village.Build("smith", 4, 18, rich);
            village.Build("tower", 7, 18, rich);
            Assert.IsFalse(village.GateOpen);
            village.Build("spring", 13, 18, rich);
            Assert.IsTrue(village.GateOpen);
            Assert.AreEqual(5, events);
        }

        [Test]
        public void RestoreClampsLevelsAndSkipsUnknown() {
            village.Restore(new[] { new PlacedBuildingState("house", 4, 9, 9), new PlacedBuildingState("castle", 1, 1, 1) });
            Assert.AreEqual(3, village.LevelOf("house"));
            Assert.AreEqual(1, village.Buildings.Count);
        }
    }
}
