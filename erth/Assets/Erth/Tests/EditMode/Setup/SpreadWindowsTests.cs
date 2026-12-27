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
        private static bool Overlaps(Vector2 a, Vector2 b) {
            return Mathf.Abs(a.x - b.x) < WindowGrid.CellWidth && Mathf.Abs(a.y - b.y) < WindowGrid.CellHeight;
        }

        [Test]
        public void 펼친_창이_없으면_게임_화면_오른쪽부터_격자로_놓는다() {
            var cells = WindowGrid.Plan(new[] { Vector2.zero }, 6);

            Assert.AreEqual(6, cells.Count);
            Assert.IsTrue(cells.All(c => c.x >= WindowGrid.StepX), "게임 화면(0,0) 위에 놓지 않는다");
            Assert.AreEqual(WindowGrid.ColumnsPerBlock, cells.Select(c => c.x).Distinct().Count(), "가로 네 칸");
            Assert.AreEqual(2, cells.Select(c => c.y).Distinct().Count(), "여섯 칸이면 두 줄");
        }

        [Test]
        public void 새_창은_이미_펼친_창의_맨_오른쪽_바깥에_놓는다() {
            var occupied = new[] { Vector2.zero, new Vector2(664f, 0f), new Vector2(1323f, -399f), new Vector2(2671f, 0f) };

            var cells = WindowGrid.Plan(occupied, 9);

            Assert.IsTrue(cells.All(c => c.x >= 2671f + WindowGrid.StepX));
            Assert.AreEqual(0f, cells.Max(c => c.y), "윗줄 높이에서 시작");
        }

        [Test]
        public void 펼친_자리끼리도_이미_펼친_창과도_겹치지_않는다() {
            var occupied = new List<Vector2> { Vector2.zero, new Vector2(664f, 0f), new Vector2(1990f, -781f), new Vector2(2671f, 0f) };

            var cells = WindowGrid.Plan(occupied, 11);

            for (int i = 0; i < cells.Count; i++) {
                foreach (var o in occupied) {
                    Assert.IsFalse(Overlaps(cells[i], o), "기존 창과 겹침: " + cells[i]);
                }
                for (int j = i + 1; j < cells.Count; j++) {
                    Assert.IsFalse(Overlaps(cells[i], cells[j]), "새 창끼리 겹침: " + cells[i] + " " + cells[j]);
                }
            }
        }

        [Test]
        public void 창이_없으면_계획도_비어_있다() {
            Assert.AreEqual(0, WindowGrid.Plan(new[] { Vector2.zero }, 0).Count);
        }

        [Test]
        public void 제자리는_0_0_근처만() {
            Assert.IsTrue(WindowGrid.IsHome(Vector2.zero));
            Assert.IsFalse(WindowGrid.IsHome(new Vector2(664f, 0f)));
        }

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
        public void 한_칸_안에_든_자리는_겹치고_한_칸_밖은_안_겹친다() {
            var others = new List<Vector2> { new Vector2(1000f, 0f) };

            Assert.IsTrue(WindowGrid.Overlaps(new Vector2(1500f, 100f), others), "가로 500, 세로 100 차이는 한 칸(640×360) 안이라 겹친다");
            Assert.IsFalse(WindowGrid.Overlaps(new Vector2(1000f + WindowGrid.StepX, 0f), others), "한 칸 + 간격 떨어지면 안 겹친다");
            Assert.IsFalse(WindowGrid.Overlaps(new Vector2(1000f, -WindowGrid.StepY), others));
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
        public void 플레이_씬의_모든_창은_격자에_들고_겹치지_않는다() {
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
                var spots = windows.Select(w => w.anchoredPosition).ToList();
                for (int i = 0; i < spots.Count; i++) {
                    Assert.IsFalse(WindowGrid.IsHome(spots[i]), windows[i].name + " 이(가) 제자리에 겹쳐 있다");
                    for (int j = i + 1; j < spots.Count; j++) {
                        Assert.IsFalse(Overlaps(spots[i], spots[j]), windows[i].name + " 과 " + windows[j].name + " 가 겹친다");
                    }
                }
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
