using System;
using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;
using UnityEngine;

namespace Erth.Art {
    public enum HeroPose {
        Idle,
        Walk,
        Run,
        Jump,
        Roll,
        Attack,
        Down,
        Win
    }

    /// <summary>외형 하나로 만든 동작별 프레임 묶음. 옆모습은 오른쪽을 보고 그리고, 왼쪽은 flipX. Front 는 앞모습, Back 은 뒷모습.</summary>
    public sealed class HeroFrames {
        public Sprite[] Idle;
        public Sprite[] Walk;
        public Sprite[] Run;
        public Sprite[] Jump;
        public Sprite[] Roll;
        public Sprite[] Attack;
        public Sprite[] Down;
        public Sprite[] Win;
        public Sprite Blink;
        public HeroFrames Front;
        public HeroFrames Back;

        public Sprite[] For(HeroPose pose) {
            switch (pose) {
                case HeroPose.Walk: return Walk;
                case HeroPose.Run: return Run;
                case HeroPose.Jump: return Jump;
                case HeroPose.Roll: return Roll;
                case HeroPose.Attack: return Attack;
                case HeroPose.Down: return Down;
                case HeroPose.Win: return Win;
                default: return Idle;
            }
        }
    }

    /// <summary>부품 그림(HeroParts)을 겹치고 고른 색을 입혀 동작 프레임을 만든다.</summary>
    public static class HeroArt {
        private const int W = HeroParts.CellWidth;
        private const int H = HeroParts.CellHeight;
        private const int BaseY = 25;
        private static readonly Vector2 Pivot = new Vector2(0.5f, (H - BaseY - 6f) / H);

        private struct Colors {
            public Color32 Skin, Hair, Top, Pants;

            public Color32 Paint(Color32 c) {
                if (c.a != 255) {
                    return c;
                }
                if (Same(c, HeroParts.PantsFoldMark)) {
                    return new Color32((byte)(Pants.r * 0.7f), (byte)(Pants.g * 0.7f), (byte)(Pants.b * 0.7f), 255);
                }
                return Same(c, HeroParts.SkinMark) ? Skin : Same(c, HeroParts.HairMark) ? Hair
                    : Same(c, HeroParts.TopMark) ? Top : Same(c, HeroParts.PantsMark) ? Pants : c;
            }

            private static bool Same(Color32 a, Color32 b) {
                return a.r == b.r && a.g == b.g && a.b == b.b;
            }
        }

        /// <summary>load 를 주면 부품 그림을 그쪽에서 읽는다 (테스트용).</summary>
        public static HeroFrames Build(Look look, LookSpec def, Func<string, Color32[]> load = null) {
            look = look.Clamped(def);
            load ??= HeroParts.Load;
            var colors = new Colors {
                Skin = Pal.Hex(def.Skins[look.Skin]),
                Hair = Pal.Hex(def.HairColors[look.HairColor]),
                Top = Pal.Hex(def.TopColors[look.TopColor]),
                Pants = look.TopColor == def.TopColors.Count - 1 ? Pal.Hex("#4a4d70") : Pal.Hex("#2b3550")
            };
            var side = Layers(look, false).Select(load).ToArray();
            var front = Layers(look, true).Select(load).ToArray();
            var back = BackLayers(look).Select(n => n == "head" ? HairOnly(load(n)) : load(n)).ToArray();
            var body = new[] { load(HeroParts.Body) };
            // 쓰러진 모습은 눈 감은 옆모습을 눕힌다 (고른 차림 그대로라 누구인지 보인다)
            const int BlinkColumn = 14;
            // 그림 파일의 위 줄이 옆모습, 아래 줄이 앞모습 (픽셀 배열은 아래부터)
            Sprite Side(int column) => Compose(side, column, HeroParts.Columns, H, colors);
            Sprite Front(int column) => Compose(front, column, HeroParts.Columns, 0, colors);
            // 뒷모습은 앞모습 그림 줄을 쓴다 (얼굴 없이 머리색으로 덮음)
            Sprite Back(int column) => Compose(back, column, HeroParts.Columns, 0, colors);
            Sprite Lying(int column) => Compose(body, column, HeroParts.BodyColumns, 0, colors);

            var f = new HeroFrames {
                Idle = new[] { Side(0), Side(1) },
                Walk = new[] { Side(2), Side(3), Side(4), Side(5) },
                Run = new[] { Side(6), Side(7), Side(8), Side(9) },
                Jump = new[] { Side(10) },
                Attack = new[] { Side(11) },
                Win = new[] { Side(12), Side(13) },
                Blink = Side(BlinkColumn),
                Roll = new[] { Lying(0), Lying(1), Lying(2), Lying(3) },
                Down = new[] { Lie(Canvas(side, BlinkColumn, HeroParts.Columns, H, colors)) }
            };
            var walk = new[] { Front(2), Front(3), Front(4), Front(5) };
            // 공격 · 구르기 · 쓰러짐은 앞모습이 없어 옆모습을 같이 쓴다
            f.Front = new HeroFrames {
                Idle = new[] { Front(0), Front(1) },
                Walk = walk,
                Run = walk,
                Jump = new[] { Front(10) },
                Win = new[] { Front(12), Front(13) },
                Blink = Front(14),
                Attack = f.Attack,
                Roll = f.Roll,
                Down = f.Down
            };
            var backWalk = new[] { Back(2), Back(3), Back(4), Back(5) };
            f.Back = new HeroFrames {
                Idle = new[] { Back(0), Back(1) },
                Walk = backWalk,
                Run = backWalk,
                Jump = new[] { Back(10) },
                Win = new[] { Back(12), Back(13) },
                Blink = Back(0),
                Attack = f.Attack,
                Roll = f.Roll,
                Down = f.Down
            };
            return f;
        }

