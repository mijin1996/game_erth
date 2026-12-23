using System;
using System.IO;
using Erth.Data.DataSource;
using NUnit.Framework;

namespace Erth.Tests.Data {
    public class FileSaveDataSourceTests {
        private string dir;
        private string path;

        [SetUp]
        public void SetUp() {
            dir = Path.Combine(Path.GetTempPath(), "erth-save-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            path = Path.Combine(dir, "erth-save.json");
        }

        [TearDown]
        public void TearDown() {
            Directory.Delete(dir, true);
        }

        [Test]
        public void 저장한_파일이_없어도_처음_저장된다() {
            var source = new FileSaveDataSource(path);

            source.Write("첫 저장");

            Assert.AreEqual("첫 저장", source.Read());
            Assert.IsFalse(File.Exists(path + ".tmp"));
        }

        [Test]
        public void 기존_저장을_새_내용으로_바꾸고_임시_파일을_남기지_않는다() {
            var source = new FileSaveDataSource(path);
            source.Write("옛 저장");

            source.Write("새 저장");

            Assert.AreEqual("새 저장", source.Read());
            Assert.IsFalse(File.Exists(path + ".tmp"));
        }

        [Test]
        public void 임시_파일을_쓰지_못하면_기존_저장이_그대로_남는다() {
            var source = new FileSaveDataSource(path);
            source.Write("옛 저장");
            Directory.CreateDirectory(path + ".tmp");   // 임시 파일 자리를 막아 쓰기를 실패시킨다

            Assert.Catch(() => source.Write("새 저장"));

            Assert.AreEqual("옛 저장", source.Read());
        }
    }
}
