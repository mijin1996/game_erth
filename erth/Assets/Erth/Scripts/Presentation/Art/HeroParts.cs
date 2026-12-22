using UnityEngine;

namespace Erth.Art {
    /// <summary>
    /// 주인공 부품 그림 (Resources/Art/hero/*.png). 한 장 = 가로 15칸(동작) × 세로 2줄(위: 옆모습, 아래: 앞모습), 칸 24×32.
    /// 파일이 있으면 파일을 쓰고, 없을 때만 아래 코드로 그린다 (굽기 원본).
    /// </summary>
    public static class HeroParts {
        public const string Folder = SpriteStore.Folder + "/hero";
        public const int CellWidth = 24;
        public const int CellHeight = 32;
        public const int Columns = 15;
        public const string Body = "body";   // 구르기 4칸
        public const int BodyColumns = 4;

        // 게임이 고른 색으로 바꿔 칠하는 자리 (기본 외형의 색이라 파일만 열어도 주인공처럼 보인다)
        public static readonly Color32 SkinMark = Pal.Hex("#f6d3b3");
        public static readonly Color32 HairMark = Pal.Hex("#3a2a1a");
        public static readonly Color32 TopMark = Pal.Hex("#1f6fd1");
        public static readonly Color32 PantsMark = Pal.Hex("#2b3550");
        // 치마 주름: 바지색보다 살짝 어둡게 칠해지는 표시 (색 한 단계 차이로 구분)
        public static readonly Color32 PantsFoldMark = Pal.Hex("#2b3551");

        private const int CX = 12;
        private const int BaseY = 25;

        public static readonly string[] Names = {
            "legs_0", "legs_1", "legs_2", "torso_0", "torso_1", "torso_2", "shade_0", "shade_1", "shade_2",
            "head", "hair_0", "hair_1", "hair_2", "hair_3", "hairback_1", "hairback_2", "eyes_0", "eyes_1", "eyes_2",
            "acc_1", "acc_2", "acc_3", "hat_1", "hat_2", "hat_3", "hat_4", "arm", Body
        };

        private struct Frame {
            public int Bob, LegA, LegB, Arm, Lean;
            public bool Jump, Blink, ArmForward;
        }

        // 칸 순서: 서기2 · 걷기4 · 달리기4 · 점프 · 공격 · 기쁨2 · 눈 깜빡
        private static Frame FrameAt(int column, bool front) {
            int[] walk = { 0, 2, 0, -2 };
            int[] arm = { 0, -1, 0, 1 };
            if (column < 2) {
                return new Frame { Bob = column };
            }
            if (column < 10) {
                int i = (column - 2) % 4;
                return new Frame { LegA = walk[i], LegB = -walk[i], Arm = arm[i], Bob = i % 2, Lean = column >= 6 && !front ? 1 : 0 };
            }
            switch (column) {
                case 10: return new Frame { LegA = -1, LegB = 1, Arm = -2, Jump = true };
                case 11: return new Frame { Lean = front ? 0 : 1, ArmForward = !front };
                case 12: return new Frame { Arm = -4 };
                case 13: return new Frame { Arm = -4, Bob = -2 };
                default: return new Frame { Blink = true };
            }
        }

        public static Color32[] Load(string name) {
            var size = SheetSize(name);
            if (SpriteStore.PreferFiles) {
                var file = Resources.Load<Texture2D>(Folder + "/" + name);
                if (file != null && file.isReadable && file.width == size.x && file.height == size.y) {
                    return file.GetPixels32();
                }
                if (file != null) {
                    Debug.LogWarning($"[erth] {name}.png 는 {size.x}×{size.y} 에 Read/Write 가 켜져 있어야 해요. 기본 그림을 씁니다.");
                }
            }
            return Draw(name).Pixels;
        }

        public static Vector2Int SheetSize(string name) {
            return name == Body ? new Vector2Int(CellWidth * BodyColumns, CellHeight) : new Vector2Int(CellWidth * Columns, CellHeight * 2);
        }

