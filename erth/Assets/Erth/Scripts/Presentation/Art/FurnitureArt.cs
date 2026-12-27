using System.Collections.Generic;
using Erth.Domain.Model;
using UnityEngine;

namespace Erth.Art {
    /// <summary>
    /// 집 안 그림 (코드로 도트를 그린다): 실내 바닥 · 가구 24종(만드는 12 + 주민 선물 12, 외곽선 없는 평면 색) · 선택 아이콘(1px 남색 테두리 16x16).
    /// 가구는 한 칸 16도트 기준으로 설계하고, 놓인 그림은 칸 수만큼 크게, 아이콘은 14도트 안에 맞춰 줄인다.
    /// </summary>
    public static class FurnitureArt {
        public const int TileDots = 16;
        public const int IconSize = 16;
        public const string BorderHex = "#1a1c2c";

        private const string IconBackHex = "#e8dcc0";
        private const string Wood = "#b5763c";
        private const string WoodDark = "#8a5a2c";
        private const string WoodLight = "#d9a066";
        private const string Cream = "#f4ecd8";
        private const string Red = "#e8432f";
        private const string Blue = "#4a78d8";
        private const string BlueDark = "#3a5ec8";
        private const string Green = "#3c9a4c";
        private const string GreenLight = "#7ac45c";
        private const string Gray = "#9aa0ad";
        private const string GrayDark = "#5a6070";
        private const string Gold = "#ffd23f";
        private const string Dark = "#2a2438";
        private const string Loaf = "#e0a050";
        private const string Pink = "#ff8fa3";

        // 조각 하나 = (x, y, 폭, 높이, 색) — 한 칸 16도트 기준
        private readonly struct Part {
            public readonly int X, Y, W, H;
            public readonly string Color;

            public Part(int x, int y, int w, int h, string color) {
                X = x;
                Y = y;
                W = w;
                H = h;
                Color = color;
            }
        }

