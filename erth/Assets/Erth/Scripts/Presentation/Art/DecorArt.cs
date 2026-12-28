using Erth.World;
using UnityEngine;

namespace Erth.Art {
    /// <summary>길가 장식 그림 — 기존 팔레트, 외곽선 없는 평면 색. PNG 를 Resources/Art 에 같은 이름으로 두면 그 그림이 쓰인다.</summary>
    public static class DecorArt {
        public static Sprite Of(DecorKind kind) {
            switch (kind) {
                case DecorKind.TreeSmall: return TreeSmall();
                case DecorKind.TreeBig: return TreeBig();
                case DecorKind.Mushroom: return Mushroom();
                case DecorKind.Pebbles: return Pebbles();
                case DecorKind.Stump: return Stump();
                case DecorKind.Grass: return Grass();
                default: return WorldArt.Tree();
            }
        }

        // 기존 나무(16×24)와 같은 색 · 같은 짜임에서 줄이거나 키운 것
        private static Sprite TreeSmall() {
            return SpriteStore.Get("decor_tree_small", () => {
                var p = new PixelCanvas(12, 18);
                p.Rect(1, 16, 10, 2, Pal.Shadow);
                p.Rect(5, 12, 2, 5, Pal.Hex("#6b4423"));
                p.Rect(1, 4, 10, 9, Pal.Hex("#2e7d3a"));
                p.Rect(3, 1, 6, 4, Pal.Hex("#3c9a4c"));
                p.Rect(3, 5, 2, 2, Pal.Hex("#5cc06a"));
                return p.ToSprite(new Vector2(0.5f, 1f / 18f));
            });
        }

        private static Sprite TreeBig() {
            return SpriteStore.Get("decor_tree_big", () => {
                var p = new PixelCanvas(22, 32);
                p.Rect(3, 29, 16, 3, Pal.Shadow);
                p.Rect(9, 22, 4, 9, Pal.Hex("#6b4423"));
                p.Rect(1, 7, 20, 16, Pal.Hex("#2e7d3a"));
                p.Rect(4, 2, 14, 6, Pal.Hex("#3c9a4c"));
                p.Rect(5, 8, 4, 3, Pal.Hex("#5cc06a"));
                p.Rect(13, 14, 2, 2, Pal.Hex("#ff6b5e"));
                p.Rect(6, 17, 2, 2, Pal.Hex("#ff6b5e"));
                return p.ToSprite(new Vector2(0.5f, 1f / 32f));
            });
        }

        private static Sprite Mushroom() {
            return SpriteStore.Get("decor_mushroom", () => {
                var p = new PixelCanvas(8, 7);
                p.Rect(3, 0, 2, 4, Pal.Hex("#f3e6c8"));
                p.Rect(1, 3, 6, 3, Pal.Hex("#ff6b5e"));
                p.Rect(2, 5, 4, 1, Pal.Hex("#ff6b5e"));
                p.Rect(2, 4, 1, 1, Pal.White);
                p.Rect(5, 3, 1, 1, Pal.White);
                return p.ToSprite(new Vector2(0.5f, 0f));
            });
        }

        private static Sprite Pebbles() {
            return SpriteStore.Get("decor_pebbles", () => {
                var p = new PixelCanvas(9, 5);
                p.Rect(0, 0, 4, 3, Pal.Hex("#8d9199"));
                p.Rect(1, 2, 2, 1, Pal.Hex("#a7abb2"));
                p.Rect(5, 0, 3, 2, Pal.Hex("#8d9199"));
                p.Rect(5, 1, 1, 1, Pal.Hex("#a7abb2"));
                p.Rect(3, 3, 2, 1, Pal.Hex("#6f737a"));
                return p.ToSprite(new Vector2(0.5f, 0f));
            });
        }

        private static Sprite Stump() {
            return SpriteStore.Get("decor_stump", () => {
                var p = new PixelCanvas(10, 8);
                p.Rect(1, 0, 8, 6, Pal.Hex("#6b4423"));
                p.Rect(0, 0, 2, 2, Pal.Hex("#6b4423"));
                p.Rect(8, 0, 2, 2, Pal.Hex("#6b4423"));
                p.Rect(1, 5, 8, 3, Pal.Hex("#b07c45"));
                p.Rect(3, 6, 4, 1, Pal.Hex("#8a5a2f"));
                return p.ToSprite(new Vector2(0.5f, 0f));
            });
        }

        private static Sprite Grass() {
            return SpriteStore.Get("decor_grass", () => {
                var p = new PixelCanvas(10, 7);
                var dark = Pal.Hex("#2f7d3a");
                var light = Pal.Hex("#5cc06a");
                p.Rect(1, 0, 1, 4, dark);
                p.Rect(3, 0, 1, 6, dark);
                p.Rect(5, 0, 1, 5, light);
                p.Rect(7, 0, 1, 3, dark);
                p.Rect(2, 0, 1, 2, light);
                p.Rect(4, 0, 1, 3, dark);
                p.Rect(6, 0, 1, 2, dark);
                return p.ToSprite(new Vector2(0.5f, 0f));
            });
        }
    }
}
