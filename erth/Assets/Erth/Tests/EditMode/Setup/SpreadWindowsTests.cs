using System.Collections.Generic;
using System.Linq;
using Erth.EditorTools;
using Erth.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Erth.Tests.Setup {
    public class SpreadWindowsTests {
        [Test]
        public void 전체화면_자식은_모두_실행_때_제자리로_돌아오는_목록에_든다() {
            var root = new GameObject("canvas");
            try {
                var full = new GameObject("Full Panel", typeof(RectTransform));
                full.transform.SetParent(root.transform, false);
                var r = (RectTransform)full.transform;
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                var small = new GameObject("Strip", typeof(RectTransform));
                small.transform.SetParent(root.transform, false);
                ((RectTransform)small.transform).anchorMin = new Vector2(0.5f, 0f);
                ((RectTransform)small.transform).anchorMax = new Vector2(0.5f, 0f);

                var snap = UiKit.FullScreenChildren(root.transform);

                CollectionAssert.AreEqual(new[] { full }, snap);
            } finally {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void 마을_캔버스의_크기가_정해진_창도_펼치기_대상이다() {
            var canvasObject = new GameObject(VillageScreens.CanvasName, typeof(RectTransform), typeof(Canvas));
            try {
                var window = new GameObject("Letter Panel", typeof(RectTransform));
                window.transform.SetParent(canvasObject.transform, false);
                var rect = (RectTransform)window.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(380f, 190f);

                var windows = SpreadWindowsMenu.CollectFrom(new[] { canvasObject.GetComponent<Canvas>() });

                CollectionAssert.Contains(windows, rect, "전체화면이 아니어도 마을 창은 창이다 (안 그러면 '씬에 없다'고 잘못 알린다)");
            } finally {
                Object.DestroyImmediate(canvasObject);
            }
        }

        [Test]
        public void 플레이_씬의_모든_창은_기본_캔버스에서_떨어진_격자에_들고_겹치지_않는다() {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Play.unity", OpenSceneMode.Additive);
            try {
                var windows = SpreadWindowsMenu.Collect(scene);
                Assert.Greater(windows.Count, 0);
                var names = windows.Select(w => w.name).ToList();
                foreach (var name in new[] { "Pause Panel", "Settings Panel", "Codex Panel", "Story Book Panel", "Friends Panel", "Home Panel", "Talent Panel", "Wardrobe" }) {
                    CollectionAssert.Contains(names, name, "펼치기 대상에서 빠진 창");
                }
                var report = SpreadWindowsMenu.Spread(scene);
                StringAssert.Contains("창 " + windows.Count + "개", report);
                var rects = windows.Select(SpreadWindowsMenu.RectOf).ToList();
                for (int i = 0; i < rects.Count; i++) {
                    Assert.IsFalse(rects[i].Overlaps(WindowGrid.BaseCanvas), windows[i].name + " 이(가) 기본 캔버스에 겹쳐 있다");
                    Assert.GreaterOrEqual(WindowGrid.Gap(rects[i], WindowGrid.BaseCanvas), WindowGrid.BaseMargin - 0.01f, windows[i].name + " 이(가) 기본 캔버스에 너무 붙었다");
                    for (int j = i + 1; j < rects.Count; j++) {
                        Assert.GreaterOrEqual(WindowGrid.Gap(rects[i], rects[j]), WindowGrid.MinGap(rects[i], rects[j]) - 0.01f, windows[i].name + " 과 " + windows[j].name + " 가 붙었다");
                    }
                }
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void 한번_펼친_뒤_다시_눌러도_창이_더_움직이지_않는다() {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Play.unity", OpenSceneMode.Additive);
            try {
                SpreadWindowsMenu.Spread(scene);
                var first = SpreadWindowsMenu.Collect(scene).Select(w => w.anchoredPosition).ToList();

                SpreadWindowsMenu.Spread(scene);
                var second = SpreadWindowsMenu.Collect(scene).Select(w => w.anchoredPosition).ToList();

                CollectionAssert.AreEqual(first, second);
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
