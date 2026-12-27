using NUnit.Framework;
using Erth.Data.DataSource;
using Erth.Data.Repository;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Tests.Data {
    public class SaveRepositoryTests {
        internal static SaveState Sample() {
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
        public void 옷장에서_산_것을_저장하고_불러온다() {
            var repo = new SaveRepository(new MemorySaveDataSource());
            repo.Save(Sample() with { Owned = OwnedLooks.Default.With(LookPart.Hat, 3), Keepsakes = 5, Zones = ZoneState.None.With(new ZoneProgress("thicket", 4)),
                Neighbors = new NeighborState(3, "bori", true, new[] { new Friend("bori", 40, 3, 3, true, true, false) }) });
            var back = ((Result<SaveState, SaveError>.Success)repo.Load()).Data;
            Assert.IsTrue(back.Owned.Has(LookPart.Hat, 3));
            Assert.AreEqual(5, back.Keepsakes);
            Assert.AreEqual(4f, back.Zones.Of("thicket").Value);
            Assert.AreEqual("bori", back.Neighbors.News);
            Assert.AreEqual(new Friend("bori", 40, 3, 3, true, true, false), back.Neighbors.Of("bori"));
            Assert.IsFalse(back.Owned.Has(LookPart.Hat, 2));
        }

        [Test]
        public void 산_목록이_없는_예전_저장은_기본만_가진다() {
            var repo = new SaveRepository(new MemorySaveDataSource());
            repo.Save(Sample());
            var back = ((Result<SaveState, SaveError>.Success)repo.Load()).Data;
            Assert.IsTrue(back.Owned == null || !back.Owned.Has(LookPart.Hat, 1));
        }

        [Test]
        public void 하루를_쉬게_한_것도_저장한다() {
            var repo = new SaveRepository(new MemorySaveDataSource());
            repo.Save(Sample() with { HaruResting = true });
            var back = ((Result<SaveState, SaveError>.Success)repo.Load()).Data;
            Assert.IsTrue(back.HaruResting);
            Assert.IsTrue(back.HaruJoined);
        }

        [Test]
        public void 저장한_일차_시각_오늘_한_일을_그대로_불러온다() {
            var repo = new SaveRepository(new MemorySaveDataSource());
            repo.Save(Sample() with { Clock = new ClockState(9, 300f), Today = new DayTally(4, 12, 2) });
            var back = ((Result<SaveState, SaveError>.Success)repo.Load()).Data;
            Assert.AreEqual(new ClockState(9, 300f), back.Clock);
            Assert.AreEqual(new DayTally(4, 12, 2), back.Today);
        }

        [Test]
        public void 일차가_없는_예전_저장은_1일차_아침이다() {
            var source = new MemorySaveDataSource();
            source.Write("{\"version\":2,\"playerName\":\"나\"}");
            var back = ((Result<SaveState, SaveError>.Success)new SaveRepository(source).Load()).Data;
            Assert.AreEqual(ClockState.Start, back.Clock);
            Assert.AreEqual(DayTally.Empty, back.Today);
        }

        [Test]
        public void 위협도와_파손_건물을_불러온다() {
            var repo = new SaveRepository(new MemorySaveDataSource());
            repo.Save(Sample() with { Threat = ThreatLevel.Normal, Buildings = new[] { new PlacedBuildingState("house", 4, 9, 2, true) } });
            var back = ((Result<SaveState, SaveError>.Success)repo.Load()).Data;
            Assert.AreEqual(ThreatLevel.Normal, back.Threat);
            Assert.IsTrue(back.Buildings[0].IsDamaged);
        }

        [Test]
        public void 오늘의_의뢰를_저장하고_불러온다() {
            var repo = new SaveRepository(new MemorySaveDataSource());
            var requests = new DailyRequestState(4, new[] {
                new RequestSlot(RequestKind.Wood, 7, false), new RequestSlot(RequestKind.Purify, 15, true) }, false, true);
            repo.Save(Sample() with { Requests = requests });

            var back = ((Result<SaveState, SaveError>.Success)repo.Load()).Data.Requests;

            Assert.AreEqual(4, back.Day);
            Assert.AreEqual(2, back.Slots.Count);
            Assert.AreEqual(new RequestSlot(RequestKind.Wood, 7, false), back.Slots[0]);
            Assert.IsTrue(back.Slots[1].IsDone);
            Assert.IsTrue(back.IsCollapsed);
        }

        [Test]
        public void 의뢰_칸이_없는_옛_저장은_의뢰_없음으로_읽는다() {
            var repo = new SaveRepository(new MemorySaveDataSource());
            repo.Save(Sample());

            var back = ((Result<SaveState, SaveError>.Success)repo.Load()).Data;

            Assert.IsNull(back.Requests);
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
