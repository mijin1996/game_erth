# 보관용 — 새 톤(갈색 1px 외곽선 + 파스텔) 시험 그림 코드. 게임에는 쓰지 않는다 (사용자 결정으로 되돌림, 커밋 7d11d4b · 3d4669f).
"""주인공 부품 그림(Resources/Art/hero/*.png)을 새 톤(갈색 1px 외곽선 + 파스텔)으로 도트로 그린다.
쓰기: python Tools/draw_hero.py [내보낼 폴더]   (기본: Assets/Erth/Resources/Art/hero 에 덮어쓴다)
미리보기: python Tools/draw_hero.py [폴더] --preview 파일.png   (기본 차림 · 옷 색은 시안 색)

한 장 = 가로 15칸(동작) × 세로 2줄(위: 옆모습, 아래: 앞모습), 칸 24×32. 동작 칸 순서와 움직임은 HeroParts.cs 와 같다.
게임이 칠해 주는 자리(피부 · 머리 · 윗옷 · 바지)는 HeroParts 의 표시 색 그대로 두고, 나머지 색은 고정 색이다.
부품마다 자기 둘레에 외곽선을 그린다. 머리카락은 머리 모양까지 같이 둘러서, 뒷모습(머리 전체가 머리색이 됨)도 선이 이어진다.
"""
import os
import sys
from PIL import Image

W, H, COLS = 24, 32, 15
X0, Y0 = 2, 8          # 칸 안에서 몸 그림(20×23)의 왼쪽 위
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out")   # 보관용: 게임 그림 폴더를 덮어쓰지 않는다


def hx(h):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255)


# 게임이 칠해 주는 표시 색 (HeroParts.cs 와 같아야 한다)
SKIN, HAIR, TOP, PANTS, FOLD = hx("#f6d3b3"), hx("#3a2a1a"), hx("#1f6fd1"), hx("#2b3550"), hx("#2b3551")
LINE = hx("#5a4a42")
EYE = hx("#3b2f2f")
CHEEK = hx("#ffb3c1")
BLUSH = hx("#ff8aa8")
SHOE = hx("#a87b6a")
RED, RED_DK = hx("#ff7a8a"), hx("#d9566a")
GOLD = hx("#ffd23f")
CREAM = hx("#fff1d6")
ROSE = hx("#ff9eb5")
WHITE = hx("#ffffff")
GREEN, GREEN_DK = hx("#8fd694"), hx("#5fbf6a")
STRAW, STRAW_BAND = hx("#f2d38a"), hx("#ff9eb5")


# ---------- 칸 ----------
def put(d, x, y, c):
    if 0 <= x < W and 0 <= y < H:
        d[(x, y)] = c


def rect(d, x, y, w, h, c):
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            put(d, xx, yy, c)


def spans(d, table, c, ox, oy):
    """table: {줄: [(왼쪽, 오른쪽), ...]} (몸 그림 안 좌표, 양끝 포함)"""
    for r, runs in table.items():
        for a, b in runs:
            for x in range(a, b + 1):
                put(d, ox + x, oy + r, c)


def ring(base, exclude):
    out = {}
    for (x, y) in base:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            p = (x + dx, y + dy)
            if p not in base and p not in exclude and 0 <= p[0] < W and 0 <= p[1] < H:
                out[p] = LINE
    return out


# ---------- 동작 칸 (HeroParts.FrameAt 과 같다) ----------
def frame_at(column, front):
    walk = [0, 2, 0, -2]
    arm = [0, -1, 0, 1]
    f = dict(bob=0, legA=0, legB=0, arm=0, lean=0, jump=False, blink=False, armFwd=False)
    if column < 2:
        f["bob"] = column
    elif column < 10:
        i = (column - 2) % 4
        f.update(legA=walk[i], legB=-walk[i], arm=arm[i], bob=i % 2, lean=1 if column >= 6 and not front else 0)
    elif column == 10:
        f.update(legA=-1, legB=1, arm=-2, jump=True)
    elif column == 11:
        f.update(lean=0 if front else 1, armFwd=not front)
    elif column == 12:
        f.update(arm=-4)
    elif column == 13:
        f.update(arm=-4, bob=-2)
    else:
        f["blink"] = True
    return f


