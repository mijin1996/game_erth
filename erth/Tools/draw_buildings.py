"""마을 건물 그림(b_*.png)을 도트로 그린다. 집 · 상점은 새 톤(갈색 1px 외곽선 + 파스텔), 나머지는 외곽선 없는 평면 색. 레벨마다 눈에 띄게 달라진다.
쓰기: python Tools/draw_buildings.py  (Assets/Erth/Resources/Art 에 덮어쓴다. b_spring_moon 은 건드리지 않는다)
좌표는 그림 왼쪽 위가 (0,0). 2칸 건물은 32x40(아래 32줄이 자리, 위 8줄은 지붕 삐죽), 1칸은 16x24.
"""
import os
import sys
from PIL import Image

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Erth", "Resources", "Art")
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


# ---------- 대장간 ----------
def smith(lv):
    p = Canvas(32, 40)
    stone, slate = "#7d7a74", "#4a4d55"
    p.r(3, 20, 26, 19, stone)
    for y in range(22, 39, 4):                      # 돌벽 줄눈
        p.r(3, y, 26, 1, "#6a6761")
    p.r(1, 14, 30, 6, slate)
    p.r(5, 11, 22, 3, "#5a5d66")
    # 굴뚝 + 연기
    p.r(22, 2, 6, 10, "#3d3d42")
    p.r(21, 1, 8, 2, "#55585f")
    p.r(23, 0 if lv < 3 else 0, 2, 1, "#9aa0a8")
    # 화덕 구멍
    p.r(5, 25, 10, 14, "#2a2420")
    p.r(4, 24, 12, 2, "#9aa3ad")                   # 돌 아치
    p.r(7, 31, 6, 8, "#ff8a2a")
    p.r(8, 34, 4, 5, GOLD)
    p.px(9, 29, "#ff8a2a")
    p.px(11, 28, GOLD)
    # 모루
    p.r(17, 33, 11, 3, "#3a3d44")
    p.r(26, 34, 3, 1, "#3a3d44")                   # 뿔
    p.r(20, 36, 5, 2, "#2e3036")
    p.r(18, 38, 9, 2, "#3a3d44")
    p.r(19, 33, 7, 1, "#6f737a")                   # 윗면 빛
    # 망치
    p.r(29, 27, 2, 11, "#8a5a2b")
    p.r(26, 24, 6, 4, "#8d9199")
    p.r(26, 24, 6, 1, "#c9ccd2")
    if lv >= 2:
        p.pts(GOLD, (24, 29), (26, 31), (17, 30), (20, 28))   # 불똥
        p.pts("#ff8a2a", (22, 31), (19, 31), (24, 3), (27, 4))
        p.r(7, 31, 6, 2, GOLD)
    if lv >= 3:
        p.r(15, 21, 7, 8, "#3a7bd5")               # 방패
        p.r(16, 22, 5, 5, "#cfe4ff")
        p.r(17, 23, 3, 3, "#3a7bd5")
        p.r(17, 29, 3, 1, "#3a7bd5")
        p.r(24, 0, 2, 1, "#cfd4db")
    p.pips(lv)
    return p


# ---------- 궁수탑 ----------
def tower(lv):
    p = Canvas(32, 40)
    stone, light = "#8d9199", "#a7abb2"
    if lv >= 3:
        p.r(5, 28, 6, 11, "#797d85")               # 받침 기둥
        p.r(21, 28, 6, 11, "#797d85")
    p.r(9, 15, 14, 24, stone)
    for y in range(18, 39, 4):                      # 벽돌 줄눈
        p.r(9, y, 14, 1, light)
    for y in range(20, 39, 4):
        p.r(12, y, 1, 3, light)
        p.r(19, y, 1, 3, light)
    p.r(5, 12, 22, 4, "#8a5a2b")                    # 전망대 마루
    p.r(5, 15, 22, 1, "#6b4423")
    for x in (5, 11, 17, 23):                       # 성가퀴
        p.r(x, 8, 4, 4, stone)
        p.r(x, 8, 4, 1, light)
    p.r(14, 20, 3, 6, "#2a2f36")                    # 활 쏘는 틈
    p.px(15, 22, "#e8c98a")
    if lv >= 2:
        p.r(11, 28, 2, 5, "#2a2f36")
        p.r(19, 28, 2, 5, "#2a2f36")
        p.r(7, 18, 2, 3, "#ff8a2a")                # 횃불
        p.px(7, 17, GOLD)
        p.r(7, 21, 2, 4, "#6b4423")
    p.r(13, 31, 6, 8, "#5a3a1e")                    # 문
    p.r(14, 30, 4, 1, "#5a3a1e")
    p.px(17, 35, GOLD)
    # 활 든 병사 머리 + 활
    p.r(12, 5, 3, 3, "#f2cfa4")
    p.r(12, 4, 3, 1, "#3a2a1a")
    p.r(21, 4, 1, 6, "#8a5a2b")
    p.pts("#8a5a2b", (20, 5), (20, 8))
    # 깃발
    p.r(15, 0, 1, 8, "#6b4423")
    p.r(16, 0, 6, 4, "#2f6fb2")
    p.px(16, 4, "#2f6fb2")
    if lv >= 2:
        p.r(17, 1, 2, 2, "#cfe4ff")
    if lv >= 3:
        p.r(6, 3, 1, 6, "#6b4423")
        p.r(7, 3, 5, 3, "#e8432f")
        p.r(5, 12, 22, 1, GOLD)
    p.pips(lv)
    return p


