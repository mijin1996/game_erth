using System.Linq;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    /// <summary>조작 안내는 설정 창에서, 마법 도감은 기록 창에서 — 서로 다른 성격의 두 내용을 나눈다.</summary>
    public class ControlsMenuTests {
        private static (GameObject go, Overlays menus) MakeMenus() {
            var go = new GameObject("menus");
            var menus = go.AddComponent<Overlays>();
            menus.canvas = UiKit.MakeCanvas(go.transform, "OverlayCanvas", 100);
            menus.CreateLayout(menus.canvas.transform);
            return (go, menus);
        }

        [Test]
        public void 설정_창에_조작_안내_줄이_있고_설정_줄_맨_아래에_이어진다() {
            var (go, menus) = MakeMenus();
            try {
                Assert.IsNotNull(menus.controlsButton);
                Assert.IsTrue(menus.controlsButton.transform.IsChildOf(menus.settings.transform));
                Assert.AreEqual(6, SettingsLayout.RowCount, "음악 · 효과음 · 흔들림 · 전체 화면 · 난이도 · 조작");
                StringAssert.Contains("조작", menus.controlsButton.GetComponentInChildren<Text>().text);
                Assert.IsFalse(menus.EnsureControlsButton(), "두 번 만들지 않는다");
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 마법_도감_창은_이름이_마법_도감이고_조작이_섞이지_않는다() {
            var (go, menus) = MakeMenus();
            try {
                var texts = menus.codex.GetComponentsInChildren<Text>(true).Select(t => t.text).ToList();

                Assert.Contains("마법 도감", texts);
                Assert.IsFalse(texts.Any(t => t.Contains("조작")), "조작 글이 없다");
                StringAssert.Contains("마법 도감", menus.codexButton.GetComponentInChildren<Text>().text);
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 메뉴에서_연_조작_안내는_닫으면_돌아갈_곳을_한_번만_부른다() {
            var go = new GameObject("guide");
            try {
                var guide = go.AddComponent<ControlsGuide>();
                int closed = 0;

                guide.ShowAllFromMenu(() => closed++);
                Assert.IsTrue(guide.IsOpen);
                guide.Dismiss();
                guide.Dismiss();

                Assert.IsFalse(guide.IsOpen);
                Assert.AreEqual(1, closed);
            } finally {
                Object.DestroyImmediate(go);
            }
        }
    }
}
