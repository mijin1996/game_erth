using NUnit.Framework;
using Erth.Data.DataSource;
using Erth.Data.Repository;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Tests.Data {
    public class CaveRecordTests {
        [Test]
        public void 처음_기록은_0이고_방을_지나갈수록_최고_방_수만_오른다() {
            var r = CaveRecord.None;
            Assert.AreEqual(0, r.BestRooms);
            Assert.AreEqual(0, r.Clears);

            r = r.AfterRoom(3).AfterRoom(2);

            Assert.AreEqual(3, r.BestRooms, "더 적은 방은 최고를 낮추지 않는다");
            Assert.AreEqual(0, r.Clears);
        }

        [Test]
        public void 끝까지_가면_클리어_횟수가_는다() {
            var r = CaveRecord.None.AfterRoom(5).AfterClear().AfterClear();

            Assert.AreEqual(2, r.Clears);
            Assert.AreEqual(5, r.BestRooms);
        }

        [Test]
        public void 음수는_0으로_본다() {
            Assert.AreEqual(0, CaveRecord.Restore(-3, -1).BestRooms);
            Assert.AreEqual(0, CaveRecord.Restore(-3, -1).Clears);
        }

        [Test]
        public void 동굴_기록을_저장하고_불러온다() {
            var source = new MemorySaveDataSource();
            new SaveRepository(source).Save(Erth.Tests.Data.SaveRepositoryTests.Sample() with { CaveLog = CaveRecord.Restore(4, 2) });

            var back = ((Result<SaveState, SaveError>.Success)new SaveRepository(source).Load()).Data.CaveLog;

            Assert.AreEqual(4, back.BestRooms);
            Assert.AreEqual(2, back.Clears);
        }

        [Test]
        public void 동굴_칸이_없는_옛_저장은_기록_0이다() {
            var source = new MemorySaveDataSource();
            new SaveRepository(source).Save(Erth.Tests.Data.SaveRepositoryTests.Sample());
            source.Write(System.Text.RegularExpressions.Regex.Replace(source.Read(), ",\\s*\"cave[A-Za-z]*\":\\s*-?\\d+", ""));

            var back = ((Result<SaveState, SaveError>.Success)new SaveRepository(source).Load()).Data.CaveLog;

            Assert.AreEqual(0, back.BestRooms);
            Assert.AreEqual(0, back.Clears);
        }
    }
}