# ---------- 모양 (몸 그림 안 좌표: 가로 0~19, 세로 0~22) ----------
HEAD = {1: [(6, 13)], 2: [(4, 15)], 3: [(3, 16)], 4: [(3, 16)], 5: [(3, 16)], 6: [(3, 16)], 7: [(3, 16)],
        8: [(3, 16)], 9: [(3, 16)], 10: [(3, 16)], 11: [(4, 15)], 12: [(6, 13)]}
TORSO_FRONT = {13: [(8, 11)], 14: [(6, 13)], 15: [(5, 14)], 16: [(6, 13)], 17: [(6, 13)], 18: [(7, 12)]}
TORSO_SIDE = {13: [(8, 11)], 14: [(7, 12)], 15: [(6, 12)], 16: [(6, 12)], 17: [(6, 12)], 18: [(7, 12)]}

HAIR_FRONT = {
    0: {1: [(6, 13)], 2: [(4, 15)], 3: [(3, 16)], 4: [(3, 5), (14, 16)], 5: [(3, 4), (15, 16)], 6: [(3, 3), (16, 16)]},
    1: {1: [(6, 13)], 2: [(4, 15)], 3: [(3, 16)], 4: [(3, 5), (14, 16)], 5: [(3, 4), (15, 16)], 6: [(3, 3), (16, 16)]},
}
HAIR_FRONT[2] = HAIR_FRONT[0]
HAIR_FRONT[3] = {1: [(4, 15)], 2: [(3, 16)], 3: [(3, 16)], 4: [(3, 4), (15, 16)], 5: [(3, 3), (16, 16)],
                 -1: [(4, 5), (9, 10), (14, 15)], 0: [(4, 5), (8, 11), (14, 15)]}
HAIR_SIDE = {
    0: {1: [(6, 13)], 2: [(4, 15)], 3: [(3, 16)], 4: [(3, 16)], 5: [(3, 12)], 6: [(3, 8)], 7: [(3, 6)], 8: [(3, 5)], 9: [(3, 4)]},
}
HAIR_SIDE[1] = HAIR_SIDE[0]
HAIR_SIDE[2] = HAIR_SIDE[0]
HAIR_SIDE[3] = {1: [(4, 15)], 2: [(3, 16)], 3: [(3, 16)], 4: [(3, 14)], 5: [(3, 8)], 6: [(3, 5)], 7: [(3, 4)],
                -1: [(4, 5), (9, 10), (14, 15)], 0: [(4, 5), (8, 11), (14, 15)]}
HAIRBACK = {
    ("front", 1): {3: [(2, 17)], 4: [(2, 17)], 5: [(2, 17)], 6: [(2, 17)], 7: [(2, 17)], 8: [(2, 17)], 9: [(2, 17)],
                   10: [(2, 17)], 11: [(2, 17)], 12: [(2, 5), (14, 17)], 13: [(2, 5), (14, 17)], 14: [(3, 5), (14, 16)]},
    ("side", 1): {3: [(2, 14)], 4: [(1, 14)], 5: [(1, 13)], 6: [(1, 13)], 7: [(1, 13)], 8: [(1, 13)], 9: [(1, 13)],
                  10: [(1, 13)], 11: [(1, 13)], 12: [(2, 12)], 13: [(3, 10)], 14: [(4, 9)]},
    ("front", 2): {5: [(17, 18)], 6: [(17, 19)], 7: [(17, 19)], 8: [(17, 19)], 9: [(17, 19)], 10: [(18, 19)], 11: [(18, 19)]},
    ("side", 2): {4: [(1, 3)], 5: [(0, 3)], 6: [(0, 3)], 7: [(0, 3)], 8: [(0, 3)], 9: [(0, 2)], 10: [(0, 1)]},
}


def head_cell(front, f):
    d = {}
    ox, oy = X0 + f["lean"], Y0 + f["bob"]
    spans(d, HEAD, SKIN, ox, oy)
    if front:
        rect(d, ox + 5, oy + 9, 2, 1, CHEEK)
        rect(d, ox + 13, oy + 9, 2, 1, CHEEK)
        rect(d, ox + 9, oy + 10, 2, 1, LINE)
    else:
        rect(d, ox + 10, oy + 9, 2, 1, CHEEK)
        rect(d, ox + 14, oy + 10, 2, 1, LINE)
    return d