        // 뒷모습: 눈 · 얼굴 소품(안경 · 볼터치)은 빼고, 늘어진 머리는 머리 위로 올린다
        private static IEnumerable<string> BackLayers(Look look) {
            yield return "legs_" + look.Bottom;
            yield return "arm";
            yield return "torso_" + look.Top;
            yield return "shade_" + look.Top;
            if (look.Accessory == 1) {
                yield return "acc_1";
            }
            yield return "head";
            yield return "hair_" + look.Hair;
            if (look.Hair == 1 || look.Hair == 2) {
                yield return "hairback_" + look.Hair;
            }
            if (look.Hat > 0) {
                yield return "hat_" + look.Hat;
            }
        }

        // 머리 그림의 살색 · 입을 모두 머리색 표시로 바꿔 뒤통수가 되게 한다 (원본 배열은 그대로)
        private static Color32[] HairOnly(Color32[] head) {
            var copy = new Color32[head.Length];
            for (int i = 0; i < head.Length; i++) {
                var c = head[i];
                copy[i] = c.a > 0 ? new Color32(HeroParts.HairMark.r, HeroParts.HairMark.g, HeroParts.HairMark.b, 255) : c;
            }
            return copy;
        }

        // 아래에서 위로 겹치는 순서. 팔은 앞모습에선 몸 뒤, 옆모습에선 맨 위.
        private static IEnumerable<string> Layers(Look look, bool front) {
            yield return "legs_" + look.Bottom;
            if (front) {
                yield return "arm";
            }
            yield return "torso_" + look.Top;
            yield return "shade_" + look.Top;
            if (look.Accessory == 1) {
                yield return "acc_1";
            }
            if (look.Hair == 1 || look.Hair == 2) {
                yield return "hairback_" + look.Hair;
            }
            yield return "head";
            yield return "hair_" + look.Hair;
            yield return "eyes_" + look.Eyes;
            if (look.Accessory >= 2) {
                yield return "acc_" + look.Accessory;
            }
            if (look.Hat > 0) {
                yield return "hat_" + look.Hat;
            }
            if (!front) {
                yield return "arm";
            }
        }

        // 시계 반대로 90도: 머리는 왼쪽, 얼굴은 위. 서 있을 때와 같은 바닥선에 놓는다
        private static Sprite Lie(PixelCanvas standing) {
            var p = new PixelCanvas(H, W);
            int minX = W, minY = H, maxY = 0;
            for (int y = 0; y < H; y++) {
                for (int x = 0; x < W; x++) {
                    if (standing.Pixels[(H - 1 - y) * W + x].a > 0) {
                        minY = Mathf.Min(minY, y);
                        maxY = Mathf.Max(maxY, y);
                        minX = Mathf.Min(minX, x);
                    }
                }
            }
            int dx = (H - (maxY - minY + 1)) / 2 - minY;
            int dy = minX - 1;
            for (int y = 0; y < H; y++) {
                for (int x = 0; x < W; x++) {
                    var c = standing.Pixels[(H - 1 - y) * W + x];
                    if (c.a > 0) {
                        p.Rect(y + dx, W - 1 - x + dy, 1, 1, c);
                    }
                }
            }
            return p.ToSprite(new Vector2(0.5f, 1f / W));
        }

        private static Sprite Compose(Color32[][] sheets, int column, int columns, int bottom, Colors colors) {
            return Canvas(sheets, column, columns, bottom, colors).ToSprite(Pivot);
        }

        private static PixelCanvas Canvas(Color32[][] sheets, int column, int columns, int bottom, Colors colors) {
            var p = new PixelCanvas(W, H);
            foreach (var sheet in sheets) {
                for (int y = 0; y < H; y++) {
                    for (int x = 0; x < W; x++) {
                        var c = sheet[(bottom + H - 1 - y) * (W * columns) + column * W + x];
                        if (c.a > 0) {
                            p.Rect(x, y, 1, 1, colors.Paint(c));
                        }
                    }
                }
            }
            Outline(p);
            return p;
        }

