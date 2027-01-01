using Erth.UI;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    public sealed class PortraitScaleTests {
        private static readonly Vector2 Base = new Vector2(640f, 360f);
        private const float TouchUnits = 44f;

        private static float TouchMm(int w, int h, float dpi, float contentWidth = 0f) {
            var screen = new Vector2(w, h);
            var reference = PortraitScale.Reference(screen, dpi, Base, contentWidth);
            return TouchUnits * PortraitScale.PixelsPerUnit(screen, reference) / dpi * 25.4f;
        }

        [TestCase(720, 1280, 320f)]
        [TestCase(1080, 1920, 420f)]
        [TestCase(1080, 2400, 400f)]
        public void 폰_세로에서도_손가락_버튼_44칸이_약_7mm_이상이다(int w, int h, float dpi) {
            Assert.GreaterOrEqual(TouchMm(w, h, dpi), 6.9f);
        }

        [Test]
        public void 태블릿_세로는_9mm_이상이고_기준_폭을_넘어_줄지_않는다() {
            Assert.GreaterOrEqual(TouchMm(1536, 2048, 264f), 9f);
            var reference = PortraitScale.Reference(new Vector2(1536f, 2048f), 264f, Base, 0f);
            Assert.LessOrEqual(reference.x, Base.x);
        }

        [TestCase(720, 1280)]
        [TestCase(1080, 1920)]
        [TestCase(1080, 2400)]
        public void 세로_폰은_가로로_들었을_때와_같은_배율이다(int w, int h) {
            var portrait = new Vector2(w, h);
            float landscape = PortraitScale.PixelsPerUnit(new Vector2(h, w), Base);
            float now = PortraitScale.PixelsPerUnit(portrait, PortraitScale.Reference(portrait, 0f, Base, 0f));
            Assert.AreEqual(landscape, now, 0.01f * landscape);
        }

        [Test]
        public void 세로_폰은_예전_폭_기준보다_크게_보인다() {
            var screen = new Vector2(1080f, 2400f);
            float before = PortraitScale.PixelsPerUnit(screen, Base);
            float after = PortraitScale.PixelsPerUnit(screen, PortraitScale.Reference(screen, 400f, Base, 0f));
            Assert.Greater(after, before * 1.7f);
        }

        [Test]
        public void 가로는_기준_해상도를_그대로_쓴다() {
            foreach (var screen in new[] { new Vector2(1920f, 1080f), new Vector2(2400f, 1080f), new Vector2(1280f, 720f), new Vector2(1000f, 1000f) }) {
                Assert.AreEqual(Base, PortraitScale.Reference(screen, 400f, Base, 500f));
            }
        }

        [Test]
        public void 세로_기준은_화면비와_같아_Expand_배율이_폭으로_정해진다() {
            var screen = new Vector2(1080f, 2400f);
            var reference = PortraitScale.Reference(screen, 400f, Base, 0f);
            Assert.AreEqual(screen.y / screen.x, reference.y / reference.x, 0.001f);
            Assert.AreEqual(screen.x / reference.x, PortraitScale.PixelsPerUnit(screen, reference), 0.001f);
        }

        [Test]
        public void 창이_넓으면_기준_폭을_넓혀_잘리지_않게_하되_기준_폭을_넘지_않는다() {
            var screen = new Vector2(1080f, 2400f);
            Assert.AreEqual(515f * PortraitScale.ContentMargin, PortraitScale.Reference(screen, 400f, Base, 515f).x, 0.01f);
            Assert.AreEqual(Base.x, PortraitScale.Reference(screen, 400f, Base, 9999f).x, 0.01f);
        }

        [Test]
        public void 좁은_기준에서도_기준보다_넓어지지_않는다() {
            var zoomed = new Vector2(320f, 180f);
            Assert.AreEqual(320f, PortraitScale.Reference(new Vector2(1080f, 2400f), 400f, zoomed, 0f).x, 0.01f);
        }

        [Test]
        public void dpi를_모르거나_이상하면_화면비로_폰과_태블릿을_가른다() {
            Assert.AreEqual(PortraitScale.PhoneWidthMm, PortraitScale.WidthMm(1080f, 2400f, 0f));
            Assert.AreEqual(PortraitScale.TabletWidthMm, PortraitScale.WidthMm(1536f, 2048f, 0f));
            Assert.AreEqual(PortraitScale.PhoneWidthMm, PortraitScale.WidthMm(1080f, 2400f, 5f));
            Assert.AreEqual(1080f / 400f * 25.4f, PortraitScale.WidthMm(1080f, 2400f, 400f), 0.01f);
        }

        [Test]
        public void 가운데_조각의_좌우_나감은_위치와_폭으로_정해진다() {
            Assert.AreEqual(110f, PortraitScale.HalfExtent(0f, 220f, 0.5f), 0.001f);
            Assert.AreEqual(260f, PortraitScale.HalfExtent(95f, 330f, 0.5f), 0.001f);
            Assert.AreEqual(255f, PortraitScale.HalfExtent(-165f, 180f, 0.5f), 0.001f);
        }

        [Test]
        public void 넓은_한_줄은_캔버스_폭에_맞춰_줄고_들어가는_것은_그대로다() {
            Assert.AreEqual(1f, PortraitScale.WideScale(300f, 360f), 0.0001f);
            Assert.AreEqual(1f, PortraitScale.WideScale(0f, 360f), 0.0001f);
            Assert.AreEqual(360f * PortraitScale.WideFit / 620f, PortraitScale.WideScale(620f, 360f), 0.0001f);
        }

        [Test]
        public void 작은_아이콘은_목표_크기까지_커지고_한도를_넘지_않으며_큰_버튼은_그대로다() {
            Assert.AreEqual(1.5f, PortraitScale.IconGrow(20f, 20f), 0.0001f);
            Assert.AreEqual(1.25f, PortraitScale.IconGrow(24f, 24f), 0.0001f);
            Assert.AreEqual(1.5f, PortraitScale.IconGrow(12f, 12f), 0.0001f);
            Assert.AreEqual(1f, PortraitScale.IconGrow(34.2f, 20f), 0.0001f);
            Assert.AreEqual(1f, PortraitScale.IconGrow(0f, 0f), 0.0001f);
        }

        [Test]
        public void 눌림_여분은_보이는_크기가_손가락_크기에_모자란_만큼만_양쪽에_더한다() {
            Assert.AreEqual(7f, PortraitScale.HitPadding(30f), 0.0001f);
            Assert.AreEqual(0f, PortraitScale.HitPadding(44f), 0.0001f);
            Assert.AreEqual(0f, PortraitScale.HitPadding(80f), 0.0001f);
        }

        [Test]
        public void 키울_때_가장자리에서_안쪽으로_떨어진_거리만_같이_벌어지고_바깥_자리는_그대로다() {
            Assert.AreEqual(-57.45f, PortraitScale.GrowOffset(1f, -38.3f, 1.5f), 0.001f);
            Assert.AreEqual(9f, PortraitScale.GrowOffset(0f, 6f, 1.5f), 0.001f);
            Assert.AreEqual(6f, PortraitScale.GrowOffset(1f, 6f, 1.5f), 0.001f);
            Assert.AreEqual(-4f, PortraitScale.GrowOffset(0f, -4f, 1.5f), 0.001f);
            Assert.AreEqual(12f, PortraitScale.GrowOffset(0.5f, 12f, 1.5f), 0.001f);
        }
    }
}
