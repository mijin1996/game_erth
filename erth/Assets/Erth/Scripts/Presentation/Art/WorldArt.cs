using Erth.Domain.Model;
using UnityEngine;

namespace Erth.Art {
    /// <summary>바닥·나무·바위·건물·괴물 등 웹 미리보기와 같은 도트 스프라이트.</summary>
    public static class WorldArt {
        private static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        private const int GrassTuftEvery = 3;       // 풀 덤불이 있는 타일 비율 (1/3)
        private const int FlowerEvery = 6;          // 꽃이 있는 타일 비율 (1/6)
        private const int PebbleEvery = 5;
        private const int ShoreWidth = 2;           // 바닷가 모래 폭 (픽셀)
        private const int PatchCells = 3;           // 풀 색 덩어리 크기 (타일)
        private static readonly Color32[] FlowerColors = { Pal.Hex("#ffffff"), Pal.Hex("#ff9ec7"), Pal.Hex("#9ad7ff"), Pal.Hex("#ffb35c") };

        private static Sprite Cached(string key, System.Func<Sprite> make) {
            return SpriteStore.Get(key, make);
        }

        /// <summary>타이틀의 끝내기(전원) · 음량 아이콘. 28×28 버튼 크기 그대로.</summary>
        public static Sprite Power() {
            return Blocks("ui_power", new[] { (13, 5, 2, 10), (9, 9, 2, 2), (7, 11, 2, 2), (7, 13, 2, 2), (7, 15, 2, 2), (7, 17, 2, 2), (9, 19, 2, 2), (11, 21, 2, 2), (13, 21, 2, 2), (15, 21, 2, 2), (17, 19, 2, 2), (19, 17, 2, 2), (19, 15, 2, 2), (19, 13, 2, 2), (19, 11, 2, 2), (17, 9, 2, 2) });
        }

        public static Sprite Speaker() {
            return Blocks("ui_speaker", new[] { (6, 11, 5, 6), (11, 9, 2, 10), (13, 7, 2, 14), (17, 11, 2, 6), (20, 8, 2, 12) });
        }

        // 왼쪽 위 기준 네모들을 한 장으로
        private static Sprite Blocks(string key, (int x, int y, int w, int h)[] rects) {
            return Cached(key, () => {
                const int Side = 28;
                var t = new Texture2D(Side, Side, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                t.SetPixels32(new Color32[Side * Side]);
                foreach (var (x, y, w, h) in rects) {
                    for (int i = 0; i < w * h; i++) {
                        t.SetPixel(x + i % w, Side - 1 - y - i / w, Pal.Hex("#f4f4f4"));
                    }
                }
                t.Apply();
                return Sprite.Create(t, new Rect(0f, 0f, Side, Side), new Vector2(0.5f, 0.5f), 16f);
            });
        }

        /// <summary>의뢰 버튼의 편지 봉투.</summary>
        public static Sprite Envelope() {
            return Cached("ui_envelope", () => {
                string[] rows = {
                    "kkkkkkkkkkkkkk",
                    "kkkwwwwwwwwkkk",
                    "kwkkwwwwwwkkwk",
                    "kwwkkkwwkkkwwk",
                    "kwwwwkkkkwwwwk",
                    "kwwwwwkkwwwwwk",
                    "kwwswwwwwwswwk",
                    "kwswwwwwwwwswk",
                    "kswwwwwwwwwwsk",
                    "kkkkkkkkkkkkkk"
                };
                var t = new Texture2D(rows[0].Length, rows.Length, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                t.SetPixels32(new Color32[t.width * t.height]);
                for (int y = 0; y < rows.Length; y++) {
                    for (int x = 0; x < rows[y].Length; x++) {
                        char ch = rows[y][x];
                        if (ch == 'k') { t.SetPixel(x, rows.Length - 1 - y, Pal.Hex("#1a1c2c")); }
                        if (ch == 'w') { t.SetPixel(x, rows.Length - 1 - y, Pal.Hex("#f4f4f4")); }
                        if (ch == 's') { t.SetPixel(x, rows.Length - 1 - y, Pal.Hex("#94a0b8")); }
                    }
                }
                t.Apply();
                return Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f), 16f);
            });
        }

        /// <summary>새 의뢰 · 새 목표를 알리는 빨간 점.</summary>
        public static Sprite AlertDot() {
            return Cached("ui_alert", () => {
                string[] rows = {
                    ".kkk.",
                    "krrrk",
                    "krrrk",
                    "krrrk",
                    ".kkk."
                };
                var t = new Texture2D(rows[0].Length, rows.Length, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                t.SetPixels32(new Color32[t.width * t.height]);
                for (int y = 0; y < rows.Length; y++) {
                    for (int x = 0; x < rows[y].Length; x++) {
                        char ch = rows[y][x];
                        if (ch == 'k') { t.SetPixel(x, rows.Length - 1 - y, Pal.Hex("#1a1c2c")); }
                        if (ch == 'r') { t.SetPixel(x, rows.Length - 1 - y, Pal.Hex("#e8432f")); }
                    }
                }
                t.Apply();
                return Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f), 16f);
            });
        }

        /// <summary>설정 버튼의 톱니바퀴.</summary>
        public static Sprite Calendar() {
            return Cached("ui_calendar", () => {
                string[] rows = {
                    "..kk.....kk..",
                    ".kkkkkkkkkkk.",
                    "krrkkrrrkkrrk",
                    "krrrrrrrrrrrk",
                    "kkkkkkkkkkkkk",
                    "kwwwwwwwwwwwk",
                    "kwkkwkkwkkwwk",
                    "kwkkwkkwkkwwk",
                    "kwwwwwwwwwwwk",
                    "kwkkwkkwrrwwk",
                    "kwkkwkkwrrwwk",
                    "kwwwwwwwwwwwk",
                    ".kkkkkkkkkkk."
                };
                var p = new PixelCanvas(13, 13);
                for (int y = 0; y < rows.Length; y++) {
                    for (int x = 0; x < rows[y].Length; x++) {
                        char c = rows[y][x];
                        if (c != '.') {
                            p.Rect(x, y, 1, 1, Pal.Hex(c == 'r' ? "#e8432f" : c == 'w' ? "#f4f4f4" : "#1a1c2c"));
                        }
                    }
                }
                return p.ToSprite(Center);
            });
        }

