"""상시 화면(HUD) 나무 틀 도트 그림 — python Tools/draw_hud_wood.py
기록 책(draw_record_book.py)과 같은 팔레트: 진한 호두색 나무 + 크림 종이. 1도트 = 캔버스 1칸(640x360 기준).
만드는 파일 (Assets/Erth/Resources/Art), 9칸 늘림 틀:
  ui_hud_frame   나무 틀 + 크림 종이 (상자)        24x24 테두리 8
  ui_hud_wood    나무 틀 + 어두운 속 (건설 막대)     24x24 테두리 8
  ui_hud_paper   둥근 종이 (안내 · 칸)               20x20 테두리 8
  ui_hud_button  둥근 나무 버튼                      24x24 테두리 9
  ui_hud_ribbon  빨간 리본 (오른쪽 끝 홈)            40x16 왼쪽 4 · 오른쪽 10
  ui_hud_bar     막대 틀                             12x8 테두리 3
"""
import math
import os
from PIL import Image, ImageDraw

OUT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Erth", "Resources", "Art")

OUT = (0x2e, 0x1a, 0x0c)
WOOD = (0x7a, 0x4a, 0x2a)
WHI = (0x9a, 0x66, 0x3e)
WSH = (0x55, 0x32, 0x1a)
PAPER = (0xf6, 0xe6, 0xc4)
PAPER_LINE = (0xd9, 0xa5, 0x74)
DARK = (0x3a, 0x22, 0x10)
RED = (0xe0, 0x50, 0x5f)
RED_DARK = (0xb0, 0x30, 0x40)


def rgba(c, a=255):
    return (c[0], c[1], c[2], a)


def offs(r):
    return [r - round(math.sqrt(max(0, r * r - (r - i - 0.5) ** 2))) for i in range(r)]


def shape(d, x0, y0, x1, y1, r, c):
    o = offs(r)
    for y in range(y0, y1 + 1):
        i = min(y - y0, y1 - y)
        k = o[i] if i < r else 0
        d.line([(x0 + k, y), (x1 - k, y)], fill=rgba(c))


def rr(d, x0, y0, x1, y1, r, fill, out=OUT):
    shape(d, x0, y0, x1, y1, r, out)
    shape(d, x0 + 1, y0 + 1, x1 - 1, y1 - 1, max(r - 1, 1), fill)


def new(w, h):
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def save(im, name):
    im.save(os.path.join(OUT_DIR, name + ".png"))


def wood_frame(name, inner_fill, inner_line, size=24, r=6, pad=4):
    im, d = new(size, size)
    rr(d, 0, 0, size - 1, size - 1, r, WOOD)
    d.line([(r, 1), (size - 1 - r, 1)], fill=rgba(WHI))
    d.line([(r, size - 2), (size - 1 - r, size - 2)], fill=rgba(WSH))
    rr(d, pad, pad, size - 1 - pad, size - 1 - pad, max(r - 2, 2), inner_fill, inner_line)
    save(im, name)


def paper():
    im, d = new(20, 20)
    rr(d, 0, 0, 19, 19, 8, PAPER)
    shape(d, 1, 1, 18, 18, 7, PAPER)
    # 안쪽 가는 선
    shape(d, 3, 3, 16, 16, 5, PAPER_LINE)
    shape(d, 4, 4, 15, 15, 4, PAPER)
    save(im, "ui_hud_paper")


def button():
    im, d = new(24, 24)
    rr(d, 0, 0, 23, 23, 9, WOOD)
    d.line([(9, 1), (14, 1)], fill=rgba(WHI))
    d.line([(8, 2), (15, 2)], fill=rgba(WHI))
    d.line([(9, 22), (14, 22)], fill=rgba(WSH))
    d.line([(8, 21), (15, 21)], fill=rgba(WSH))
    save(im, "ui_hud_button")


def ribbon():
    im, d = new(40, 16)
    pts = [(0, 0), (39, 0), (31, 7), (39, 15), (0, 15)]
    d.polygon(pts, fill=rgba(RED), outline=rgba(OUT))
    d.line([(1, 1), (37, 1)], fill=rgba((0xf0, 0x80, 0x88)))
    d.line([(1, 14), (37, 14)], fill=rgba(RED_DARK))
    save(im, "ui_hud_ribbon")


def bar():
    im, d = new(12, 8)
    rr(d, 0, 0, 11, 7, 2, DARK, OUT)
    save(im, "ui_hud_bar")


if __name__ == "__main__":
    wood_frame("ui_hud_frame", PAPER, WSH)
    wood_frame("ui_hud_wood", DARK, OUT)
    paper()
    button()
    ribbon()
    bar()
    print("ok")