def torso_cell(style, front, f):
    d = {}
    ox, oy = X0 + f["lean"], Y0 + f["bob"]
    spans(d, TORSO_FRONT if front else TORSO_SIDE, TOP, ox, oy)
    if style == 1 and not front:                       # 후드: 목 뒤로 두둑하게
        rect(d, ox + 5, oy + 13, 3, 2, TOP)
    if style == 1 and front:                           # 후드 목선
        rect(d, ox + 8, oy + 13, 4, 1, CREAM)
    if style == 2:                                     # 조끼: 속옷은 크림, 조끼는 윗옷색
        inner = {13: [(8, 11)], 14: [(8, 11)], 15: [(8, 11)], 16: [(8, 11)], 17: [(8, 11)]} if front else \
            {14: [(9, 12)], 15: [(9, 12)], 16: [(9, 12)], 17: [(9, 12)]}
        spans(d, inner, CREAM, ox, oy)
        put(d, ox + (9 if front else 10), oy + 15, GOLD)
        put(d, ox + (9 if front else 10), oy + 17, GOLD)
        if front:
            put(d, ox + 10, oy + 15, GOLD)
            put(d, ox + 10, oy + 17, GOLD)
    return d


def shade_cell(style, front, f):
    d = {}
    ox, oy = X0 + f["lean"], Y0 + f["bob"]
    soft = (0, 0, 0, 40)
    white = (255, 255, 255, 140)
    if style == 1:
        if front:
            rect(d, ox + 8, oy + 15, 1, 2, white)
            rect(d, ox + 11, oy + 15, 1, 2, white)
        else:
            rect(d, ox + 9, oy + 14, 1, 2, white)
    # 윗옷 아랫단 그림자
    for x in range((7 if front else 7), (13 if front else 13)):
        put(d, ox + x, oy + 17, soft)
    return d


def legs_cell(style, front, f):
    d = {}
    if front:
        for base, lift in ((7, 1 if f["jump"] or f["legA"] > 0 else 0), (11, 1 if f["jump"] or f["legB"] > 0 else 0)):
            _leg(d, style, base, lift)
        if style == 2:
            _skirt(d)
    else:
        lift = 1 if f["jump"] else 0
        _leg(d, style, 7 + f["legA"], lift)
        _leg(d, style, 10 + f["legB"], lift if f["jump"] else 0)
        if style == 2:
            _skirt(d)
    return d


def _leg(d, style, x, lift):
    top = Y0 + 19 - lift
    if style == 2:
        rect(d, X0 + x, top + 2, 2, 1, SKIN)
        return
    rect(d, X0 + x, top, 2, 1, PANTS)
    rect(d, X0 + x, top + 1, 2, 1, PANTS if style == 0 else SKIN)
    rect(d, X0 + x, top + 2, 2, 1, SHOE)


def _skirt(d):
    ox, oy = X0, Y0
    spans(d, {18: [(6, 13)], 19: [(5, 14)], 20: [(4, 15)]}, PANTS, ox, oy)
    for x in (7, 12):
        put(d, ox + x, oy + 19, FOLD)
        put(d, ox + x - 1, oy + 20, FOLD)
        put(d, ox + x + 1, oy + 20, FOLD)


def arm_cell(front, f):
    d = {}
    bob, lean = f["bob"], f["lean"]
    ox, oy = X0 + lean, Y0 + bob
    if front:
        swing = f["arm"] if f["arm"] > -2 else 0
        raised = f["arm"] if f["arm"] <= -2 else 0
        rect(d, ox + 5, oy + 16 + raised + swing, 1, 2, SKIN)
        rect(d, ox + 14, oy + 16 + raised - swing, 1, 2, SKIN)
    elif f["armFwd"]:
        rect(d, ox + 11, oy + 15, 4, 2, SKIN)
    elif f["arm"] <= -2:
        rect(d, ox + 13, oy + 11 + (f["arm"] + 4), 2, 4, SKIN)
    else:
        rect(d, ox + 9 + f["arm"], oy + 15, 2, 2, SKIN)
    return d


