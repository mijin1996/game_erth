using Erth.Domain.Model;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    public class PortraitsTests {
        private static readonly string[] Speakers = { "{me}", "하루", "낯선 아이", "할머니", "보리", "모모", "수호자" };

        [Test]
        public void 모든_인물_그림은_정사각형이다() {
            var look = TestConfig.Load().Look;

            foreach (var who in Speakers) {
                var face = Portraits.For(who, Look.Default, look);

                Assert.IsNotNull(face, who);
                Assert.AreEqual(face.rect.width, face.rect.height, who);
            }
        }

        [Test]
        public void 모든_인물은_발이_그림_바닥에_닿고_가장_긴_쪽이_칸을_채운다() {
            var look = TestConfig.Load().Look;

            foreach (var who in Speakers) {
                var face = Portraits.For(who, Look.Default, look);
                var tex = face.texture;
                int side = (int)face.rect.width;
                bool bottom = false, top = false, left = false, right = false;
                for (int i = 0; i < side; i++) {
                    bottom |= tex.GetPixel(i, 0).a > 0f;
                    top |= tex.GetPixel(i, side - 1).a > 0f;
                    left |= tex.GetPixel(0, i).a > 0f;
                    right |= tex.GetPixel(side - 1, i).a > 0f;
                }

                Assert.IsTrue(bottom, who + " 바닥");
                Assert.IsTrue(top || (left && right), who + " 가장 긴 쪽");   // 모닥불처럼 넓은 그림은 좌우가 찬다
            }
        }
    }
}
