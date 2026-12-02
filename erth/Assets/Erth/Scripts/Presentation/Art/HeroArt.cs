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

    /// <summary>외형 하나로 만든 동작별 프레임 묶음. 오른쪽을 보고 그리고, 왼쪽은 flipX.</summary>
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

    /// <summary>웹 미리보기 drawHero를 그대로 옮긴 캐릭터 도트.</summary>
    public static class HeroArt {
        private const int W = 24;
        private const int H = 32;
        private const int CX = 12;
        private const int BaseY = 25;
        private static readonly Vector2 Pivot = new Vector2(0.5f, (H - BaseY - 6f) / H);

        private struct Colors {
            public Color32 Skin, Hair, Top, Pants;
        }

        private struct Frame {
            public int Bob, LegA, LegB, Arm, Lean;
            public bool Jump, Blink, ArmForward;
        }

        public static HeroFrames Build(Look look, LookSpec def) {
            look = look.Clamped(def);
            var c = new Colors {
                Skin = Pal.Hex(def.Skins[look.Skin]),
                Hair = Pal.Hex(def.HairColors[look.HairColor]),
                Top = Pal.Hex(def.TopColors[look.TopColor]),
                Pants = look.TopColor == def.TopColors.Count - 1 ? Pal.Hex("#4a4d70") : Pal.Hex("#2b3550")
            };
            int[] walk = { 0, 2, 0, -2 };
            int[] arm = { 0, -1, 0, 1 };
            var f = new HeroFrames {
                Idle = new[] { Draw(look, c, new Frame()), Draw(look, c, new Frame { Bob = 1 }) },
                Walk = new Sprite[4],
                Run = new Sprite[4],
                Jump = new[] { Draw(look, c, new Frame { LegA = -1, LegB = 1, Arm = -2, Jump = true }) },
                Attack = new[] { Draw(look, c, new Frame { Lean = 1, ArmForward = true }) },
                Win = new[] { Draw(look, c, new Frame { Arm = -4 }), Draw(look, c, new Frame { Arm = -4, Bob = -2 }) },
                Roll = new Sprite[4],
                Down = new[] { DrawDown(c) },
                Blink = Draw(look, c, new Frame { Blink = true })
            };
            for (int i = 0; i < 4; i++) {
                f.Walk[i] = Draw(look, c, new Frame { LegA = walk[i], LegB = -walk[i], Arm = arm[i], Bob = i % 2 });
                f.Run[i] = Draw(look, c, new Frame { LegA = walk[i], LegB = -walk[i], Arm = arm[i], Bob = i % 2, Lean = 1 });
                f.Roll[i] = DrawRoll(c, i);
            }
            return f;
        }

        private static Sprite Draw(Look L, Colors c, Frame fr) {
            var p = new PixelCanvas(W, H);
            int x = CX, yz = BaseY, s = 1;
            int bob = fr.Bob, la = fr.LegA, lb = fr.LegB, lean = fr.Lean;
            // 하의
            int legL = x - 3 + la * s, legR = x + 1 + lb * s, ly = yz + 1 + (fr.Jump ? -1 : 0);
            if (L.Bottom == 2) {
                p.Rect(legL, yz + 3, 2, 2, c.Skin);
                p.Rect(legR, yz + 3, 2, 2, c.Skin);
                p.Rect(x - 5, yz, 10, 3, c.Pants);
            } else if (L.Bottom == 1) {
                p.Rect(legL, ly, 2, 2, c.Pants);
                p.Rect(legR, yz + 1, 2, 2, c.Pants);
                p.Rect(legL, ly + 2, 2, 3, c.Skin);
                p.Rect(legR, yz + 3, 2, 2, c.Skin);
            } else {
                p.Rect(legL, ly, 2, 5, c.Pants);
                p.Rect(legR, yz + 1, 2, 5, c.Pants);
            }
            var shoe = Pal.Hex("#2a1f18");
            p.Rect(legL, yz + 5, 2, 1, shoe);
            p.Rect(legR, yz + 5, 2, 1, shoe);
            // 상의
            int bx = x - 4 + lean, by = yz - 5 + bob;
            if (L.Top == 2) {
                p.Rect(bx, by, 8, 7, Pal.Hex("#e9e2d0"));
                p.Rect(bx + 1, by + 2, 6, 5, c.Top);
                p.Rect(bx + 1, by, 1, 2, c.Top);
                p.Rect(bx + 6, by, 1, 2, c.Top);
                p.Rect(bx + 2, by + 3, 1, 1, Pal.Gold);
            } else {
                p.Rect(bx, by, 8, 7, c.Top);
                if (L.Top == 1) {
                    p.Rect(bx, by - 2, 2, 3, c.Top);
                    p.Rect(bx + 3, by + 1, 1, 2, new Color32(255, 255, 255, 140));
                }
            }
            p.Rect(bx, by + 4, 8, 1, new Color32(0, 0, 0, 64));
            var red = Pal.Hex("#e8432f");
            if (L.Accessory == 1) {
                p.Rect(bx, by - 1, 8, 2, red);
                p.Rect(bx, by + 1, 2, 3, red);
            }
            // 머리
            int hx = x - 4 + lean, hy = yz - 12 + bob;
            if (L.Hair == 1) {
                p.Rect(hx - 1, hy - 1, 10, 9, c.Hair);
            }
            if (L.Hair == 2) {
                p.Rect(hx - 2, hy + 1, 2, 4, c.Hair);
            }
            p.Rect(hx, hy, 8, 7, c.Skin);
            if (L.Hair == 3) {
                p.Rect(hx, hy - 1, 8, 2, c.Hair);
                p.Rect(hx, hy - 3, 2, 2, c.Hair);
                p.Rect(hx + 3, hy - 4, 2, 3, c.Hair);
                p.Rect(hx + 6, hy - 3, 2, 2, c.Hair);
            } else {
                p.Rect(hx, hy - 1, 8, 3, c.Hair);
                p.Rect(hx, hy + 1, 1, 3, c.Hair);
            }
            int ex = x + 1 + lean, ey = hy + 3;
            if (fr.Blink || L.Eyes == 2) {
                p.Rect(ex, ey + 1, 2, 1, Pal.Ink);
            } else if (L.Eyes == 1) {
                p.Rect(ex, ey + 1, 1, 1, Pal.Ink);
                p.Rect(ex + 1, ey, 1, 1, Pal.Ink);
            } else {
                p.Rect(ex, ey, 1, 2, Pal.Ink);
            }
            if (L.Accessory == 2) {
                p.Rect(hx + 1, ey, 7, 1, Pal.Ink);
            }
            if (L.Accessory == 3) {
                p.Rect(ex + 1, ey + 2, 2, 1, Pal.Hex("#ff8aa8"));
            }
            // 모자
            switch (L.Hat) {
                case 1:
                    p.Rect(hx, hy - 3, 8, 3, red);
                    p.Rect(hx, hy - 1, 8, 1, Pal.Hex("#b0273a"));
                    p.Rect(hx + 3, hy - 4, 2, 1, Pal.White);
                    break;
                case 2:
                    p.Rect(hx - 2, hy - 1, 12, 1, Pal.Hex("#e0c070"));
                    p.Rect(hx + 1, hy - 3, 6, 2, Pal.Hex("#e0c070"));
                    p.Rect(hx + 1, hy - 2, 6, 1, Pal.Hex("#c94a4a"));
                    break;
                case 3:
                    p.Rect(hx + 4, hy - 4, 1, 3, Pal.Hex("#3c9a4c"));
                    p.Rect(hx + 1, hy - 5, 3, 2, Pal.Hex("#7bd36a"));
                    p.Rect(hx + 5, hy - 6, 3, 2, Pal.Hex("#7bd36a"));
                    break;
                case 4:
                    p.Rect(hx + 1, hy - 3, 6, 2, Pal.Gold);
                    p.Rect(hx + 1, hy - 4, 1, 1, Pal.Gold);
                    p.Rect(hx + 3, hy - 5, 2, 2, Pal.Gold);
                    p.Rect(hx + 6, hy - 4, 1, 1, Pal.Gold);
                    p.Rect(hx + 3, hy - 3, 2, 1, red);
                    break;
            }
            // 팔
            if (fr.ArmForward) {
                p.Rect(x + 3 + lean, yz - 4 + bob, 3, 2, c.Skin);
            } else {
                p.Rect(x + 4 + lean, yz - 3 + bob + fr.Arm, 2, 4, c.Skin);
            }
            return p.ToSprite(Pivot);
        }

        private static Sprite DrawRoll(Colors c, int f) {
            var p = new PixelCanvas(W, H);
            int[] ox = { 0, 1, 0, -1 };
            int[] oy = { -1, 0, 1, 0 };
            p.Rect(CX - 5, BaseY - 6, 10, 10, c.Top);
            p.Rect(CX - 4 + ox[f] * 2, BaseY - 3 + oy[f] * 2, 5, 4, c.Skin);
            p.Rect(CX - 3 - ox[f] * 2, BaseY - 2 - oy[f] * 2, 4, 3, c.Hair);
            return p.ToSprite(Pivot);
        }

        private static Sprite DrawDown(Colors c) {
            var p = new PixelCanvas(W, H);
            p.Rect(CX - 7, BaseY + 1, 14, 5, c.Top);
            p.Rect(CX - 11, BaseY, 5, 6, c.Skin);
            p.Rect(CX - 11, BaseY - 1, 5, 2, c.Hair);
            return p.ToSprite(Pivot);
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
            } else {
                p.Rect(3, 2, 1, 7, Pal.Hex("#e6eef8"));
                p.Rect(2, 8, 3, 1, Pal.Hex("#8a5a2b"));
            }
            return p.ToSprite(new Vector2(0.5f, 0.15f));
        }
    }
}
