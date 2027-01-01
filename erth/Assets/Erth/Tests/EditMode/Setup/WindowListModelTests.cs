using System.Linq;
using Erth.EditorTools;
using NUnit.Framework;
using UnityEditor.SceneManagement;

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

        [Test]
        public void 빠진_필수_창은_이름으로_알려_준다() {
            var present = WindowListModel.RequiredPlayWindows.Where(n => n != "OverlayCanvas/Build Shop");

            CollectionAssert.AreEqual(new[] { "OverlayCanvas/Build Shop" }, WindowListModel.MissingFrom(present));
            Assert.AreEqual(0, WindowListModel.MissingFrom(WindowListModel.RequiredPlayWindows).Count);
        }

        [Test]
        public void 빠진_창_만들기_메뉴_한_번이면_필수_창이_모두_씬에_생기고_창_목록에_잡힌다() {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Play.unity", OpenSceneMode.Additive);
            try {
                MissingPanelsMenu.Create(scene);
                var found = WindowListModel.Gather(scene).Select(WindowListModel.Key).ToList();

                CollectionAssert.IsEmpty(WindowListModel.MissingFrom(found), "씬에 없는 창: " + string.Join(", ", WindowListModel.MissingFrom(found)));
                Assert.AreEqual(found.Count, found.Distinct().Count(), "같은 창이 두 번 나오지 않는다");
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void 건설_상점_루트는_창_목록과_펼치기_둘_다에_잡힌다() {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Play.unity", OpenSceneMode.Additive);
            try {
                MissingPanelsMenu.Create(scene);

                Assert.IsTrue(WindowListModel.Gather(scene).Any(w => w.name == Erth.UI.BuildShopView.RootName), "창 목록");
                Assert.IsTrue(SpreadWindowsMenu.Collect(scene).Any(w => w.name == Erth.UI.BuildShopView.RootName), "펼치기");
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