        public static PixelCanvas Draw(string name) {
            var size = SheetSize(name);
            var sheet = new PixelCanvas(size.x, size.y) { Straight = true };
            if (name == Body) {
                for (int i = 0; i < BodyColumns; i++) {
                    Blit(sheet, i * CellWidth, 0, DrawBody(i));
                }
                return sheet;
            }
            int cut = name.LastIndexOf('_');
            string part = cut < 0 ? name : name.Substring(0, cut);
            int style = cut < 0 ? 0 : int.Parse(name.Substring(cut + 1));
            for (int row = 0; row < 2; row++) {
                bool front = row == 1;
                for (int column = 0; column < Columns; column++) {
                    var cell = new PixelCanvas(CellWidth, CellHeight) { Straight = true };
                    DrawPart(cell, part, style, FrameAt(column, front), front);
                    Blit(sheet, column * CellWidth, row * CellHeight, cell);
                }
            }
            return sheet;
        }

        private static void Blit(PixelCanvas sheet, int ox, int oy, PixelCanvas cell) {
            for (int y = 0; y < cell.Height; y++) {
                for (int x = 0; x < cell.Width; x++) {
                    var c = cell.Pixels[(cell.Height - 1 - y) * cell.Width + x];
                    if (c.a > 0) {
                        sheet.Rect(ox + x, oy + y, 1, 1, c);
                    }
                }
            }
        }

        private static void DrawPart(PixelCanvas p, string part, int style, Frame fr, bool front) {
            int x = CX, yz = BaseY;
            int bob = fr.Bob, lean = fr.Lean;
            int bx = x - 4 + lean, by = yz - 5 + bob;   // 몸통
            int hx = x - 4 + lean, hy = yz - 12 + bob;  // 머리
            int ex = x + 1 + lean, ey = hy + 3;         // 옆모습 눈
            var red = Pal.Hex("#e8432f");
            var white = new Color32(255, 255, 255, 140);
            switch (part) {
                case "legs":
                    if (front) {
                        DrawFrontLegs(p, style, fr);
                    } else {
                        DrawSideLegs(p, style, fr);
                    }
                    break;
                case "torso":
                    if (style == 2) {
                        p.Rect(bx, by, 8, 7, Pal.Hex("#e9e2d0"));
                        p.Rect(bx + 1, by + 2, 6, 5, TopMark);
                        p.Rect(bx + 1, by, 1, 2, TopMark);
                        p.Rect(bx + 6, by, 1, 2, TopMark);
                        p.Rect(bx + 2, by + 3, 1, 1, Pal.Gold);
                        if (front) {
                            p.Rect(bx + 5, by + 3, 1, 1, Pal.Gold);
                        }
                    } else {
                        p.Rect(bx, by, 8, 7, TopMark);
                        if (style == 1 && !front) {
                            p.Rect(bx, by - 2, 2, 3, TopMark);
                        }
                    }
                    break;
                case "shade":
                    if (style == 1) {
                        if (front) {
                            p.Rect(bx + 2, by + 2, 1, 2, white);
                            p.Rect(bx + 5, by + 2, 1, 2, white);
                        } else {
                            p.Rect(bx + 3, by + 1, 1, 2, white);
                        }
                    }
                    p.Rect(bx, by + 4, 8, 1, new Color32(0, 0, 0, 64));
                    break;
                case "head":
                    p.Rect(hx, hy, 8, 7, SkinMark);
                    break;
                case "hairback":
                    if (style == 1) {
                        p.Rect(hx - 1, hy - 1, 10, 9, HairMark);
                    } else if (front) {
                        p.Rect(hx + 8, hy + 1, 2, 5, HairMark);
                    } else {
                        p.Rect(hx - 2, hy + 1, 2, 4, HairMark);
                    }
                    break;
                case "hair":
                    // 앞모습 옆머리는 눈 위까지만 (눈이 머리색에 묻히지 않게)
                    DrawHairTop(p, style, hx, hy, front ? 2 : 3);
                    if (front) {
                        p.Rect(hx + 7, hy + 1, 1, 2, HairMark);
                    }
                    break;
                case "eyes":
                    if (front) {
                        DrawFrontEyes(p, style, fr.Blink, hx, hy);
                    } else if (fr.Blink || style == 2) {
                        p.Rect(ex, ey + 1, 2, 1, Pal.Ink);
                    } else {
                        if (style == 1) {
                            DrawSmileEye(p, ex, ey);
                        } else {
                            p.Rect(ex, ey, 1, 2, Pal.Ink);
                        }
                    }
                    break;
                case "acc":
                    if (style == 1 && front) {
                        p.Rect(bx, by + 1, 8, 2, red);
                        p.Rect(bx + 1, by + 3, 2, 3, red);
                    } else if (style == 1) {
                        p.Rect(bx, by - 1, 8, 2, red);
                        p.Rect(bx, by + 1, 2, 3, red);
                    } else if (style == 2) {
                        p.Rect(hx + 1, ey, front ? 6 : 7, 1, Pal.Ink);
                    } else {
                        var blush = Pal.Hex("#ff8aa8");
                        if (front) {
                            p.Rect(hx + 1, ey + 2, 1, 1, blush);
                            p.Rect(hx + 6, ey + 2, 1, 1, blush);
                        } else {
                            p.Rect(ex + 1, ey + 2, 2, 1, blush);
                        }
                    }
                    break;
                case "hat":
                    DrawHat(p, style, hx, hy);
                    break;
                case "arm":
                    DrawArm(p, fr, front);
                    break;
            }
        }