# ---------- 치유의 샘 ----------
def spring(lv):
    p = Canvas(32, 40)
    p.ell(16, 31, 15, 8, "#9aa3ad")                 # 돌 테두리
    p.ell(16, 29, 15, 7, "#b9c0c9")
    p.ell(16, 31, 12, 6, "#58c3df")                 # 물
    p.ell(16, 30, 12, 5, "#7ad8ee")
    p.r(10, 29, 4, 1, "#d6f6ff")                    # 물결
    p.r(18, 32, 5, 1, "#d6f6ff")
    p.r(13, 34, 3, 1, "#3aa7b5")
    for x, y in ((4, 29), (27, 30), (9, 37), (23, 37)):   # 이끼 · 풀
        p.r(x, y, 3, 2, "#3c9a4c")
    # 하트
    heart = ["01100110", "11111111", "11111111", "01111110", "00111100", "00011000"]
    hy = 11 if lv < 3 else 9
    for j, row in enumerate(heart):
        for i, ch in enumerate(row):
            if ch == "1":
                p.px(12 + i, hy + j, "#ff6b9a")
    p.pts("#ffc4d8", (13, hy + 1), (14, hy + 1))
    p.pts("#ffffff", (8, 14), (24, 12), (20, 18), (11, 20))
    if lv >= 2:
        for x, y, c in ((2, 26, "#ff6b9a"), (28, 27, "#ffffff"), (5, 36, "#ffd23f"), (26, 36, "#ff6b9a")):
            p.r(x, y, 2, 2, c)
    if lv >= 3:
        for x in (1, 27):                           # 빛나는 돌기둥
            p.r(x, 16, 4, 15, "#b9c0c9")
            p.r(x, 14, 4, 2, "#cfd4db")
            p.r(x + 1, 11, 2, 3, "#7ad8ee")
            p.px(x + 1, 11, "#ffffff")
    p.pips(lv)
    return p


# ---------- 마법 서재 ----------
def library(lv):
    p = Canvas(32, 40)
    p.r(4, 21, 24, 18, "#4a3a6a")
    p.r(2, 16, 28, 5, "#6a2bb0")
    p.r(2, 20, 28, 1, "#4f1f88")
    p.r(6, 11, 20, 5, "#8a4bd8")
    p.r(10, 7, 12, 4, "#8a4bd8")
    p.r(13, 5, 6, 2, "#a35ae8")
    p.r(15, 4, 2, 1, "#a35ae8")
    # 꼭대기 금별 (6x5)
    star = ["001100", "001100", "111111", "011110", "110011"]
    for j, row in enumerate(star):
        for i, ch in enumerate(row):
            if ch == "1":
                p.px(13 + i, j, GOLD)
    for wx in (5, 21):                              # 책장이 보이는 창
        p.r(wx, 24, 7, 8, "#2a1f3a")
        cols = ["#e8432f", "#5aa9e6", GOLD, "#7ad06a", "#ff8ac8", "#e8432f", "#5aa9e6"]
        for i in range(7):
            p.r(wx + i, 25, 1, 3, cols[i])
            p.r(wx + i, 29, 1, 3, cols[(i + 3) % 7])
        p.r(wx, 28, 7, 1, "#6a4a2a")
        p.r(wx - 1, 23, 9, 1, "#8a7bb0")           # 창틀
        p.r(wx - 1, 32, 9, 1, "#8a7bb0")
    p.r(13, 30, 6, 9, "#2a1f18")                    # 문
    p.r(14, 29, 4, 1, "#2a1f18")
    p.px(17, 35, GOLD)
    # 펼친 책 간판
    p.r(12, 24, 4, 4, "#f7ead0")
    p.r(16, 24, 4, 4, "#e6d9b8")
    p.r(15, 24, 2, 4, "#6a4a2a")
    p.pts("#8a6a4a", (13, 25), (14, 26), (17, 25), (18, 26))
    if lv >= 2:
        p.pts("#ffe14d", (3, 10), (28, 9), (1, 24), (30, 27))
    if lv >= 3:
        p.r(24, 2, 5, 4, "#f7ead0")                # 떠다니는 책
        p.r(26, 2, 1, 4, "#6a4a2a")
        p.r(24, 6, 5, 1, "#b46bff")
        p.pts("#ffe14d", (22, 1), (30, 6), (5, 4), (9, 1))
        p.r(2, 15, 28, 1, GOLD)
    p.pips(lv)
    return p