        /// <summary>도감의 못 연 칸 자물쇠 — 회청색 평면 도트, 외곽선 없음 (11×13).</summary>
        public static Sprite Lock() {
            return Cached("ui_lock", () => {
                string[] rows = {
                    "...sssss...",
                    "..sssssss..",
                    "..ss...ss..",
                    "..ss...ss..",
                    "..ss...ss..",
                    "bbbbbbbbbbb",
                    "bbbbbbbbbbb",
                    "bbbbkkkbbbb",
                    "bbbbkkkbbbb",
                    "bbbbbkbbbbb",
                    "bbbbbkbbbbb",
                    "bbbbbbbbbbb",
                    "bbbbbbbbbbb"
                };
                var p = new PixelCanvas(11, 13);
                for (int y = 0; y < rows.Length; y++) {
                    for (int x = 0; x < rows[y].Length; x++) {
                        char c = rows[y][x];
                        if (c != '.') {
                            p.Rect(x, y, 1, 1, Pal.Hex(c == 's' ? "#94b0c2" : c == 'b' ? "#6f8aa0" : "#1b1e36"));
                        }
                    }
                }
                return p.ToSprite(Center);
            });
        }

        public static Sprite Flag() {
            return Cached("ui_flag", () => {
                string[] rows = {
                    ".............",
                    "..kk.........",
                    "..kbkkkkkk...",
                    "..kbkrrrrrk..",
                    "..kbkrrrrrrk.",
                    "..kbkrryrrrk.",
                    "..kbkrrrrrrk.",
                    "..kbkrrrrrk..",
                    "..kbkkkkkk...",
                    "..kbk........",
                    "..kbk........",
                    ".kbbbk.......",
                    ".kkkkk......."
                };
                var p = new PixelCanvas(13, 13);
                for (int y = 0; y < rows.Length; y++) {
                    for (int x = 0; x < rows[y].Length; x++) {
                        char c = rows[y][x];
                        if (c != '.') {
                            p.Rect(x, y, 1, 1, Pal.Hex(c == 'r' ? "#e8432f" : c == 'y' ? "#ffd23f" : c == 'b' ? "#8a5a32" : "#1a1c2c"));
                        }
                    }
                }
                return p.ToSprite(Center);
            });
        }

        /// <summary>설정 톱니바퀴 — 그림 파일(ui_gear)이 있으면 그것, 없을 때만 코드로 그린 밝은 평면색.</summary>
        public static Sprite Gear() {
            return Cached("ui_gear", () => {
                string[] rows = {
                    "......#......",
                    "..#...#...#..",
                    ".###.###.###.",
                    "..#########..",
                    "..###...###..",
                    ".####...####.",
                    "####.....####",
                    ".####...####.",
                    "..###...###..",
                    "..#########..",
                    ".###.###.###.",
                    "..#...#...#..",
                    "......#......"
                };
                var p = new PixelCanvas(13, 13);
                for (int y = 0; y < rows.Length; y++) {
                    for (int x = 0; x < rows[y].Length; x++) {
                        if (rows[y][x] == '#') {
                            p.Rect(x, y, 1, 1, Pal.Hex("#f4e9c8"));
                        }
                    }
                }
                return p.ToSprite(new Vector2(0.5f, 0.5f));
            });
        }

        /// <summary>건설 자리의 방향 화살표 (위를 본다).</summary>
        public static readonly Color32 ArrowColor = Pal.Hex("#e6eeff");   // 노랑 대신 연한 푸른 흰색

        public static Sprite BuildArrow() {
            return Cached("ui_arrow", () => {
                var p = new PixelCanvas(5, 5);
                p.Rect(2, 0, 1, 1, ArrowColor);
                p.Rect(1, 1, 3, 1, ArrowColor);
                p.Rect(0, 2, 5, 1, ArrowColor);
                p.Rect(1, 3, 3, 2, ArrowColor);
                return p.ToSprite(new Vector2(0.5f, 0.5f));
            });
        }

        // ---------- 바닥 (한 장으로 굽기) ----------
        /// <summary>바닥 한 장. PNG(ground, ground_open)는 맵 크기·마을 위치를 바꾸면 다시 구워야 한다.</summary>
        public static Sprite Ground(WorldSpec w, bool gateOpen) {
            return Cached(gateOpen ? "ground_open" : "ground", () => DrawGround(w, gateOpen));
        }

        /// <summary>파일 · 캐시를 거치지 않고 지금 배치로 바닥을 새로 그린다 (편집 미리보기 · 바닥 다시 굽기).</summary>
        public static Sprite DrawGroundFresh(WorldSpec w, bool gateOpen) {
            return DrawGround(w, gateOpen);
        }

        private static Sprite DrawGround(WorldSpec w, bool gateOpen) {
            int T = w.Tile;
            var p = new PixelCanvas(w.Width * T, w.Height * T);
            for (int ty = 0; ty < w.Height; ty++) {
                for (int tx = 0; tx < w.Width; tx++) {
                    p.Rect(tx * T, ty * T, T, T, TileColor(w, tx, ty, gateOpen));
                    bool village = w.Village.Contains(tx, ty, 1);
                    bool path = ty == 15 || ty == 16;
                    bool edge = tx == 0 || ty == 0 || tx == w.Width - 1 || ty == w.Height - 1;
                    bool gate = tx == w.GateX || tx == w.GateX + 1;
                    bool grass = !village && !path && !edge && !gate && tx < w.BossX - 1;
                    if (edge) {
                        DrawWaterRipple(p, tx, ty, T);
                    } else if (grass) {
                        DrawShore(p, w, tx, ty, T);
                        DrawGrassDecor(p, tx, ty, T);
                    } else if (village && !path) {
                        DrawDirtSpeckle(p, tx, ty, T);
                        DrawPebbles(p, tx, ty, T);
                    }
                    if (tx == w.GateX && !gateOpen) {
                        p.Rect(tx * T + 3, ty * T + 3, 10, 5, Pal.Hex("#8d9199"));
                    }
                }
            }
            return p.ToSprite(Vector2.zero);
        }

