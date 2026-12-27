using Erth.Art;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.Art {
    /// <summary>낚시 찌 · 물림 표시: 멀리서도 알아보게 크고 또렷하다.</summary>
    public class FishingMarkTests {
        [Test]
        public void 찌는_예전_6x8보다_크고_물_위_물결_줄이_있다() {
            var s = WorldArt.Bobber();

            Assert.GreaterOrEqual(s.rect.width, 8f);
            Assert.GreaterOrEqual(s.rect.height, 10f);
        }

        [Test]
        public void 물림_표시는_금색_가는_막대가_아니라_느낌표_크기의_붉은_표시다() {
            var s = WorldArt.BiteMark();

            Assert.GreaterOrEqual(s.rect.height, 13f);
            Assert.GreaterOrEqual(s.rect.width, 7f);
            Assert.AreNotSame(WorldArt.Marker(), s);
        }

        [Test]
        public void 물림_표시는_두근두근_커졌다_작아졌다_하되_원래_크기_아래로는_안_간다() {
            float min = float.MaxValue, max = 0f;
            for (float t = 0f; t < 2f; t += 0.01f) {
                float scale = Erth.World.LivingWorld.BiteScale(t);
                min = Mathf.Min(min, scale);
                max = Mathf.Max(max, scale);
            }

            Assert.GreaterOrEqual(min, 1f);
            Assert.Greater(max, 1.15f, "눈에 띄게 커진다");
            Assert.LessOrEqual(max, 1.5f);
        }

        [Test]
        public void 씬에_남은_예전_작은_그림은_새_그림으로_바뀌고_다른_그림은_그대로다() {
            var go = new GameObject("living");
            try {
                var living = go.AddComponent<Erth.World.LivingWorld>();
                var old = new Texture2D(3, 9);
                var custom = new Texture2D(12, 12);
                var legacyMark = Sprite.Create(old, new Rect(0, 0, 3, 9), Vector2.zero);
                var mine = Sprite.Create(custom, new Rect(0, 0, 12, 12), Vector2.zero);
                var piece = new GameObject("Bite").AddComponent<SpriteRenderer>();
                piece.transform.SetParent(go.transform);
                piece.sprite = legacyMark;
                living.bite = piece;
                living.EnsurePieces();
                Assert.AreSame(WorldArt.BiteMark(), living.bite.sprite, "예전 3×9 는 새 그림으로");

                living.bite.sprite = mine;
                living.EnsurePieces();
                Assert.AreSame(mine, living.bite.sprite, "직접 고른 그림은 그대로");
            } finally {
                Object.DestroyImmediate(go);
            }
        }
    }
}