# ---------- 제재소 ----------
def mill(lv):
    p = Canvas(32, 40)
    p.r(5, 20, 22, 19, "#4a3320")                   # 안쪽
    p.r(3, 20, 2, 19, "#6b4423")                    # 기둥
    p.r(27, 20, 2, 19, "#6b4423")
    p.r(1, 14, 30, 6, "#6b4423")                    # 지붕
    p.r(4, 11, 24, 3, "#7d5230")
    p.r(1, 14, 30, 1, "#8a6038")
    for x in range(3, 30, 5):
        p.r(x, 16, 1, 3, "#553419")
    # 둥근 톱날
    cx, cy = 20, 27
    p.disc(cx, cy, 7, "#c9ccd2")
    for k in range(12):
        import math
        a = k * math.pi / 6
        p.px(int(round(cx + 8 * math.cos(a))), int(round(cy + 8 * math.sin(a))), "#8d9199")
    p.disc(cx, cy, 5, "#aab0b8")
    p.disc(cx, cy, 2, "#6f737a")
    p.px(cx, cy, "#2a2a2e")
    p.pts("#ffffff", (17, 22), (18, 22))
    # 작업대
    p.r(12, 34, 16, 4, "#a8784a")
    p.r(12, 34, 16, 1, "#c99a62")
    p.r(13, 38, 2, 1, "#6b4423")
    p.r(25, 38, 2, 1, "#6b4423")
    # 통나무 더미 (단면 나이테)
    logs = [(6, 36), (11, 36), (8, 31)]
    if lv >= 3:
        logs += [(13, 31)]
    for (lx, ly) in logs:
        p.disc(lx, ly, 3, "#8a5a2b")                # 껍질
        p.disc(lx, ly, 2, "#e0b070")                # 단면
        p.disc(lx, ly, 0.5, "#c08a50")
    # 대팻밥 · 널빤지
    p.pts("#f0d9a8", (15, 33), (18, 33), (23, 33), (26, 33))
    if lv >= 2:
        p.r(21, 35, 8, 4, "#d9b07a")
        p.r(21, 36, 8, 1, "#b98446")
        p.r(21, 38, 8, 1, "#b98446")
    if lv >= 3:
        p.r(15, 0, 1, 11, "#6b4423")
        p.r(16, 1, 6, 4, "#e8432f")
        p.r(3, 12, 26, 1, GOLD)
    p.pips(lv)
    return p


# ---------- 채석장 ----------
def quarry(lv):
    p = Canvas(32, 40)
    rock, dark = "#8d9199", "#797d85"
    p.r(12, 10, 9, 5, "#a7abb2")
    p.r(8, 14, 17, 5, "#a7abb2")
    p.r(4, 18, 24, 6, "#9ba0a8")
    p.r(1, 23, 30, 16, rock)
    p.r(22, 18, 6, 6, dark)
    p.r(20, 23, 11, 16, dark)
    p.r(12, 10, 9, 1, "#c9ccd2")
    p.r(8, 14, 5, 1, "#c9ccd2")
    p.r(4, 18, 5, 1, "#c9ccd2")
    p.pts("#6f737a", (9, 21), (15, 18), (6, 28), (18, 26))
    # 갱도 입구
    p.r(11, 27, 10, 12, "#2a2a2e")
    p.r(10, 26, 12, 2, "#8a5a2b")
    p.r(10, 27, 2, 12, "#8a5a2b")
    p.r(20, 27, 2, 12, "#8a5a2b")
    p.r(13, 31, 6, 8, "#17171a")
    # 곡괭이
    p.r(4, 30, 2, 9, "#8a5a2b")
    p.pts("#6f737a", (1, 31), (2, 30), (3, 29), (4, 29), (5, 29), (6, 29), (7, 30), (8, 31))
    p.pts("#c9ccd2", (2, 30), (3, 29), (4, 29))
    # 잘라낸 돌덩이
    p.r(23, 34, 8, 5, "#c9ccd2")
    p.r(23, 34, 8, 1, "#e6e9ee")
    p.r(25, 30, 5, 4, "#b9c0c9")
    p.r(27, 37, 1, 2, "#9aa3ad")
    p.pts("#6f737a", (1, 38), (3, 38), (9, 38))
    if lv >= 2:
        p.pts(GOLD, (7, 22), (16, 15), (26, 26), (6, 33))
        p.r(23, 24, 7, 4, "#6b4423")                # 광석 수레
        p.r(23, 24, 7, 1, "#8a5a2b")
        p.pts(GOLD, (24, 23), (26, 22), (28, 23))
        p.disc(24, 28, 1.2, "#2a2a2e")
        p.disc(28, 28, 1.2, "#2a2a2e")
    if lv >= 3:
        p.pts("#ffffff", (7, 21), (16, 14), (26, 25))
        p.r(14, 6, 5, 4, "#a7abb2")
        p.r(15, 3, 3, 3, "#c9ccd2")
        p.pts(GOLD, (16, 4), (17, 5))
        p.r(13, 22, 6, 1, GOLD)
    p.pips(lv)
    return p