        // 타일 좌표만으로 정해지는 값 (같은 맵은 늘 같은 그림 — 바닥은 파일로 구워 두므로)
        private static int TileHash(int tx, int ty, int salt) {
            unchecked {
                int h = tx * 73856093 ^ ty * 19349663 ^ salt * 83492791;
                h ^= h >> 13;
                return h & 0x7fffffff;
            }
        }

        // 풀 덤불 (한 타일에 하나) — 이전보다 자주, 모양 두 가지
        private static void DrawGrassDecor(PixelCanvas p, int tx, int ty, int T) {
            int h = TileHash(tx, ty, 1);
            int ox = tx * T, oy = ty * T;
            if (h % GrassTuftEvery == 0) {
                var g = Pal.Hex("#2f7d3a");
                int dx = 2 + h / 7 % 5;
                p.Rect(ox + dx, oy + 9, 1, 3, g);
                p.Rect(ox + dx + 2, oy + 8, 1, 4, g);
                p.Rect(ox + dx + 4, oy + 10, 1, 2, g);
            }
            if (TileHash(tx, ty, 2) % FlowerEvery == 0) {
                var petal = FlowerColors[TileHash(tx, ty, 3) % FlowerColors.Length];
                int fx = 3 + TileHash(tx, ty, 4) % 9, fy = 3 + TileHash(tx, ty, 5) % 9;
                p.Rect(ox + fx + 1, oy + fy, 1, 3, petal);
                p.Rect(ox + fx, oy + fy + 1, 3, 1, petal);
                p.Rect(ox + fx + 1, oy + fy + 1, 1, 1, Pal.Gold);
            }
        }

        // 마을 흙바닥 색: 타일마다 번갈아 칠하면 큰 체커로 보여서, 3×3 덩어리마다 거의 같은 세 톤 중 하나 (차이 2)
        private static string DirtPatch(int tx, int ty) {
            int cell = TileHash(tx / PatchCells, ty / PatchCells, 11) % 5;
            return cell == 0 ? "#d7b888" : cell == 1 ? "#d3b484" : "#d5b686";
        }

        // 흙 얼룩: 타일 안에 2×2 · 3×2 칸의 밝은 흙 · 짙은 흙 몇 점 (격자 대신 무늬로 보이게)
        private static void DrawDirtSpeckle(PixelCanvas p, int tx, int ty, int T) {
            int count = 2 + TileHash(tx, ty, 12) % 3;
            for (int i = 0; i < count; i++) {
                int h = TileHash(tx, ty, 20 + i);
                int x = tx * T + 1 + h % (T - 4);
                int y = ty * T + 1 + h / 17 % (T - 4);
                bool light = h / 5 % 2 == 0;
                p.Rect(x, y, 2 + h / 3 % 2, 2, Pal.Hex(light ? "#e0c697" : "#c9a874"));
            }
        }

        // 마을 흙바닥의 작은 돌 — 평평한 색 하나가 넓게 깔려 심심해 보이던 곳
        private static void DrawPebbles(PixelCanvas p, int tx, int ty, int T) {
            int h = TileHash(tx, ty, 6);
            if (h % PebbleEvery != 0) {
                return;
            }
            int x = tx * T + 2 + h / 11 % 10, y = ty * T + 2 + h / 13 % 10;
            p.Rect(x, y, 3, 2, Pal.Hex("#bf9f6e"));
            p.Rect(x + 1, y + 2, 1, 1, Pal.Hex("#e6cda4"));
        }

        // 바다와 맞닿은 풀밭 한 줄은 모래 (경계가 선 하나로 끊기지 않게)
        private static void DrawShore(PixelCanvas p, WorldSpec w, int tx, int ty, int T) {
            var sand = Pal.Hex("#e3cf9a");
            int ox = tx * T, oy = ty * T;
            if (ty == 1) {
                p.Rect(ox, oy, T, ShoreWidth + TileHash(tx, ty, 7) % 2, sand);
            }
            if (ty == w.Height - 2) {
                p.Rect(ox, oy + T - ShoreWidth, T, ShoreWidth, sand);
            }
            if (tx == 1) {
                p.Rect(ox, oy, ShoreWidth + TileHash(tx, ty, 8) % 2, T, sand);
            }
            if (tx == w.Width - 2) {
                p.Rect(ox + T - ShoreWidth, oy, ShoreWidth, T, sand);
            }
        }

        // 물 위의 작은 물결
        private static void DrawWaterRipple(PixelCanvas p, int tx, int ty, int T) {
            int h = TileHash(tx, ty, 9);
            if (h % 3 == 0) {
                p.Rect(tx * T + 2 + h / 5 % 8, ty * T + 3 + h / 9 % 8, 3, 1, Pal.Hex("#8cc3ec"));
            }
        }

