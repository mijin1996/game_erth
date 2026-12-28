using Erth.World;
using NUnit.Framework;
using UnityEngine;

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

        [Test]
        public void 아랫면_그늘은_낮에_가장_세고_밤에는_절반이다() {
            Assert.AreEqual(0.3f, DepthMath.BottomAlpha(0f, 0.3f), 0.0001f);
            Assert.AreEqual(0.15f, DepthMath.BottomAlpha(1f, 0.3f), 0.0001f);
            Assert.AreEqual(0.3f, DepthMath.BottomAlpha(-3f, 0.3f), 0.0001f);
        }

        [Test]
        public void 불빛_깜빡임은_정해진_폭을_넘지_않고_폭이_0이면_없다() {
            for (float t = 0f; t < 20f; t += 0.37f) {
                Assert.LessOrEqual(Mathf.Abs(DepthMath.Flicker(t, 0.1f, 1.3f) - 1f), 0.1f + 0.0001f);
            }
            Assert.AreEqual(1f, DepthMath.Flicker(5f, 0f, 2f), 0.0001f);
        }

        [Test]
        public void 낮은_메모리_기기에서는_부가_효과를_끈다() {
            Assert.IsTrue(DepthMath.UseExtras(4096, 3000));
            Assert.IsTrue(DepthMath.UseExtras(3000, 3000));
            Assert.IsFalse(DepthMath.UseExtras(2048, 3000));
            Assert.IsTrue(DepthMath.UseExtras(0, 3000));   // 알 수 없으면 켠다
        }

        [Test]
        public void 부가_효과가_꺼지면_불빛은_원래_밝기다() {
            Assert.AreEqual(1.5f, DepthMath.LightScale(true, 1.5f), 0.0001f);
            Assert.AreEqual(1f, DepthMath.LightScale(false, 1.5f), 0.0001f);
            Assert.AreEqual(0f, DepthMath.LightScale(true, -1f), 0.0001f);
        }

        [Test]
        public void 시간대_색은_아침과_저녁이_다르고_따뜻함이_0이면_흰색이다() {
            var morning = new Color(1f, 0.9f, 0.7f);
            var dusk = new Color(1f, 0.65f, 0.4f);
            Assert.AreEqual(Color.white, DepthMath.WarmTint(0f, true, morning, dusk, 0.6f));
            var m = DepthMath.WarmTint(0.8f, true, morning, dusk, 1f);
            var d = DepthMath.WarmTint(0.8f, false, morning, dusk, 1f);
            Assert.Greater(m.g, d.g, "저녁이 더 주황");
            Assert.AreEqual(Color.Lerp(Color.white, dusk, 0.8f).b, d.b, 0.0001f);
        }

        [Test]
        public void 시간대_색_세기는_0에서_1로_자른다() {
            var dusk = new Color(1f, 0.5f, 0.2f);
            Assert.AreEqual(dusk.b, DepthMath.WarmTint(5f, false, dusk, dusk, 5f).b, 0.0001f);
            Assert.AreEqual(1f, DepthMath.WarmTint(1f, false, dusk, dusk, -1f).b, 0.0001f);
        }

        [Test]
        public void 접지선은_그림_맨_아래_고정_픽셀만_자른다() {
            var tex = new Texture2D(8, 20);
            var src = Sprite.Create(tex, new Rect(0, 0, 8, 20), new Vector2(0.5f, 0f), 16f);
            var line = TopLight.CutPixels(src, 1, true);
            Assert.AreEqual(1f, line.rect.height, 0.0001f);
            Assert.AreEqual(0f, line.rect.y, 0.0001f);
            Assert.AreSame(line, TopLight.CutPixels(src, 1, true), "같은 그림 · 같은 높이는 한 번만");
            Object.DestroyImmediate(tex);
        }

        [Test]
        public void 아랫면_띠는_그림_아래쪽만_자른다() {
            var tex = new Texture2D(8, 20);
            var src = Sprite.Create(tex, new Rect(0, 0, 8, 20), new Vector2(0.5f, 0f), 16f);
            var cut = TopLight.Cut(src, 0.2f, true);
            Assert.AreEqual(4f, cut.rect.height, 0.0001f);
            Assert.AreEqual(0f, cut.rect.y, 0.0001f);
            var top = TopLight.Cut(src, 0.2f, false);
            Assert.AreEqual(16f, top.rect.y, 0.0001f);
            Object.DestroyImmediate(tex);
        }
    }
}