# ---------- 분수 ----------
def fountain(lv):
    p = Canvas(32, 40)
    p.r(2, 29, 28, 10, "#9aa3ad")
    p.r(2, 29, 28, 2, "#b9c0c9")
    p.r(4, 38, 24, 1, "#7d838c")
    p.r(5, 31, 22, 6, "#5ec8e5")
    p.r(6, 32, 20, 1, "#a8e8f5")
    p.r(13, 18, 6, 12, "#c9ccd2")                   # 기둥
    p.r(13, 18, 2, 12, "#e6e9ee")
    p.r(9, 18, 14, 3, "#b9c0c9")                    # 윗 그릇
    p.r(10, 17, 12, 1, "#5ec8e5")
    p.r(15, 8, 2, 9, "#cfeffc")                     # 물줄기
    p.r(15, 6, 2, 2, "#ffffff")
    p.pts("#8fdcf2", (12, 12), (11, 14), (12, 16), (19, 12), (20, 14), (19, 16), (13, 10), (18, 10))
    p.pts("#ffffff", (10, 16), (21, 16), (14, 9), (17, 9))
    p.pts("#a8e8f5", (8, 33), (24, 35), (16, 35))
    p.pips(lv)
    return p


# ---------- 밭 (1칸, 아래 자리 기준 위쪽 16줄 안) ----------
def field(lv):
    p = Canvas(32, 40)
    p.r(1, 10, 14, 14, "#8a5a2b")
    p.r(1, 10, 14, 1, "#a8723a")
    for y in (13, 17, 21):
        p.r(2, y, 12, 1, "#6b4423")
    for y in (12, 16, 20):
        for x in (3, 7, 11):
            p.r(x, y, 2, 2, "#3c9a4c")
            p.px(x, y, "#6ccf6a")
    return p


# ---------- 1칸 꾸미기 ----------
def flower():
    p = Canvas(16, 24)
    p.r(2, 18, 12, 4, "#3c9a4c")
    p.r(3, 17, 3, 1, "#5fb86a")
    p.r(9, 17, 4, 1, "#5fb86a")
    for x, y, c in ((3, 14, "#ff6b9a"), (7, 12, GOLD), (11, 15, "#b46bff"), (5, 16, "#ffffff")):
        p.r(x, y, 2, 2, c)
        p.px(x, y + 2, "#2f7a3a")
        p.px(x + 1, y + 2, "#2f7a3a")
    p.px(8, 14, "#ff8a2a")
    return p


def lamp():
    p = Canvas(16, 24)
    p.r(7, 13, 2, 10, "#3a3d44")
    p.r(5, 22, 6, 2, "#3a3d44")
    p.r(5, 8, 6, 2, "#3a3d44")
    p.r(6, 10, 4, 4, GOLD)
    p.r(7, 11, 2, 2, "#fff2a8")
    p.r(6, 14, 4, 1, "#3a3d44")
    p.r(7, 6, 2, 2, "#3a3d44")
    return p


def flag():
    p = Canvas(16, 24)
    p.r(4, 5, 2, 19, "#6b4423")
    p.r(2, 22, 6, 2, "#9aa3ad")
    p.r(3, 3, 4, 3, GOLD)
    p.r(6, 5, 8, 4, "#e8432f")
    p.r(6, 9, 6, 3, GOLD)
    p.r(12, 9, 1, 1, GOLD)
    return p


def fence():
    p = Canvas(16, 24)
    p.r(0, 16, 16, 2, "#c99a62")
    p.r(0, 20, 16, 2, "#c99a62")
    for x in (1, 5, 9, 13):
        p.r(x, 14, 2, 10, "#a8784a")
        p.px(x, 13, "#a8784a")
        p.px(x, 14, "#c99a62")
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
