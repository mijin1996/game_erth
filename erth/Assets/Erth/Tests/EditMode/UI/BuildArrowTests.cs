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

        [Test]
        public void 큰_건물도_위아래_화살표가_좌우처럼_건물에_바짝_붙는다() {
            var wide = new Bounds(new Vector3(10f, 10f, 0f), new Vector3(6f, 4f, 0f));

            float up = BuildMode.ArrowCenter(wide, 0).y - wide.max.y;
            float right = BuildMode.ArrowCenter(wide, 3).x - wide.max.x;

            Assert.AreEqual(right, up, 0.001f, "위쪽 간격이 오른쪽 간격과 같다");
            Assert.LessOrEqual(up, 0.25f, "큰 건물이라고 멀리 띄우지 않는다");
        }

        [Test]
        public void 화면이_좁아도_화살표는_건물_안으로_들어가지_않고_바깥_네_방향에_남는다() {
            var building = new Bounds(new Vector3(10f, 8f, 0f), new Vector3(4f, 4f, 0f));
            var cramped = new Rect(0f, 0f, 20f, 7f);   // 건물 위쪽이 안내 글에 가려 위 화살표 자리가 화면 밖

            for (int side = 0; side < 4; side++) {
                var spot = BuildMode.ArrowSpot(building, side, cramped, 0.4f);
                var apart = building;
                apart.Expand(0.2f);

                Assert.IsFalse(apart.Contains(spot), $"{side}번 화살표가 건물과 겹침");
                var dir = new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right }[side];
                Assert.Greater(Vector2.Dot(spot - (Vector2)building.center, dir), 0f, $"{side}번 화살표가 제 방향 반대쪽에 있음");
            }
        }

        [Test]
        public void 화면이_넉넉하면_화살표는_화면_안으로_밀려_들어온다() {
            var building = new Bounds(new Vector3(10f, 8f, 0f), new Vector3(2f, 2f, 0f));
            var view = new Rect(0f, 0f, 12f, 12f);

            var spot = BuildMode.ArrowSpot(building, 3, view, 0.4f);

            Assert.LessOrEqual(spot.x, 11.6f + 0.001f);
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
        public void 화살표는_건물_그림이_실제로_칠해진_사각형_네_변_가운데에서_같은_간격이다(string id) {
            var go = new GameObject("ghost");
            try {
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = Erth.Art.WorldArt.Building(id, 1);
                go.transform.position = new Vector3(3.5f, 7.25f, 0f);

                var painted = PaintedByHand(r);
                var drawn = BuildMode.DrawnBounds(r);

                Assert.AreEqual(painted.center.x, drawn.center.x, 0.001f, id + " 가운데 x");
                Assert.AreEqual(painted.center.y, drawn.center.y, 0.001f, id + " 가운데 y");
                var up = BuildMode.ArrowCenter(drawn, 0);
                var down = BuildMode.ArrowCenter(drawn, 1);
                var left = BuildMode.ArrowCenter(drawn, 2);
                var right = BuildMode.ArrowCenter(drawn, 3);
                Assert.AreEqual(painted.center.x, up.x, 0.001f, id + " 위는 윗변 가운데");
                Assert.AreEqual(painted.center.x, down.x, 0.001f, id + " 아래는 아랫변 가운데");
                Assert.AreEqual(painted.center.y, left.y, 0.001f, id + " 왼쪽은 왼변 가운데");
                Assert.AreEqual(painted.center.y, right.y, 0.001f, id + " 오른쪽은 오른변 가운데");
                float gap = up.y - painted.max.y;
                Assert.Greater(gap, 0f, id);
                Assert.AreEqual(gap, painted.min.y - down.y, 0.001f, id + " 아래 간격");
                Assert.AreEqual(gap, painted.min.x - left.x, 0.001f, id + " 왼쪽 간격");
                Assert.AreEqual(gap, right.x - painted.max.x, 0.001f, id + " 오른쪽 간격");
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 간격은_건물_크기와_상관없이_같고_바짝_붙는다() {
            var small = new Bounds(Vector3.zero, new Vector3(0.5f, 0.5f, 0f));
            var big = new Bounds(Vector3.zero, new Vector3(2f, 2f, 0f));

            float smallGap = BuildMode.ArrowCenter(small, 0).y - small.max.y;
            float bigGap = BuildMode.ArrowCenter(big, 0).y - big.max.y;

            Assert.AreEqual(smallGap, bigGap, 0.001f);
            Assert.AreEqual(0.2f, bigGap, 0.001f);
        }

        [Test]
        public void 화면_가장자리나_아래_막대에_가리는_화살표는_보이는_영역_안으로_밀린다() {
            var screen = new Rect(0f, 0f, 20f, 12f);
            var bar = new Rect(2f, 0f, 16f, 3f);
            var view = BuildMode.VisibleArea(screen, bar);

            Assert.AreEqual(3f, view.yMin, 0.001f);
            Assert.AreEqual(12f, view.yMax, 0.001f);
            Assert.AreEqual(new Vector2(10f, 3.5f), BuildMode.KeepInView(new Vector2(10f, 1f), view, 0.5f));   // 막대 뒤 → 막대 위로
            Assert.AreEqual(new Vector2(19.5f, 6f), BuildMode.KeepInView(new Vector2(25f, 6f), view, 0.5f));    // 오른쪽 밖 → 안쪽
            Assert.AreEqual(new Vector2(8f, 6f), BuildMode.KeepInView(new Vector2(8f, 6f), view, 0.5f));        // 보이면 그대로
        }

        [Test]
        public void 막대가_위에_붙은_터치_화면에서는_막대_아래가_보이는_영역이다() {
            var view = BuildMode.VisibleArea(new Rect(0f, 0f, 20f, 12f), new Rect(1f, 9f, 16f, 3f));

            Assert.AreEqual(0f, view.yMin, 0.001f);
            Assert.AreEqual(9f, view.yMax, 0.001f);
        }

        [Test]
        public void 위쪽_안내_글이_떠_있으면_화살표가_갈_수_있는_곳은_그_아래까지다() {
            var screen = new Rect(0f, 0f, 1000f, 600f);
            var bar = new Rect(0f, 0f, 1000f, 100f);
            var notice = new Rect(300f, 520f, 400f, 40f);

            var visible = BuildMode.VisibleArea(screen, bar, notice);

            Assert.AreEqual(100f, visible.yMin);
            Assert.AreEqual(520f, visible.yMax);
            Assert.AreEqual(screen.yMax, BuildMode.VisibleArea(screen, bar).yMax, "안내가 없으면 위는 화면 끝");
            Assert.AreEqual(screen, BuildMode.VisibleArea(screen, default, default));
        }

        [Test]
        public void 막대가_아래면_카메라를_내려_지을_자리가_막대_위_가운데에_온다() {
            var screen = new Rect(0f, 0f, 1280f, 720f);
            var cover = new Rect(0f, 0f, 1280f, 360f);   // 막대 + 설명 창이 아래 절반
            float size = 5f;

            float shift = BuildMode.FocusShift(screen, cover, size);

            // 카메라가 shift 만큼 움직이면 세계 y=0 인 자리는 화면 높이의 (1+f)/2 에 온다 = 보이는 영역(위 절반)의 가운데
            float cursorOnScreen = 0.5f + (0f - shift) / (2f * size);
            Assert.AreEqual(0.75f, cursorOnScreen, 0.0001f);
            Assert.Less(shift, 0f);
        }

        [Test]
        public void 막대가_위에_붙은_터치_화면은_카메라를_올린다() {
            var screen = new Rect(0f, 0f, 640f, 360f);
            var cover = new Rect(0f, 200f, 640f, 160f);

            Assert.Greater(BuildMode.FocusShift(screen, cover, 4f), 0f);
        }

        [Test]
        public void 막대가_없으면_카메라를_밀지_않는다() {
            Assert.AreEqual(0f, BuildMode.FocusShift(new Rect(0f, 0f, 640f, 360f), default, 4f));
        }

        private const float ArrowHalf = 0.16f;   // 화살표 그림 한 변(5도트 ÷ 16)의 절반

        private static bool Overlaps(Bounds building, Vector2 arrowCenter) {
            var arrow = new Bounds(arrowCenter, new Vector3(ArrowHalf * 2f, ArrowHalf * 2f, 1f));
            var box = new Bounds(building.center, new Vector3(building.size.x, building.size.y, 1f));
            return box.Intersects(arrow) && Mathf.Min(box.max.x, arrow.max.x) - Mathf.Max(box.min.x, arrow.min.x) > 0.001f
                && Mathf.Min(box.max.y, arrow.max.y) - Mathf.Max(box.min.y, arrow.min.y) > 0.001f;
        }

        [Test]
        public void 세로_화면처럼_보이는_폭이_좁아도_화살표가_건물_그림_안으로_겹쳐_들어가지_않는다() {
            // 1080x2400 실측: 건물 그림 (10.06,17.06)~(11.94,19.25), 보이는 세계 x 9.21~12.46 · y 14.41~20.83
            var building = new Bounds();
            building.SetMinMax(new Vector3(10.06f, 17.06f, 0f), new Vector3(11.94f, 19.25f, 0f));
            var view = Rect.MinMaxRect(9.21f, 14.41f, 12.46f, 20.83f);

            for (int side = 0; side < 4; side++) {
                var spot = BuildMode.ArrowSpot(building, side, view, 0.4f);

                Assert.IsFalse(Overlaps(building, spot), $"{side}번 화살표가 건물 그림과 겹침: {spot}");
            }
        }

        [Test]
        public void 화살표_자리는_여러_화면_폭과_건물_크기에서_건물에_붙고_가려질_때만_밀린다() {
            foreach (float viewWidth in new[] { 3.0f, 3.4f, 5f, 9f, 16.4f }) {
                foreach (var size in new[] { new Vector2(1f, 1.3f), new Vector2(1.9f, 2.2f), new Vector2(3.9f, 4.4f) }) {
                    for (float offsetX = -2f; offsetX <= 2f; offsetX += 0.5f) {
                        var building = new Bounds(new Vector3(10f + offsetX, 18f, 0f), new Vector3(size.x, size.y, 0f));
                        var view = new Rect(10f - viewWidth / 2f, 14f, viewWidth, 7f);
                        for (int side = 0; side < 4; side++) {
                            var wanted = BuildMode.ArrowCenter(building, side);
                            var spot = BuildMode.ArrowSpot(building, side, view, 0.4f);
                            string where = $"폭 {viewWidth} 건물 {size} 옆으로 {offsetX} 방향 {side}";

                            Assert.IsFalse(Overlaps(building, spot), "겹침 — " + where);
                            bool visible = wanted.x >= view.xMin + 0.4f && wanted.x <= view.xMax - 0.4f && wanted.y >= view.yMin + 0.4f && wanted.y <= view.yMax - 0.4f;
                            if (visible) {
                                Assert.AreEqual(wanted.x, spot.x, 0.0001f, "보이는데 밀림 — " + where);
                                Assert.AreEqual(wanted.y, spot.y, 0.0001f, "보이는데 밀림 — " + where);
                            }
                        }
                    }
                }
            }
        }

        private static Color32[] Blank(int w, int h) {
            return new Color32[w * h];
        }

        private static void Fill(Color32[] px, int w, int x0, int y0, int x1, int y1) {
            for (int y = y0; y < y1; y++) {
                for (int x = x0; x < x1; x++) {
                    px[y * w + x] = new Color32(200, 80, 60, 255);
                }
            }
        }

        [Test]
        public void 칠해진_자리는_투명하지_않은_픽셀의_사각형이고_아예_투명하면_그림_전체다() {
            var px = Blank(32, 40);
            Fill(px, 32, 4, 2, 28, 26);
            Fill(px, 32, 12, 30, 19, 34);

            Assert.AreEqual(Rect.MinMaxRect(4f, 2f, 28f, 34f), BuildMode.PaintedRect(px, 32, 40));
            Assert.AreEqual(new Rect(0f, 0f, 16f, 24f), BuildMode.PaintedRect(Blank(16, 24), 16, 24));
        }

        [Test]
        public void 읽을_수_없는_그림도_읽을_수_있는_그림과_같은_칠해진_자리를_돌려준다() {
            if (UnityEngine.SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) {
                Assert.Ignore("그래픽 장치가 없어 화면 읽기를 못 한다");
            }
            var px = Blank(32, 40);
            Fill(px, 32, 4, 2, 28, 26);
            Fill(px, 32, 12, 30, 19, 34);
            var readable = new Texture2D(32, 40, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            readable.SetPixels32(px);
            readable.Apply(false, false);
            var hidden = new Texture2D(32, 40, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            hidden.SetPixels32(px);
            hidden.Apply(false, true);   // 읽기 막기 — 실행 파일의 그림과 같은 상태
            var open = Sprite.Create(readable, new Rect(0, 0, 32, 40), new Vector2(0.5f, 0.5f), 16f);
            var closed = Sprite.Create(hidden, new Rect(0, 0, 32, 40), new Vector2(0.5f, 0.5f), 16f);
            try {
                Assert.IsFalse(hidden.isReadable);
                Assert.AreEqual(BuildMode.PaintedPixels(open), BuildMode.PaintedPixels(closed));
                Assert.AreEqual(Rect.MinMaxRect(4f, 2f, 28f, 34f), BuildMode.PaintedPixels(closed));
            } finally {
                Object.DestroyImmediate(open);
                Object.DestroyImmediate(closed);
                Object.DestroyImmediate(readable);
                Object.DestroyImmediate(hidden);
            }
        }
    }
}
