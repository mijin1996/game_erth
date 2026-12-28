using Erth.Input;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    public class PointerRectTests {
        private static Sprite MakeSprite(int w, int h) {
            var tex = new Texture2D(w, h);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.zero, 16f);   // 왼쪽 아래 기준, 16픽셀 = 1칸
            return sprite;
        }

        [Test]
        public void 그린_그림_사각형_안은_모서리까지_눌린다() {
            // Arrange: 가로 2칸 · 세로 2.5칸 건물
            var sprite = MakeSprite(32, 40);
            var rect = PointerTarget.SpriteRect(new Vector2(10f, 5f), sprite);
            // Act · Assert
            Assert.IsTrue(PointerTarget.HitsRect(new Vector2(10.05f, 7.45f), rect), "위쪽 모서리");
            Assert.IsTrue(PointerTarget.HitsRect(new Vector2(11.95f, 5.05f), rect), "아래쪽 모서리");
            Assert.IsFalse(PointerTarget.HitsRect(new Vector2(9.9f, 6f), rect));
            Assert.IsFalse(PointerTarget.HitsRect(new Vector2(11f, 7.6f), rect));
            Object.DestroyImmediate(sprite.texture);
            Object.DestroyImmediate(sprite);
        }

        [Test]
        public void 클릭이_없으면_키_입력이라_늘_맞는다() {
            Assert.IsTrue(PointerTarget.HitsRect(null, new Rect(0, 0, 1, 1)));
        }

        [Test]
        public void 주민은_발에서_머리_위까지_누를_수_있다() {
            var rect = PointerTarget.SpriteRect(new Vector2(0f, 0f), MakeSprite(16, 28));   // 높이 1.75칸 (보리)
            Assert.IsTrue(PointerTarget.HitsRect(new Vector2(0.5f, 1.7f), rect), "머리");
        }
    }
}
