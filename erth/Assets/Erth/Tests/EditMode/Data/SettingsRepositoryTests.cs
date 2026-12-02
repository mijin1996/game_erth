using NUnit.Framework;
using Erth.Data.Repository;
using Erth.Domain.Model;

namespace Erth.Tests.Data {
    public class SettingsRepositoryTests {
        private PlayerPrefsSettingsRepository repo;

        [SetUp]
        public void SetUp() {
            repo = new PlayerPrefsSettingsRepository("erth.test.");
            repo.Clear();
        }

        [TearDown]
        public void TearDown() {
            repo.Clear();
        }

        [Test]
        public void MissingSettingsAreDefaults() {
            Assert.AreEqual(GameSettings.Default, repo.Load());
        }

        [Test]
        public void SavedSettingsComeBackEqual() {
            var s = new GameSettings(0.25f, 0.5f, false, false, true);
            repo.Save(s);
            Assert.AreEqual(s, repo.Load());
        }
    }
}