        private static Color32 TileColor(WorldSpec w, int tx, int ty, bool gateOpen) {
            if (tx == 0 || ty == 0 || tx == w.Width - 1 || ty == w.Height - 1) {
                return Pal.Hex((tx + ty) % 3 != 0 ? "#3b82c4" : "#4a90d0");
            }
            if ((tx == w.GateX || tx == w.GateX + 1) && !gateOpen) {
                return Pal.Hex(ty % 2 == 1 ? "#7a7d85" : "#6b6e75");
            }
            if (w.Village.Contains(tx, ty, 1)) {
                return Pal.Hex(DirtPatch(tx, ty));
            }
            if (ty == 15 || ty == 16) {
                return Pal.Hex("#c9a46a");
            }
            if (tx >= w.BossX - 1) {
                return Pal.Hex((tx + ty) % 2 == 1 ? "#9b8f7a" : "#948872");
            }
            if (tx >= 18) {
                return Pal.Hex(GrassPatch(tx, ty, (tx * 7 + ty * 3) % 5 != 0 ? "#3f9a4b" : "#3a9146", "#48a655", "#358a41"));
            }
            return Pal.Hex(GrassPatch(tx, ty, (tx * 7 + ty * 3) % 5 != 0 ? "#4fae5a" : "#49a554", "#5bb967", "#439e4e"));
        }

        // 3×3 타일 덩어리마다 밝은 풀 · 어두운 풀이 섞여 같은 초록이 넓게 깔리지 않게
        private static string GrassPatch(int tx, int ty, string basic, string light, string dark) {
            int cell = TileHash(tx / PatchCells, ty / PatchCells, 10) % 7;
            return cell == 0 ? light : cell == 1 ? dark : basic;
        }

        // ---------- 자연물 ----------
        public static Sprite Tree() {
            return Cached("tree", () => {
                var p = new PixelCanvas(16, 24);
                p.Rect(2, 21, 12, 3, Pal.Shadow);
                p.Rect(6, 16, 4, 7, Pal.Hex("#6b4423"));
                p.Rect(1, 5, 14, 12, Pal.Hex("#2e7d3a"));
                p.Rect(3, 2, 10, 4, Pal.Hex("#3c9a4c"));
                p.Rect(4, 6, 3, 2, Pal.Hex("#5cc06a"));
                p.Rect(10, 10, 2, 2, Pal.Hex("#ff6b5e"));
                return p.ToSprite(new Vector2(0.5f, 1f / 24f));
            });
        }

        public static Sprite Rock() {
            return Cached("rock", () => {
                var p = new PixelCanvas(14, 12);
                p.Rect(1, 9, 12, 3, Pal.Shadow);
                p.Rect(1, 3, 12, 8, Pal.Hex("#8d9199"));
                p.Rect(3, 1, 8, 3, Pal.Hex("#a7abb2"));
                p.Rect(8, 6, 3, 2, Pal.Hex("#6f737a"));
                p.Rect(4, 4, 2, 1, Pal.Hex("#e6e9ee"));
                return p.ToSprite(new Vector2(0.5f, 1f / 12f));
            });
        }

        public static Sprite Stump() {
            return Cached("stump", () => {
                var p = new PixelCanvas(8, 4);
                p.Rect(1, 1, 6, 3, new Color32(0, 0, 0, 48));
                return p.ToSprite(Bottom);
            });
        }

        public static Sprite Ruin() {
            return Cached("ruin", () => {
                var p = new PixelCanvas(64, 40);
                var stone = Pal.Hex("#7a7d85");
                p.Rect(2, 8, 10, 18, stone);
                p.Rect(2, 4, 6, 4, stone);
                p.Rect(50, 12, 12, 14, stone);
                p.Rect(56, 8, 6, 4, stone);
                p.Rect(2, 8, 10, 2, Pal.Hex("#8d9199"));
                p.Rect(4, 0, 2, 4, Pal.Hex("#8d9199"));
                p.Rect(52, 16, 6, 7, Pal.Hex("#6a2bb0"));
                p.Rect(54, 18, 2, 2, Pal.Gold);
                p.Rect(18, 34, 6, 3, Pal.Hex("#6b6e75"));
                return p.ToSprite(new Vector2(0.5f, 0.25f));
            });
        }

        public static Sprite Cave() {
            return Cached("cave", () => {
                var p = new PixelCanvas(44, 30);
                p.Rect(0, 4, 44, 26, Pal.Hex("#6f737a"));
                p.Rect(4, 0, 36, 6, Pal.Hex("#8d9199"));
                p.Rect(12, 12, 20, 18, Pal.Hex("#1a1b22"));
                p.Rect(14, 10, 16, 2, Pal.Hex("#1a1b22"));
                return p.ToSprite(Bottom);
            });
        }

        public static Sprite Rift(int frame) {
            return Cached("rift_" + frame, () => {
                int w = 3 + frame;
                var p = new PixelCanvas(16, 26);
                p.Rect(8 - w - 2, 0, w * 2 + 4, 24, new Color32(106, 43, 176, 90));
                p.Rect(8 - w, 2, w * 2, 20, Pal.Hex("#2a1050"));
                p.Rect(7, 2, 2, 20, Pal.Hex("#b46bff"));
                p.Rect(8 - w, 10, w * 2, 2, Pal.Hex("#e8c8ff"));
                return p.ToSprite(new Vector2(0.5f, 0.1f));
            });
        }

        public static Sprite RiftScar() {
            return Cached("rift_scar", () => {
                var p = new PixelCanvas(4, 18);
                p.Rect(1, 0, 2, 16, new Color32(180, 107, 255, 64));
                return p.ToSprite(Bottom);
            });
        }

