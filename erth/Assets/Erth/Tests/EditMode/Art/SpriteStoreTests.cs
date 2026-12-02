using NUnit.Framework;
using Erth.Art;
using UnityEngine;

namespace Erth.Tests.Art {
    public class SpriteStoreTests {
        private const string MissingKey = "__test_no_such_file__";

        [TearDown]
        public void Restore() {
            SpriteStore.PreferFiles = true;
            SpriteStore.Clear();
        }

        private static Sprite OnePixel() {
            var p = new PixelCanvas(1, 1);
            p.Rect(0, 0, 1, 1, Pal.White);
            return p.ToSprite(Vector2.zero);
        }

        [Test]
        public void Get_DrawsOnceThenCaches() {
            // Arrange
            int draws = 0;
            // Act
            var a = SpriteStore.Get(MissingKey, () => { draws++; return OnePixel(); });
            var b = SpriteStore.Get(MissingKey, () => { draws++; return OnePixel(); });
            // Assert
            Assert.AreEqual(1, draws);
            Assert.AreSame(a, b);
            Assert.AreEqual(MissingKey, a.name);
        }

        [Test]
        public void Get_WithoutFile_RaisesGeneratedWithKey() {
            // Arrange
            SpriteStore.PreferFiles = false;
            string seen = null;
            void Listen(string key, Sprite s) {
                seen = key;
            }
            SpriteStore.Generated += Listen;
            // Act
            SpriteStore.Get(MissingKey, OnePixel);
            SpriteStore.Generated -= Listen;
            // Assert
            Assert.AreEqual(MissingKey, seen);
        }

        [Test]
        public void Clear_ForgetsCachedSprites() {
            // Arrange
            int draws = 0;
            SpriteStore.Get(MissingKey, () => { draws++; return OnePixel(); });
            // Act
            SpriteStore.Clear();
            SpriteStore.Get(MissingKey, () => { draws++; return OnePixel(); });
            // Assert
            Assert.AreEqual(2, draws);
        }
    }
}
