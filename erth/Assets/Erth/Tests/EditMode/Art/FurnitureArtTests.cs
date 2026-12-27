using Erth.Art;
using Erth.Domain.Model;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests {
    public sealed class FurnitureArtTests {
        private static readonly GameConfig Config = TestConfig.Load();

        [Test]
        public void 데이터의_가구_12종_모두_그림이_있다() {
            foreach (var f in Config.Furniture) {
                Assert.IsTrue(FurnitureArt.Has(f.Id), f.Id + " 그림 없음");
                Assert.IsNotNull(FurnitureArt.Piece(f.Id, f.Width, f.Height));
                Assert.IsNotNull(FurnitureArt.Icon(f.Id, f.Width, f.Height));
            }
        }

        [Test]
        public void 놓인_그림은_칸_수에_16도트를_곱한_크기다() {
            foreach (var f in Config.Furniture) {
                var tex = FurnitureArt.Piece(f.Id, f.Width, f.Height).texture;
                Assert.AreEqual(f.Width * 16, tex.width, f.Id);
                Assert.AreEqual(f.Height * 16, tex.height, f.Id);
            }
        }

        [Test]
        public void 아이콘은_16x16이고_테두리_한_줄이_어두운_남색이다() {
            var border = (Color32)Pal.Hex(FurnitureArt.BorderHex);
            foreach (var f in Config.Furniture) {
                var tex = FurnitureArt.Icon(f.Id, f.Width, f.Height).texture;
                Assert.AreEqual(16, tex.width, f.Id);
                Assert.AreEqual(16, tex.height, f.Id);
                var px = tex.GetPixels32();
                for (int i = 0; i < 16; i++) {
                    foreach (var at in new[] { i, 15 * 16 + i, i * 16, i * 16 + 15 }) {
                        Assert.AreEqual(border, px[at], $"{f.Id} 테두리 {at}");
                    }
                }
                Assert.AreNotEqual(border, px[8 * 16 + 8], f.Id + " 속이 비었다");
            }
        }

        [Test]
        public void 가구_그림은_외곽선_없이_가장자리가_투명하거나_색이다() {
            // 평면 색: 어두운 남색 테두리(아이콘 전용)가 놓인 그림에는 없다
            var border = (Color32)Pal.Hex(FurnitureArt.BorderHex);
            foreach (var f in Config.Furniture) {
                foreach (var px in FurnitureArt.Piece(f.Id, f.Width, f.Height).texture.GetPixels32()) {
                    Assert.AreNotEqual(border, px, f.Id);
                }
            }
        }

        [Test]
        public void 모르는_가구는_그림이_없다() {
            Assert.IsNull(FurnitureArt.Piece("piano", 1, 1));
            Assert.IsNull(FurnitureArt.Icon("piano", 1, 1));
        }

        [Test]
        public void 실내_바닥은_16x16_두_가지다() {
            Assert.AreEqual(16, FurnitureArt.Floor(0).texture.width);
            Assert.AreNotSame(FurnitureArt.Floor(0), FurnitureArt.Floor(1));
        }
    }
}
