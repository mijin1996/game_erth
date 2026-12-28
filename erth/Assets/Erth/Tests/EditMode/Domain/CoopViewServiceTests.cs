using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests.Domain {
    public class CoopViewServiceTests {
        private const float W = 20f, H = 11.25f;

        [Test]
        public void 바로_옆에_있으면_줌아웃_없이_한_화면() {
            Assert.AreEqual(1f, CoopViewService.Zoom(0f, 0f, W, H), 0.0001f);
            Assert.IsFalse(CoopViewService.ShouldSplit(false, 0f, 0f, W, H));
        }

        [Test]
        public void 거리가_늘면_화면을_넓히되_상한에서_멈춘다() {
            float mid = CoopViewService.Zoom(W * 0.8f, 0f, W, H);
            Assert.Greater(mid, 1f);
            Assert.LessOrEqual(CoopViewService.Zoom(W * 5f, 0f, W, H), CoopViewService.MaxZoom);
        }

        [Test]
        public void 가로든_세로든_멀면_갈라진다() {
            Assert.IsTrue(CoopViewService.ShouldSplit(false, W, 0f, W, H));
            Assert.IsTrue(CoopViewService.ShouldSplit(false, 0f, H, W, H));
        }

        [Test]
        public void 방향은_상관없다_음수_거리도_같다() {
            Assert.AreEqual(CoopViewService.ShouldSplit(false, W, 0f, W, H), CoopViewService.ShouldSplit(false, -W, 0f, W, H));
        }

        [Test]
        public void 갈라진_뒤에는_갈라지는_거리보다_더_가까워야_합쳐진다() {
            float edge = (CoopViewService.MaxZoom - CoopViewService.MarginRatio) * W;   // 막 갈라지는 가로 거리
            Assert.IsTrue(CoopViewService.ShouldSplit(false, edge + 0.1f, 0f, W, H));
            Assert.IsTrue(CoopViewService.ShouldSplit(true, edge - 0.1f, 0f, W, H), "경계 바로 안쪽에서는 갈라진 채");
            Assert.IsFalse(CoopViewService.ShouldSplit(true, W * 0.7f, 0f, W, H), "충분히 모이면 합쳐진다");
        }
    }
}
