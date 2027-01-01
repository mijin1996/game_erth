using Erth.EditorTools;
using NUnit.Framework;

namespace Erth.Tests.Setup {
    public sealed class WindowListModelTests {
        [Test]
        public void 한_창만_켜고_나머지는_끈다() {
            CollectionAssert.AreEqual(new[] { false, true, false }, WindowListModel.OnlyThis(3, 1));
        }

        [TestCase(-1)]
        [TestCase(3)]
        public void 번호가_범위_밖이면_모두_끈다(int index) {
            CollectionAssert.AreEqual(new[] { false, false, false }, WindowListModel.OnlyThis(3, index));
        }

        [Test]
        public void 창이_없으면_빈_표다() {
            Assert.AreEqual(0, WindowListModel.OnlyThis(0, 0).Length);
        }

        [Test]
        public void 이름이_Panel_이나_Notice_로_끝나는_캔버스_아래_조각은_창으로_더한다() {
            Assert.IsTrue(WindowListModel.IsExtraWindow("Volume Panel"));
            Assert.IsTrue(WindowListModel.IsExtraWindow("Login Notice"));
            Assert.IsFalse(WindowListModel.IsExtraWindow("Logo"));
            Assert.IsFalse(WindowListModel.IsExtraWindow("Menu"));
        }

        [Test]
        public void 목록_글자는_캔버스와_창_이름이다() {
            Assert.AreEqual("OverlayCanvas / Record Book", WindowListModel.Label("OverlayCanvas", "Record Book"));
        }
    }
}
