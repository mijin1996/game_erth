using Erth.Domain.Model;
using UnityEngine;

namespace Erth.Art {
    /// <summary>바닥·나무·바위·건물·괴물 등 웹 미리보기와 같은 도트 스프라이트.</summary>
    public static class WorldArt {
        private static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        private static Sprite Cached(string key, System.Func<Sprite> make) {
            return SpriteStore.Get(key, make);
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
                    if ((tx * 13 + ty * 7) % 9 == 0 && !village && !path && !edge) {
                        var g = Pal.Hex("#2f7d3a");
                        p.Rect(tx * T + 5, ty * T + 9, 1, 3, g);
                        p.Rect(tx * T + 7, ty * T + 8, 1, 4, g);
                        p.Rect(tx * T + 9, ty * T + 10, 1, 2, g);
                    }
                    if (tx == w.GateX && !gateOpen) {
                        p.Rect(tx * T + 3, ty * T + 3, 10, 5, Pal.Hex("#8d9199"));
                        p.Rect(tx * T + 18, ty * T + 9, 10, 5, Pal.Hex("#8d9199"));
                    }
                }
            }
            return p.ToSprite(Vector2.zero);
        }

        private static Color32 TileColor(WorldSpec w, int tx, int ty, bool gateOpen) {
            if (tx == 0 || ty == 0 || tx == w.Width - 1 || ty == w.Height - 1) {
                return Pal.Hex((tx + ty) % 3 != 0 ? "#3b82c4" : "#4a90d0");
            }
            if ((tx == w.GateX || tx == w.GateX + 1) && !gateOpen) {
                return Pal.Hex(ty % 2 == 1 ? "#7a7d85" : "#6b6e75");
            }
            if (w.Village.Contains(tx, ty, 1)) {
                return Pal.Hex((tx + ty) % 2 == 1 ? "#d8b98a" : "#d2b282");
            }
            if (ty == 15 || ty == 16) {
                return Pal.Hex("#c9a46a");
            }
            if (tx >= w.BossX - 1) {
                return Pal.Hex((tx + ty) % 2 == 1 ? "#9b8f7a" : "#948872");
            }
            if (tx >= 18) {
                return Pal.Hex((tx * 7 + ty * 3) % 5 != 0 ? "#3f9a4b" : "#3a9146");
            }
            return Pal.Hex((tx * 7 + ty * 3) % 5 != 0 ? "#4fae5a" : "#49a554");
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

        public static Sprite Pickup(string res) {
            return Cached("pickup_" + res, () => {
                var p = new PixelCanvas(6, 6);
                if (res == "gold") {
                    p.Rect(1, 1, 4, 4, Pal.Gold);
                    p.Rect(1, 1, 1, 1, Pal.White);
                } else if (res == "wood") {
                    p.Rect(0, 2, 6, 3, Pal.Hex("#a8784a"));
                    p.Rect(0, 2, 1, 3, Pal.Hex("#d8b98a"));
                } else {
                    p.Rect(1, 1, 5, 4, Pal.Hex("#a7abb2"));
                    p.Rect(2, 1, 2, 1, Pal.Hex("#e6e9ee"));
                }
                return p.ToSprite(new Vector2(0.5f, 0f));
            });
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
                case "shop":
                    p.Rect(X + 3, Y + 12, s - 6, s - 13, Pal.Hex("#d8c08a"));
                    for (int i = 0; i < 6; i++) {
                        p.Rect(X + 2 + i * 5, Y + 8, 5, 6, i % 2 == 1 ? Pal.White : Pal.Hex("#e8432f"));
                    }
                    p.Rect(X + 6, Y + 20, s - 12, 4, Pal.Hex("#8a5a2b"));
                    p.Rect(X + 13, Y + 1, 6, 6, Pal.Gold);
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