        private static void DrawSideLegs(PixelCanvas p, int style, Frame fr) {
            int x = CX, yz = BaseY;
            int legL = x - 3 + fr.LegA, legR = x + 1 + fr.LegB, ly = yz + 1 + (fr.Jump ? -1 : 0);
            if (style == 2) {
                // 치마: 몸통 아래로 두 줄이 보이고 아랫단이 한 칸씩 퍼진다
                p.Rect(legL, yz + 4, 2, 1, SkinMark);
                p.Rect(legR, yz + 4, 2, 1, SkinMark);
                DrawSkirt(p);
            } else if (style == 1) {
                // 반바지: 무릎 위까지 바지 세 줄, 맨다리는 한 줄만
                p.Rect(legL, ly, 2, 3, PantsMark);
                p.Rect(legR, yz + 1, 2, 3, PantsMark);
                p.Rect(legL, ly + 3, 2, 2, SkinMark);
                p.Rect(legR, yz + 4, 2, 1, SkinMark);
            } else {
                p.Rect(legL, ly, 2, 5, PantsMark);
                p.Rect(legR, yz + 1, 2, 5, PantsMark);
            }
            var shoe = Pal.Hex("#2a1f18");
            p.Rect(legL, yz + 5, 2, 1, shoe);
            p.Rect(legR, yz + 5, 2, 1, shoe);
        }

        // 앞모습 걷기는 다리를 옆으로 벌리지 않고 번갈아 든다
        private static void DrawFrontLegs(PixelCanvas p, int style, Frame fr) {
            int x = CX, yz = BaseY;
            var shoe = Pal.Hex("#2a1f18");
            int liftL = fr.Jump || fr.LegA > 0 ? 1 : 0, liftR = fr.Jump || fr.LegB > 0 ? 1 : 0;
            foreach (var (leg, lift) in new[] { (x - 3, liftL), (x + 1, liftR) }) {
                if (style == 2) {
                    p.Rect(leg, yz + 4 - lift, 2, 1, SkinMark);
                } else if (style == 1) {
                    p.Rect(leg, yz + 1 - lift, 2, 3, PantsMark);
                    p.Rect(leg, yz + 4 - lift, 2, 1, SkinMark);
                } else {
                    p.Rect(leg, yz + 1 - lift, 2, 4, PantsMark);
                }
                p.Rect(leg, yz + 5 - lift, 2, 1, shoe);
            }
            if (style == 2) {
                DrawSkirt(p);
            }
        }

