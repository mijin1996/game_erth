"""건설 상점 창 도트 그림 — python Tools/draw_build_shop.py
기록 책(draw_record_book.py)과 같은 팔레트 · 같은 도구를 쓴다: 진한 호두색 나무 + 크림 종이. 1도트 = 캔버스 1칸(640x360 기준).
만드는 파일 (Assets/Erth/Resources/Art):
  ui_shop_frame       가로 창 (나무 틀 + 가운데 접힌 두 쪽)   640x360
  ui_shop_frame_tall  세로 창 (한 장 종이 + 가운데 가로 접힘선) 344x590
  ui_shop_ribbon      빨간 리본 제목                          180x28
  ui_shop_close       둥근 닫기 버튼 (X)                     24x24
  ui_shop_card        카드 (모서리 6 늘림)                    16x16
  ui_shop_card_sel    고른 카드 — 노란 채움, 테두리 틀 없음    16x16
  ui_shop_button_on / ui_shop_button_off  짓기 버튼 (초록 · 회색)  24x16
  ui_shop_mark_ok / ui_shop_mark_no       ✓ ✗ (글꼴에 글리프가 없어 그림으로)  11x10
  ui_shop_confirm_ok / _off / _no         배치 확정 단추 위 큰 ✓(크림 · 회색) ✗(크림)  24x22
  ui_shop_dot_on / ui_shop_dot_off        단계 점                9x9
"""
import os
from PIL import Image, ImageDraw
from draw_record_book import (OUT, WOOD, WHI, WSH, PAPER, PAPER2, GOLD, RED, WHITE, OUT_DIR,
                              rgba, lerp, shape, rr, new, save, meta)

RED_DARK = (0xb0, 0x30, 0x40)
RED_LIGHT = (0xf0, 0x80, 0x88)
GREEN = (0x6c, 0xc0, 0x5a)
GREEN_LIGHT = (0xa4, 0xe0, 0x8c)
GREEN_DARK = (0x3a, 0x8a, 0x3a)
CARD = (0xec, 0xd6, 0xa8)
GRAY = (0xc9, 0xbc, 0xa0)
GRAY_DARK = (0x8a, 0x7a, 0x5e)
MARK_OK = (0x3a, 0x9a, 0x46)
MARK_NO = (0xd8, 0x44, 0x4f)
DOT_ON = (0x7a, 0x4a, 0x2a)


def wood_body(d, w, h):
    """나무 틀 + 크림 종이 (프레임 공통). 종이는 (10,10)~(w-11,h-11)."""
    rr(d, 0, 0, w - 1, h - 1, 9, WOOD)
    d.line([(10, 1), (w - 11, 1)], fill=rgba(WHI))
    d.line([(10, h - 2), (w - 11, h - 2)], fill=rgba(WSH))
    rr(d, 9, 9, w - 10, h - 10, 5, PAPER, WSH)


def shadowed(w, h):
    im = Image.new("RGBA", (w + 8, h + 8), (0, 0, 0, 0))
    return im


def frame():
    W, H = 640, 360
    im, d = new(W, H)
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sh)
    shape(sd, 32, 16, 612, 354, 9, (0, 0, 0))
    sh.putalpha(sh.getchannel("A").point(lambda v: 70 if v else 0))
    im.alpha_composite(sh)
    d = ImageDraw.Draw(im)
    # 나무 틀 30..610 x 12..350, 종이 40..600 x 22..340
    rr(d, 30, 12, 610, 350, 9, WOOD)
    d.line([(40, 13), (600, 13)], fill=rgba(WHI))
    d.line([(40, 349), (600, 349)], fill=rgba(WSH))
    rr(d, 40, 22, 600, 340, 5, PAPER, WSH)
    # 두 쪽: 가운데로 갈수록 그늘
    for x in range(41, 600):
        t = abs(x - 320) / 280.0
        if t < 0.1:
            shade = lerp(PAPER, lerp(PAPER2, WSH, 0.35), (1 - t / 0.1) ** 1.5)
            d.line([(x, 23), (x, 339)], fill=rgba(shade))
    d.line([(320, 24), (320, 338)], fill=rgba(WSH))
    d.line([(319, 24), (319, 338)], fill=rgba(PAPER2))
    for yy in (34, 90, 150, 210, 270, 326):
        d.rectangle((318, yy, 322, yy + 3), fill=rgba(WSH), outline=rgba(OUT))
    save(im, "ui_shop_frame")


def frame_tall():
    W, H = 344, 590
    im, d = new(W, H)
    wood_body(d, W, H)
    for y in range(11, H - 10):
        t = abs(y - 332) / 40.0
        if t < 0.1 * 6:
            pass
    # 위 쪽 / 아래 쪽 사이 접힘선 (가로)
    for y in range(300, 345):
        t = abs(y - 330) / 30.0
        if t < 1:
            d.line([(10, y), (W - 11, y)], fill=rgba(lerp(PAPER, lerp(PAPER2, WSH, 0.3), (1 - t) ** 2.2 * 0.7)))
    d.line([(10, 330), (W - 11, 330)], fill=rgba(WSH))
    d.line([(10, 329), (W - 11, 329)], fill=rgba(PAPER2))
    for xx in (40, 120, 172, 224, 304):
        d.rectangle((xx, 328, xx + 3, 332), fill=rgba(WSH), outline=rgba(OUT))
    save(im, "ui_shop_frame_tall")


