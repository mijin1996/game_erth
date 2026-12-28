# 보관용 — 새 톤(갈색 1px 외곽선 + 파스텔) 시험 그림 코드. 게임에는 쓰지 않는다 (사용자 결정으로 되돌림, 커밋 7d11d4b · 3d4669f).
"""마을 건물 그림(b_*.png)을 도트로 그린다. 새 톤: 따뜻한 갈색 1px 외곽선 + 파스텔. 레벨마다 눈에 띄게 달라진다.
쓰기: python Tools/draw_buildings.py  (Assets/Erth/Resources/Art 에 덮어쓴다. b_spring_moon 은 건드리지 않는다)
좌표는 그림 왼쪽 위가 (0,0). 2칸 건물은 32x40(아래 32줄이 자리, 위 8줄은 지붕 삐죽), 1칸은 16x24.
"""
import os
import sys
from PIL import Image

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out")   # 보관용: 게임 그림 폴더를 덮어쓰지 않는다
if len(sys.argv) > 1:
    OUT = sys.argv[1]

GOLD = "#ffd23f"


class Canvas:
    def __init__(self, w, h):
        self.im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        self.w, self.h = w, h

    def px(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.im.putpixel((x, y), _rgba(c))

    def r(self, x, y, w, h, c):
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                self.px(xx, yy, c)

    def disc(self, cx, cy, rad, c):
        for yy in range(int(cy - rad) - 1, int(cy + rad) + 2):
            for xx in range(int(cx - rad) - 1, int(cx + rad) + 2):
                if (xx - cx) ** 2 + (yy - cy) ** 2 <= rad * rad + 0.5:
                    self.px(xx, yy, c)

    def ell(self, cx, cy, rx, ry, c):
        for yy in range(int(cy - ry) - 1, int(cy + ry) + 2):
            for xx in range(int(cx - rx) - 1, int(cx + rx) + 2):
                if ((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2 <= 1.0:
                    self.px(xx, yy, c)

    def pts(self, c, *xy):
        for x, y in xy:
            self.px(x, y, c)

    def pips(self, lv):
        for i in range(lv):
            self.r(2 + i * 4, 36, 3, 3, GOLD)

    def save(self, name):
        self.im.save(os.path.join(OUT, name + ".png"))


def _rgba(c):
    c = c.lstrip("#")
    return (int(c[0:2], 16), int(c[2:4], 16), int(c[4:6], 16), 255)


# ---------- 새 톤: 따뜻한 갈색 1px 외곽선 + 파스텔 (집 · 상점부터 적용) ----------
LINE = "#6b4f5e"
ROSE, ROSE_LT, ROSE_DK = "#ff9eb5", "#ffc8d6", "#f27d9c"
CREAM, CREAM_DK = "#fff1d6", "#f3dcb8"
SKY, LEAF, WOOD = "#bfe6ff", "#8fd694", "#b98a62"


def outline(p):
    """그려 둔 모양 둘레에 갈색 외곽선 한 줄 (위 · 아래 · 옆 이웃만, 모서리는 둥글게 남는다)."""
    src = p.im.copy()
    for y in range(p.h):
        for x in range(p.w):
            if src.getpixel((x, y))[3] != 0:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < p.w and 0 <= ny < p.h and src.getpixel((nx, ny))[3] != 0:
                    p.px(x, y, LINE)
                    break


def box(p, x, y, w, h, fill):
    """속을 채운 상자 + 안쪽 외곽선 (창 · 문 틀)."""
    p.r(x, y, w, h, LINE)
    p.r(x + 1, y + 1, w - 2, h - 2, fill)


def pips_small(p, lv, x=5, y=34):
    for i in range(lv):
        p.r(x + i * 3, y, 2, 2, GOLD)


# ---------- 집 ----------
def house(lv):
    p = Canvas(32, 40)
    p.r(3, 23, 26, 16, CREAM)                      # 벽
    p.r(3, 23, 26, 1, CREAM_DK)
    for i, y in enumerate(range(8, 21)):           # 박공 지붕 (한 줄에 양옆 한 칸씩 넓어짐)
        half = 2 + i
        p.r(16 - half, y, half * 2, 1, ROSE)
    p.r(1, 21, 30, 2, ROSE_LT)                     # 처마
    p.r(1, 22, 30, 1, LINE)                        # 처마 밑 선
    for x in range(6, 27, 5):                      # 기와 줄무늬
        p.r(x, 17, 2, 1, ROSE_DK)
    for x in range(4, 27, 5):
        p.r(x, 20, 2, 1, ROSE_DK)
    p.pts(ROSE_LT, (13, 10), (14, 10), (10, 13), (11, 13))
    if lv >= 2:
        p.r(22, 6, 5, 9, "#d9a98a")                # 굴뚝
        p.r(22, 6, 5, 2, ROSE_LT)
        p.r(24, 6, 1, 9, "#c58f70")
    if lv >= 3:
        box(p, 13, 13, 6, 6, "#ffe98a")            # 다락 창 (십자 창살)
        p.r(15, 14, 1, 4, LINE)
        p.r(14, 15, 4, 1, LINE)
    for wx in (5, 21):
        box(p, wx, 25, 7, 6, SKY)
        p.pts("#ffffff", (wx + 1, 26), (wx + 2, 26), (wx + 1, 27))
        p.r(wx - 1, 31, 9, 2, LEAF)                # 창 밑 화단
        p.r(wx - 1, 33, 9, 1, LINE)
        if lv >= 2:
            p.r(wx - 2, 25, 1, 6, ROSE)            # 덧창
            p.r(wx + 7, 25, 1, 6, ROSE)
        if lv >= 3:
            p.pts("#ff6b9a", (wx, 31), (wx + 3, 31), (wx + 6, 31))
            p.pts("#fff1d6", (wx + 1, 31), (wx + 5, 31))
    box(p, 12, 28, 8, 11, WOOD)                    # 문
    p.r(13, 29, 6, 1, "#d6ae86")
    p.px(17, 34, GOLD)
    p.r(11, 39, 10, 1, "#d9d2cf")                  # 문 앞 돌계단
    outline(p)
    if lv >= 3:
        p.r(23, 1, 3, 2, "#ffffff")                # 굴뚝 연기
        p.r(25, 0, 2, 1, "#e6e9ee")
    pips_small(p, lv)
    return p


# ---------- 상점 ----------
def shop(lv):
    p = Canvas(32, 40)
    inner = "#e9c9a5"
    p.r(3, 22, 26, 17, inner)                      # 안쪽 벽
    p.r(3, 22, 26, 2, "#d9b48c")
    p.r(3, 29, 26, 1, "#c99a72")                   # 선반 판
    for x, c in ((5, "#ff7a8a"), (8, "#7ec8ff"), (11, "#8fd694"), (20, "#c9a0ff"), (23, "#ff7a8a")):
        p.r(x, 26, 2, 3, c)                        # 선반 위 병
        p.px(x, 25, "#ffffff")
    if lv >= 2:
        for x, c in ((14, GOLD), (17, "#7ec8ff"), (26, "#8fd694")):
            p.r(x, 26, 2, 3, c)
            p.px(x, 25, "#ffffff")
    p.r(1, 21, 2, 18, WOOD)                        # 기둥
    p.r(29, 21, 2, 18, WOOD)
    for i in range(8):                             # 차양: 분홍 / 크림 줄무늬 + 물결 끝
        c = ROSE if i % 2 == 0 else CREAM
        p.r(i * 4, 13, 4, 7, c)
        p.r(i * 4 + 1, 20, 2, 2, c)
    p.r(0, 13, 32, 1, ROSE_LT)
    if lv >= 2:
        p.r(0, 12, 32, 1, ROSE_LT)
    p.r(2, 32, 28, 7, WOOD)                        # 판매대
    p.r(2, 32, 28, 2, "#d6ae86")
    p.r(2, 36, 28, 1, "#9a6f47")
    p.r(5, 29, 4, 4, "#ff7a8a")                    # 사과
    p.px(6, 29, "#ffc0c8")
    p.px(7, 28, "#5fbf6a")
    p.r(13, 30, 7, 3, "#f2c27a")                   # 빵
    p.r(14, 29, 5, 1, "#f8d9a0")
    p.r(23, 29, 4, 4, CREAM)                       # 꾸러미
    p.px(24, 29, ROSE)
    p.px(25, 29, ROSE)
    p.r(15, 9, 2, 4, WOOD)                         # 동전 간판 기둥
    p.disc(15.5, 6, 5, GOLD)
    p.r(15, 3, 1, 7, "#f2b81c")
    p.r(14, 5, 3, 1, "#f2b81c")
    if lv >= 3:
        p.r(1, 6, 1, 7, WOOD)                      # 모서리 깃발
        p.r(2, 6, 4, 3, ROSE)
        p.r(30, 6, 1, 7, WOOD)
        p.r(26, 6, 4, 3, ROSE)
    outline(p)
    if lv >= 3:
        p.pts("#ffffff", (21, 2), (9, 3), (24, 8))
    pips_small(p, lv)
    return p


# ---------- 새 톤 공통 색 ----------
STONE, STONE_DK, STONE_LT = "#ddd5cc", "#c4bab2", "#efe9e2"
SLATE, SLATE_LT = "#9aa3c7", "#b9c1e0"
DARK = "#6b5a66"
FIRE, FIRE_LT = "#ffb35c", "#ffe38a"
METAL, METAL_LT = "#8f93ab", "#c4c8da"
WATER, WATER_LT = "#7fd3ea", "#c8f0fa"
PURPLE, PURPLE_LT, PURPLE_DK = "#c9a0ff", "#e2cbff", "#a67ee0"
PINK = "#ff8fb0"
LEAF_DK = "#6fc27a"


def joints(p, x, y, w, h, c, step=4):
    for yy in range(y, y + h, step):
        p.r(x, yy, w, 1, c)


# ---------- 대장간 ----------
def smith(lv):
    p = Canvas(32, 40)
    p.r(3, 20, 26, 19, STONE)
    joints(p, 3, 23, 26, 16, STONE_DK)
    p.r(1, 14, 30, 6, SLATE)                        # 지붕
    p.r(5, 11, 22, 3, SLATE_LT)
    p.r(1, 19, 30, 1, LINE)
    p.r(22, 3, 6, 9, "#a49cb0")                     # 굴뚝
    p.r(21, 2, 8, 2, STONE_LT)
    p.r(23, 1, 2, 1, "#ffffff")
    box(p, 4, 24, 12, 15, DARK)                     # 화덕 입구
    p.r(4, 24, 12, 2, STONE_LT)
    p.r(7, 31, 6, 8, FIRE)
    p.r(8, 34, 4, 5, FIRE_LT)
    p.pts(FIRE, (9, 29), (7, 29)); p.pts(FIRE_LT, (11, 28))
    p.r(17, 33, 11, 3, METAL)                       # 모루
    p.r(26, 34, 3, 1, METAL)
    p.r(20, 36, 5, 2, "#7a7e96")
    p.r(18, 38, 9, 1, METAL)
    p.r(19, 33, 7, 1, METAL_LT)
    p.r(29, 27, 2, 11, "#b98a62")                   # 망치
    p.r(26, 24, 6, 4, METAL)
    p.r(26, 24, 6, 1, METAL_LT)
    if lv >= 2:
        p.pts(FIRE_LT, (24, 29), (26, 31), (17, 30), (20, 28))
        p.pts(FIRE, (22, 31), (19, 31))
    if lv >= 3:
        p.r(15, 20, 7, 8, "#8ec5ff")               # 방패
        p.r(16, 21, 5, 5, "#fff1d6")
        p.r(17, 22, 3, 3, "#8ec5ff")
        p.r(17, 28, 3, 1, "#8ec5ff")
    outline(p)
    pips_small(p, lv, y=35)
    return p


# ---------- 궁수탑 ----------
def tower(lv):
    p = Canvas(32, 40)
    if lv >= 3:
        p.r(5, 28, 6, 11, STONE_DK)
        p.r(21, 28, 6, 11, STONE_DK)
    p.r(9, 15, 14, 24, STONE)
    joints(p, 9, 18, 14, 21, STONE_DK)
    for y in range(20, 39, 4):
        p.r(12, y, 1, 3, STONE_DK)
        p.r(19, y, 1, 3, STONE_DK)
    p.r(5, 12, 22, 4, "#d6ae86")                    # 전망대 마루
    p.r(5, 15, 22, 1, "#b98a62")
    for x in (5, 11, 17, 23):                       # 성가퀴
        p.r(x, 8, 4, 4, STONE)
        p.r(x, 8, 4, 1, STONE_LT)
    box(p, 13, 19, 5, 8, DARK)                      # 활 틈
    p.px(15, 22, FIRE_LT)
    if lv >= 2:
        p.r(11, 28, 2, 5, DARK)
        p.r(19, 28, 2, 5, DARK)
        p.r(7, 18, 2, 3, FIRE)
        p.px(7, 17, FIRE_LT)
        p.r(7, 21, 2, 4, "#b98a62")
    box(p, 12, 30, 8, 9, WOOD)                      # 문
    p.px(17, 35, GOLD)
    p.r(12, 5, 3, 3, "#ffdccb")                     # 병사 머리 + 활
    p.r(12, 4, 3, 1, "#7a5545")
    p.r(21, 4, 1, 6, "#b98a62")
    p.pts("#b98a62", (20, 5), (20, 8))
    p.r(15, 1, 1, 7, "#b98a62")                     # 깃발
    p.r(16, 1, 6, 4, "#8ec5ff")
    if lv >= 2:
        p.r(17, 2, 2, 2, "#ffffff")
    if lv >= 3:
        p.r(6, 3, 1, 6, "#b98a62")
        p.r(7, 3, 5, 3, ROSE)
        p.r(5, 12, 22, 1, GOLD)
    outline(p)
    pips_small(p, lv, x=11, y=36)
    return p


# ---------- 치유의 샘 ----------
def spring(lv):
    p = Canvas(32, 40)
    p.ell(16, 31, 15, 8, STONE_DK)
    p.ell(16, 29, 15, 7, STONE)
    p.ell(16, 31, 12, 6, WATER)
    p.ell(16, 30, 12, 5, WATER_LT)
    p.r(10, 29, 4, 1, "#ffffff")
    p.r(18, 32, 5, 1, "#ffffff")
    p.r(13, 34, 3, 1, WATER)
    for x, y in ((4, 29), (27, 30), (9, 37), (23, 37)):
        p.r(x, y, 3, 2, LEAF)
    heart = ["01100110", "11111111", "11111111", "01111110", "00111100", "00011000"]
    hy = 11 if lv < 3 else 9
    for j, row in enumerate(heart):
        for i, ch in enumerate(row):
            if ch == "1":
                p.px(12 + i, hy + j, PINK)
    p.pts("#ffd0de", (13, hy + 1), (14, hy + 1))
    if lv >= 2:
        for x, y, c in ((2, 26, PINK), (28, 27, "#ffffff"), (5, 36, GOLD), (26, 36, PINK)):
            p.r(x, y, 2, 2, c)
    if lv >= 3:
        for x in (1, 27):
            p.r(x, 16, 4, 15, STONE)
            p.r(x, 14, 4, 2, STONE_LT)
            p.r(x + 1, 11, 2, 3, WATER_LT)
    outline(p)
    p.pts("#ffffff", (8, 14), (24, 12), (20, 18), (11, 20))
    pips_small(p, lv, x=13, y=34)
    return p


# ---------- 마법 서재 ----------
def library(lv):
    p = Canvas(32, 40)
    p.r(4, 21, 24, 18, "#e8def5")                   # 벽
    p.r(2, 16, 28, 5, PURPLE)
    p.r(2, 20, 28, 1, PURPLE_DK)
    p.r(6, 11, 20, 5, PURPLE_LT)
    p.r(10, 7, 12, 4, PURPLE)
    p.r(13, 5, 6, 2, PURPLE_LT)
    star = ["001100", "001100", "111111", "011110", "110011"]
    for j, row in enumerate(star):
        for i, ch in enumerate(row):
            if ch == "1":
                p.px(13 + i, 1 + j, GOLD)
    cols = ["#ff8a9a", "#8ec5ff", GOLD, LEAF, "#ffb3d9", "#ff8a9a", "#8ec5ff"]
    for wx in (5, 21):                              # 책장이 보이는 창
        box(p, wx - 1, 23, 9, 10, DARK)
        for i in range(7):
            p.r(wx + i, 24, 1, 3, cols[i])
            p.r(wx + i, 29, 1, 3, cols[(i + 3) % 7])
        p.r(wx, 28, 7, 1, "#b98a62")
    box(p, 12, 29, 8, 10, "#8a6fb0")                # 문
    p.px(17, 35, GOLD)
    p.r(12, 17, 4, 3, "#fff1d6")                    # 펼친 책 간판
    p.r(16, 17, 4, 3, "#f3e6c8")
    p.r(15, 17, 2, 3, "#b98a62")
    if lv >= 2:
        p.pts(FIRE_LT, (3, 10), (28, 9), (1, 24), (30, 27))
    if lv >= 3:
        p.r(24, 2, 5, 4, "#fff1d6")
        p.r(26, 2, 1, 4, "#b98a62")
        p.r(24, 6, 5, 1, PURPLE)
        p.pts(FIRE_LT, (22, 1), (30, 6), (5, 4), (9, 2))
        p.r(2, 15, 28, 1, GOLD)
    outline(p)
    pips_small(p, lv, x=4, y=35)
    return p


# ---------- 제재소 ----------
def mill(lv):
    import math
    p = Canvas(32, 40)
    p.r(5, 20, 22, 19, "#e9cfa8")                   # 안쪽
    p.r(3, 20, 2, 19, WOOD)                         # 기둥
    p.r(27, 20, 2, 19, WOOD)
    p.r(1, 14, 30, 6, "#d6ae86")                    # 지붕
    p.r(4, 11, 24, 3, "#e6c29c")
    p.r(1, 19, 30, 1, LINE)
    for x in range(3, 30, 5):
        p.r(x, 16, 1, 3, "#c4976e")
    cx, cy = 20, 27                                 # 둥근 톱날
    p.disc(cx, cy, 7, METAL_LT)
    for k in range(12):
        a = k * math.pi / 6
        p.px(int(round(cx + 8 * math.cos(a))), int(round(cy + 8 * math.sin(a))), METAL)
    p.disc(cx, cy, 5, "#dfe2ee")
    p.disc(cx, cy, 2, METAL)
    p.px(cx, cy, DARK)
    p.pts("#ffffff", (17, 22), (18, 22))
    p.r(12, 34, 16, 4, "#d6ae86")                   # 작업대
    p.r(12, 34, 16, 1, "#efd0a8")
    p.r(13, 38, 2, 1, WOOD)
    p.r(25, 38, 2, 1, WOOD)
    logs = [(6, 36), (11, 36), (8, 31)]
    if lv >= 3:
        logs += [(13, 31)]
    for (lx, ly) in logs:
        p.disc(lx, ly, 3, "#b98a62")
        p.disc(lx, ly, 2, "#f2cf9a")
        p.disc(lx, ly, 0.5, "#d9a86c")
    p.pts("#fff1d6", (15, 33), (18, 33), (23, 33), (26, 33))
    if lv >= 2:
        p.r(21, 35, 8, 4, "#f2cf9a")
        p.r(21, 36, 8, 1, "#d9a86c")
        p.r(21, 38, 8, 1, "#d9a86c")
    if lv >= 3:
        p.r(15, 2, 1, 9, WOOD)
        p.r(16, 2, 6, 4, ROSE)
        p.r(3, 12, 26, 1, GOLD)
    outline(p)
    pips_small(p, lv, x=3, y=24)
    return p


# ---------- 채석장 ----------
def quarry(lv):
    p = Canvas(32, 40)
    rock, dark = "#cfc7c0", "#b8aea6"
    p.r(12, 10, 9, 5, STONE_LT)
    p.r(8, 14, 17, 5, STONE_LT)
    p.r(4, 18, 24, 6, "#e0d9d2")
    p.r(1, 23, 30, 16, rock)
    p.r(22, 18, 6, 6, dark)
    p.r(20, 23, 11, 16, dark)
    p.r(12, 10, 9, 1, "#ffffff")
    p.pts("#b0a69e", (9, 21), (15, 18), (6, 28), (18, 26))
    box(p, 10, 26, 12, 13, DARK)                    # 갱도 입구
    p.r(10, 26, 12, 2, WOOD)
    p.r(10, 27, 2, 12, WOOD)
    p.r(20, 27, 2, 12, WOOD)
    p.r(4, 30, 2, 9, "#b98a62")                     # 곡괭이
    p.pts(METAL, (1, 31), (2, 30), (3, 29), (4, 29), (5, 29), (6, 29), (7, 30), (8, 31))
    p.pts(METAL_LT, (2, 30), (3, 29), (4, 29))
    p.r(23, 34, 8, 5, "#ece6e0")                    # 돌덩이
    p.r(23, 34, 8, 1, "#ffffff")
    p.r(25, 30, 5, 4, "#e0d9d2")
    if lv >= 2:
        p.pts(FIRE_LT, (7, 22), (16, 15), (26, 26), (6, 33))
        p.r(23, 24, 7, 4, "#b98a62")
        p.pts(FIRE_LT, (24, 23), (26, 22), (28, 23))
        p.disc(24, 28, 1.2, DARK)
        p.disc(28, 28, 1.2, DARK)
    if lv >= 3:
        p.pts("#ffffff", (7, 21), (16, 14), (26, 25))
        p.r(14, 6, 5, 4, STONE_LT)
        p.r(15, 3, 3, 3, "#ffffff")
        p.pts(GOLD, (16, 4), (17, 5))
        p.r(13, 22, 6, 1, GOLD)
    outline(p)
    pips_small(p, lv, x=2, y=35)
    return p


# ---------- 분수 ----------
def fountain(lv):
    p = Canvas(32, 40)
    p.r(2, 29, 28, 10, STONE_DK)
    p.r(2, 29, 28, 2, STONE)
    p.r(5, 31, 22, 6, WATER)
    p.r(6, 32, 20, 1, WATER_LT)
    p.r(13, 18, 6, 12, STONE)
    p.r(13, 18, 2, 12, STONE_LT)
    p.r(9, 18, 14, 3, STONE_DK)
    p.r(10, 17, 12, 1, WATER)
    p.r(15, 8, 2, 9, WATER_LT)
    p.r(15, 6, 2, 2, "#ffffff")
    p.pts(WATER, (12, 12), (11, 14), (12, 16), (19, 12), (20, 14), (19, 16), (13, 10), (18, 10))
    outline(p)
    p.pts("#ffffff", (10, 16), (21, 16), (8, 33), (24, 35), (16, 35))
    pips_small(p, lv, x=13, y=36)
    return p


# ---------- 밭 (1칸, 아래 자리 기준 위쪽 16줄 안) ----------
def field(lv):
    p = Canvas(32, 40)
    p.r(1, 10, 14, 14, "#c99a72")
    p.r(1, 10, 14, 1, "#e0b890")
    for y in (13, 17, 21):
        p.r(2, y, 12, 1, "#a87a56")
    for y in (12, 16, 20):
        for x in (3, 7, 11):
            p.r(x, y, 2, 2, LEAF_DK)
            p.px(x, y, LEAF)
    outline(p)
    return p


# ---------- 1칸 꾸미기 ----------
def flower():
    p = Canvas(16, 24)
    p.r(2, 18, 12, 4, LEAF)
    p.r(3, 17, 3, 1, LEAF)
    p.r(9, 17, 4, 1, LEAF)
    for x, y, c in ((3, 14, PINK), (7, 12, GOLD), (11, 15, PURPLE), (5, 16, "#ffffff")):
        p.r(x, y, 2, 2, c)
        p.px(x, y + 2, LEAF_DK)
        p.px(x + 1, y + 2, LEAF_DK)
    p.px(8, 14, FIRE)
    outline(p)
    return p


def lamp():
    p = Canvas(16, 24)
    p.r(7, 13, 2, 10, METAL)
    p.r(5, 21, 6, 2, METAL)
    p.r(5, 8, 6, 2, METAL)
    p.r(6, 10, 4, 4, GOLD)
    p.r(7, 11, 2, 2, "#fff6c8")
    p.r(6, 14, 4, 1, METAL)
    p.r(7, 6, 2, 2, METAL)
    outline(p)
    return p


def flag():
    p = Canvas(16, 24)
    p.r(4, 5, 2, 17, "#b98a62")
    p.r(2, 21, 6, 2, STONE_DK)
    p.r(3, 3, 4, 3, GOLD)
    p.r(6, 5, 8, 4, ROSE)
    p.r(6, 9, 6, 3, "#fff1d6")
    outline(p)
    return p


def fence():
    p = Canvas(16, 24)
    p.r(0, 16, 16, 2, "#e6c29c")
    p.r(0, 20, 16, 2, "#e6c29c")
    for x in (1, 5, 9, 13):
        p.r(x, 14, 2, 9, "#d6ae86")
        p.px(x, 13, "#d6ae86")
        p.px(x, 14, "#efd0a8")
    outline(p)
    return p


def main():
    os.makedirs(OUT, exist_ok=True)
    for name, fn in (("house", house), ("shop", shop), ("smith", smith), ("tower", tower), ("spring", spring),
                     ("library", library), ("mill", mill), ("quarry", quarry)):
        for lv in (1, 2, 3):
            fn(lv).save("b_%s_%d" % (name, lv))
    fountain(1).save("b_fountain_1")
    field(1).save("b_field_1")
    flower().save("b_flower_1")
    lamp().save("b_lamp_1")
    flag().save("b_flag_1")
    fence().save("b_fence_1")


if __name__ == "__main__":
    main()