        // 치마 (앞 · 옆 같은 모양): 바지색 10칸 폭 네 줄에 세로 주름. 몸통이 윗부분을 덮는다
        private static void DrawSkirt(PixelCanvas p) {
            p.Rect(CX - 5, BaseY, 10, 4, PantsMark);
            for (int dx = -3; dx <= 3; dx += 3) {
                p.Rect(CX + dx, BaseY, 1, 4, PantsFoldMark);
            }
        }

        private static void DrawArm(PixelCanvas p, Frame fr, bool front) {
            int x = CX, yz = BaseY;
            int bob = fr.Bob, lean = fr.Lean;
            if (front) {
                int swing = fr.Arm > -2 ? fr.Arm : 0;
                int raise = fr.Arm <= -2 ? fr.Arm : 0;
                p.Rect(x - 6, yz - 3 + bob + raise + swing, 2, 4, SkinMark);
                p.Rect(x + 4, yz - 3 + bob + raise - swing, 2, 4, SkinMark);
            } else if (fr.ArmForward) {
                p.Rect(x + 3 + lean, yz - 4 + bob, 3, 2, SkinMark);
            } else if (fr.Arm <= -2) {
                p.Rect(x + 4 + lean, yz - 3 + bob + fr.Arm, 2, 4, SkinMark);
            } else {
                // 소매는 윗옷과 같은 색이라 손만 보인다. 걸을 때는 앞뒤로 흔든다
                p.Rect(x + 1 + lean + fr.Arm, yz - 2 + bob, 2, 2, SkinMark);
            }
        }

        private static void DrawFrontEyes(PixelCanvas p, int style, bool blink, int hx, int hy) {
            int left = hx + 2, right = hx + 5, ey = hy + 3;
            if (blink || style == 2) {
                // 졸림 (눈 깜빡임과 같은 가로선): 다른 눈의 아랫줄 기준
                p.Rect(left - 1, ey + 1, 2, 1, Pal.Ink);
                p.Rect(right, ey + 1, 2, 1, Pal.Ink);
            } else if (style == 1) {
                // 웃음: 위로 둥근 ^
                DrawSmileEye(p, left - 1, ey);
                DrawSmileEye(p, right + 1, ey);
            } else {
                // 동글: 세로로 긴 눈 (기본)
                p.Rect(left, ey, 1, 2, Pal.Ink);
                p.Rect(right, ey, 1, 2, Pal.Ink);
            }
        }

        // 위로 둥근 ^ 모양 (맨 아랫줄이 y + 1)
        private static void DrawSmileEye(PixelCanvas p, int x, int y) {
            p.Rect(x - 1, y + 1, 1, 1, Pal.Ink);
            p.Rect(x, y, 1, 1, Pal.Ink);
            p.Rect(x + 1, y + 1, 1, 1, Pal.Ink);
        }

        private static void DrawHairTop(PixelCanvas p, int style, int hx, int hy, int sideRows) {
            if (style == 3) {
                p.Rect(hx, hy - 1, 8, 2, HairMark);
                p.Rect(hx, hy - 3, 2, 2, HairMark);
                p.Rect(hx + 3, hy - 4, 2, 3, HairMark);
                p.Rect(hx + 6, hy - 3, 2, 2, HairMark);
            } else {
                p.Rect(hx, hy - 1, 8, 3, HairMark);
                p.Rect(hx, hy + 1, 1, sideRows, HairMark);
            }
        }

        private static void DrawHat(PixelCanvas p, int hat, int hx, int hy) {
            var red = Pal.Hex("#e8432f");
            switch (hat) {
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
        }

        private static PixelCanvas DrawBody(int column) {
            var p = new PixelCanvas(CellWidth, CellHeight);
            int[] ox = { 0, 1, 0, -1 };
            int[] oy = { -1, 0, 1, 0 };
            p.Rect(CX - 5, BaseY - 6, 10, 10, TopMark);
            p.Rect(CX - 4 + ox[column] * 2, BaseY - 3 + oy[column] * 2, 5, 4, SkinMark);
            p.Rect(CX - 3 - ox[column] * 2, BaseY - 2 - oy[column] * 2, 4, 3, HairMark);
            return p;
        }
    }
}
