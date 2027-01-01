using System.Collections.Generic;
using System.Linq;
using Erth.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.Setup {
    public class WindowGridTests {
        private static readonly Vector2 Full = new Vector2(640f, 360f);
        private static readonly Vector2 Mid = new Vector2(420f, 260f);
        private static readonly Vector2 Small = new Vector2(300f, 190f);

        private static List<WindowGrid.Item> Items(params (Vector2 size, int group)[] list) {
            return list.Select(i => new WindowGrid.Item(i.size, i.group)).ToList();
        }

        // 여러 크기 · 여섯 묶음 스물세 창
        private static List<WindowGrid.Item> Many() {
            var sizes = new[] { Full, Small, Full, Mid, Full, Full, Small, Mid };
            var items = new List<WindowGrid.Item>();
            for (int i = 0; i < 23; i++) {
                items.Add(new WindowGrid.Item(sizes[i % sizes.Length], i * 6 / 23));
            }
            return items;
        }

        private static List<Rect> RectsOf(IReadOnlyList<WindowGrid.Item> items, IReadOnlyList<Vector2> centers) {
            var rects = new List<Rect>();
            for (int i = 0; i < items.Count; i++) {
                rects.Add(new Rect(centers[i] - items[i].Size * 0.5f, items[i].Size));
            }
            return rects;
        }

        [Test]
        public void 새_창은_기본_캔버스에서_창_폭_절반_이상_떨어진_바깥에서_시작한다() {
            var items = Many();

            var rects = RectsOf(items, WindowGrid.Plan(new List<Rect>(), items));

            foreach (var r in rects) {
                Assert.IsFalse(r.Overlaps(WindowGrid.BaseCanvas));
                Assert.GreaterOrEqual(WindowGrid.Gap(r, WindowGrid.BaseCanvas), WindowGrid.CellWidth * 0.5f - 0.01f);
            }
            Assert.GreaterOrEqual(WindowGrid.BaseMargin, WindowGrid.CellWidth * 0.5f);
            Assert.LessOrEqual(WindowGrid.BaseMargin, WindowGrid.CellWidth);
        }

        [Test]
        public void 크기가_다른_창_스물세_개도_서로_겹치지_않고_창_크기의_열다섯_퍼센트_이상_떨어진다() {
            var items = Many();

            var rects = RectsOf(items, WindowGrid.Plan(new List<Rect>(), items));

            for (int i = 0; i < rects.Count; i++) {
                for (int j = i + 1; j < rects.Count; j++) {
                    Assert.IsFalse(rects[i].Overlaps(rects[j]), $"{i} 과 {j} 겹침");
                    Assert.GreaterOrEqual(WindowGrid.Gap(rects[i], rects[j]), WindowGrid.MinGap(rects[i], rects[j]) - 0.01f, $"{i} 과 {j} 가 붙음");
                }
            }
        }

        [Test]
        public void 한_열의_폭은_그_열에서_가장_큰_창_기준이라_작은_창_옆에도_큰_창이_안_겹친다() {
            var items = Items((Small, 0), (Full, 0), (Small, 0), (Full, 0), (Full, 0), (Small, 0));

            var rects = RectsOf(items, WindowGrid.Plan(new List<Rect>(), items));

            for (int i = 0; i < rects.Count; i++) {
                for (int j = i + 1; j < rects.Count; j++) {
                    Assert.IsFalse(rects[i].Overlaps(rects[j]));
                }
            }
        }

        [Test]
        public void 묶음_사이_간격은_묶음_안_간격보다_크다() {
            var items = Items((Full, 0), (Full, 0), (Full, 0), (Full, 0), (Full, 0), (Full, 0), (Full, 0), (Full, 0), (Full, 1), (Full, 1));

            var rects = RectsOf(items, WindowGrid.Plan(new List<Rect>(), items));

            float insideRows = rects[0].yMin - rects[4].yMax;   // 0묶음 첫 줄 → 둘째 줄
            float betweenGroups = rects[4].yMin - rects[8].yMax;   // 0묶음 둘째 줄 → 1묶음 첫 줄
            Assert.Greater(betweenGroups, insideRows + 1f);
        }

        [Test]
        public void 순서는_왼쪽_위부터_가로로_채우고_다음_줄로_내려간다() {
            var items = Items((Full, 0), (Full, 0), (Full, 0), (Full, 0), (Full, 0));

            var centers = WindowGrid.Plan(new List<Rect>(), items);

            Assert.Less(centers[0].x, centers[1].x);
            Assert.Less(centers[2].x, centers[3].x);
            Assert.AreEqual(centers[0].y, centers[3].y, 0.01f);
            Assert.Less(centers[4].y, centers[0].y);
            Assert.AreEqual(centers[0].x, centers[4].x, 0.01f);
        }

        [Test]
        public void 이미_펼친_창이_있으면_그_오른쪽_바깥에서_시작하고_겹치지_않는다() {
            var placed = new List<Rect> { new Rect(900f, -200f, 640f, 360f), new Rect(2600f, 100f, 420f, 260f) };
            var items = Many();

            var rects = RectsOf(items, WindowGrid.Plan(placed, items));

            foreach (var r in rects) {
                foreach (var p in placed) {
                    Assert.IsFalse(r.Overlaps(p));
                    Assert.GreaterOrEqual(r.xMin, p.xMax);
                }
            }
        }

        [Test]
        public void 창이_없으면_계획도_비어_있다() {
            Assert.AreEqual(0, WindowGrid.Plan(new List<Rect>(), new List<WindowGrid.Item>()).Count);
        }

        [Test]
        public void 제자리는_0_0_근처만() {
            Assert.IsTrue(WindowGrid.IsHome(Vector2.zero));
            Assert.IsFalse(WindowGrid.IsHome(new Vector2(664f, 0f)));
        }

        [Test]
        public void 옛_격자처럼_붙은_창과_기본_캔버스에_붙은_창은_다시_펼칠_대상이다() {
            var canvas = WindowGrid.BaseCanvas;
            var nearCanvas = new Rect(canvas.xMax + 40f, -180f, 640f, 360f);   // 옛 격자: 기본 캔버스에서 40
            var farAway = new Rect(canvas.xMax + 2000f, -180f, 640f, 360f);
            var tightNeighbor = new Rect(farAway.xMax + 40f, -180f, 640f, 360f);
            var roomyNeighbor = new Rect(farAway.xMin, -180f - 360f - 200f, 640f, 360f);

            Assert.IsTrue(WindowGrid.IsTooClose(nearCanvas, new List<Rect>()));
            Assert.IsTrue(WindowGrid.IsTooClose(farAway, new List<Rect> { tightNeighbor }));
            Assert.IsFalse(WindowGrid.IsTooClose(farAway, new List<Rect> { roomyNeighbor }));
            Assert.IsFalse(WindowGrid.IsTooClose(farAway, new List<Rect>()));
        }
    }
}