def ribbon():
    im, d = new(180, 28)
    # 뒤쪽 꼬리 (어두운 빨강) — 양 끝에 V 홈
    for side in (0, 1):
        x0, x1 = (0, 19) if side == 0 else (160, 179)
        pts = [(x0, 5), (x1, 5), (x1, 27), (x0, 27)]
        if side == 0:
            pts = [(0, 5), (19, 5), (19, 27), (0, 27), (5, 16)]
        else:
            pts = [(160, 5), (179, 5), (174, 16), (179, 27), (160, 27)]
        d.polygon(pts, fill=rgba(RED_DARK), outline=rgba(OUT))
    # 앞 몸통
    d.rectangle((12, 0, 167, 23), fill=rgba(RED), outline=rgba(OUT))
    d.line([(13, 1), (166, 1)], fill=rgba(RED_LIGHT))
    d.line([(13, 22), (166, 22)], fill=rgba(RED_DARK))
    # 꼬리 접힌 자리 삼각형
    d.polygon([(12, 23), (19, 23), (19, 27)], fill=rgba(OUT))
    d.polygon([(167, 23), (160, 23), (160, 27)], fill=rgba(OUT))
    save(im, "ui_shop_ribbon")


def close():
    im, d = new(24, 24)
    d.ellipse((0, 0, 23, 23), fill=rgba(WOOD), outline=rgba(OUT))
    d.arc((2, 2, 21, 21), 200, 340, fill=rgba(WHI))
    d.arc((2, 2, 21, 21), 20, 160, fill=rgba(WSH))
    for i in range(8):
        for t in (0, 1):
            d.point((8 + i, 8 + i + t - 0), fill=rgba(PAPER))
            d.point((15 - i, 8 + i + t), fill=rgba(PAPER))
    save(im, "ui_shop_close")


def card():
    im, d = new(16, 16)
    rr(d, 0, 0, 15, 15, 5, CARD, OUT)
    save(im, "ui_shop_card")
    im, d = new(16, 16)
    shape(d, 0, 0, 15, 15, 5, GOLD)   # 고른 카드: 노란 채움만 (테두리 틀 없음)
    save(im, "ui_shop_card_sel")


def buttons():
    im, d = new(24, 16)
    rr(d, 0, 0, 23, 15, 5, GREEN, OUT)
    d.line([(4, 1), (19, 1)], fill=rgba(GREEN_LIGHT))
    d.line([(4, 14), (19, 14)], fill=rgba(GREEN_DARK))
    save(im, "ui_shop_button_on")
    im, d = new(24, 16)
    rr(d, 0, 0, 23, 15, 5, GRAY, GRAY_DARK)
    save(im, "ui_shop_button_off")


def marks():
    im, d = new(11, 10)
    for i, (x, y) in enumerate([(0, 5), (1, 6), (2, 7), (3, 8), (4, 7), (5, 6), (6, 5), (7, 4), (8, 3), (9, 2), (10, 1)]):
        d.point((x, y), fill=rgba(MARK_OK))
        d.point((x, y - 1), fill=rgba(MARK_OK))
    save(im, "ui_shop_mark_ok")
    im, d = new(11, 10)
    for i in range(9):
        for t in (0, 1):
            d.point((1 + i + t, 0 + i), fill=rgba(MARK_NO))
            d.point((9 - i + t, 0 + i), fill=rgba(MARK_NO))
    save(im, "ui_shop_mark_no")


CREAM_MARK = (0xff, 0xf4, 0xd6)
MARK_SHADOW = (0x2e, 0x1a, 0x0c)


def confirm_mark(name, points, color):
    """배치 확정 단추 위의 큰 ✓ ✗ (작은 표시 그림의 2배, 크림색 + 아래 오른쪽 1칸 진한 그림자)."""
    im, d = new(24, 22)
    for dx, dy, c in ((1, 1, MARK_SHADOW), (0, 0, color)):
        for (x, y) in points:
            d.rectangle((x * 2 + dx, y * 2 + dy, x * 2 + dx + 1, y * 2 + dy + 1), fill=rgba(c))
    save(im, name)


def confirm_marks():
    ok = []
    for x, y in [(0, 5), (1, 6), (2, 7), (3, 8), (4, 7), (5, 6), (6, 5), (7, 4), (8, 3), (9, 2), (10, 1)]:
        ok += [(x, y), (x, y - 1)]
    no = []
    for i in range(9):
        for t in (0, 1):
            no += [(1 + i + t, i), (9 - i + t, i)]
    confirm_mark("ui_shop_confirm_ok", ok, CREAM_MARK)
    confirm_mark("ui_shop_confirm_off", ok, GRAY_DARK)
    confirm_mark("ui_shop_confirm_no", no, CREAM_MARK)


def dots():
    im, d = new(9, 9)
    d.ellipse((0, 0, 8, 8), fill=rgba(DOT_ON), outline=rgba(OUT))
    d.point((2, 2), fill=rgba(WHI))
    save(im, "ui_shop_dot_on")
    im, d = new(9, 9)
    d.ellipse((0, 0, 8, 8), fill=(0, 0, 0, 0), outline=rgba(WSH))
    save(im, "ui_shop_dot_off")


SLICED = {"ui_shop_card": 6, "ui_shop_card_sel": 6, "ui_shop_button_on": 6, "ui_shop_button_off": 6}
NAMES = ["ui_shop_frame", "ui_shop_frame_tall", "ui_shop_ribbon", "ui_shop_close", "ui_shop_mark_ok", "ui_shop_mark_no",
         "ui_shop_dot_on", "ui_shop_dot_off", "ui_shop_confirm_ok", "ui_shop_confirm_off", "ui_shop_confirm_no"] + list(SLICED)

if __name__ == "__main__":
    os.makedirs(OUT_DIR, exist_ok=True)
    frame()
    frame_tall()
    ribbon()
    close()
    card()
    buttons()
    marks()
    confirm_marks()
    dots()
    for n in NAMES:
        meta(n, SLICED.get(n, 0))
    print("wrote", len(NAMES), "sprites to", os.path.normpath(OUT_DIR))
