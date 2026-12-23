using System.Linq;
using NUnit.Framework;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Tests {
    public sealed class EarlyComboTests {
        [Test]
        public void 하루를_만나면_불꽃과_바람을_함께_배운다() {
            var config = TestConfig.Load();
            var story = new StoryService(config);
            story.Restore(new StorySnapshot(StoryStage.Book, null, 0f, false, false, false, 0f));

            var learned = new MagicService(config).Learned(story).Select(e => e.Id).ToArray();

            CollectionAssert.AreEquivalent(new[] { "fire", "wind" }, learned);
            Assert.IsNotNull(config.Magic.FindCombo("fire", "wind"));
        }

        [Test]
        public void 연습_침공은_약하게_한_번만_온다() {
            var practice = TestConfig.Load().Invasion.Practice;

            Assert.AreEqual(3, practice.Count);
            Assert.AreEqual(2f, practice.ShootRate);
            Assert.AreEqual(5f, practice.Delay);
            Assert.AreEqual(10, practice.Reward);
        }

        [Test]
        public void 연습_침공은_잠시_뒤_한_웨이브_나오고_다_잡으면_끝난다() {
            var raid = TestConfig.Load().Invasion.StartPractice();

            Assert.IsNull(raid.Tick(4f, 0));
            var wave = raid.Tick(1f, 0);
            raid.Tick(1f, wave.Count);
            Assert.AreEqual(InvasionState.Fighting, raid.State);
            raid.Tick(1f, 0);

            Assert.AreEqual(3, wave.Count);
            Assert.IsFalse(wave.HasElite);
            Assert.AreEqual(InvasionState.Won, raid.State);
        }
    }
}
