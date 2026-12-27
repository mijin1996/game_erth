using System.Text.RegularExpressions;
using NUnit.Framework;
using Erth.Data.DataSource;
using Erth.Data.Repository;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Tests.Data {
    public class ForgeSaveTests {
        private static SaveState Load(MemorySaveDataSource source) {
            return ((Result<SaveState, SaveError>.Success)new SaveRepository(source).Load()).Data;
        }

        [Test]
        public void 대장간_재료_강화_주문을_저장하고_불러온다() {
            var source = new MemorySaveDataSource();
            var forge = ForgeState.Restore(new[] { 1, 0, 3, 0 }, new[] { 4, 0, 10, 0, 0, 0 }, 2);
            new SaveRepository(source).Save(Erth.Tests.Data.SaveRepositoryTests.Sample() with { Forge = forge });

            var back = Load(source).Forge;

            Assert.AreEqual(3, back.MaterialCount(2));
            Assert.AreEqual(10, back.LevelOf(2));
            Assert.AreEqual(2, back.Pending);
        }

        [Test]
        public void 대장간_칸이_없는_옛_저장은_빈_대장간이다() {
            var source = new MemorySaveDataSource();
            new SaveRepository(source).Save(Erth.Tests.Data.SaveRepositoryTests.Sample());
            source.Write(Regex.Replace(source.Read(), ",\\s*\"forge[A-Za-z]*\":\\s*(\\[[^\\]]*\\]|-?\\d+)", ""));

            var back = Load(source).Forge;

            Assert.AreEqual(0, back.TotalMaterials);
            Assert.IsFalse(back.HasOrder);
        }
    }
}