        public static Sprite Campfire(int frame) {
            return Cached("fire_" + frame, () => {
                var p = new PixelCanvas(16, 16);
                p.Rect(1, 12, 14, 3, Pal.Hex("#5a3a1e"));
                p.Rect(3, 10, 3, 4, Pal.Hex("#6b4423"));
                p.Rect(10, 10, 3, 4, Pal.Hex("#6b4423"));
                // 불꽃 혀와 튀는 불씨가 장마다 자리를 바꿔 피어오르는 느낌을 낸다
                var flame = Pal.Hex("#ff8a2a");
                p.Rect(4, 8, 8, 4, flame);
                p.Rect(5, 6, 6, 2, flame);
                if (frame == 0) {
                    p.Rect(7, 3, 2, 3, flame);
                    p.Rect(10, 4, 1, 2, flame);
                    p.Rect(4, 2, 1, 1, Pal.Gold);
                } else if (frame == 1) {
                    p.Rect(6, 2, 2, 4, flame);
                    p.Rect(4, 5, 1, 2, flame);
                    p.Rect(10, 1, 1, 1, Pal.Gold);
                } else {
                    p.Rect(8, 4, 2, 2, flame);
                    p.Rect(9, 1, 1, 2, flame);
                    p.Rect(5, 0, 1, 1, Pal.Gold);
                }
                p.Rect(6, 7, 4, 4, Pal.Gold);
                p.Rect(7, 5 + frame % 2, 2, 2, Pal.Gold);
                p.Rect(7, 9, 2, 2, Pal.Hex("#fff7d6"));
                return p.ToSprite(new Vector2(0.5f, 0.1f));
            });
        }

        // ---------- 생물 ----------
        public static Sprite Slime(string id, int frame, bool angry) {
            return Cached($"slime_{id}_{frame}{(angry ? "_angry" : "")}", () => {
                bool red = id == "red";
                int sq = frame == 0 ? 1 : -1;
                int w = 12 + sq * 2, h = 8 - sq;
                var body = Pal.Hex(red ? "#ff8a5e" : "#7bd36a");
                var top = Pal.Hex(red ? "#ffb08a" : "#94e384");
                var p = new PixelCanvas(18, 14);
                int x = 9, y = 10;
                p.Rect(x - 6, y + 2, 12, 2, Pal.Shadow);
                p.Rect(x - w / 2, y + 2 - h, w, h, body);
                p.Rect(x - w / 2 + 2, y - h, w - 4, 3, top);
                p.Rect(x - w / 2 + 2, y + 3 - h, 2, 1, Pal.White);
                var eye = angry ? Pal.Hex("#e8102a") : Pal.Ink;
                p.Rect(x - 3, y - 3, 2, 2, eye);
                p.Rect(x + 2, y - 3, 2, 2, eye);
                if (angry) {
                    p.Rect(x - 4, y - 5, 3, 1, Pal.Ink);
                    p.Rect(x + 2, y - 5, 3, 1, Pal.Ink);
                }
                return p.ToSprite(new Vector2(0.5f, 2f / 14f));
            });
        }

        public static Sprite Boss(int frame) {
            return Cached("boss_" + frame, () => {
                var p = new PixelCanvas(44, 46);
                int x = 22, y = 30, a = frame == 0 ? 2 : -2;
                p.Rect(x - 16, y + 14, 32, 2, Pal.Shadow);
                p.Rect(x - 14, y - 14, 28, 28, Pal.Hex("#6e6a64"));
                p.Rect(x - 10, y - 19, 20, 6, Pal.Hex("#5e8a5a"));
                p.Rect(x - 14, y - 14, 28, 3, Pal.Hex("#4f7d4b"));
                p.Rect(x - 18, y - 23, 3, 6, Pal.Hex("#8a6a4a"));
                p.Rect(x + 15, y - 23, 3, 6, Pal.Hex("#8a6a4a"));
                p.Rect(x - 20, y - 6 + a, 6, 16, Pal.Hex("#5c5853"));
                p.Rect(x + 14, y - 6 - a, 6, 16, Pal.Hex("#5c5853"));
                p.Rect(x - 4, y - 2, 8, 8, Pal.Hex(frame == 0 ? "#b46bff" : "#8a4bd8"));
                p.Rect(x - 8, y - 10, 5, 4, Pal.Hex("#ff5a3d"));
                p.Rect(x + 3, y - 10, 5, 4, Pal.Hex("#ff5a3d"));
                return p.ToSprite(new Vector2(0.5f, 2f / 46f));
            });
        }

        public static Sprite Grandma(int frame) {
            return Cached("grandma_" + frame, () => {
                var p = new PixelCanvas(16, 24);
                int x = 8, y = 18, bob = frame;
                p.Rect(x - 5, y + 4, 10, 2, Pal.Shadow);
                p.Rect(x - 4, y - 4 + bob, 8, 10 - bob, Pal.Hex("#7a4a8a"));
                p.Rect(x - 5, y - 4 + bob, 10, 3, Pal.Hex("#c98bb5"));
                p.Rect(x - 4, y - 11 + bob, 8, 7, Pal.Hex("#f2c9a0"));
                p.Rect(x - 4, y - 12 + bob, 8, 3, Pal.Hex("#d9dde3"));
                p.Rect(x - 2, y - 15 + bob, 4, 3, Pal.Hex("#d9dde3"));
                p.Rect(x - 2, y - 8 + bob, 2, 1, Pal.Ink);
                p.Rect(x + 1, y - 8 + bob, 2, 1, Pal.Ink);
                p.Rect(x + 5, y - 3, 1, 9, Pal.Hex("#8a5a2b"));
                return p.ToSprite(new Vector2(0.5f, 2f / 24f));
            });
        }

        public static Sprite Bori(int frame, bool chefHat) {
            return Cached($"bori_{frame}{(chefHat ? "_chef" : "")}", () => {
                var p = new PixelCanvas(16, 28);
                int x = 8, y = 22, bob = frame;
                var fur = Pal.Hex("#8a5a3a");
                p.Rect(x - 6, y + 4, 12, 2, Pal.Shadow);
                p.Rect(x - 6, y - 4 + bob, 12, 10 - bob, fur);
                p.Rect(x - 3, y - 1 + bob, 6, 6, chefHat ? Pal.White : Pal.Hex("#c9a07a"));
                p.Rect(x - 5, y - 13 + bob, 10, 9, fur);
                p.Rect(x - 6, y - 15 + bob, 3, 3, fur);
                p.Rect(x + 3, y - 15 + bob, 3, 3, fur);
                p.Rect(x - 2, y - 8 + bob, 4, 3, Pal.Hex("#d8b98a"));
                p.Rect(x - 3, y - 11 + bob, 1, 2, Pal.Ink);
                p.Rect(x + 2, y - 11 + bob, 1, 2, Pal.Ink);
                if (chefHat) {
                    p.Rect(x - 4, y - 18 + bob, 8, 4, Pal.White);
                    p.Rect(x - 3, y - 20 + bob, 6, 2, Pal.White);
                }
                return p.ToSprite(new Vector2(0.5f, 2f / 28f));
            });
        }