        private static readonly Dictionary<string, Part[]> Pieces = new Dictionary<string, Part[]> {
            ["bed"] = new[] {
                new Part(1, 1, 30, 30, WoodDark), new Part(3, 3, 26, 26, Cream),
                new Part(5, 5, 10, 7, "#ffffff"), new Part(17, 5, 10, 7, "#ffffff"),
                new Part(3, 14, 26, 15, Blue), new Part(3, 14, 26, 3, "#7aa0f0")
            },
            ["table"] = new[] {
                new Part(1, 2, 30, 10, Wood), new Part(1, 10, 30, 2, WoodDark),
                new Part(3, 12, 3, 4, WoodDark), new Part(26, 12, 3, 4, WoodDark), new Part(13, 4, 6, 4, Cream)
            },
            ["chair"] = new[] {
                new Part(4, 1, 8, 7, Wood), new Part(3, 7, 10, 5, WoodLight),
                new Part(4, 12, 2, 3, WoodDark), new Part(10, 12, 2, 3, WoodDark)
            },
            ["shelf"] = new[] {
                new Part(1, 1, 30, 14, WoodDark), new Part(2, 2, 28, 12, Wood), new Part(2, 7, 28, 1, WoodDark),
                new Part(4, 3, 2, 4, Red), new Part(7, 3, 2, 4, Blue), new Part(10, 3, 2, 4, Green), new Part(13, 3, 2, 4, Gold),
                new Part(18, 9, 2, 5, Blue), new Part(21, 9, 2, 5, Red), new Part(24, 10, 4, 4, Cream)
            },
            ["rug"] = new[] {
                new Part(1, 1, 30, 30, Red), new Part(3, 3, 26, 26, Cream),
                new Part(5, 5, 22, 22, Red), new Part(9, 9, 14, 14, Gold)
            },
            ["lamp"] = new[] {
                new Part(5, 13, 6, 2, GrayDark), new Part(7, 6, 2, 7, Gray),
                new Part(4, 1, 8, 6, Gold), new Part(6, 3, 4, 2, "#fff2a8")
            },
            ["plant"] = new[] {
                new Part(3, 8, 10, 2, "#d9824a"), new Part(4, 10, 8, 5, "#c8683c"),
                new Part(7, 2, 2, 6, Green), new Part(3, 3, 4, 4, Green), new Part(9, 4, 4, 4, GreenLight)
            },
            ["chest"] = new[] {
                new Part(1, 5, 14, 10, Wood), new Part(1, 3, 14, 4, WoodLight),
                new Part(1, 8, 14, 2, WoodDark), new Part(7, 7, 2, 3, Gold)
            },
            ["dresser"] = new[] {
                new Part(1, 2, 30, 13, Wood), new Part(3, 4, 12, 5, WoodLight), new Part(17, 4, 12, 5, WoodLight),
                new Part(8, 6, 2, 1, Gold), new Part(22, 6, 2, 1, Gold), new Part(3, 10, 26, 4, WoodDark)
            },
            ["clock"] = new[] {
                new Part(4, 1, 8, 14, WoodDark), new Part(5, 2, 6, 6, Cream),
                new Part(7, 3, 1, 3, Dark), new Part(7, 5, 3, 1, Dark), new Part(7, 10, 2, 4, Gold)
            },
            ["sofa"] = new[] {
                new Part(1, 1, 30, 7, BlueDark), new Part(1, 5, 4, 9, BlueDark), new Part(27, 5, 4, 9, BlueDark),
                new Part(5, 7, 22, 7, Blue), new Part(8, 8, 6, 4, "#ff8fa3")
            },
            ["fireplace"] = new[] {
                new Part(0, 1, 32, 3, "#7a8090"), new Part(1, 3, 30, 13, Gray), new Part(8, 6, 16, 10, Dark),
                new Part(12, 10, 8, 6, "#f08a2a"), new Part(14, 8, 4, 6, Gold)
            },
            // 주민 전용 선물 가구 (호감 80 보상)
            ["knit_basket"] = new[] {
                new Part(4, 2, 5, 5, Red), new Part(8, 3, 5, 5, Blue), new Part(1, 6, 14, 2, WoodDark),
                new Part(2, 7, 12, 8, WoodLight), new Part(2, 10, 12, 1, Wood), new Part(2, 13, 12, 1, Wood)
            },
            ["bread_rack"] = new[] {
                new Part(1, 1, 30, 14, WoodDark), new Part(2, 2, 28, 12, Wood), new Part(2, 8, 28, 1, WoodDark),
                new Part(4, 4, 7, 4, Loaf), new Part(13, 4, 7, 4, Loaf), new Part(22, 4, 6, 4, Loaf),
                new Part(5, 10, 8, 4, Loaf), new Part(17, 10, 10, 4, Loaf)
            },
            ["mini_fire"] = new[] {
                new Part(5, 4, 6, 8, "#f08a2a"), new Part(6, 2, 4, 6, Gold), new Part(7, 6, 2, 5, "#fff2a8"),
                new Part(2, 11, 12, 3, WoodDark), new Part(4, 13, 8, 2, Wood)
            },
            ["fishbowl"] = new[] {
                new Part(3, 4, 10, 1, "#d6f0fa"), new Part(3, 5, 10, 9, "#9fd8f0"), new Part(6, 8, 4, 3, "#f08a2a"),
                new Part(10, 9, 2, 1, "#f08a2a"), new Part(3, 12, 10, 2, "#e8dcc0"), new Part(4, 14, 8, 1, Gray)
            },
            ["conch_lamp"] = new[] {
                new Part(6, 2, 4, 4, "#fff2a8"), new Part(4, 6, 8, 8, "#f2c8b0"), new Part(6, 8, 4, 4, "#e8a890"),
                new Part(11, 9, 3, 3, "#f2c8b0"), new Part(5, 14, 6, 1, GrayDark)
            },
            ["gold_scale"] = new[] {
                new Part(7, 2, 2, 2, Gold), new Part(2, 4, 12, 1, Gold), new Part(7, 4, 2, 9, "#c8a030"),
                new Part(1, 5, 4, 2, Gold), new Part(11, 5, 4, 2, Gold), new Part(4, 13, 8, 2, GrayDark)
            },
            ["wood_horse"] = new[] {
                new Part(1, 4, 2, 3, WoodDark), new Part(3, 4, 9, 5, Wood), new Part(10, 2, 4, 4, Wood),
                new Part(10, 2, 2, 5, WoodDark), new Part(13, 4, 2, 2, WoodLight), new Part(12, 3, 1, 1, Dark),
                new Part(4, 9, 2, 3, WoodDark), new Part(10, 9, 2, 3, WoodDark), new Part(2, 12, 12, 2, WoodLight)
            },
            ["mannequin"] = new[] {
                new Part(6, 1, 4, 2, Cream), new Part(7, 3, 2, 1, Cream), new Part(5, 4, 6, 7, Cream),
                new Part(5, 7, 6, 1, Red), new Part(7, 11, 2, 3, GrayDark), new Part(4, 14, 8, 1, GrayDark)
            },
            ["easel"] = new[] {
                new Part(2, 5, 2, 10, WoodDark), new Part(12, 5, 2, 10, WoodDark), new Part(7, 6, 2, 9, WoodDark),
                new Part(3, 1, 10, 8, Cream), new Part(4, 2, 3, 3, Blue), new Part(8, 3, 4, 4, GreenLight),
                new Part(5, 6, 3, 2, Red), new Part(2, 9, 12, 1, Wood)
            },
            ["music_box"] = new[] {
                new Part(5, 3, 2, 3, Pink), new Part(7, 2, 3, 1, Pink), new Part(9, 2, 1, 3, Pink),
                new Part(2, 5, 12, 3, WoodLight), new Part(2, 8, 12, 6, WoodDark), new Part(3, 9, 10, 4, Wood),
                new Part(7, 10, 2, 2, Gold), new Part(14, 8, 1, 3, Gold)
            },
            ["radish_pot"] = new[] {
                new Part(5, 1, 3, 4, Green), new Part(9, 2, 3, 3, GreenLight), new Part(5, 5, 3, 4, "#e8f0f8"),
                new Part(9, 5, 3, 4, "#e8f0f8"), new Part(2, 8, 12, 2, "#d9824a"), new Part(3, 10, 10, 5, "#c8683c")
            },
            ["telescope"] = new[] {
                new Part(2, 5, 2, 2, "#9fd8f0"), new Part(3, 4, 10, 4, BlueDark), new Part(7, 4, 1, 4, Gold),
                new Part(10, 3, 5, 6, Gold), new Part(4, 9, 1, 6, WoodDark), new Part(11, 9, 1, 6, WoodDark),
                new Part(7, 10, 2, 5, WoodDark)
            }
        };

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static IReadOnlyCollection<string> Ids => Pieces.Keys;