def eyes_cell(style, front, f):
    d = {}
    ox, oy = X0 + f["lean"], Y0 + f["bob"]
    sleepy = f["blink"] or style == 2
    if front:
        xs = (6, 12)
        for x in xs:
            if sleepy:
                rect(d, ox + x, oy + 8, 2, 1, EYE)
            elif style == 1:
                put(d, ox + x - 1, oy + 8, EYE)
                put(d, ox + x, oy + 7, EYE)
                put(d, ox + x + 1, oy + 7, EYE)
                put(d, ox + x + 2, oy + 8, EYE)
            else:
                rect(d, ox + x, oy + 7, 2, 2, EYE)
    else:
        x = 12
        if sleepy:
            rect(d, ox + x, oy + 8, 2, 1, EYE)
        elif style == 1:
            put(d, ox + x - 1, oy + 8, EYE)
            put(d, ox + x, oy + 7, EYE)
            put(d, ox + x + 1, oy + 7, EYE)
            put(d, ox + x + 2, oy + 8, EYE)
        else:
            rect(d, ox + x, oy + 7, 2, 2, EYE)
    return d


def hair_cell(style, front, f):
    d = {}
    ox, oy = X0 + f["lean"], Y0 + f["bob"]
    spans(d, (HAIR_FRONT if front else HAIR_SIDE)[style], HAIR, ox, oy)
    return d


def hairback_cell(style, front, f):
    d = {}
    ox, oy = X0 + f["lean"], Y0 + f["bob"]
    spans(d, HAIRBACK[("front" if front else "side", style)], HAIR, ox, oy)
    if style == 2:
        tie = [(17, 4), (18, 4)] if front else [(2, 3), (3, 3)]
        for x, y in tie:
            put(d, ox + x, oy + y, ROSE)
    return d


def acc_cell(style, front, f):
    d = {}
    ox, oy = X0 + f["lean"], Y0 + f["bob"]
    if style == 1:                                     # 목도리
        if front:
            rect(d, ox + 6, oy + 13, 8, 2, RED)
            rect(d, ox + 6, oy + 15, 3, 3, RED)
            rect(d, ox + 6, oy + 17, 3, 1, RED_DK)
        else:
            rect(d, ox + 6, oy + 13, 7, 2, RED)
            rect(d, ox + 3, oy + 14, 4, 2, RED)
            rect(d, ox + 2, oy + 16, 3, 2, RED_DK)
    elif style == 2:                                   # 안경
        if front:
            for x in (5, 11):
                rect(d, ox + x, oy + 6, 4, 1, EYE)
                rect(d, ox + x, oy + 9, 4, 1, EYE)
                rect(d, ox + x, oy + 7, 1, 2, EYE)
                rect(d, ox + x + 3, oy + 7, 1, 2, EYE)
            rect(d, ox + 9, oy + 7, 2, 1, EYE)
        else:
            rect(d, ox + 11, oy + 6, 4, 1, EYE)
            rect(d, ox + 11, oy + 9, 4, 1, EYE)
            rect(d, ox + 11, oy + 7, 1, 2, EYE)
            rect(d, ox + 14, oy + 7, 1, 2, EYE)
            rect(d, ox + 5, oy + 7, 6, 1, EYE)
    else:                                              # 볼터치 (진하게)
        if front:
            rect(d, ox + 4, oy + 9, 3, 2, BLUSH)
            rect(d, ox + 13, oy + 9, 3, 2, BLUSH)
        else:
            rect(d, ox + 9, oy + 9, 3, 2, BLUSH)
    return d


def hat_cell(style, front, f):
    d = {}
    ox, oy = X0 + f["lean"], Y0 + f["bob"]
    brown = hx("#c98a5e")
    if style == 1:                                     # 빨간 모자 + 방울
        spans(d, {-2: [(7, 12)], -1: [(5, 14)], 0: [(4, 15)], 1: [(3, 16)]}, RED, ox, oy)
        spans(d, {2: [(3, 16)]}, RED_DK, ox, oy)
        if not front:
            spans(d, {2: [(17, 18)]}, RED_DK, ox, oy)
        rect(d, ox + 9, oy - 4, 2, 2, WHITE)
    elif style == 2:                                   # 밀짚모자
        spans(d, {-2: [(6, 13)], -1: [(5, 14)], 0: [(5, 14)]}, STRAW, ox, oy)
        spans(d, {0: [(5, 14)]}, STRAW_BAND, ox, oy)
        spans(d, {1: [(0, 19)], 2: [(2, 17)]}, STRAW, ox, oy)
    elif style == 3:                                   # 새싹
        rect(d, ox + 9, oy - 3, 2, 3, GREEN_DK)
        spans(d, {-5: [(5, 8)], -4: [(4, 9)], -3: [(5, 8)]}, GREEN, ox, oy)
        spans(d, {-6: [(11, 14)], -5: [(10, 15)], -4: [(11, 14)]}, GREEN, ox, oy)
    else:                                              # 왕관
        spans(d, {-3: [(4, 5), (9, 10), (14, 15)], -2: [(4, 5), (8, 11), (14, 15)], -1: [(4, 15)], 0: [(4, 15)]}, GOLD, ox, oy)
        rect(d, ox + 9, oy - 1, 2, 1, RED)
    return d