        // 겹쳐 합친 몸 둘레에 1px 짙은 테두리 (월드 그림과 같은 규칙: 이웃 색을 어둡게 한 색 + 따뜻한 갈색. Tools/outline_pass.py)
        private const float OutlineDarken = 0.45f;
        private const float OutlineNeighborShare = 0.35f;
        private static readonly Color32 OutlineWarm = new Color32(74, 50, 40, 255);
        private const byte SolidAlpha = 128;

        private static void Outline(PixelCanvas p) {
            var px = p.Pixels;
            var ring = new List<(int index, Color32 color)>();
            for (int y = 0; y < p.Height; y++) {
                for (int x = 0; x < p.Width; x++) {
                    int i = y * p.Width + x;
                    if (px[i].a >= SolidAlpha) {
                        continue;
                    }
                    float r = 0f, g = 0f, b = 0f;
                    int n = 0;
                    Near(px, p.Width, p.Height, x + 1, y, ref r, ref g, ref b, ref n);
                    Near(px, p.Width, p.Height, x - 1, y, ref r, ref g, ref b, ref n);
                    Near(px, p.Width, p.Height, x, y + 1, ref r, ref g, ref b, ref n);
                    Near(px, p.Width, p.Height, x, y - 1, ref r, ref g, ref b, ref n);
                    if (n > 0) {
                        ring.Add((i, new Color32(Mix(r / n, OutlineWarm.r), Mix(g / n, OutlineWarm.g), Mix(b / n, OutlineWarm.b), 255)));
                    }
                }
            }
            foreach (var (index, color) in ring) {
                px[index] = color;
            }
        }

        private static byte Mix(float neighbor, byte warm) {
            return (byte)(neighbor * OutlineDarken * OutlineNeighborShare + warm * (1f - OutlineNeighborShare));
        }

        private static void Near(Color32[] px, int w, int h, int x, int y, ref float r, ref float g, ref float b, ref int n) {
            if (x < 0 || y < 0 || x >= w || y >= h || px[y * w + x].a < SolidAlpha) {
                return;
            }
            var c = px[y * w + x];
            r += c.r;
            g += c.g;
            b += c.b;
            n++;
        }

        /// <summary>아래를 보며 서기 · 이동 · 점프 · 기쁨일 때만 앞모습 (대각선은 옆모습).</summary>
        public static bool ShowsFront(HeroPose pose, Vector2 facing) {
            return HasFrontAndBack(pose) && -facing.y > Mathf.Abs(facing.x);
        }

        /// <summary>위를 보며 서기 · 이동 · 점프 · 기쁨일 때만 뒷모습 (대각선은 옆모습).</summary>
        public static bool ShowsBack(HeroPose pose, Vector2 facing) {
            return HasFrontAndBack(pose) && facing.y > Mathf.Abs(facing.x);
        }

        // 공격 · 구르기 · 쓰러짐은 앞 · 뒷모습이 없어 옆모습을 같이 쓴다
        private static bool HasFrontAndBack(HeroPose pose) {
            return pose != HeroPose.Attack && pose != HeroPose.Roll && pose != HeroPose.Down;
        }

        public static Sprite Shadow() {
            return SpriteStore.Get("shadow", DrawShadow);
        }

        private static Sprite DrawShadow() {
            var p = new PixelCanvas(12, 3);
            p.Rect(1, 0, 10, 2, Pal.Shadow);
            return p.ToSprite(new Vector2(0.5f, 0.5f));
        }

        public static Sprite WeaponIdle(string id) {
            return SpriteStore.Get("weapon_" + id, () => DrawWeaponIdle(id));
        }

        private static Sprite DrawWeaponIdle(string id) {
            var p = new PixelCanvas(8, 12);
            if (id == "hammer") {
                p.Rect(3, 3, 1, 8, Pal.Hex("#8a5a2b"));
                p.Rect(1, 1, 5, 3, Pal.Hex("#8d9199"));
            } else if (id == "bow") {
                p.Rect(4, 2, 1, 9, Pal.Hex("#c98a4b"));
                p.Rect(3, 1, 1, 1, Pal.Hex("#c98a4b"));
                p.Rect(3, 11, 1, 1, Pal.Hex("#c98a4b"));
                p.Rect(2, 2, 1, 9, Pal.Hex("#f0f0f0"));
            } else if (id == "spear") {
                p.Rect(4, 1, 1, 9, Pal.Hex("#8a5a2b"));
                p.Rect(3, 10, 3, 1, Pal.Hex("#e6eef8"));
                p.Rect(4, 11, 1, 1, Pal.Hex("#e6eef8"));
            } else if (id == "staff") {
                p.Rect(4, 1, 1, 8, Pal.Hex("#8a5a2b"));
                p.Rect(3, 9, 3, 3, Pal.Hex("#b99cff"));
                p.Rect(4, 10, 1, 1, Pal.Hex("#f0e8ff"));
            } else {
                p.Rect(3, 2, 1, 7, Pal.Hex("#e6eef8"));
                p.Rect(2, 8, 3, 1, Pal.Hex("#8a5a2b"));
            }
            return p.ToSprite(new Vector2(0.5f, 0.15f));
        }
    }
}
