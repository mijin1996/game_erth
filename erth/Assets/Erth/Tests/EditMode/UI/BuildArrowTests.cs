using Erth.Village;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    public class BuildArrowTests {
        [Test]
        public void 화살표는_건물_바깥_네_방향에_있고_누르면_그_방향이다() {
            var building = new Bounds(new Vector3(10f, 10f, 0f), new Vector3(2f, 2f, 0f));

            for (int side = 0; side < 4; side++) {
                var center = BuildMode.ArrowCenter(building, side);

                Assert.IsFalse(building.Contains(center));
                Assert.AreEqual(side, BuildMode.ArrowAt(center, building));
            }
            Assert.AreEqual(-1, BuildMode.ArrowAt(new Vector2(10f, 10f), building));
        }

        [Test]
        public void 네_방향_화살표는_건물_가운데에서_같은_거리다() {
            var building = new Bounds(new Vector3(10f, 10f, 0f), new Vector3(2f, 2f, 0f));

            var distances = new float[4];
            for (int side = 0; side < 4; side++) {
                distances[side] = Vector2.Distance(BuildMode.ArrowCenter(building, side), building.center);
            }

            Assert.AreEqual(distances[0], distances[1], 0.001f);
            Assert.AreEqual(distances[0], distances[2], 0.001f);
            Assert.AreEqual(distances[0], distances[3], 0.001f);
        }

        private static readonly string[] BuildingIds = { "house", "shop", "smith", "tower", "library", "mill", "quarry", "spring", "fountain", "field", "flower", "lamp", "flag", "fence" };

        // 그림 파일 속 실제로 칠해진 칸(투명하지 않은 픽셀)의 사각형 — 시험이 따로 센다
        private static Bounds PaintedByHand(SpriteRenderer r) {
            var sprite = r.sprite;
            var pixels = sprite.texture.GetPixels32();
            int w = sprite.texture.width;
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            for (int y = (int)sprite.rect.yMin; y < (int)sprite.rect.yMax; y++) {
                for (int x = (int)sprite.rect.xMin; x < (int)sprite.rect.xMax; x++) {
                    if (pixels[y * w + x].a > 25) {
                        minX = Mathf.Min(minX, x);
                        maxX = Mathf.Max(maxX, x);
                        minY = Mathf.Min(minY, y);
                        maxY = Mathf.Max(maxY, y);
                    }
                }
            }
            float ppu = sprite.pixelsPerUnit;
            var min = r.transform.TransformPoint(new Vector3((minX - sprite.pivot.x - sprite.rect.xMin) / ppu, (minY - sprite.pivot.y - sprite.rect.yMin) / ppu, 0f));
            var max = r.transform.TransformPoint(new Vector3((maxX + 1 - sprite.pivot.x - sprite.rect.xMin) / ppu, (maxY + 1 - sprite.pivot.y - sprite.rect.yMin) / ppu, 0f));
            var b = new Bounds((min + max) * 0.5f, Vector3.zero);
            b.SetMinMax(min, max);
            return b;
        }

        [TestCaseSource(nameof(BuildingIds))]
        public void 화살표는_건물_그림이_실제로_칠해진_사각형_가운데에서_네_방향이_같은_거리다(string id) {
            var go = new GameObject("ghost");
            try {
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = Erth.Art.WorldArt.Building(id, 1);
                go.transform.position = new Vector3(3.5f, 7.25f, 0f);

                var painted = PaintedByHand(r);
                var drawn = BuildMode.DrawnBounds(r);

                Assert.AreEqual(painted.center.x, drawn.center.x, 0.001f, id + " 가운데 x");
                Assert.AreEqual(painted.center.y, drawn.center.y, 0.001f, id + " 가운데 y");
                var d = new float[4];
                for (int side = 0; side < 4; side++) {
                    d[side] = Vector2.Distance(BuildMode.ArrowCenter(drawn, side), painted.center);
                }
                for (int side = 1; side < 4; side++) {
                    Assert.AreEqual(d[0], d[side], 0.001f, id + " 방향 " + side);
                }
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 가로_세로가_달라도_네_방향_거리는_긴_쪽_기준으로_같다() {
            var wide = new Bounds(new Vector3(0f, 0f, 0f), new Vector3(2f, 1f, 0f));

            Assert.AreEqual(Vector2.Distance(BuildMode.ArrowCenter(wide, 0), wide.center), Vector2.Distance(BuildMode.ArrowCenter(wide, 3), wide.center), 0.001f);
        }
    }
}
