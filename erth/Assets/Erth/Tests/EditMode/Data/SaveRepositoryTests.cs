using NUnit.Framework;
using Erth.Data.DataSource;
using Erth.Data.Repository;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Tests.Data {
    public class SaveRepositoryTests {
        private static SaveState Sample() {
            return new SaveState(
                PlayerName: "미진",
                Look: Look.Default,
                Wood: 3, Stone: 4, Gold: 5,
                Buildings: new[] { new PlacedBuildingState("house", 4, 9, 2) },
                Story: new StorySnapshot(StoryStage.Book, new[] { true, false, true, false }, 1.5f, true, false, false, 0.25f),
                HaruJoined: true, PlayTime: 120f, MaxHp0: 8, MaxHp1: 6, Kills: 7, Combos: 2,
                FoundCombos: new[] { "steam" });
        }

        [Test]
        public void SaveThenLoadReturnsEqualState() {
            // Arrange
            var repo = new SaveRepository(new MemorySaveDataSource());
            var state = Sample();
            // Act
            repo.Save(state);
            var loaded = repo.Load();
            // Assert
            Assert.IsInstanceOf<Result<SaveState, SaveError>.Success>(loaded);
            var back = ((Result<SaveState, SaveError>.Success)loaded).Data;
            Assert.AreEqual("미진", back.PlayerName);
            Assert.AreEqual(5, back.Gold);
            Assert.AreEqual(new PlacedBuildingState("house", 4, 9, 2), back.Buildings[0]);
            Assert.AreEqual(StoryStage.Book, back.Story.Stage);
            Assert.IsTrue(back.Story.Pages[2]);
            Assert.AreEqual(state.Look, back.Look);
            CollectionAssert.AreEqual(new[] { "steam" }, back.FoundCombos);
        }

        [Test]
        public void EmptyStorageIsNotFound() {
            var repo = new SaveRepository(new MemorySaveDataSource());
            Assert.IsFalse(repo.Exists);
            var r = repo.Load();
            Assert.AreEqual(SaveError.NotFound, ((Result<SaveState, SaveError>.Failure)r).Error);
        }

        [Test]
        public void CorruptFileIsReportedAsCorrupt() {
            var source = new MemorySaveDataSource();
            source.Write("{ broken");
            var r = new SaveRepository(source).Load();
            Assert.AreEqual(SaveError.Corrupt, ((Result<SaveState, SaveError>.Failure)r).Error);
        }
    }
}
