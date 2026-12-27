using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Erth.Data.DataSource;
using Erth.Data.Repository;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Tests.Data {
    public class VillageSaveTests {
        private static SaveState Load(MemorySaveDataSource source) {
            return ((Result<SaveState, SaveError>.Success)new SaveRepository(source).Load()).Data;
        }

        private static VillageState Sample() {
            return VillageState.Fresh with {
                Name = "달빛", Stage = 2, StageDays = new[] { 0, 3, 9 },
                Titles = new[] { new EarnedTitle("first_neighbor", 2), new EarnedTitle("face", 9) },
                TotalGuests = 21, DayGuests = 4, PrevGuests = 3,
                DayBuilds = new[] { "house:2" }, PrevBuilds = new[] { "shop:1" },
                Baseline = new[] { new AffinityMark("grandma", 12) },
                Letter = new VillageLetter(9, VillageLetterKinds.Guest, "momo", 1, "3", true), SeenReal = 20100
            };
        }

        [Test]
        public void 마을_이름_단계_칭호_손님_편지를_저장하고_불러온다() {
            var source = new MemorySaveDataSource();
            new SaveRepository(source).Save(SaveRepositoryTests.Sample() with { Village = Sample() });

            var back = Load(source).Village;

            Assert.AreEqual("달빛", back.Name);
            Assert.AreEqual(2, back.Stage);
            CollectionAssert.AreEqual(new[] { 0, 3, 9 }, back.StageDays.ToArray());
            CollectionAssert.AreEqual(new[] { "first_neighbor", "face" }, back.Titles.Select(t => t.Id).ToArray());
            Assert.AreEqual(9, back.Titles[1].Day);
            Assert.AreEqual(21, back.TotalGuests);
            Assert.AreEqual(4, back.DayGuests);
            Assert.AreEqual(3, back.PrevGuests);
            CollectionAssert.AreEqual(new[] { "house:2" }, back.DayBuilds.ToArray());
            CollectionAssert.AreEqual(new[] { "shop:1" }, back.PrevBuilds.ToArray());
            Assert.AreEqual(12, back.BaselineOf("grandma"));
            Assert.AreEqual("momo", back.Letter.Sender);
            Assert.IsTrue(back.Letter.IsRead);
            Assert.AreEqual(20100, back.SeenReal);
        }

        [Test]
        public void 편지가_없으면_없는_채로_돌아온다() {
            var source = new MemorySaveDataSource();
            new SaveRepository(source).Save(SaveRepositoryTests.Sample() with { Village = Sample() with { Letter = null } });

            Assert.IsNull(Load(source).Village.Letter);
        }

        [Test]
        public void 마을_칸이_없는_옛_저장은_Village_가_비어_이어하기가_막히지_않는다() {
            var source = new MemorySaveDataSource();
            new SaveRepository(source).Save(SaveRepositoryTests.Sample());
            source.Write(Regex.Replace(source.Read(), ",\\s*\"village[A-Za-z]*\":\\s*(\\[[^\\]]*\\]|\"[^\"]*\"|-?\\d+|true|false)", ""));

            Assert.IsNull(Load(source).Village);
        }
    }
}
