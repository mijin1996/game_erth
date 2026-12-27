using Erth.World;
using NUnit.Framework;

namespace Erth.Tests.World {
    /// <summary>입체 효과 계산 (add-depth-look): 낮밤 보간 · 범위 자르기 · 띠 높이 · 비네트 상한.</summary>
    public class DepthMathTests {
        [Test]
        public void 낮에는_낮_투명도_밤에는_밤_투명도() {
            Assert.AreEqual(0.3f, DepthMath.ShadowAlpha(0f, 0.3f, 0.1f), 0.0001f);
            Assert.AreEqual(0.1f, DepthMath.ShadowAlpha(1f, 0.3f, 0.1f), 0.0001f);
            Assert.AreEqual(0.2f, DepthMath.ShadowAlpha(0.5f, 0.3f, 0.1f), 0.0001f);
        }

        [Test]
        public void 어둠이_범위_밖이면_0에서_1로_자른다() {
            Assert.AreEqual(0.3f, DepthMath.ShadowAlpha(-2f, 0.3f, 0.1f), 0.0001f);
            Assert.AreEqual(0.1f, DepthMath.ShadowAlpha(5f, 0.3f, 0.1f), 0.0001f);
        }

        [Test]
        public void 낮에는_오른쪽으로_밀리고_밤에는_밀림이_없다() {
            Assert.AreEqual(0.2f, DepthMath.ShadowShift(2f, 0f, 0.1f), 0.0001f);
            Assert.AreEqual(0f, DepthMath.ShadowShift(2f, 1f, 0.1f), 0.0001f);
            Assert.Greater(DepthMath.ShadowShift(1f, 0.2f, 0.1f), 0f);
        }

        [Test]
        public void 낮에는_늘어지고_밤에는_그대로() {
            Assert.AreEqual(1.25f, DepthMath.ShadowStretch(0f, 1.25f), 0.0001f);
            Assert.AreEqual(1f, DepthMath.ShadowStretch(1f, 1.25f), 0.0001f);
        }

        [Test]
        public void 그림자_너비는_그림_너비에_비례한다() {
            float building = DepthMath.ShadowWidth(2f, 0.8f);
            float monster = DepthMath.ShadowWidth(0.5f, 0.8f);
            Assert.Greater(building, monster);
            Assert.AreEqual(1.6f, building, 0.0001f);
        }

        [Test]
        public void 너비가_0이어도_그림자는_최소_너비를_가진다() {
            Assert.Greater(DepthMath.ShadowWidth(0f, 0.8f), 0f);
        }

        [Test]
        public void 띠_높이는_비율대로_최소_2픽셀() {
            Assert.AreEqual(6, DepthMath.BandPixels(32, 0.2f));
            Assert.AreEqual(2, DepthMath.BandPixels(8, 0.1f));
        }

        [Test]
        public void 띠_높이는_그림_높이를_넘지_않는다() {
            Assert.AreEqual(1, DepthMath.BandPixels(1, 0.5f));
            Assert.AreEqual(0, DepthMath.BandPixels(0, 0.5f));
        }

        [Test]
        public void 띠는_낮에_가장_세고_밤에는_사라진다() {
            Assert.AreEqual(0.2f, DepthMath.BandAlpha(0f, 0.2f), 0.0001f);
            Assert.AreEqual(0f, DepthMath.BandAlpha(1f, 0.2f), 0.0001f);
        }

        [Test]
        public void 비네트는_밤에_줄고_상한을_넘지_않는다() {
            Assert.AreEqual(0.3f, DepthMath.VignetteIntensity(0.3f, 0f, 0.5f), 0.0001f);
            Assert.AreEqual(0.15f, DepthMath.VignetteIntensity(0.3f, 1f, 0.5f), 0.0001f);
            Assert.AreEqual(DepthMath.VignetteMax, DepthMath.VignetteIntensity(0.9f, 0f, 0.5f), 0.0001f);
            Assert.AreEqual(0f, DepthMath.VignetteIntensity(-1f, 0f, 0.5f), 0.0001f);
        }

        [Test]
        public void 어둠은_0점02_단위로_끊는다() {
            Assert.AreEqual(DepthMath.Step(0.500f), DepthMath.Step(0.505f), 0.00001f);
            Assert.AreNotEqual(DepthMath.Step(0.50f), DepthMath.Step(0.54f));
            Assert.AreEqual(1f, DepthMath.Step(1.3f), 0.00001f);
        }
    }
}