        // ---------- 탄·아이템 ----------
        public static Sprite Bullet(int palette) {
            return Cached("bullet_" + palette, () => {
                string[] outer = { "#ff4fa3", "#ff8a2a", "#b46bff" };
                string[] inner = { "#ffc2e5", "#ffd23f", "#e8c8ff" };
                var p = new PixelCanvas(6, 6);
                p.Rect(0, 0, 6, 6, Pal.Hex(outer[palette]));
                p.Rect(1, 1, 4, 4, Pal.Hex(inner[palette]));
                p.Rect(2, 2, 2, 2, Pal.White);
                return p.ToSprite(Center);
            });
        }

        public static Sprite Arrow() {
            return Cached("arrow", () => {
                var p = new PixelCanvas(8, 3);
                p.Rect(0, 1, 6, 1, Pal.Hex("#c98a4b"));
                p.Rect(6, 0, 2, 3, Pal.Hex("#e6eef8"));
                return p.ToSprite(Center);
            });
        }

        private static readonly string[] CropColors = { "#e8432f", "#d8b98a", "#e8602f", "#ffd23f", "#c98a4b", "#ff8a2a", "#bff0ff", "#ffffff" };

        /// <summary>밭 위에 겹치는 작물. stage 0 새싹 · 1 자람 · 2 다 자람.</summary>
        public static Sprite Crop(int crop, int stage) {
            return Cached($"crop_{crop}_{stage}", () => {
                var p = new PixelCanvas(16, 24);
                var leaf = Pal.Hex("#3c9a4c");
                for (int i = 0; i < 2; i++) {
                    int x = 3 + i * 7;
                    int h = 2 + stage * 2;
                    p.Rect(x + 1, 20 - h, 1, h, leaf);
                    p.Rect(x, 20 - h, 3, 1, leaf);
                    if (stage == 2) {
                        p.Rect(x, 16, 3, 3, Pal.Hex(CropColors[crop]));
                    }
                }
                return p.ToSprite(Vector2.zero);
            });
        }

        private static readonly string[] DishColors = { "#e43b44", "#e8c060", "#f0b848", "#8a5a3a", "#f08a2a" };
        private static readonly string[] FishColors = { "#9ab87a", "#6a7080", "#c8d8e8", "#7a6a4a", "#e8826a", "#c8a84a", "#bfe8ff", "#d86a5a", "#5fa8d8" };

        /// <summary>작물 · 요리 · 물고기의 작은 그림.</summary>
        public static Sprite Item(Domain.Model.ItemId id) {
            int i = (int)id;
            return Cached(id == Domain.Model.ItemId.Seafish ? "item_fish_sea" : "item_" + i, () => {
                var p = new PixelCanvas(12, 10);
                if (i < (int)Domain.Model.ItemId.Jam) {
                    var c = Pal.Hex(CropColors[i]);
                    p.Rect(3, 3, 6, 5, c);
                    p.Rect(4, 2, 4, 7, c);
                    p.Rect(5, 0, 2, 2, Pal.Hex("#3c9a4c"));
                } else if (i <= (int)Domain.Model.ItemId.Pie) {
                    p.Rect(3, 2, 6, 3, Pal.Hex(DishColors[i - (int)Domain.Model.ItemId.Jam]));
                    p.Rect(1, 5, 10, 2, Pal.Hex("#e8e0d0"));
                    p.Rect(3, 7, 6, 2, Pal.Hex("#c8bca8"));
                } else {
                    var c = Pal.Hex(FishColors[i - (int)Domain.Model.ItemId.Minnow]);
                    p.Rect(2, 3, 7, 4, c);
                    p.Rect(3, 2, 4, 6, c);
                    p.Rect(9, 2, 2, 6, c);
                    p.Rect(3, 4, 1, 1, Pal.Hex("#202028"));
                }
                return p.ToSprite(new Vector2(0.5f, 0.5f));
            });
        }

        public static Sprite Pond() {
            return Cached("pond", () => {
                var p = new PixelCanvas(80, 48);
                Ellipse(p, 40, 24, 40, 24, Pal.Hex("#c8b080"));
                Ellipse(p, 40, 24, 36, 21, Pal.Hex("#4a90c8"));
                Ellipse(p, 40, 26, 28, 15, Pal.Hex("#3a78b0"));
                p.Rect(20, 16, 10, 1, Pal.Hex("#bfe8ff"));
                p.Rect(48, 30, 12, 1, Pal.Hex("#bfe8ff"));
                return p.ToSprite(new Vector2(0.5f, 0.5f));
            });
        }

        private static void Ellipse(PixelCanvas p, int cx, int cy, int rx, int ry, Color32 c) {
            for (int y = -ry; y < ry; y++) {
                float v = (y + 0.5f) / ry;
                int half = Mathf.RoundToInt(rx * Mathf.Sqrt(Mathf.Max(0f, 1f - v * v)));
                p.Rect(cx - half, cy + y, half * 2, 1, c);
            }
        }

