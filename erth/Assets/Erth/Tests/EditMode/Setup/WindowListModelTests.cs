using System.Linq;
using Erth.EditorTools;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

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

        private static RectTransform Window(string canvas, string name) {
            var parent = new GameObject(canvas, typeof(RectTransform));
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent.transform, false);
            return (RectTransform)child.transform;
        }

        [Test]
        public void 창은_누르는_순서로_건설_기록_깃발_설정_다음_일시정지_안쪽_창_마을_창_차례다() {
            var keys = WindowListModel.Groups.SelectMany(g => g.windows).ToList();

            Assert.Less(keys.IndexOf("OverlayCanvas/Build Shop"), keys.IndexOf("OverlayCanvas/Record Book"));
            Assert.Less(keys.IndexOf("OverlayCanvas/Record Book"), keys.IndexOf("OverlayCanvas/Pause Panel"));
            Assert.Less(keys.IndexOf("OverlayCanvas/Pause Panel"), keys.IndexOf("OverlayCanvas/Settings Panel"));
            Assert.Less(keys.IndexOf("OverlayCanvas/Settings Panel"), keys.IndexOf("VillageCanvas/Letter Panel"));
            Assert.Less(keys.IndexOf("VillageCanvas/Naming Panel"), keys.IndexOf("ForgeCanvas/Forge Panel"));
        }

        [Test]
        public void 같은_창_목록은_입력_순서와_상관없이_늘_같은_순서이고_표에_없는_창은_이름순으로_뒤에_온다() {
            var a = new[] { Window("OverlayCanvas", "Record Book"), Window("ZCanvas", "B Extra"), Window("OverlayCanvas", "Build Shop"), Window("ACanvas", "Z Extra") };
            var b = a.Reverse().ToArray();
            try {
                var first = WindowListModel.Sorted(a).Select(WindowListModel.Key).ToList();
                var second = WindowListModel.Sorted(b).Select(WindowListModel.Key).ToList();

                CollectionAssert.AreEqual(first, second);
                CollectionAssert.AreEqual(new[] { "OverlayCanvas/Build Shop", "OverlayCanvas/Record Book", "ACanvas/Z Extra", "ZCanvas/B Extra" }, first);
            } finally {
                foreach (var w in a) {
                    Object.DestroyImmediate(w.parent.gameObject);
                }
            }
        }

        [Test]
        public void 모든_필수_창과_타이틀_창에는_번호와_묶음_제목이_있다() {
            foreach (var key in WindowListModel.Groups.SelectMany(g => g.windows)) {
                Assert.Less(WindowListModel.Rank(key), int.MaxValue, key);
                Assert.AreNotEqual(WindowListModel.OtherTitle, WindowListModel.GroupTitle(key), key);
            }
            Assert.AreEqual(int.MaxValue, WindowListModel.Rank("OverlayCanvas/없는 창"));
            Assert.AreEqual(WindowListModel.OtherTitle, WindowListModel.GroupTitle("OverlayCanvas/없는 창"));
        }

        [Test]
        public void 같은_창이_두_묶음에_들지_않는다() {
            var all = WindowListModel.Groups.SelectMany(g => g.windows).ToList();

            Assert.AreEqual(all.Count, all.Distinct().Count());
        }

        [Test]
        public void 플레이_씬에_만든_창은_모두_번호가_있고_목록은_여는_순서다() {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Play.unity", OpenSceneMode.Additive);
            try {
                MissingPanelsMenu.Create(scene);
                var list = WindowListModel.Gather(scene);
                var ranks = list.Select(w => WindowListModel.Rank(WindowListModel.Key(w))).ToList();

                Assert.IsTrue(ranks.All(r => r < int.MaxValue), "번호 없는 창: " + string.Join(", ", list.Where(w => WindowListModel.Rank(WindowListModel.Key(w)) == int.MaxValue).Select(WindowListModel.Key)));
                CollectionAssert.AreEqual(ranks.OrderBy(r => r).ToList(), ranks);
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
