using Erth.Domain.Model;
using UnityEngine;

namespace Erth.Art {
    /// <summary>마법 도트: 모양(SpellShape)마다 한 장, 색은 데이터의 속성 colors.</summary>
    public static class SpellArt {
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        public static Sprite Projectile(ElementSpec e) {
            return SpriteStore.Get("spell_" + e.Id + "_" + e.Shape.ToString().ToLowerInvariant(), () => DrawProjectile(e));
        }

        private static Sprite DrawProjectile(ElementSpec e) {
            var c = e.Colors;
            Color32 c0 = Pal.Hex(c[0]), c1 = Pal.Hex(c[1]), c2 = Pal.Hex(c[2]), c3 = Pal.Hex(c[3]);
            PixelCanvas p;
            switch (e.Shape) {
                case SpellShape.Wave:
                    p = new PixelCanvas(10, 18);
                    for (int y = 0; y < 18; y++) {
                        float u = (y - 8.5f) / 8.5f;
                        int x = Mathf.RoundToInt(6f - 5f * u * u);
                        p.Rect(x, y, 2, 1, Mathf.Abs(u) < 0.35f ? c0 : Mathf.Abs(u) < 0.7f ? c1 : c2);
                        p.Rect(x - 1, y, 1, 1, c3);
                    }
                    break;
                case SpellShape.Shard:
                    p = new PixelCanvas(12, 4);
                    p.Rect(0, 1, 8, 2, c2);
                    p.Rect(4, 1, 6, 2, c1);
                    p.Rect(9, 0, 3, 4, c0);
                    break;
                default:
                    p = new PixelCanvas(8, 8);
                    p.Rect(0, 0, 8, 8, c3);
                    p.Rect(1, 1, 6, 6, c2);
                    p.Rect(2, 2, 3, 3, c1);
                    p.Rect(3, 3, 1, 1, c0);
                    break;
            }
            return p.ToSprite(Center);
        }

        /// <summary>괴물 머리 위 속성 표식 구슬.</summary>
        public static Sprite MarkOrb(ElementSpec e) {
            return SpriteStore.Get("mark_" + e.Id, () => DrawMarkOrb(e));
        }

        private static Sprite DrawMarkOrb(ElementSpec e) {
            var p = new PixelCanvas(6, 6);
            p.Rect(0, 0, 6, 6, Pal.Hex(e.Colors[3]));
            p.Rect(1, 1, 4, 4, Pal.Hex(e.Colors[2]));
            p.Rect(1, 1, 2, 2, Pal.Hex(e.Colors[0]));
            return p.ToSprite(Center);
        }
    }
}
