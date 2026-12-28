using System.Linq;
using Erth.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    /// <summary>글꼴 없이 씬에 저장된 글자는 그려지지 않아 빈 상자로 보인다 — 시작 때 한 번 모두 채운다.</summary>
    public class FontFillTests {
        private Font before;

        [SetUp]
        public void RememberFont() {
            before = UiKit.CurrentFont;   // 다른 테스트가 쓰는 글꼴을 지우지 않는다
        }

        [TearDown]
        public void RestoreFont() {
            UiKit.SetFont(before);
        }

        [Test]
        public void 글꼴이_빈_글자는_캔버스가_꺼져_있어도_모두_채우고_정해진_글꼴은_그대로_둔다() {
            var root = new GameObject("root");
            try {
                var own = Font.CreateDynamicFontFromOSFont("Arial", 12);
                var game = Font.CreateDynamicFontFromOSFont("Arial", 14);
                var a = UiKit.MakeCanvas(root.transform, "A", 1);
                var b = UiKit.MakeCanvas(root.transform, "B", 2);
                var ta = UiKit.Label(a.transform, "ta", Vector2.zero, Vector2.zero, Vector2.one, 10, TextAnchor.UpperLeft, Color.white, "가");
                var tb = UiKit.Label(b.transform, "tb", Vector2.zero, Vector2.zero, Vector2.one, 10, TextAnchor.UpperLeft, Color.white, "나");
                var tc = UiKit.Label(b.transform, "tc", Vector2.zero, Vector2.zero, Vector2.one, 10, TextAnchor.UpperLeft, Color.white, "다");
                ta.font = null;
                tb.font = null;
                tc.font = own;
                b.gameObject.SetActive(false);   // 꺼진 창에 있어도
                UiKit.SetFont(game);

                int count = UiKit.FillAllMissingFonts();

                Assert.GreaterOrEqual(count, 2);
                Assert.AreSame(game, ta.font);
                Assert.AreSame(game, tb.font);
                Assert.AreSame(own, tc.font, "이미 정해진 글꼴은 그대로");
            } finally {
                Object.DestroyImmediate(root);
            }
        }

        [TestCase("Assets/Scenes/Play.unity")]
        [TestCase("Assets/Scenes/Title.unity")]
        public void 씬의_모든_글자는_시작_뒤_글꼴이_있다(string path) {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try {
                UiKit.SetFont(Font.CreateDynamicFontFromOSFont("Arial", 14));

                UiKit.FillAllMissingFonts();

                var missing = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Text>(true)).Where(t => t.font == null).Select(t => t.name).ToList();
                Assert.IsEmpty(missing, "글꼴 없는 글자: " + string.Join(", ", missing));
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
