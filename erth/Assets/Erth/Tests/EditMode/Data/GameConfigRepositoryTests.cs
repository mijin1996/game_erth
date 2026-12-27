using NUnit.Framework;
using Erth.Data.DataSource;
using Erth.Data.Repository;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Tests.Data {
    public class GameConfigRepositoryTests {
        /// <summary>호출 횟수를 세는 테스트 대역(Fake) DataSource.</summary>
        private sealed class CountingSource : IConfigDataSource {
            private readonly IConfigDataSource inner;
            public int Calls { get; private set; }

            public CountingSource(IConfigDataSource inner) {
                this.inner = inner;
            }

            public Result<string, DataError> ReadJson() {
                Calls++;
                return inner.ReadJson();
            }
        }

        private static GameConfig Ok(Result<GameConfig, ConfigFailure> r) {
            Assert.IsInstanceOf<Result<GameConfig, ConfigFailure>.Success>(r);
            return ((Result<GameConfig, ConfigFailure>.Success)r).Data;
        }

        private static ConfigFailure Fail(Result<GameConfig, ConfigFailure> r) {
            Assert.IsInstanceOf<Result<GameConfig, ConfigFailure>.Failure>(r);
            return ((Result<GameConfig, ConfigFailure>.Failure)r).Error;
        }

        [Test]
        public void LoadsSharedJsonIntoDomainModel() {
            // Arrange
            var repo = new GameConfigRepository(new ResourcesConfigDataSource());
            // Act
            var cfg = Ok(repo.Load());
            // Assert
            Assert.AreEqual(6, cfg.Weapons.Count);
            Assert.AreEqual(13, cfg.Enemies.Count);
            Assert.AreEqual(14, cfg.Buildings.Count);
            Assert.AreEqual(4, cfg.Story.Pages.Count);
            Assert.AreEqual(4, cfg.World.Rifts.Count);
            Assert.AreEqual(4, cfg.Magic.Elements.Count);
            Assert.AreEqual(6, cfg.Magic.Combos.Count);
        }

        [Test]
        public void MapperConvertsStringsToTypedEnums() {
            var cfg = TestConfig.Load();
            Assert.AreEqual(BuildingEffect.MaxHp, cfg.FindBuilding("house").Effect);
            Assert.AreEqual(BuildingEffect.Magic, cfg.FindBuilding("library").Effect);
            Assert.IsTrue(cfg.FindBuilding("flower").IsDeco);
            Assert.AreEqual(BulletPattern.BossCycle, cfg.FindEnemy("boss").Pattern);
            Assert.AreEqual(PageType.NightInZone, cfg.Story.Pages[2].Type);
            Assert.AreEqual(SpellShape.Strike, cfg.Magic.FindElement("thunder").Shape);
            Assert.AreEqual(ComboShape.Chain, cfg.Magic.FindCombo("frost", "thunder").Shape);
            Assert.IsTrue(cfg.FindWeapon("bow").IsRanged);
            Assert.IsNull(cfg.FindBuilding("castle"));
        }

        [Test]
        public void RepositoryCachesAfterFirstLoad() {
            var source = new CountingSource(new ResourcesConfigDataSource());
            var repo = new GameConfigRepository(source);
            var first = Ok(repo.Load());
            var second = Ok(repo.Load());
            Assert.AreSame(first, second);
            Assert.AreEqual(1, source.Calls);
        }

        [Test]
        public void BrokenJsonIsAFailureNotAnException() {
            var repo = new GameConfigRepository(new TextConfigDataSource("{ not json"));
            Assert.AreEqual(ConfigError.InvalidJson, Fail(repo.Load()).Kind);
        }

        [Test]
        public void MissingSectionIsReported() {
            var repo = new GameConfigRepository(new TextConfigDataSource("{\"version\":1}"));
            var f = Fail(repo.Load());
            Assert.AreEqual(ConfigError.MissingSection, f.Kind);
            StringAssert.Contains("world", f.Detail);
        }

        [Test]
        public void MissingFileIsNotFound() {
            var repo = new GameConfigRepository(new ResourcesConfigDataSource("no-such-file"));
            Assert.AreEqual(ConfigError.NotFound, Fail(repo.Load()).Kind);
        }
    }
}
