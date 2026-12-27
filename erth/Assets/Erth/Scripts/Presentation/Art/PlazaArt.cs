using Erth.Domain.Model;
using UnityEngine;

namespace Erth.Art {
    /// <summary>
    /// 광장의 게시판 · 비석 · 받침돌 · 동상. 그림 파일(plaza_board · plaza_monument · plaza_pedestal)이 Resources/Art 에 있으면 SpriteStore 가 그것을 쓰고,
    /// 없으면 코드 도형으로 대신한다 (월드 그림: 외곽선 없이 평면 색). 동상은 내 모습의 머리 · 옷 색을 돌 색에 섞어 그린다.
    /// </summary>
    public static class PlazaArt {
        private static readonly Color32 StoneLight = Pal.Hex("#b4bcc8");
        private static readonly Color32 Stone = Pal.Hex("#8e97a6");
        private static readonly Color32 StoneDark = Pal.Hex("#6a7384");
        private static readonly Color32 Wood = Pal.Hex("#8a5a2b");
        private static readonly Color32 WoodLight = Pal.Hex("#a67c52");
        private static readonly Color32 Paper = Pal.Hex("#f2e8cf");
        private static readonly Color32 PaperShade = Pal.Hex("#d9caa3");
        private const float StoneMix = 0.5f;   // 내 색이 돌에 얼마나 묻어나나 (0 = 완전 돌, 1 = 원래 색)
        private static readonly Vector2 FootPivot = new Vector2(0.5f, 0f);

        public static Sprite Board() => SpriteStore.Get(FileArt.PlazaBoardKey, () => {
            var p = new PixelCanvas(32, 28);
            p.Rect(3, 10, 3, 18, Wood);
            p.Rect(26, 10, 3, 18, Wood);
            p.Rect(1, 1, 30, 17, WoodLight);
            p.Rect(1, 15, 30, 3, Wood);
            p.Rect(4, 3, 10, 9, Paper);
            p.Rect(16, 3, 11, 5, Paper);
            p.Rect(16, 9, 11, 4, PaperShade);
            p.Rect(6, 5, 6, 1, PaperShade);
            p.Rect(6, 8, 6, 1, PaperShade);
            return p.ToSprite(FootPivot);
        });

        public static Sprite Monument() => SpriteStore.Get(FileArt.PlazaMonumentKey, () => {
            var p = new PixelCanvas(20, 30);
            p.Rect(2, 26, 16, 4, StoneDark);
            p.Rect(4, 3, 12, 24, Stone);
            p.Rect(4, 3, 12, 3, StoneLight);
            p.Rect(6, 3, 8, 1, StoneLight);
            p.Rect(6, 9, 8, 1, StoneDark);
            p.Rect(6, 13, 8, 1, StoneDark);
            p.Rect(6, 17, 8, 1, StoneDark);
            p.Rect(6, 21, 5, 1, StoneDark);
            return p.ToSprite(FootPivot);
        });

        public static Sprite Pedestal() => SpriteStore.Get(FileArt.PlazaPedestalKey, () => {
            var p = new PixelCanvas(24, 12);
            p.Rect(0, 8, 24, 4, StoneDark);
            p.Rect(2, 2, 20, 7, Stone);
            p.Rect(2, 2, 20, 2, StoneLight);
            return p.ToSprite(FootPivot);
        });

        /// <summary>동상: 머리카락 · 옷 색을 돌 색에 섞고, 나머지는 돌. 모습이 바뀌면 새로 그린다.</summary>
        public static Sprite Statue(Look look, LookSpec spec) {
            string key = $"plaza_statue_{look.HairColor}_{look.TopColor}";
            return SpriteStore.Get(key, () => {
                var hair = Soften(ColorAt(spec.HairColors, look.HairColor));
                var top = Soften(ColorAt(spec.TopColors, look.TopColor));
                var p = new PixelCanvas(12, 22);
                p.Rect(2, 1, 8, 3, hair);
                p.Rect(3, 4, 6, 4, StoneLight);
                p.Rect(4, 5, 1, 1, StoneDark);
                p.Rect(7, 5, 1, 1, StoneDark);
                p.Rect(1, 9, 1, 6, Stone);
                p.Rect(10, 9, 1, 6, Stone);
                p.Rect(2, 8, 8, 8, top);
                p.Rect(3, 16, 2, 6, StoneDark);
                p.Rect(7, 16, 2, 6, StoneDark);
                return p.ToSprite(FootPivot);
            });
        }

        private static Color32 ColorAt(System.Collections.Generic.IReadOnlyList<string> colors, int index) {
            return colors != null && index >= 0 && index < colors.Count ? Pal.Hex(colors[index]) : Stone;
        }

        private static Color32 Soften(Color32 c) {
            return new Color32(
                (byte)Mathf.Lerp(Stone.r, c.r, StoneMix),
                (byte)Mathf.Lerp(Stone.g, c.g, StoneMix),
                (byte)Mathf.Lerp(Stone.b, c.b, StoneMix), 255);
        }
    }
}