        // 찌: 남색 테두리 + 위는 붉게 · 아래는 희게, 물 위에 퍼지는 연한 물결 줄 (멀리서도 보이게 8×10). 도트 y 는 위가 0
        public static Sprite Bobber() {
            return Cached("bobber", () => {
                var p = new PixelCanvas(8, 10);
                p.Rect(2, 0, 4, 9, Pal.Hex("#1a1c2c"));
                p.Rect(3, 1, 2, 3, Pal.Hex("#e43b44"));
                p.Rect(3, 4, 2, 4, Pal.Hex("#f4f4f4"));
                p.Rect(0, 9, 8, 1, Pal.Hex("#cfeaff"));
                return p.ToSprite(new Vector2(0.5f, 0.2f));
            });
        }

        // 물림 표시: 남색 테두리 붉은 느낌표 (가늘고 작은 금색 막대는 월드에서 잘 안 보였다)
        public static Sprite BiteMark() {
            return Cached("bite_mark", () => {
                var p = new PixelCanvas(9, 14);
                var navy = Pal.Hex("#1a1c2c");
                var red = Pal.Hex("#e43b44");
                p.Rect(2, 0, 5, 10, navy);
                p.Rect(3, 1, 3, 8, red);
                p.Rect(4, 2, 1, 2, Pal.Hex("#ffd0d0"));
                p.Rect(2, 11, 5, 3, navy);
                p.Rect(3, 12, 3, 1, red);
                return p.ToSprite(Bottom);
            });
        }

        // 도트 한 칸 = 화면 한 점이 되게 12×12 를 32 PPU 로 (땅에서 크기는 예전 6×6 과 같다)
        private static readonly string[] WoodRows = {
            "............",
            "............",
            "..bbbbbbbee.",
            ".blllllllerr",
            ".bbbbbbbbere",
            ".blblllblere",
            ".bbbbbbbbere",
            ".bllllbbberr",
            "..kkkkkkkee.",
            "............",
            "............",
            "............"
        };
        private static readonly string[] StoneRows = {
            "............",
            "............",
            "....wwws....",
            "...wwwsss...",
            "..wwsssssd..",
            "..wsssswsdd.",
            ".wsssssssdd.",
            ".ssssdsssddd",
            ".dsssssddddd",
            "..ddddddddd.",
            "............",
            "............"
        };
        private static readonly string[] GoldRows = {
            "............",
            "....yyyy....",
            "..yyhhhyyo..",
            "..yhyyyyoo..",
            ".yhyynnyyoo.",
            ".yhyynyyyoo.",
            ".yhyynyyyoo.",
            ".yyyynnyyoo.",
            "..yyyyyyoo..",
            "..ooyyyooo..",
            "....oooo....",
            "............"
        };

        public static Sprite Pickup(string res) {
            return Cached("pickup_" + res, () => {
                string[] rows = res == "gold" ? GoldRows : res == "wood" ? WoodRows : StoneRows;
                var p = new PixelCanvas(12, 12);
                for (int y = 0; y < rows.Length; y++) {
                    for (int x = 0; x < rows[y].Length; x++) {
                        if (rows[y][x] != '.') {
                            p.Rect(x, y, 1, 1, Pal.Hex(PickupColor(rows[y][x])));
                        }
                    }
                }
                return p.ToSprite(new Vector2(0.5f, 0f));
            });
        }

        private static string PickupColor(char c) {
            return c switch {
                'b' => "#8a5a32", 'l' => "#b9824a", 'e' => "#e8c48a", 'r' => "#a8743f", 'k' => "#3b2416",
                'd' => "#4a5163", 's' => "#8c98a8", 'w' => "#c9d2dd",
                'y' => "#ffd23f", 'o' => "#d99a1e", 'h' => "#fff3b0", _ => "#8a5a12"
            };
        }

        public static Sprite Pixel() {
            return Cached("pixel", () => {
                var p = new PixelCanvas(1, 1);
                p.Rect(0, 0, 1, 1, Pal.White);
                return p.ToSprite(Center);
            });
        }

        public static Sprite Marker() {
            return Cached("marker", () => {
                var p = new PixelCanvas(3, 9);
                p.Rect(0, 0, 3, 6, Pal.Gold);
                p.Rect(0, 7, 3, 2, Pal.Gold);
                return p.ToSprite(Bottom);
            });
        }

        // ---------- 건물 ----------
        public static Sprite Building(string id, int level) {
            return Cached($"b_{id}_{level}", () => DrawBuilding(id, level));
        }

