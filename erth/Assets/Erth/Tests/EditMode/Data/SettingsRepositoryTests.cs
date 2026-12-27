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

        [Test]
        public void 입체_효과는_기본_켜짐이고_끄면_저장된다() {
            Assert.IsTrue(repo.Load().DepthEffects);
            repo.Save(GameSettings.Default.With(depthEffects: false));
            Assert.IsFalse(repo.Load().DepthEffects);
        }

        [Test]
        public void 입체_효과_값이_없는_옛_설정은_켜짐이다() {
            repo.Save(GameSettings.Default.With(music: 0.3f));
            UnityEngine.PlayerPrefs.DeleteKey("erth.test.depth");
            Assert.IsTrue(repo.Load().DepthEffects);
            Assert.AreEqual(0.3f, repo.Load().Music, 0.0001f);
        }
    }
}
