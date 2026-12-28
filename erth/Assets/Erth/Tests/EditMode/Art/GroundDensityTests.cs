using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Model;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.Art {
    /// <summary>바닥 그림이 밋밋하지 않게: 풀 색 변주 · 꽃 · 바닷가 모래, 그리고 마을 · 길은 그대로.</summary>
    public class GroundDensityTests {
        private static WorldSpec Sample() {
            return new WorldSpec(16, 48, 32, 37, 40, 5, new GridArea(3, 8, 17, 23), new GridPoint(10, 12),
                new GridPoint(24.5f, 8.6f), new GridPoint(31.5f, 27f),
                new List<GridPoint> { new GridPoint(27, 5), new GridPoint(33, 13), new GridPoint(27, 23) });
        }

        private static Color32[] Pixels(WorldSpec w) {
            var sprite = WorldArt.DrawGroundFresh(w, false);
            return sprite.texture.GetPixels32();
        }

        // 타일 좌표 (ty 0 = 그림 맨 위) 영역의 서로 다른 색 수
        private static HashSet<Color32> ColorsIn(Color32[] px, WorldSpec w, int x0, int y0, int x1, int y1) {
            int W = w.Width * w.Tile, H = w.Height * w.Tile;
            var set = new HashSet<Color32>();
            for (int y = y0 * w.Tile; y < y1 * w.Tile; y++) {
                for (int x = x0 * w.Tile; x < x1 * w.Tile; x++) {
                    set.Add(px[(H - 1 - y) * W + x]);
                }
            }
            return set;
        }

        [Test]
        public void 같은_맵은_늘_같은_바닥이다() {
            var w = Sample();

            CollectionAssert.AreEqual(Pixels(w), Pixels(w));
        }

        [Test]
        public void 풀밭에는_풀빛_변주와_꽃과_덤불로_색이_여덟_가지_넘게_쓰인다() {
            var w = Sample();
            var colors = ColorsIn(Pixels(w), w, 18, 2, 30, 14);

            Assert.GreaterOrEqual(colors.Count, 8);
        }

        [Test]
        public void 분홍_꽃이_풀밭에_핀다() {
            var w = Sample();
            var colors = ColorsIn(Pixels(w), w, 18, 2, 36, 30);

            Assert.IsTrue(colors.Contains(Pal.Hex("#ff9ec7")));
        }

        [Test]
        public void 바다와_맞닿은_풀밭에는_모래_줄이_있다() {
            var w = Sample();
            var colors = ColorsIn(Pixels(w), w, 20, 1, 30, 2);

            Assert.IsTrue(colors.Contains(Pal.Hex("#e3cf9a")));
        }

        [Test]
        public void 마을_밖_길은_흙색_한_가지로_그대로다() {
            var w = Sample();
            var colors = ColorsIn(Pixels(w), w, 19, 15, 30, 17);

            CollectionAssert.AreEquivalent(new[] { Pal.Hex("#c9a46a") }, colors);
        }

        // 타일 평균색 (타일 좌표, ty 0 = 맨 위)
        private static Vector3 TileMean(Color32[] px, WorldSpec w, int tx, int ty) {
            int W = w.Width * w.Tile, H = w.Height * w.Tile;
            Vector3 sum = Vector3.zero;
            for (int y = ty * w.Tile; y < (ty + 1) * w.Tile; y++) {
                for (int x = tx * w.Tile; x < (tx + 1) * w.Tile; x++) {
                    var c = px[(H - 1 - y) * W + x];
                    sum += new Vector3(c.r, c.g, c.b);
                }
            }
            return sum / (w.Tile * w.Tile);
        }

        [Test]
        public void 마을_흙바닥은_이웃_타일끼리_평균색이_거의_같아_체커로_보이지_않는다() {
            var w = Sample();
            var px = Pixels(w);
            float worst = 0f;
            for (int ty = 9; ty < 14; ty++) {
                for (int tx = 5; tx < 15; tx++) {
                    var a = TileMean(px, w, tx, ty);
                    worst = Mathf.Max(worst, Vector3.Distance(a, TileMean(px, w, tx + 1, ty)), Vector3.Distance(a, TileMean(px, w, tx, ty + 1)));
                }
            }

            Assert.LessOrEqual(worst, 7f, "이웃 타일 평균색 차이 (이전 체커는 약 12)");
        }

        [Test]
        public void 마을_흙바닥에는_흙_얼룩과_자갈로_색이_여섯_가지_넘게_쓰인다() {
            var w = Sample();
            var colors = ColorsIn(Pixels(w), w, 5, 9, 15, 14);

            Assert.GreaterOrEqual(colors.Count, 6);
        }

        [Test]
        public void 마을_흙바닥_색은_기존_흙_팔레트_근처에_머문다() {
            var w = Sample();
            var basic = Pal.Hex("#d5b686");
            foreach (var c in ColorsIn(Pixels(w), w, 5, 9, 15, 14)) {
                Assert.LessOrEqual(Mathf.Abs(c.r - basic.r), 40);
                Assert.LessOrEqual(Mathf.Abs(c.g - basic.g), 50);
                Assert.LessOrEqual(Mathf.Abs(c.b - basic.b), 60);
            }
        }

        [Test]
        public void 마을_안에는_꽃이_피지_않는다() {
            var w = Sample();
            var colors = ColorsIn(Pixels(w), w, 4, 9, 16, 22);

            Assert.IsFalse(colors.Contains(Pal.Hex("#ff9ec7")));
            Assert.IsFalse(colors.Contains(Pal.Hex("#9ad7ff")));
        }
    }
}