        public static bool Has(string id) => id != null && Pieces.ContainsKey(id);

        /// <summary>실내 바닥 한 칸 (16x16). parity 0 · 1 은 번갈아 놓아 널빤지가 이어져 보인다.</summary>
        public static Sprite Floor(int parity) {
            return Cached("floor_" + (parity & 1), () => {
                var c = new PixelCanvas(TileDots, TileDots);
                bool alt = (parity & 1) == 1;
                c.Rect(0, 0, TileDots, TileDots, Pal.Hex(alt ? "#c8996a" : "#cda070"));
                c.Rect(0, 0, TileDots, 1, Pal.Hex("#b5844e"));
                c.Rect(0, 8, TileDots, 1, Pal.Hex("#b5844e"));
                c.Rect(alt ? 5 : 11, 1, 1, 7, Pal.Hex("#b5844e"));
                c.Rect(alt ? 12 : 4, 9, 1, 7, Pal.Hex("#b5844e"));
                return c.ToSprite(new Vector2(0.5f, 0.5f));
            });
        }

        /// <summary>방에 놓인 가구 그림: 가로 width 칸 x 세로 height 칸 (한 칸 16도트, 외곽선 없음). 모르는 가구는 null.</summary>
        public static Sprite Piece(string id, int width, int height) {
            if (!Has(id)) {
                return null;
            }
            return Cached($"piece_{id}_{width}x{height}", () => {
                var c = new PixelCanvas(width * TileDots, height * TileDots);
                Draw(c, Pieces[id], 0, 0, 1f);
                return c.ToSprite(new Vector2(0.5f, 0.5f));
            });
        }

        /// <summary>가구 고르는 아이콘 16x16: 1px 어두운 남색 테두리 안에 가구를 맞춰 넣는다. 모르는 가구는 null.</summary>
        public static Sprite Icon(string id, int width, int height) {
            if (!Has(id)) {
                return null;
            }
            return Cached($"icon_{id}_{width}x{height}", () => {
                var c = new PixelCanvas(IconSize, IconSize);
                var border = Pal.Hex(BorderHex);
                c.Rect(0, 0, IconSize, IconSize, border);
                c.Rect(1, 1, IconSize - 2, IconSize - 2, Pal.Hex(IconBackHex));
                // 14x14 안에서 가구 비율대로 줄여 가운데에
                const int inner = IconSize - 2;
                float scale = Mathf.Min(inner / (float)(width * TileDots), inner / (float)(height * TileDots));
                int w = Mathf.RoundToInt(width * TileDots * scale);
                int h = Mathf.RoundToInt(height * TileDots * scale);
                Draw(c, Pieces[id], 1 + (inner - w) / 2, 1 + (inner - h) / 2, scale);
                return c.ToSprite(new Vector2(0.5f, 0.5f));
            });
        }

        private static void Draw(PixelCanvas c, Part[] parts, int ox, int oy, float scale) {
            foreach (var p in parts) {
                int x0 = Mathf.RoundToInt(p.X * scale);
                int y0 = Mathf.RoundToInt(p.Y * scale);
                int x1 = Mathf.Max(x0 + 1, Mathf.RoundToInt((p.X + p.W) * scale));
                int y1 = Mathf.Max(y0 + 1, Mathf.RoundToInt((p.Y + p.H) * scale));
                c.Rect(ox + x0, oy + y0, x1 - x0, y1 - y0, Pal.Hex(p.Color));
            }
        }

        private static Sprite Cached(string key, System.Func<Sprite> make) {
            if (!Cache.TryGetValue(key, out var sprite) || sprite == null) {
                Cache[key] = sprite = make();
            }
            return sprite;
        }
    }
}
