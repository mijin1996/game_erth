using System.Collections.Generic;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    public class BuildConfirmPlacerTests {
        private static readonly Rect Screen720 = new Rect(0f, 0f, 1280f, 720f);
        private static readonly IReadOnlyList<Rect> None = new Rect[0];

        private static bool Inside(Rect outer, Rect inner) {
            return inner.xMin >= outer.xMin - 0.01f && inner.xMax <= outer.xMax + 0.01f && inner.yMin >= outer.yMin - 0.01f && inner.yMax <= outer.yMax + 0.01f;
        }

        [Test]
        public void 자리가_넉넉하면_건물_오른쪽에_위_짓기_아래_취소로_붙는다() {
            var building = new Rect(500f, 300f, 128f, 160f);

            var spot = BuildConfirmPlacer.Place(building, 96f, 10f, Screen720, None);

            Assert.AreEqual(BuildConfirmPlacer.Side.Right, spot.Side);
            Assert.AreEqual(building.xMax + 10f, spot.Confirm.xMin, 0.01f);
            Assert.Greater(spot.Confirm.yMin, spot.Cancel.yMin);   // 화면 y 는 위로 커진다
            Assert.AreEqual(96f, spot.Confirm.width, 0.01f);
            Assert.AreEqual(96f, spot.Cancel.height, 0.01f);
        }

        [Test]
        public void 오른쪽_끝이면_왼쪽으로_접힌다() {
            var building = new Rect(1100f, 300f, 128f, 160f);

            var spot = BuildConfirmPlacer.Place(building, 96f, 10f, Screen720, None);

            Assert.AreEqual(BuildConfirmPlacer.Side.Left, spot.Side);
            Assert.LessOrEqual(spot.Confirm.xMax, building.xMin);
            Assert.IsTrue(Inside(Screen720, spot.Confirm));
        }

        [Test]
        public void 아래쪽_끝이면_세로로_밀려_화면_안에_남는다() {
            var building = new Rect(500f, 0f, 128f, 160f);

            var spot = BuildConfirmPlacer.Place(building, 96f, 10f, Screen720, None);

            Assert.IsTrue(Inside(Screen720, spot.Confirm));
            Assert.IsTrue(Inside(Screen720, spot.Cancel));
        }

        [Test]
        public void 양옆이_다_막히면_건물_아래나_위에_가로로_놓인다() {
            var narrow = new Rect(0f, 0f, 260f, 720f);   // 옆으로 단추 폭(96)이 둘 다 안 들어가는 좁은 화면
            var building = new Rect(70f, 300f, 120f, 120f);

            var spot = BuildConfirmPlacer.Place(building, 96f, 10f, narrow, None);

            Assert.IsTrue(spot.Side == BuildConfirmPlacer.Side.Below || spot.Side == BuildConfirmPlacer.Side.Above);
            Assert.IsTrue(Inside(narrow, spot.Confirm));
            Assert.IsTrue(Inside(narrow, spot.Cancel));
            Assert.AreEqual(spot.Confirm.y, spot.Cancel.y, 0.01f);
        }

        [Test]
        public void 피할_자리를_피해_다른_쪽으로_간다() {
            var building = new Rect(500f, 300f, 128f, 160f);
            var hud = new[] { new Rect(640f, 200f, 300f, 400f) };   // 오른쪽이 막혀 있다

            var spot = BuildConfirmPlacer.Place(building, 96f, 10f, Screen720, hud);

            Assert.AreEqual(BuildConfirmPlacer.Side.Left, spot.Side);
            Assert.IsFalse(spot.Confirm.Overlaps(hud[0]));
            Assert.IsFalse(spot.Cancel.Overlaps(hud[0]));
        }

        [Test]
        public void 피할_자리가_모든_쪽을_막아도_화면_안에는_남는다() {
            var building = new Rect(500f, 300f, 128f, 160f);
            var all = new[] { Screen720 };

            var spot = BuildConfirmPlacer.Place(building, 96f, 10f, Screen720, all);

            Assert.IsTrue(Inside(Screen720, spot.Confirm));
            Assert.IsTrue(Inside(Screen720, spot.Cancel));
        }

        [Test]
        public void 단추_한_변은_44_단위_아래로_줄지_않는다() {
            Assert.AreEqual(44f * 2f, BuildConfirmPlacer.SidePixels(20f, 2f), 0.01f);
            Assert.AreEqual(48f * 1.6875f, BuildConfirmPlacer.SidePixels(48f, 1.6875f), 0.01f);
            Assert.AreEqual(44f, BuildConfirmPlacer.MinUnits);
        }

        [Test]
        public void 단추가_서로_겹치지_않고_건물도_가리지_않는다_여러_해상도_건물_위치() {
            var screens = new[] { new Vector2(1280f, 720f), new Vector2(1080f, 2400f), new Vector2(720f, 1280f), new Vector2(640f, 360f) };
            var sizes = new[] { new Vector2(64f, 80f), new Vector2(128f, 160f), new Vector2(256f, 200f) };
            foreach (var s in screens) {
                var safe = new Rect(0f, 0f, s.x, s.y);
                float side = BuildConfirmPlacer.SidePixels(48f, s.x >= s.y ? s.x / 640f : s.x / 360f * 0.6f);
                foreach (var size in sizes) {
                    for (float fx = 0f; fx <= 1f; fx += 0.125f) {
                        for (float fy = 0f; fy <= 1f; fy += 0.125f) {
                            var b = new Rect((s.x - size.x) * fx, (s.y - size.y) * fy, size.x, size.y);
                            var spot = BuildConfirmPlacer.Place(b, side, side * 0.1f, safe, None);
                            string at = $"{s} {size} ({fx},{fy}) {spot.Side}";
                            Assert.IsTrue(Inside(safe, spot.Confirm), "짓기가 화면 밖 " + at);
                            Assert.IsTrue(Inside(safe, spot.Cancel), "취소가 화면 밖 " + at);
                            Assert.IsFalse(spot.Confirm.Overlaps(spot.Cancel), "두 단추 겹침 " + at);
                            Assert.IsFalse(spot.Confirm.Overlaps(b), "짓기가 건물을 가림 " + at);
                            Assert.IsFalse(spot.Cancel.Overlaps(b), "취소가 건물을 가림 " + at);
                        }
                    }
                }
            }
        }
    }
}
