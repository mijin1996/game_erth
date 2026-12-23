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
        public void 지은_건물은_빈_자리로_옮길_수_있고_겹치면_안_된다() {
            Ok(village.Build("house", 4, 9, rich));
            Ok(village.Build("flower", 7, 9, rich));
            var house = village.Find("house");
            int wood = rich.Get("wood");

            Assert.IsFalse(village.Move(house, 6, 9).IsSuccess, "꽃밭과 겹침");
            Assert.IsTrue(village.Move(house, 5, 9).IsSuccess, "자기 자리와 겹치는 것은 됨");

            Assert.AreEqual(5, house.X);
            Assert.AreEqual(wood, rich.Get("wood"), "값이 들지 않음");
        }

        [Test]
        public void 제재소와_채석장은_채집량을_레벨만큼_늘린다() {
            Assert.AreEqual(0, village.GatherBonus("wood"));
            Ok(village.Build("mill", 4, 9, rich));
            Assert.AreEqual(1, village.GatherBonus("wood"));
            Assert.AreEqual(0, village.GatherBonus("stone"));
            Ok(village.Build("mill", 4, 9, rich));
            Assert.AreEqual(2, village.GatherBonus("wood"));
        }

        [Test]
        public void 상점은_아무것도_생산하지_않는다() {
            var shop = TestConfig.Load().FindBuilding("shop");

            Assert.AreEqual(BuildingEffect.None, shop.Effect);
            Assert.AreEqual("", shop.Produces);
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
