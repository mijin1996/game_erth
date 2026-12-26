using Erth.UI;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    public class WarnBannerTests {
        [Test]
        public void 경고는_뜨고_1점5초_뒤에_사라진다() {
            var banner = new WarnBanner();

            banner.Show("마을 땅 안에만 지을 수 있어요");
            Assert.IsTrue(banner.IsVisible);
            Assert.AreEqual("마을 땅 안에만 지을 수 있어요", banner.Text);

            banner.Tick(1.4f);
            Assert.IsTrue(banner.IsVisible);
            banner.Tick(0.2f);
            Assert.IsFalse(banner.IsVisible);
        }

        [Test]
        public void 같은_경고가_이어서_오면_쌓이지_않고_시간만_다시_시작한다() {
            var banner = new WarnBanner();
            banner.Show("자리가 겹쳐요");
            banner.Tick(1.2f);

            banner.Show("자리가 겹쳐요");
            banner.Tick(1.2f);

            Assert.IsTrue(banner.IsVisible);
            Assert.AreEqual("자리가 겹쳐요", banner.Text);
        }

        [Test]
        public void 다른_경고가_오면_바로_바뀐다() {
            var banner = new WarnBanner();
            banner.Show("재료가 부족해요");

            banner.Show("자리가 겹쳐요");

            Assert.AreEqual("자리가 겹쳐요", banner.Text);
        }

        [Test]
        public void 사라지기_직전에는_흐려진다() {
            var banner = new WarnBanner();
            banner.Show("x");

            Assert.AreEqual(1f, banner.Alpha, 0.001f);
            banner.Tick(WarnBanner.Seconds - 0.1f);
            Assert.Less(banner.Alpha, 1f);
            Assert.Greater(banner.Alpha, 0f);
        }

        [Test]
        public void 자리는_기준_화면_가운데_조금_위이고_안에_다_들어간다() {
            var box = new Rect(WarnBanner.Pos - WarnBanner.Size * 0.5f, WarnBanner.Size);
            var screen = new Rect(-PauseLayout.HalfWidth, -PauseLayout.HalfHeight, PauseLayout.HalfWidth * 2f, PauseLayout.HalfHeight * 2f);

            Assert.IsTrue(screen.Contains(box.min) && screen.Contains(box.max));
            Assert.Greater(WarnBanner.Pos.y, 0f);
            Assert.AreEqual(0f, WarnBanner.Pos.x);
        }
    }
}
