"""마을 건물 그림(b_*.png)을 도트로 그린다. 외곽선 없는 평면 색.
1) base_*  : 원래 그림 (WorldArt.DrawBuilding 과 같은 모양 · 발자국 · 바닥 기준선)
2) detail_*: 그 위에 이름이 한눈에 읽히는 디테일을 레벨 단계별로 얹는다 (색 · 캔버스는 그대로)
쓰기: python Tools/draw_buildings.py [출력 폴더]  (기본 Assets/Erth/Resources/Art 에 덮어쓴다. b_spring_moon 은 건드리지 않는다)
좌표는 그림 왼쪽 위가 (0,0). 2칸 건물은 32x40(아래 32줄이 자리, 위 8줄은 지붕 삐죽), 1칸은 16x24.
"""
import math
import os
import sys
from PIL import Image

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Erth", "Resources", "Art")
if len(sys.argv) > 1:
    OUT = sys.argv[1]

GOLD = "#ffd23f"
Y0 = 8  # 2칸 건물은 위 8줄이 지붕 삐죽 (WorldArt 의 Y 와 같다)


def rgba(c):
    c = c.lstrip("#")
    return (int(c[0:2], 16), int(c[2:4], 16), int(c[4:6], 16), 255)


class Pic:
    def __init__(self, w, h):
        self.im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        self.w, self.h = w, h

    def px(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.im.putpixel((x, y), rgba(c) if isinstance(c, str) else c)

    def r(self, x, y, w, h, c):
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                self.px(xx, yy, c)

    def clear(self, x, y, w, h):
        self.r(x, y, w, h, (0, 0, 0, 0))

    def pts(self, c, *xy):
        for x, y in xy:
            self.px(x, y, c)

    def disc(self, cx, cy, rad, c):
        for yy in range(int(cy - rad) - 1, int(cy + rad) + 2):
            for xx in range(int(cx - rad) - 1, int(cx + rad) + 2):
                if (xx - cx) ** 2 + (yy - cy) ** 2 <= rad * rad + 0.5:
                    self.px(xx, yy, c)

    def pips(self, lv):
        for i in range(lv):
            self.r(2 + i * 4, 36, 3, 3, GOLD)

    def shape(self, x, y, rows, c):
        for j, row in enumerate(rows):
            for i, ch in enumerate(row):
                if ch == "1":
                    self.px(x + i, y + j, c)


# ======== 1) 원래 그림 ========
def base_building(p, name, lv):
    X, Y, s = 0, Y0, 32
    if name == "house":
        p.r(X + 3, Y + 14, s - 6, s - 15, "#c98a4b")
        p.r(X + 1, Y + 9, s - 2, 6, "#b23b3b")
        p.r(X + 5, Y + 4, s - 10, 6, "#b23b3b")
        p.r(X + 9, Y + 1, s - 18, 4, "#c94a4a")
        p.r(X + 13, Y + 22, 6, 9, "#5a3a1e")
        p.r(X + 6, Y + 18, 5, 4, GOLD)
        p.r(X + 21, Y + 18, 5, 4, GOLD)
        if lv >= 2:
            p.r(X + 22, Y - 2, 4, 7, "#6b4423")
    elif name == "shop":
        p.r(X + 3, Y + 12, s - 6, s - 13, "#c93a32")
        for i in range(6):
            p.r(X + 1 + i * 5, Y + 6, 5, 7, "#8e1f26" if i % 2 == 1 else GOLD)
        p.r(X + 6, Y + 20, s - 12, 4, "#f7ead0")
        p.r(X + 12, Y - 4, 8, 8, GOLD)
        p.r(X + 15, Y - 2, 2, 4, "#8e1f26")
    elif name == "smith":
        p.r(X + 3, Y + 10, s - 6, s - 11, "#6e6a64")
        p.r(X + 1, Y + 6, s - 2, 5, "#55585f")
        p.r(X + 24, Y - 2, 5, 10, "#444444")
        p.r(X + 8, Y + 22, 10, 3, "#333333")
        p.r(X + 20, Y + 16, 6, 6, "#ff8a2a")
    elif name == "tower":
        p.r(X + 8, Y + 6, 16, s - 6, "#8a5a2b")
        p.r(X + 4, Y + 2, 24, 6, "#6b4423")
        p.r(X + 6, Y - 4, 20, 6, "#2f6fb2")
        p.r(X + 12, Y + 14, 8, 4, "#3a2a1a")
    elif name == "spring":
        p.r(X + 2, Y + 8, s - 4, s - 10, "#9aa3ad")
        p.r(X + 5, Y + 11, s - 10, s - 16, "#3aa7b5")
        p.r(X + 9, Y + 14, 3, 1, "#bff0ff")
    elif name == "library":
        p.r(X + 4, Y + 10, s - 8, s - 11, "#4a3a6a")
        p.r(X + 2, Y + 6, s - 4, 5, "#6a2bb0")
        p.r(X + 6, Y + 1, s - 12, 6, "#8a4bd8")
        p.r(X + 12, Y - 3, 8, 4, "#b46bff")
        p.r(X + 7, Y + 14, 4, 7, "#e8432f")
        p.r(X + 13, Y + 14, 4, 7, "#5aa9e6")
        p.r(X + 19, Y + 14, 4, 7, GOLD)
        p.r(X + 13, Y + 24, 6, 8, "#2a1f18")
        p.r(X + 15, Y - 6, 2, 2, "#ffe14d")
    elif name == "mill":
        p.r(X + 3, Y + 12, s - 6, s - 13, "#a8784a")
        p.r(X + 1, Y + 8, s - 2, 5, "#6b4423")
        p.r(X + 14, Y + 18, 5, 8, "#c9ccd2")
    elif name == "quarry":
        p.r(X + 3, Y + 14, 12, 12, "#8d9199")
        p.r(X + 12, Y + 8, 14, 18, "#a7abb2")
        p.r(X + 6, Y + 20, 18, 8, "#6f737a")
    elif name == "fountain":
        p.r(X + 2, Y + 16, s - 4, s - 18, "#9aa3ad")
        p.r(X + 5, Y + 18, s - 10, s - 24, "#5ec8e5")
        p.r(X + 14, Y + 6, 4, 14, "#c9ccd2")
    p.pips(lv)


def base_small(p, name):
    X, Y = 0, 8
    if name == "flower":
        p.r(X + 2, Y + 8, 12, 6, "#3c9a4c")
        p.r(X + 3, Y + 7, 2, 2, "#ff6b9a")
        p.r(X + 8, Y + 6, 2, 2, GOLD)
        p.r(X + 11, Y + 8, 2, 2, "#b46bff")
        p.r(X + 6, Y + 10, 2, 2, "#ffffff")
    elif name == "lamp":
        p.r(X + 7, Y + 2, 2, 13, "#3a3d44")
        p.r(X + 5, Y, 6, 4, GOLD)
    elif name == "flag":
        p.r(X + 4, Y - 4, 1, 19, "#6b4423")
        p.r(X + 5, Y - 4, 8, 3, "#e8432f")
        p.r(X + 5, Y - 1, 7, 2, GOLD)
    elif name == "fence":
        p.r(X, Y + 8, 16, 2, "#8a5a2b")
        p.r(X, Y + 12, 16, 2, "#8a5a2b")
        p.r(X + 2, Y + 5, 2, 10, "#6b4423")
        p.r(X + 12, Y + 5, 2, 10, "#6b4423")


def base_field(p):
    X, Y = 0, 8
    p.r(X + 1, Y + 2, 14, 13, "#8a5a2b")
    for i in range(4):
        p.r(X + 2, Y + 4 + i * 3, 12, 1, "#6b4423")
    p.pips(1)


# ---------- 이웃집 원래 그림 ----------
def baseNeighborhouse(p):
    wall, shade = "#f1e3c6", "#d9c7a0"
    roof, roofdk = "#3a8f9b", "#2b6f7a"
    p.r(4, 22, 24, 17, wall)
    p.r(4, 22, 24, 1, shade)                       # 처마 그림자
    p.r(2, 17, 28, 5, roof)
    p.r(2, 21, 28, 1, roofdk)
    p.r(6, 12, 20, 5, roof)
    p.r(10, 8, 12, 5, "#4aa5b1")
    for x in range(4, 29, 4):                      # 기와 줄
        p.r(x, 18, 1, 2, roofdk)
    p.r(22, 5, 4, 8, "#9b6a4a")                    # 굴뚝 + 연기
    p.r(21, 4, 6, 2, "#6e4a33")
    p.r(23, 1, 2, 2, "#e6e9ee")
    p.r(25, 0, 2, 1, "#cfd4db")
    p.r(7, 26, 6, 6, GOLD)                         # 불 켠 창
    p.r(9, 26, 1, 6, wall)
    p.r(7, 29, 6, 1, wall)
    p.r(6, 32, 8, 2, "#3c9a4c")                    # 꽃 상자
    p.pts("#ff6b9a", (7, 31), (10, 31), (12, 31))
    p.r(17, 28, 7, 11, "#c0553a")                  # 빨간 문
    p.r(17, 28, 7, 1, "#d9694d")
    p.px(22, 34, GOLD)
    p.r(16, 39, 9, 1, "#9aa3ad")                   # 문 앞 돌계단
    p.r(27, 31, 1, 8, "#6b4423")                   # 우편함 기둥
    p.r(26, 29, 4, 3, "#e8432f")
    p.px(29, 28, GOLD)                             # 깃발: 새 이웃이 기다리는 집



# ======== 2) 디테일 ========
# ---------- 집 ----------
def detail_house(p, lv):
    for wx in (6, 21):
        p.r(wx + 2, 26, 1, 4, "#c98a4b")           # 창살
        p.r(wx, 28, 5, 1, "#c98a4b")
    p.r(3, 22, 26, 1, "#a8713a")                   # 처마 그림자
    for x in range(3, 30, 4):
        p.r(x, 19, 1, 2, "#9c3232")                # 기와 줄
    p.px(17, 34, GOLD)                             # 문고리
    if lv >= 2:
        for wx in (6, 21):
            p.r(wx - 1, 26, 1, 5, "#3a7bd5")       # 덧창
            p.r(wx + 5, 26, 1, 5, "#3a7bd5")
    if lv >= 3:
        p.r(14, 9, 4, 4, GOLD)                     # 다락 창
        p.r(15, 9, 2, 4, "#b23b3b")
        for wx in (6, 21):
            p.r(wx - 1, 31, 7, 2, "#3c9a4c")       # 꽃 상자
            p.pts("#ff6b9a", (wx, 31), (wx + 3, 31))
            p.pts("#ffffff", (wx + 1, 31), (wx + 5, 31))
        p.r(23, 3, 2, 2, "#e6e9ee")
        p.r(25, 0, 2, 2, "#cfd4db")


# ---------- 상점 ----------
def detail_shop(p, lv):
    red, dred = "#c93a32", "#8e1f26"
    for i in range(6):                              # 차양 물결 가장자리
        c = dred if i % 2 == 1 else GOLD
        p.r(1 + i * 5 + 1, 21, 3, 1, c)
        p.r(1 + i * 5 + 2, 22, 1, 1, c)
    p.r(5, 23, 21, 5, "#5a1418")                   # 진열창 안쪽 (어둡게 한 덩어리)
    for x, c in ((8, "#5aa9e6"), (13, GOLD), (18, "#7ad06a")):
        p.r(x, 24, 2, 3, c)                        # 병 셋만
    p.r(7, 27, 4, 3, "#e8432f")                    # 판매대 위 사과 · 빵
    p.px(8, 26, "#3c9a4c")
    p.r(14, 28, 6, 2, "#d9a050")
    p.r(22, 27, 3, 3, "#f7ead0")                   # 꾸러미
    p.r(3, 32, 26, 1, dred)                        # 판매대 앞 줄 하나
    if lv >= 2:
        p.r(1, 13, 30, 1, "#f7ead0")               # 차양 윗줄
    if lv >= 3:
        p.r(1, 6, 1, 8, "#6b4423")
        p.r(2, 6, 4, 3, "#c93a32")
        p.r(30, 6, 1, 8, "#6b4423")
        p.r(26, 6, 4, 3, "#c93a32")
        p.pts("#ffffff", (9, 3), (22, 2), (24, 8))


# ---------- 대장간 ----------
def detail_smith(p, lv):
    wall = "#6e6a64"
    for y in (23, 27, 31):
        for x0 in range(4, 28, 8):
            p.r(x0 + (y // 4 % 2) * 4, y, 1, 3, "#625e58")   # 돌 줄눈
    p.r(24, 5, 5, 1, "#666666")                    # 굴뚝 뚜껑
    p.r(19, 23, 8, 8, "#333333")                   # 화덕 테두리
    p.r(20, 24, 6, 6, "#ff8a2a")
    p.r(21, 26, 4, 4, GOLD)
    p.pts("#ff8a2a", (22, 25), (24, 25))
    p.r(8, 30, 10, 3, wall)                        # 원래 틈을 모루로 바꿈
    p.r(13, 32, 13, 3, "#333333")                  # 모루 윗면 + 뿔
    p.r(26, 33, 3, 1, "#333333")
    p.r(16, 35, 7, 2, "#2a2a2e")
    p.r(14, 37, 11, 2, "#333333")
    p.r(15, 32, 8, 1, "#6f737a")
    p.r(7, 23, 5, 3, "#8d9199")                    # 벽에 기댄 망치
    p.r(9, 26, 1, 7, "#8a5a2b")
    if lv >= 2:
        p.pts(GOLD, (12, 30), (28, 30), (24, 31))
        p.pts("#ff8a2a", (11, 28), (27, 29), (29, 27))
        p.r(25, 2, 3, 2, "#9aa0a8")                # 연기
    if lv >= 3:
        p.r(11, 19, 5, 5, "#3a7bd5")               # 방패
        p.r(12, 20, 3, 3, "#cfe4ff")
        p.r(24, 0, 3, 2, "#cfd4db")


# ---------- 이웃집 ----------
def detailNeighborhouse(p, lv):
    p.pts("#3c9a4c", (3, 37), (4, 38), (5, 37), (6, 38))
    p.pts("#ff6b9a", (4, 36), (6, 37))
    p.pts(GOLD, (5, 36))


# ---------- 제재소 ----------
def detail_mill(p, lv):
    p.r(3, 13, 26, 3, "#7d5230")                   # 지붕 윗단
    p.r(1, 20, 30, 1, "#553419")                   # 처마 그림자
    for y in (24, 28, 32, 36):
        p.r(3, y, 26, 1, "#94683c")                # 벽 널빤지 줄
    p.clear(14, 26, 5, 8)
    p.r(3, 22, 26, 16, "#a8784a") if False else None
    p.r(14, 26, 5, 8, "#a8784a")
    cx, cy = 16, 30
    p.disc(cx, cy, 5.5, "#c9ccd2")                 # 둥근 톱날
    for k in range(12):
        a = k * math.pi / 6
        p.px(int(round(cx + 6.5 * math.cos(a))), int(round(cy + 6.5 * math.sin(a))), "#8d9199")
    p.disc(cx, cy, 3, "#aab0b8")
    p.disc(cx, cy, 1, "#6f737a")
    p.pts("#ffffff", (13, 26), (14, 26))
    logs = [(23, 35), (28, 35), (25, 30)]
    if lv >= 3:
        logs.append((31, 30))
    for lx, ly in logs:                            # 통나무 더미 (나이테 보이는 단면)
        p.disc(lx, ly, 3, "#8a5a2b")
        p.disc(lx, ly, 2, "#e0b070")
        p.disc(lx, ly, 0.5, "#c08a50")
    if lv >= 2:
        p.r(4, 31, 6, 4, "#d9b07a")                # 널빤지 더미
        p.r(4, 33, 6, 1, "#b98446")
    if lv >= 3:
        p.r(15, 0, 1, 13, "#6b4423")
        p.r(16, 1, 6, 4, "#e8432f")
        p.pts("#f0d9a8", (12, 37), (19, 37), (10, 38))


# ---------- 채석장 ----------
def detail_quarry(p, lv):
    p.r(12, 16, 14, 1, "#c9ccd2")                  # 바위 윗면 빛
    p.r(3, 22, 6, 1, "#c9ccd2")
    p.pts("#6f737a", (16, 20), (20, 24), (7, 26), (22, 19))
    p.r(10, 30, 8, 6, "#2a2a2e")                   # 갱도 입구
    p.r(9, 29, 10, 1, "#8a5a2b")
    p.r(9, 30, 1, 6, "#8a5a2b")
    p.r(18, 30, 1, 6, "#8a5a2b")
    p.r(12, 33, 4, 3, "#17171a")
    p.r(27, 26, 1, 10, "#8a5a2b")                  # 박힌 곡괭이
    p.pts("#6f737a", (24, 25), (25, 24), (26, 24), (27, 24), (28, 24), (29, 25), (30, 26))
    p.pts("#c9ccd2", (25, 24), (26, 24))
    p.r(22, 33, 8, 5, "#c9ccd2")                   # 잘라낸 돌덩이
    p.r(22, 33, 8, 1, "#e6e9ee")
    p.r(26, 35, 1, 3, "#9aa3ad")
    p.pts("#6f737a", (15, 38), (20, 38), (5, 35))
    if lv >= 2:
        p.pts(GOLD, (8, 24), (16, 19), (21, 28), (5, 30))
        p.r(24, 27, 6, 4, "#6b4423")               # 광석 수레
        p.pts(GOLD, (25, 26), (27, 25), (29, 26))
        p.disc(25, 31, 1.2, "#2a2a2e")
        p.disc(29, 31, 1.2, "#2a2a2e")
    if lv >= 3:
        p.pts("#ffffff", (8, 23), (16, 18), (21, 27))
        p.r(15, 12, 6, 4, "#c9ccd2")               # 솟은 돌덩이 위 금 박힘
        p.pts(GOLD, (17, 13), (18, 14))
        p.r(19, 37, 3, 1, GOLD)


# ---------- 궁수탑 ----------
def detail_tower(p, lv):
    stone, light = "#8d9199", "#a7abb2"
    p.clear(6, 0, 20, 10)                          # 파란 지붕 → 총안(톱니 난간) + 깃발
    for x in (5, 11, 17, 23):
        p.r(x, 5, 4, 5, stone)
        p.r(x, 5, 4, 1, light)
    p.r(5, 9, 22, 1, "#6b4423")
    p.r(8, 16, 16, 23, stone)                      # 갈색 몸통 → 돌 몸통
    for y in range(18, 39, 4):
        p.r(8, y, 16, 1, light)
    for y in range(20, 39, 4):
        p.r(12 + (y // 4 % 2) * 4, y, 1, 3, light)
    p.r(15, 20, 2, 7, "#2a2f36")                   # 화살 구멍
    p.px(15, 23, "#e8c98a")
    p.r(13, 32, 6, 7, "#5a3a1e")                   # 문
    p.r(14, 31, 4, 1, "#5a3a1e")
    p.px(17, 35, GOLD)
    p.r(15, 0, 1, 9, "#6b4423")                    # 깃발
    p.r(16, 0, 7, 4, "#2f6fb2")
    p.px(16, 4, "#2f6fb2")
    p.r(24, 20, 1, 9, "#8a5a2b")                   # 밖으로 나온 활
    p.pts("#8a5a2b", (23, 19), (22, 18), (23, 29), (22, 30))
    p.r(25, 19, 1, 11, "#e8e0c8")                  # 활시위
    p.r(5, 25, 3, 6, "#6b4423")                    # 화살통 + 화살깃
    p.pts("#e8432f", (5, 23), (6, 22), (7, 23))
    p.pts("#ffffff", (5, 24), (7, 24))
    if lv >= 2:
        p.r(10, 27, 2, 4, "#2a2f36")
        p.r(20, 27, 2, 4, "#2a2f36")
        p.r(6, 13, 2, 3, "#ff8a2a")                # 횃불
        p.px(6, 12, GOLD)
    if lv >= 3:
        p.r(4, 31, 5, 8, "#797d85")                # 받침 기둥
        p.r(23, 31, 5, 8, "#797d85")
        p.r(6, 0, 1, 8, "#6b4423")
        p.r(7, 0, 5, 3, "#e8432f")
        p.r(5, 9, 22, 1, GOLD)


# ---------- 치유의 샘 ----------
def detail_spring(p, lv):
    p.pts((0, 0, 0, 0), (2, 16), (29, 16), (2, 37), (29, 37))   # 모서리 둥글게
    for x in (6, 12, 18, 24):
        p.r(x, 16, 1, 3, "#8a929c")               # 돌 테두리 줄눈
        p.r(x, 35, 1, 3, "#8a929c")
    for y in (22, 29):
        p.r(2, y, 3, 1, "#8a929c")
        p.r(27, y, 3, 1, "#8a929c")
    p.pts("#8fe6c6", (13, 24), (14, 24), (17, 28), (21, 26), (10, 30))   # 샘 안 작은 빛 알갱이
    p.r(9, 22, 3, 1, "#bff0ff")
    p.pts("#3c9a4c", (3, 17), (4, 18), (27, 17), (26, 18), (3, 36), (28, 36))   # 이끼
    p.pts("#ff6b9a", (8, 17), (22, 36))            # 주변 꽃
    p.pts("#ffffff", (24, 17), (10, 36))
    p.pts(GOLD, (16, 17), (6, 36))
    p.shape(12, 3, ["01100110", "11111111", "11111111", "01111110", "00111100", "00011000"], "#ff6b9a")   # 하트
    p.pts("#ffc4d8", (13, 4), (14, 4))
    p.shape(4, 8, ["010", "111", "010"], "#ffffff")       # 십자 빛
    p.shape(24, 6, ["010", "111", "010"], "#bff0ff")
    p.pts("#ffffff", (8, 13), (22, 12), (17, 13), (16, 29))
    if lv >= 2:
        p.pts("#ff6b9a", (3, 19), (28, 19), (2, 35))
        p.pts("#ffffff", (4, 19), (27, 19))
        p.shape(27, 12, ["010", "111", "010"], "#ffffff")
        p.shape(2, 13, ["010", "111", "010"], "#bff0ff")
    if lv >= 3:
        for x in (0, 28):                           # 빛나는 돌기둥
            p.r(x, 10, 4, 11, "#c9ccd2")
            p.r(x, 9, 4, 1, "#e6e9ee")
            p.r(x + 1, 6, 2, 3, "#8fe6c6")
            p.px(x + 1, 6, "#ffffff")


# ---------- 마법 서재 ----------
def detail_library(p, lv):
    p.shape(13, 0, ["001100", "001100", "111111", "011110", "110011"], GOLD)     # 꼭대기 금별
    p.r(6, 21, 18, 1, "#8a7bb0")                   # 책장 틀
    p.r(6, 29, 18, 1, "#8a7bb0")
    p.r(6, 22, 1, 7, "#8a7bb0")
    p.r(23, 22, 1, 7, "#8a7bb0")
    p.r(11, 22, 2, 7, "#2a1f3a")                   # 창 사이 틈도 책장으로
    p.r(17, 22, 2, 7, "#2a1f3a")
    for i, c in enumerate(("#e8432f", "#5aa9e6", GOLD, "#7ad06a")):
        p.r(11 + i % 2, 22 + (i % 2), 1, 6 - (i % 2), c)
        p.r(17 + i % 2, 22 + ((i + 1) % 2), 1, 6 - ((i + 1) % 2), c)
    p.r(7, 25, 16, 1, "#2a1f3a")                   # 책장 선반
    p.r(12, 30, 3, 2, "#f7ead0")                   # 펼친 책 간판
    p.r(15, 30, 3, 2, "#e6d9b8")
    p.r(14, 30, 2, 2, "#6a4a2a")
    p.shape(21, 10, ["0111", "1100", "1100", "0111"], GOLD)   # 초승달
    p.pts("#ffe14d", (5, 11), (9, 16), (25, 12))
    if lv >= 2:
        p.pts("#ffe14d", (2, 8), (29, 8), (1, 24), (30, 28))
        p.r(2, 19, 28, 1, "#8a4bd8")
    if lv >= 3:
        p.r(24, 2, 5, 4, "#f7ead0")               # 떠다니는 책
        p.r(26, 2, 1, 4, "#6a4a2a")
        p.r(24, 6, 5, 1, "#b46bff")
        p.pts("#ffe14d", (22, 1), (30, 7), (5, 3), (9, 1))
        p.r(2, 14, 28, 1, GOLD)


# ---------- 분수 ----------
def detail_fountain(p, lv):
    p.pts((0, 0, 0, 0), (2, 24), (29, 24), (2, 37), (29, 37))
    p.r(3, 24, 26, 1, "#b9c0c9")                   # 윗 테두리 빛
    p.r(3, 36, 26, 2, "#7d838c")                   # 아랫 단
    for x in (8, 14, 20):
        p.r(x, 35, 1, 2, "#8a929c")
    p.r(9, 17, 14, 3, "#c9ccd2")                   # 윗 그릇
    p.r(9, 17, 14, 1, "#e6e9ee")
    p.r(10, 16, 12, 1, "#5ec8e5")
    p.r(15, 5, 2, 11, "#cfeffc")                   # 솟는 물줄기
    p.r(15, 3, 2, 2, "#ffffff")
    p.pts("#8fdcf2", (12, 10), (11, 13), (12, 15), (19, 10), (20, 13), (19, 15), (13, 8), (18, 8))
    p.pts("#ffffff", (10, 15), (21, 15), (14, 7), (17, 7))
    p.r(8, 20, 1, 3, "#8fdcf2")                    # 떨어지는 물
    p.r(23, 20, 1, 3, "#8fdcf2")
    p.r(8, 28, 6, 1, "#a8e8f5")                    # 물 위 물결
    p.r(19, 30, 6, 1, "#a8e8f5")
    p.r(12, 31, 8, 1, "#a8e8f5")


# ---------- 꾸미기 (1칸) ----------
def detail_flower(p, lv):
    p.r(3, 13, 1, 3, "#2f7a3a")
    p.r(8, 11, 1, 4, "#2f7a3a")
    p.r(11, 14, 1, 3, "#2f7a3a")
    p.pts("#5fb86a", (4, 17), (5, 17), (9, 17), (10, 17))
    p.pts("#ff6b9a", (2, 12), (4, 12), (3, 11))
    p.pts(GOLD, (7, 9), (9, 9), (8, 8))
    p.pts("#b46bff", (10, 13), (12, 13), (11, 12))
    p.pts("#ffffff", (2, 16), (3, 15))


def detail_lamp(p, lv):
    p.r(5, 7, 6, 1, "#3a3d44")                     # 뚜껑
    p.r(7, 5, 2, 2, "#3a3d44")
    p.r(6, 8, 4, 4, GOLD)
    p.r(7, 9, 2, 2, "#fff2a8")
    p.r(6, 12, 4, 1, "#3a3d44")
    p.r(5, 21, 6, 2, "#3a3d44")                    # 받침


def detail_flag(p, lv):
    p.r(2, 21, 6, 2, "#9aa3ad")
    p.r(3, 3, 4, 3, GOLD)
    p.r(5, 4, 1, 1, "#e8432f")
    p.pts("#e8432f", (13, 5), (13, 6))
    p.pts(GOLD, (11, 9), (12, 9))


def detail_fence(p, lv):
    p.pts("#6b4423", (3, 12), (12, 12))            # 말뚝 끝 뾰족
    p.r(8, 14, 1, 9, "#8a5a2b")                   # 가운데 말뚝
    p.px(8, 13, "#8a5a2b")


def detail_field(p, lv):
    for y in (12, 16, 20):
        for x in (3, 7, 11):
            p.r(x, y, 2, 2, "#3c9a4c")
            p.px(x, y, "#6ccf6a")



# ======== 3) 굽기 ========
BIG = ["house", "shop", "smith", "tower", "spring", "library", "mill", "quarry"]
SMALL = {"flower": detail_flower, "lamp": detail_lamp, "flag": detail_flag, "fence": detail_fence}
DETAIL = {"house": detail_house, "shop": detail_shop, "smith": detail_smith, "tower": detail_tower,
          "spring": detail_spring, "library": detail_library, "mill": detail_mill, "quarry": detail_quarry}


def save(p, name):
    p.im.save(os.path.join(OUT, name + ".png"))


def main():
    os.makedirs(OUT, exist_ok=True)
    for name in BIG:
        for lv in (1, 2, 3):
            p = Pic(32, 40)
            base_building(p, name, lv)
            DETAIL[name](p, lv)
            p.pips(lv)                       # 디테일이 레벨 점을 덮지 않게 다시 찍는다
            save(p, "b_%s_%d" % (name, lv))
    p = Pic(32, 40)
    base_building(p, "fountain", 1)
    detail_fountain(p, 1)
    p.pips(1)
    save(p, "b_fountain_1")
    for name, fn in SMALL.items():
        p = Pic(16, 24)
        base_small(p, name)
        fn(p, 1)
        save(p, "b_%s_1" % name)
    p = Pic(32, 40)
    base_field(p)
    detail_field(p, 1)
    p.pips(1)
    save(p, "b_field_1")
    p = Pic(32, 40)
    baseNeighborhouse(p)
    detailNeighborhouse(p, 1)
    save(p, "b_neighborhouse_1")


if __name__ == "__main__":
    main()
