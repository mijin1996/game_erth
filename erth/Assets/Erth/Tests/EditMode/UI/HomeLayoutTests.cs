using Erth.UI;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests {
    public sealed class HomeLayoutTests {
        [Test]
        public void 방_격자는_기준_화면_왼쪽에_들어가고_오른쪽_칸을_남긴다() {
            var size = HomeLayout.GridSize(10, 8);
            float left = HomeLayout.GridCenter.x - size.x / 2f;
            float right = HomeLayout.GridCenter.x + size.x / 2f;

            Assert.GreaterOrEqual(left, -UiKitReference.Width / 2f);
            Assert.Less(right, HomeLayout.RightCenter.x - 140f + 1f);   // 오른쪽 창(폭 280)과 겹치지 않는다
        }

        [Test]
        public void 칸_모서리는_왼쪽_위_기준으로_아래로_갈수록_음수다() {
            Assert.AreEqual(new Vector2(0f, 0f), HomeLayout.CellCorner(0, 0));
            Assert.AreEqual(new Vector2(64f, -96f), HomeLayout.CellCorner(2, 3));
        }

        [Test]
        public void 가구_크기는_칸_수에_한_칸_크기를_곱한_값이다() {
            Assert.AreEqual(new Vector2(64f, 32f), HomeLayout.FootprintSize(2, 1));
        }

        private static class UiKitReference {
            public const float Width = 640f;
        }
    }
}
