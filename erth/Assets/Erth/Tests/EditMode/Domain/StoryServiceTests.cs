using NUnit.Framework;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Tests.Domain {
    public class StoryServiceTests {
        /// <summary>세계 상태를 마음대로 정하는 테스트 대역.</summary>
        private sealed class FakeWorld : IStoryWorld {
            public int Flowers;
            public int Houses;
            public bool IsNight { get; set; }
            public bool AnyPlayerInForest { get; set; }

            public int CountBuilt(string id) {
                return id == "flower" ? Flowers : id == "house" ? Houses : 0;
            }
        }

        [Test]
        public void PlaysThroughPrologueAndBookOne() {
            // Arrange
            var cfg = TestConfig.Load();
            var story = new StoryService(cfg);
            var world = new FakeWorld();
            var wallet = new WalletService();
            int pagesDone = 0;
            bool finished = false;
            story.PageCompleted += _ => pagesDone++;
            story.BookCompleted += () => finished = true;

            // Act + Assert
            Assert.AreEqual(StoryStage.Intro, story.Stage);
            story.FinishIntro();
            Assert.IsTrue(story.TalkToGrandma(wallet));
            Assert.AreEqual(3, wallet.Get("wood"));
            Assert.AreEqual(StoryStage.PlantFlower, story.Stage);

            world.Flowers = 1;
            story.Tick(world, 0.1f);
            Assert.AreEqual(StoryStage.FindForest, story.Stage);
            Assert.AreEqual(cfg.Rules.GrayAfterBloom, story.Gray, 1e-4);

            story.MeetHaru();
            Assert.AreEqual(StoryStage.Book, story.Stage);

            world.Flowers = 3;
            story.Tick(world, 0.1f);
            Assert.AreEqual(1, pagesDone);

            story.FindBori();
            world.Houses = 1;
            story.Tick(world, 0.1f);
            Assert.IsTrue(story.BoriHome);
            Assert.AreEqual(2, pagesDone);

            world.IsNight = true;
            world.AnyPlayerInForest = true;
            for (int i = 0; i < 50; i++) {
                story.Tick(world, 0.1f);
            }
            Assert.AreEqual(3, pagesDone);

            story.PurifyGuardian();
            story.Tick(world, 0.1f);
            Assert.AreEqual(4, pagesDone);
            Assert.IsTrue(finished);
            Assert.AreEqual(StoryStage.Done, story.Stage);
            Assert.AreEqual(0f, story.Gray, 1e-4);
        }

        [Test]
        public void GuardianPurifiedEarlyCountsWhenBookOpens() {
            var story = new StoryService(TestConfig.Load());
            story.Restore(new StorySnapshot(StoryStage.Book, new bool[4], 0f, false, false, true, 0.5f));
            story.Tick(new FakeWorld(), 0.1f);
            Assert.IsTrue(story.IsPageDone(3));
        }

        [Test]
        public void GrandmaGivesSeedsOnlyOnce() {
            var story = new StoryService(TestConfig.Load());
            var wallet = new WalletService();
            Assert.IsFalse(story.TalkToGrandma(wallet));
            story.FinishIntro();
            Assert.IsTrue(story.TalkToGrandma(wallet));
            Assert.IsFalse(story.TalkToGrandma(wallet));
            Assert.AreEqual(3, wallet.Get("wood"));
        }

        [Test]
        public void SnapshotRoundTrips() {
            var story = new StoryService(TestConfig.Load());
            var snap = new StorySnapshot(StoryStage.Book, new[] { true, false, true, false }, 2f, true, true, false, 0.3f);
            story.Restore(snap);
            var back = story.Snapshot();
            Assert.AreEqual(snap.Stage, back.Stage);
            CollectionAssert.AreEqual(snap.Pages, back.Pages);
            Assert.AreEqual(snap.Gray, back.Gray, 1e-4);
        }

        [Test]
        public void 네_장을_모두_끝낸_채_저장된_이야기는_불러온_뒤_첫_틱에_끝난다() {
            // 마지막 장 저장은 이야기 완성(Done) 전에 일어나서, 그 틈에 끄면 Book 단계에 모든 장이 끝난 저장이 남는다
            var story = new StoryService(TestConfig.Load());
            int finished = 0;
            story.BookCompleted += () => finished++;
            story.Restore(new StorySnapshot(StoryStage.Book, new[] { true, true, true, true }, 4f, true, true, true, 0.125f));

            story.Tick(new FakeWorld(), 0.1f);

            Assert.AreEqual(StoryStage.Done, story.Stage);
            Assert.AreEqual(0f, story.Gray, 1e-4);
            Assert.AreEqual(1, finished);
            story.Tick(new FakeWorld(), 0.1f);
            Assert.AreEqual(1, finished, "한 번만 끝난다");
        }
    }
}
