using Erth.Art;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    public class EndingArtTests {
        [TearDown]
        public void Restore() {
            SpriteStore.PreferFiles = true;
            SpriteStore.Clear();
        }

        private static (GameObject go, Overlays menus) MakeMenus() {
            var go = new GameObject("menus");
            var menus = go.AddComponent<Overlays>();
            menus.canvas = UiKit.MakeCanvas(go.transform, "OverlayCanvas", 100);
            menus.CreateLayout(menus.canvas.transform);
            return (go, menus);
        }

        // 위 가운데 기준 부모에서 위쪽 끝이 내려온 거리
        private static float TopEdge(RectTransform r) {
            return -(r.anchoredPosition.y + r.sizeDelta.y * (1f - r.pivot.y));
        }

        private static void Invoke(Overlays menus, bool isEnding) {
            typeof(Overlays).GetMethod("ShowEndingArt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(menus, new object[] { isEnding });

        }

        [Test]
        public void 엔딩_그림_파일이_있고_색은_여덟_가지_이하의_평면_색이다() {
            var sprite = FileArt.Ending();

            Assert.IsNotNull(sprite, "Resources/Art/ending_art.png");
            Assert.AreEqual(FilterMode.Point, sprite.texture.filterMode);
            Assert.LessOrEqual(sprite.rect.width * Overlays.EndingArtScale, 220f, "창 안에 들어간다");
            var colors = new System.Collections.Generic.HashSet<Color32>();
            var pixels = sprite.texture.isReadable ? sprite.texture.GetPixels32() : new Color32[0];
            foreach (var c in pixels) {
                if (c.a > 0) {
                    colors.Add(c);
                }
            }
            if (pixels.Length > 0) {
                Assert.LessOrEqual(colors.Count, 8);
            }
        }

        [Test]
        public void 엔딩이면_제목_위에_그림을_보이고_제목을_가리지_않는다() {
            var (go, menus) = MakeMenus();
            try {
                Invoke(menus, true);

                var art = menus.clear.transform.Find(Overlays.EndingArtName);
                Assert.IsNotNull(art);
                Assert.IsTrue(art.gameObject.activeSelf);
                var rect = (RectTransform)art;
                Assert.AreEqual(FileArt.Ending().rect.size * Overlays.EndingArtScale, rect.sizeDelta);
                var heading = (RectTransform)menus.clear.transform.Find("Heading");
                float artBottom = TopEdge(rect) + rect.sizeDelta.y;
                float headingTop = TopEdge(heading);
                Assert.LessOrEqual(artBottom, headingTop + 0.01f, "그림이 제목을 가리지 않는다");
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 엔딩이_아니면_그림을_숨긴다() {
            var (go, menus) = MakeMenus();
            try {
                Invoke(menus, true);
                Invoke(menus, false);

                Assert.IsFalse(menus.clear.transform.Find(Overlays.EndingArtName).gameObject.activeSelf);
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 그림_파일이_없으면_그림_자리를_만들지_않는다() {
            SpriteStore.PreferFiles = false;
            var (go, menus) = MakeMenus();
            try {
                Invoke(menus, true);

                Assert.IsNull(menus.clear.transform.Find(Overlays.EndingArtName));
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 씬에_놓은_그림_자리는_위치와_크기를_덮어쓰지_않는다() {
            var (go, menus) = MakeMenus();
            try {
                var placed = UiKit.Picture(menus.clear.transform, Overlays.EndingArtName, new Vector2(0.5f, 1f), new Vector2(11f, -22f), new Vector2(99f, 33f), null);

                Invoke(menus, true);

                var rect = (RectTransform)menus.clear.transform.Find(Overlays.EndingArtName);
                Assert.AreSame(placed.rectTransform, rect);
                Assert.AreEqual(new Vector2(11f, -22f), rect.anchoredPosition);
                Assert.AreEqual(new Vector2(99f, 33f), rect.sizeDelta);
                Assert.IsNotNull(placed.sprite);
            } finally {
                Object.DestroyImmediate(go);
            }
        }
    }
}