# ---------- 부품 → 칸 (+외곽선) ----------
def part_cell(part, style, front, f):
    """(속 그림, 외곽선 그림) — 외곽선은 속 그림 밑에 깔린다."""
    cell = {
        "head": lambda: head_cell(front, f),
        "torso": lambda: torso_cell(style, front, f),
        "shade": lambda: shade_cell(style, front, f),
        "legs": lambda: legs_cell(style, front, f),
        "arm": lambda: arm_cell(front, f),
        "eyes": lambda: eyes_cell(style, front, f),
        "hair": lambda: hair_cell(style, front, f),
        "hairback": lambda: hairback_cell(style, front, f),
        "acc": lambda: acc_cell(style, front, f),
        "hat": lambda: hat_cell(style, front, f),
    }[part]()
    head = head_cell(front, f)
    torso = {}
    for s in (0, 1, 2):
        torso.update(torso_cell(s, front, f))
    legs = {}
    for s in (0, 1, 2):
        legs.update(legs_cell(s, front, f))
    line = {}
    if part == "head":
        line = ring(cell, torso)
    elif part in ("hair", "hairback"):
        line = ring({**cell, **head}, set(torso))
    elif part == "torso":
        line = ring(cell, set(legs) | set(arm_cell(front, f)) if front else set(legs))
    elif part == "legs":
        line = ring(cell, set(torso))
    elif part == "arm":
        line = ring(cell, set(torso) if front else set())
    elif part in ("hat", "acc") and not (part == "acc" and style in (2, 3)):
        line = ring(cell, set())
    return cell, line


def sheet_for(part, style):
    im = Image.new("RGBA", (W * COLS, H * 2), (0, 0, 0, 0))
    for row in range(2):
        front = row == 1
        for column in range(COLS):
            f = frame_at(column, front)
            cell, line = part_cell(part, style, front, f)
            for layer in (line, cell):
                for (x, y), c in layer.items():
                    im.putpixel((column * W + x, row * H + y), c)
    return im


def body_sheet():
    """구르기 4칸: 동그란 몸에 얼굴과 머리가 돌아간다."""
    im = Image.new("RGBA", (W * 4, H), (0, 0, 0, 0))
    ox = [0, 1, 0, -1]
    oy = [-1, 0, 1, 0]
    for i in range(4):
        d = {}
        cx, cy, r = 11.5, 23.5, 6.4
        inside = lambda x, y: (x - cx) ** 2 + (y - cy) ** 2 <= r * r
        for y in range(H):
            for x in range(W):
                if inside(x, y):
                    d[(x, y)] = TOP
        for (px, py, pw, ph, c) in ((9 + ox[i] * 2, 22 + oy[i] * 2, 5, 4, SKIN), (9 - ox[i] * 2, 22 - oy[i] * 2, 4, 3, HAIR)):
            for y in range(py, py + ph):
                for x in range(px, px + pw):
                    if inside(x, y):
                        d[(x, y)] = c
        line = ring(d, set())
        for layer in (line, d):
            for (x, y), c in layer.items():
                im.putpixel((i * W + x, y), c)
    return im


NAMES = [("legs", 3), ("torso", 3), ("shade", 3), ("head", 1), ("hair", 4), ("hairback", [1, 2]),
         ("eyes", 3), ("acc", [1, 2, 3]), ("hat", [1, 2, 3, 4])]


def all_sheets():
    out = {}
    for part, styles in NAMES:
        if part == "head":
            out["head"] = sheet_for("head", 0)
            continue
        for s in (range(styles) if isinstance(styles, int) else styles):
            out["%s_%d" % (part, s)] = sheet_for(part, s)
    out["arm"] = sheet_for("arm", 0)
    out["body"] = body_sheet()
    return out