        private static Sprite DrawBuilding(string id, int lv) {
            bool small = id == "flower" || id == "lamp" || id == "flag" || id == "fence";
            int s = small ? 16 : 32;
            var p = new PixelCanvas(s, s + 8);
            int X = 0, Y = 8;
            switch (id) {
                case "house":
                    p.Rect(X + 3, Y + 14, s - 6, s - 15, Pal.Hex("#c98a4b"));
                    p.Rect(X + 1, Y + 9, s - 2, 6, Pal.Hex("#b23b3b"));
                    p.Rect(X + 5, Y + 4, s - 10, 6, Pal.Hex("#b23b3b"));
                    p.Rect(X + 9, Y + 1, s - 18, 4, Pal.Hex("#c94a4a"));
                    p.Rect(X + 13, Y + 22, 6, 9, Pal.Hex("#5a3a1e"));
                    p.Rect(X + 6, Y + 18, 5, 4, Pal.Gold);
                    p.Rect(X + 21, Y + 18, 5, 4, Pal.Gold);
                    if (lv >= 2) {
                        p.Rect(X + 22, Y - 2, 4, 7, Pal.Hex("#6b4423"));
                    }
                    break;
                case "shop":   // 모래색 바닥에서 눈에 띄게 빨간 가게 + 지붕 위 동전. 다른 건물처럼 테두리 없음
                    p.Rect(X + 3, Y + 12, s - 6, s - 13, Pal.Hex("#c93a32"));
                    for (int i = 0; i < 6; i++) {
                        p.Rect(X + 1 + i * 5, Y + 6, 5, 7, i % 2 == 1 ? Pal.Hex("#8e1f26") : Pal.Gold);
                    }
                    p.Rect(X + 6, Y + 20, s - 12, 4, Pal.Hex("#f7ead0"));
                    p.Rect(X + 12, Y - 4, 8, 8, Pal.Gold);
                    p.Rect(X + 15, Y - 2, 2, 4, Pal.Hex("#8e1f26"));
                    break;
                case "smith":
                    p.Rect(X + 3, Y + 10, s - 6, s - 11, Pal.Hex("#6e6a64"));
                    p.Rect(X + 1, Y + 6, s - 2, 5, Pal.Hex("#55585f"));
                    p.Rect(X + 24, Y - 2, 5, 10, Pal.Hex("#444444"));
                    p.Rect(X + 8, Y + 22, 10, 3, Pal.Hex("#333333"));
                    p.Rect(X + 20, Y + 16, 6, 6, Pal.Hex("#ff8a2a"));
                    break;
                case "tower":
                    p.Rect(X + 8, Y + 6, 16, s - 6, Pal.Hex("#8a5a2b"));
                    p.Rect(X + 4, Y + 2, 24, 6, Pal.Hex("#6b4423"));
                    p.Rect(X + 6, Y - 4, 20, 6, Pal.Hex("#2f6fb2"));
                    p.Rect(X + 12, Y + 14, 8, 4, Pal.Hex("#3a2a1a"));
                    break;
                case "spring":
                    p.Rect(X + 2, Y + 8, s - 4, s - 10, Pal.Hex("#9aa3ad"));
                    p.Rect(X + 5, Y + 11, s - 10, s - 16, Pal.Hex("#3aa7b5"));
                    p.Rect(X + 9, Y + 14, 3, 1, Pal.Hex("#bff0ff"));
                    break;
                case "library":
                    p.Rect(X + 4, Y + 10, s - 8, s - 11, Pal.Hex("#4a3a6a"));
                    p.Rect(X + 2, Y + 6, s - 4, 5, Pal.Hex("#6a2bb0"));
                    p.Rect(X + 6, Y + 1, s - 12, 6, Pal.Hex("#8a4bd8"));
                    p.Rect(X + 12, Y - 3, 8, 4, Pal.Hex("#b46bff"));
                    p.Rect(X + 7, Y + 14, 4, 7, Pal.Hex("#e8432f"));
                    p.Rect(X + 13, Y + 14, 4, 7, Pal.Hex("#5aa9e6"));
                    p.Rect(X + 19, Y + 14, 4, 7, Pal.Gold);
                    p.Rect(X + 13, Y + 24, 6, 8, Pal.Hex("#2a1f18"));
                    p.Rect(X + 15, Y - 6, 2, 2, Pal.Hex("#ffe14d"));
                    break;
                case "mill":
                    p.Rect(X + 3, Y + 12, s - 6, s - 13, Pal.Hex("#a8784a"));
                    p.Rect(X + 1, Y + 8, s - 2, 5, Pal.Hex("#6b4423"));
                    p.Rect(X + 14, Y + 18, 5, 8, Pal.Hex("#c9ccd2"));
                    break;
                case "quarry":
                    p.Rect(X + 3, Y + 14, 12, 12, Pal.Hex("#8d9199"));
                    p.Rect(X + 12, Y + 8, 14, 18, Pal.Hex("#a7abb2"));
                    p.Rect(X + 6, Y + 20, 18, 8, Pal.Hex("#6f737a"));
                    break;
                case "fountain":
                    p.Rect(X + 2, Y + 16, s - 4, s - 18, Pal.Hex("#9aa3ad"));
                    p.Rect(X + 5, Y + 18, s - 10, s - 24, Pal.Hex("#5ec8e5"));
                    p.Rect(X + 14, Y + 6, 4, 14, Pal.Hex("#c9ccd2"));
                    break;
                case "field":
                    p.Rect(X + 1, Y + 2, 14, 13, Pal.Hex("#8a5a2b"));
                    for (int i = 0; i < 4; i++) {
                        p.Rect(X + 2, Y + 4 + i * 3, 12, 1, Pal.Hex("#6b4423"));
                    }
                    break;
                case "flower":
                    p.Rect(X + 2, Y + 8, 12, 6, Pal.Hex("#3c9a4c"));
                    p.Rect(X + 3, Y + 7, 2, 2, Pal.Hex("#ff6b9a"));
                    p.Rect(X + 8, Y + 6, 2, 2, Pal.Gold);
                    p.Rect(X + 11, Y + 8, 2, 2, Pal.Hex("#b46bff"));
                    p.Rect(X + 6, Y + 10, 2, 2, Pal.White);
                    break;
                case "lamp":
                    p.Rect(X + 7, Y + 2, 2, 13, Pal.Hex("#3a3d44"));
                    p.Rect(X + 5, Y, 6, 4, Pal.Gold);
                    break;
                case "flag":
                    p.Rect(X + 4, Y - 4, 1, 19, Pal.Hex("#6b4423"));
                    p.Rect(X + 5, Y - 4, 8, 3, Pal.Hex("#e8432f"));
                    p.Rect(X + 5, Y - 1, 7, 2, Pal.Gold);
                    break;
                default:
                    p.Rect(X, Y + 8, 16, 2, Pal.Hex("#8a5a2b"));
                    p.Rect(X, Y + 12, 16, 2, Pal.Hex("#8a5a2b"));
                    p.Rect(X + 2, Y + 5, 2, 10, Pal.Hex("#6b4423"));
                    p.Rect(X + 12, Y + 5, 2, 10, Pal.Hex("#6b4423"));
                    break;
            }
            if (!small) {
                for (int i = 0; i < lv; i++) {
                    p.Rect(X + 2 + i * 4, Y + s - 4, 3, 3, Pal.Gold);
                }
            }
            return p.ToSprite(new Vector2(0f, 0f));
        }
    }
}