# ---------- 미리보기 (HeroArt.Build 와 같은 겹침) ----------
def compose(sheets, look, column, row, colors):
    """look: dict(bottom, top, hair, eyes, acc, hat). row 0=옆, 1=앞, 2=뒤"""
    front = row == 1
    back = row == 2
    names = []
    if back:
        names = ["legs_%d" % look["bottom"], "arm", "torso_%d" % look["top"], "shade_%d" % look["top"]]
        if look["acc"] == 1:
            names.append("acc_1")
        names += ["head*", "hair_%d" % look["hair"]]
        if look["hair"] in (1, 2):
            names.append("hairback_%d" % look["hair"])
        if look["hat"]:
            names.append("hat_%d" % look["hat"])
    else:
        names = ["legs_%d" % look["bottom"]]
        if front:
            names.append("arm")
        names += ["torso_%d" % look["top"], "shade_%d" % look["top"]]
        if look["acc"] == 1:
            names.append("acc_1")
        if look["hair"] in (1, 2):
            names.append("hairback_%d" % look["hair"])
        names += ["head", "hair_%d" % look["hair"], "eyes_%d" % look["eyes"]]
        if look["acc"] >= 2:
            names.append("acc_%d" % look["acc"])
        if look["hat"]:
            names.append("hat_%d" % look["hat"])
        if not front:
            names.append("arm")
    cell = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    srow = 0 if row == 0 else 1
    for n in names:
        key = n.rstrip("*")
        sh = sheets[key]
        for y in range(H):
            for x in range(W):
                c = sh.getpixel((column * W + x, srow * H + y))
                if c[3] == 0:
                    continue
                if n.endswith("*"):
                    c = colors["hair"]
                elif c[3] == 255:
                    c = recolor(c, colors)
                    cell.putpixel((x, y), c)
                    continue
                if c[3] != 255:
                    base = cell.getpixel((x, y))
                    a = c[3] / 255.0
                    mix = tuple(int(base[i] * (1 - a) + c[i] * a) for i in range(3)) + (max(base[3], c[3]),)
                    cell.putpixel((x, y), mix)
                else:
                    cell.putpixel((x, y), c)
    return cell


def recolor(c, colors):
    if c == FOLD:
        p = colors["pants"]
        return (int(p[0] * 0.7), int(p[1] * 0.7), int(p[2] * 0.7), 255)
    for mark, key in ((SKIN, "skin"), (HAIR, "hair"), (TOP, "top"), (PANTS, "pants")):
        if c == mark:
            return colors[key]
    return c


GAME = dict(skin=hx("#f6d3b3"), hair=hx("#3a2a1a"), top=hx("#1f6fd1"), pants=hx("#2b3550"))
SKETCH = dict(skin=hx("#ffdccb"), hair=hx("#7a5545"), top=hx("#8ec5ff"), pants=hx("#fff0b8"))


def preview(sheets, colors, path, scale=6, bg=(205, 238, 176)):
    looks = [dict(bottom=0, top=0, hair=0, eyes=0, acc=0, hat=0),
             dict(bottom=1, top=1, hair=1, eyes=1, acc=1, hat=1),
             dict(bottom=2, top=2, hair=2, eyes=2, acc=2, hat=2),
             dict(bottom=0, top=0, hair=3, eyes=0, acc=3, hat=4),
             dict(bottom=1, top=0, hair=0, eyes=0, acc=0, hat=3)]
    rows = []
    for look in looks:
        for r in (1, 0, 2):
            rows.append([compose(sheets, look, c, r, colors) for c in range(COLS)])
    cv = Image.new("RGBA", (COLS * (W + 1), len(rows) * (H + 1)), bg + (255,))
    for j, r in enumerate(rows):
        for i, im in enumerate(r):
            cv.alpha_composite(im, (i * (W + 1), j * (H + 1)))
    cv = cv.resize((cv.width * scale, cv.height * scale), Image.NEAREST)
    cv.save(path)


def main():
    argv = sys.argv[1:]
    path = None
    if "--preview" in argv:
        i = argv.index("--preview")
        path = argv[i + 1]
        del argv[i:i + 2]
    args = [a for a in argv if not a.startswith("--")]
    out = args[0] if args else OUT
    sheets = all_sheets()
    if path:
        preview(sheets, SKETCH if "--sketch" in sys.argv else GAME, path)
        return
    os.makedirs(out, exist_ok=True)
    for name, im in sheets.items():
        im.save(os.path.join(out, name + ".png"))
    print(len(sheets), "files ->", out)


if __name__ == "__main__":
    main()
