"""기록 창 '펼친 책' 도트 그림 — python Tools/draw_record_book.py
640x360 기준 화면에 1도트 = 1칸으로 그린다 (붉은 가죽 표지 + 겹겹 종이 단면 + 어두운 책등 + 크림 종이).
만드는 파일 (Assets/Erth/Resources/Art): ui_book_frame(+_tall), ui_book_tab(+_sel, _top, _top_sel), ui_book_badge,
ui_book_card, ui_book_card_lock, ui_book_card_sel, ui_book_chip, ui_book_chip_sel, ui_book_box,
ui_book_turn_1~6 · ui_book_turn_tall_1~6 (쪽 넘김 6장: 책 위에 덮는 투명 그림)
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
PAPER2 = (0xe6, 0xd0, 0xa4)
GOLD = (0xff, 0xd2, 0x3f)
GOLD_DARK = (0xc9, 0x94, 0x1a)
TAB = (0xe8, 0xc8, 0x8f)
RED = (0xe0, 0x50, 0x5f)
WHITE = (255, 255, 255)

# 가로 책 (표지 26..634 x 6..334, 종이 단면 38..622 x 15..318, 쪽 56..604 x 21..300, 책등 x=330) — RecordBookLayout.Landscape 와 같은 자리
CV = (26, 6, 634, 334)
PG = (56, 21, 604, 300)
ST = (PG[0] - 18, PG[1] - 6, PG[2] + 18, PG[3] + 18)
XM = (PG[0] + PG[2] + 1) // 2
DIP_MAX = 13


def rgba(c, a=255):
    return (c[0], c[1], c[2], a)


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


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


# 표지 가죽 (기존 리본 빨강보다 조금 어둡게) · 종이 단면 · 책등
LEATHER = (0x9c, 0x2f, 0x3b)
LEATHER_HI = (0xb9, 0x45, 0x4e)
LEATHER_SH = (0x72, 0x20, 0x2c)
LEATHER_DEEP = (0x52, 0x16, 0x20)
EDGE_CYCLE = [(0xf0, 0xc8, 0x98), (0xc8, 0x96, 0x5a), (0x8a, 0x5a, 0x34), (0xc8, 0x96, 0x5a)]   # 살구 · 연갈색 · 진갈색 줄
STACK_BASE = (0x3a, 0x22, 0x14)
SPINE = (0x3a, 0x1c, 0x16)
SPINE_EDGE = (0x9a, 0x66, 0x3e)
CURL_BACK = (0xe8, 0xd2, 0xa0)
CURL_FRONT = (0xfb, 0xf0, 0xd2)


def noise(x, y):
    """같은 자리는 늘 같은 값 (그림이 매번 똑같이 그려지게)"""
    return (x * 73856093 ^ y * 19349663) % 97


def dip(x):
    half = (PG[2] - PG[0]) / 2
    t = min(1.0, abs(x - XM) / half)
    return round(DIP_MAX * (1 - t) ** 2.4)


def cover_and_stack(im, cv, st, pg):
    """두꺼운 붉은 가죽 표지 + 쪽 바깥에 여러 겹 쌓인 종이 단면 (위쪽 모서리는 비스듬히)."""
    d = ImageDraw.Draw(im)
    rr(d, cv[0] + 4, cv[3] - 4, cv[2] - 4, cv[3] + 9, 6, LEATHER_SH)   # 아랫단 (표지 두께)
    d.line([(cv[0] + 10, cv[3] + 6), (cv[2] - 10, cv[3] + 6)], fill=rgba(LEATHER_DEEP))
    rr(d, cv[0], cv[1], cv[2], cv[3], 14, LEATHER)
    for y in range(cv[1] + 1, cv[3]):
        for x in range(cv[0] + 1, cv[2]):
            if im.getpixel((x, y))[:3] != LEATHER:
                continue
            n = noise(x, y)
            if n < 6:
                im.putpixel((x, y), rgba(LEATHER_HI))
            elif n > 89:
                im.putpixel((x, y), rgba(LEATHER_SH))
    d.line([(cv[0] + 14, cv[1] + 1), (cv[2] - 14, cv[1] + 1)], fill=rgba(LEATHER_HI))
    d.line([(cv[0] + 1, cv[1] + 14), (cv[0] + 1, cv[3] - 14)], fill=rgba(LEATHER_HI))
    d.line([(cv[2] - 1, cv[1] + 14), (cv[2] - 1, cv[3] - 14)], fill=rgba(LEATHER_SH))
    d.line([(cv[0] + 14, cv[3] - 1), (cv[2] - 14, cv[3] - 1)], fill=rgba(LEATHER_SH))
    d.rectangle((cv[0] + 4, cv[1] + 4, cv[2] - 4, cv[3] - 4), outline=rgba(LEATHER_SH))   # 안쪽 장식 줄
    d.rectangle((st[0] - 1, st[1] - 1, st[2] + 1, st[3] + 1), outline=rgba(OUT), fill=rgba(STACK_BASE))
    for y in range(st[1], st[3] + 1):
        for x in range(st[0], st[2] + 1):
            cut = max(0, (20 - min(x - st[0], st[2] - x)) // 2)
            if y < st[1] + cut:
                im.putpixel((x, y), rgba(LEATHER_SH))
                continue
            dist = max(pg[0] - x, x - pg[2], pg[1] - y, y - pg[3], 0)
            if dist > 0:
                c = EDGE_CYCLE[(dist - 1) % 4]
                im.putpixel((x, y), rgba(lerp(c, WSH, 0.25) if noise(x, y) < 4 else c))


def gold_corners(d, cv):
    length, thick = 20, 4
    for cx, cy, sx, sy in [(cv[0], cv[1], 1, 1), (cv[2], cv[1], -1, 1), (cv[0], cv[3], 1, -1), (cv[2], cv[3], -1, -1)]:
        for i in range(length):
            for j in range(thick):
                c = rgba(GOLD if j < thick - 1 else GOLD_DARK)
                d.point((cx + sx * (1 + i), cy + sy * (1 + j)), fill=c)
                d.point((cx + sx * (1 + j), cy + sy * (1 + i)), fill=c)
        for i in range(6):
            for j in range(6):
                d.point((cx + sx * (1 + i), cy + sy * (1 + j)), fill=rgba(GOLD if i + j < 8 else GOLD_DARK))
        d.point((cx + sx * 3, cy + sy * 3), fill=rgba(OUT))


def bottom_cap(d, cx, cover_bottom, ribbon_top):
    """책 아래로 튀어나온 책등 장식과 붉은 책갈피 리본"""
    rr(d, cx - 30, cover_bottom - 4, cx + 30, cover_bottom + 16, 6, LEATHER_SH)
    d.rectangle((cx - 22, cover_bottom + 5, cx + 22, cover_bottom + 8), fill=rgba(GOLD))
    d.line([(cx - 22, cover_bottom + 9), (cx + 22, cover_bottom + 9)], fill=rgba(GOLD_DARK))
    d.line([(cx - 26, cover_bottom - 2), (cx + 26, cover_bottom - 2)], fill=rgba(LEATHER_HI))
    rx = cx + 10
    d.polygon([(rx, ribbon_top), (rx + 12, ribbon_top), (rx + 12, cover_bottom + 24), (rx + 6, cover_bottom + 17), (rx, cover_bottom + 24)], fill=rgba(RED), outline=rgba(OUT))


def faint_lines(im, x0, x1, y0, y1, skip):
    """쪽에 아주 연한 글줄 무늬 (글자 칸 뒤라 눈에 안 띄게)"""
    for y in range(y0, y1, 7):
        x = x0
        while x < x1:
            n = noise(x, y)
            w = 6 + n % 14
            if n % 5 != 0:
                for xx in range(x, min(x + w, x1)):
                    if skip(xx, y):
                        continue
                    r, g, b, a = im.getpixel((xx, y))
                    if a:
                        im.putpixel((xx, y), rgba(lerp((r, g, b), WSH, 0.07)))
            x += w + 3 + n % 4


def page_curl(d, x1, y1):
    """오른쪽 아래 말린 모서리 (여기를 누르면 다음 쪽)"""
    d.polygon([(x1 - 1, y1 - 24), (x1 - 1, y1 - 1), (x1 - 24, y1 - 1)], fill=rgba(CURL_BACK), outline=rgba(WSH))
    d.polygon([(x1 - 1, y1 - 24), (x1 - 24, y1 - 1), (x1 - 24, y1 - 22)], fill=rgba(CURL_FRONT), outline=rgba(WSH))


def shadow(im, cv, extra):
    sh = Image.new("RGBA", im.size, (0, 0, 0, 0))
    shape(ImageDraw.Draw(sh), cv[0] + 8, cv[1] + 14, cv[2] + 6, cv[3] + extra, 14, (0, 0, 0))
    sh.putalpha(sh.getchannel("A").point(lambda v: 80 if v else 0))
    im.alpha_composite(sh)


def frame():
    im, d = new(640, 360)
    shadow(im, CV, 18)
    cover_and_stack(im, CV, ST, PG)
    d = ImageDraw.Draw(im)
    for x in range(PG[0], PG[2] + 1):
        near = max(0, 1 - abs(x - XM) / 78) ** 1.7
        shade = lerp(PAPER, lerp(PAPER2, WSH, 0.5), near)
        jag = 1 if (x // 11 + noise(x // 11, 3)) % 7 == 0 else 0   # 위 모서리가 살짝 들쭉날쭉
        top = PG[1] + dip(x) + jag + max(0, (10 - min(x - PG[0], PG[2] - x)) // 3)
        bottom = PG[3] - dip(x)
        d.line([(x, top), (x, bottom)], fill=rgba(shade))
        d.point((x, top - 1), fill=rgba(OUT))
        d.point((x, bottom + 1), fill=rgba(OUT))
    d.line([(PG[0], PG[1] + dip(PG[0]) + 3), (PG[0], PG[3])], fill=rgba(WSH))
    d.line([(PG[2], PG[1] + dip(PG[2]) + 3), (PG[2], PG[3])], fill=rgba(WSH))
    faint_lines(im, PG[0] + 8, PG[2] - 8, PG[1] + 14, PG[3] - 8, lambda x, y: abs(x - XM) < 12)
    d = ImageDraw.Draw(im)
    d.rectangle((XM - 8, ST[1] - 1, XM + 8, ST[3] + 2), fill=rgba(SPINE_EDGE), outline=rgba(OUT))   # 책등 (어두운 제본 골)
    d.rectangle((XM - 6, ST[1], XM + 6, ST[3] + 1), fill=rgba(SPINE))
    d.line([(XM - 6, ST[1]), (XM - 6, ST[3] + 1)], fill=rgba(lerp(SPINE, SPINE_EDGE, 0.4)))
    for yy in range(ST[1] + 8, ST[3] - 4, 26):
        d.rectangle((XM - 3, yy, XM + 3, yy + 6), fill=rgba(OUT))
    gold_corners(d, CV)
    bottom_cap(d, XM, CV[3], PG[3] - 10)
    page_curl(d, PG[2], PG[3])
    save(im, "ui_book_frame")


def tab(selected):
    """탭 칸은 둘 다 48x42 (자리가 안 변하게). 고르지 않은 탭은 왼쪽 6도트가 비어 덜 튀어나온다."""
    im, d = new(48, 42)
    x0 = 0 if selected else 6
    w = 48 - x0
    fill = GOLD if selected else TAB
    rr(d, x0, 0, 47, 41, 7, fill)
    d.rectangle((40, 1, 47, 40), fill=rgba(fill))
    d.line([(47, 1), (47, 40)], fill=rgba(OUT))
    d.line([(x0 + 7, 1), (46, 1)], fill=rgba(lerp(fill, WHITE, 0.45)))
    d.line([(x0 + 7, 40), (46, 40)], fill=rgba(GOLD_DARK if selected else lerp(TAB, WSH, 0.35)))
    save(im, "ui_book_tab_sel" if selected else "ui_book_tab")


def badge():
    im, d = new(14, 14)
    d.ellipse((0, 0, 13, 13), fill=rgba(RED), outline=rgba(OUT))
    d.point((3, 3), fill=rgba((0xff, 0xa0, 0xa8)))
    save(im, "ui_book_badge")


def card(name, fill, out, w=16, h=16, r=5, extra=None):
    im, d = new(w, h)
    rr(d, 0, 0, w - 1, h - 1, r, fill, out)
    if extra:
        extra(d, w, h)
    save(im, name)


def cards():
    card("ui_book_card", WHITE, OUT)
    card("ui_book_card_lock", PAPER2, WSH)

    def gold_ring(d, w, h):
        shape(d, 1, 1, w - 2, h - 2, 4, GOLD)
        shape(d, 2, 2, w - 3, h - 3, 3, WHITE)
    card("ui_book_card_sel", WHITE, OUT, extra=gold_ring)
    card("ui_book_chip", TAB, OUT, r=6)
    card("ui_book_chip_sel", GOLD, OUT, r=6)
    card("ui_book_box", PAPER2, WSH, r=5)


# ---- 세로 화면용: 두 쪽이 위아래로 쌓인 책 (344x590) + 위쪽에 튀어나온 책갈피 탭 — 표지 · 단면 · 책등 규칙은 가로와 같다
TW, TH = 344, 590
TCV = (1, 30, 343, 578)
TPG = (18, 46, 326, 552)
TST = (TPG[0] - 9, TPG[1] - 6, TPG[2] + 9, TPG[3] + 14)
TYM = (TPG[1] + TPG[3] + 1) // 2
TDIP_MAX = 10


def tdip(y):
    half = (TPG[3] - TPG[1]) / 2
    t = min(1.0, abs(y - TYM) / half)
    return round(TDIP_MAX * (1 - t) ** 2.4)


def frame_tall():
    im, d = new(TW, TH)
    shadow(im, TCV, 10)
    cover_and_stack(im, TCV, TST, TPG)
    d = ImageDraw.Draw(im)
    for y in range(TPG[1], TPG[3] + 1):
        near = max(0, 1 - abs(y - TYM) / 78) ** 1.7
        shade = lerp(PAPER, lerp(PAPER2, WSH, 0.5), near)
        jag = 1 if (y // 11 + noise(3, y // 11)) % 7 == 0 else 0
        corner = max(0, (10 - min(y - TPG[1], TPG[3] - y)) // 3)
        left = TPG[0] + tdip(y) + jag + corner
        right = TPG[2] - tdip(y) - corner
        d.line([(left, y), (right, y)], fill=rgba(shade))
        d.point((left - 1, y), fill=rgba(OUT))
        d.point((right + 1, y), fill=rgba(OUT))
    d.line([(TPG[0] + 3, TPG[1]), (TPG[2] - 3, TPG[1])], fill=rgba(WSH))
    d.line([(TPG[0] + 3, TPG[3]), (TPG[2] - 3, TPG[3])], fill=rgba(WSH))
    faint_lines(im, TPG[0] + 8, TPG[2] - 8, TPG[1] + 14, TPG[3] - 8, lambda x, y: abs(y - TYM) < 12)
    d = ImageDraw.Draw(im)
    d.rectangle((TST[0] - 1, TYM - 8, TST[2] + 1, TYM + 8), fill=rgba(SPINE_EDGE), outline=rgba(OUT))   # 책등 (가운데 가로 골)
    d.rectangle((TST[0], TYM - 6, TST[2], TYM + 6), fill=rgba(SPINE))
    d.line([(TST[0], TYM - 6), (TST[2], TYM - 6)], fill=rgba(lerp(SPINE, SPINE_EDGE, 0.4)))
    for xx in range(TST[0] + 10, TST[2] - 10, 28):
        d.rectangle((xx, TYM - 3, xx + 6, TYM + 3), fill=rgba(OUT))
    gold_corners(d, TCV)
    bottom_cap(d, TW // 2, TCV[3] - 6, TPG[3] - 6)
    page_curl(d, TPG[2], TPG[3])
    save(im, "ui_book_frame_tall")


# ---- 쪽 넘김: 책장을 넘기는 6장 (쪽 자리 크기, 위에 덮는 투명 그림). 시작 · 끝 장은 책 그림 그대로라 넘기는 중간 6장만 굽는다
TURN_PROGRESS = [0.14, 0.30, 0.46, 0.54, 0.70, 0.86]


def turn_leaf(length, across, p):
    """넘어가는 한 장. 책등이 가운데(x=length)이고 오른쪽 쪽이 왼쪽으로 넘어간다. 캔버스 (2*length, across)."""
    im, d = new(2 * length, across)
    top, bottom = 2, across - 3
    width = length - 3
    th = p * math.pi
    bend = 0.55 * math.sin(th)
    steps = width * 2
    pts = []
    x = float(length)
    for i in range(steps + 1):
        u = i / steps
        phi = th - bend * (1 - u)   # 책등 쪽은 덜 들리고 끝은 더 들려 휜다
        if i > 0:
            x += (width / steps) * math.cos(phi)
        f = 1 - 0.10 * math.sin(phi) * u
        mid = (top + bottom) / 2
        half = (bottom - top) / 2 * f
        lift = 6 * math.sin(th) * u
        pts.append((x, mid - half - lift, mid + half - lift, phi, u))
    tip = pts[-1][0]
    sh = Image.new("RGBA", im.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(sh)
    for k in range(14):
        a = int(70 * (1 - k / 14) * math.sin(th) ** 0.6)
        xx = round(tip + (k + 1)) if p < 0.5 else round(tip - (k + 1))
        if 0 <= xx < im.width:
            sd.line([(xx, top + 4), (xx, bottom - 2)], fill=(30, 16, 8, a))
    im.alpha_composite(sh)
    d = ImageDraw.Draw(im)
    for (xa, t0, b0, phi, u), (xb, _, _, _, _) in zip(pts, pts[1:]):
        is_back = math.cos(phi) < 0
        if is_back:
            c = lerp(PAPER2, WSH, 0.18 + 0.22 * u)
        else:
            c = lerp(PAPER, PAPER2, 0.25 * (1 - u)) if u < 0.85 else lerp(PAPER, (255, 248, 226), 0.6)
        for xx in range(round(min(xa, xb)), round(max(xa, xb)) + 1):
            d.line([(xx, t0), (xx, b0)], fill=rgba(c))
            d.point((xx, round(t0)), fill=rgba(WSH))
            d.point((xx, round(b0)), fill=rgba(WSH))
    xt, t, b = pts[-1][0], pts[-1][1], pts[-1][2]
    d.line([(round(xt), round(t)), (round(xt), round(b))], fill=rgba(WSH))
    for xa, t0, b0, phi, u in pts[::18]:
        if math.cos(phi) < 0:
            for y in range(int(t0) + 14, int(b0) - 8, 9):
                d.point((round(xa), y), fill=rgba(lerp(PAPER2, WSH, 0.5)))
    return im


def turns():
    land_w, land_h = PG[2] - PG[0], PG[3] - PG[1]
    tall_w, tall_h = TPG[2] - TPG[0], TPG[3] - TPG[1]
    for i, p in enumerate(TURN_PROGRESS, 1):
        save(turn_leaf(land_w // 2, land_h, p), f"ui_book_turn_{i}")
        # 세로는 가로 그림을 시계 방향으로 돌려 아래 쪽이 위로 넘어가게 한다
        tall = turn_leaf(tall_h // 2, tall_w, p).rotate(-90, expand=True)
        save(tall, f"ui_book_turn_tall_{i}")


def tab_top(selected):
    """위쪽 탭 칸은 둘 다 60x32. 고르지 않은 탭은 위 6도트가 비어 덜 튀어나온다."""
    im, d = new(60, 32)
    y0 = 0 if selected else 6
    fill = GOLD if selected else TAB
    rr(d, 0, y0, 59, 31, 7, fill)
    d.rectangle((1, 24, 58, 31), fill=rgba(fill))
    d.line([(0, 31), (59, 31)], fill=rgba(OUT))
    d.line([(1, y0 + 2), (1, 30)], fill=rgba(lerp(fill, WHITE, 0.45)))
    save(im, "ui_book_tab_top_sel" if selected else "ui_book_tab_top")


def meta(name, border=0, ppu=100):
    """Unity 가 읽는 스프라이트 설정 (도트: Point · 무압축, 1도트 = 캔버스 1칸)"""
    import hashlib
    guid = hashlib.md5(("erth-record-book-" + name).encode()).hexdigest()
    text = f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: {ppu}
  spriteBorder: {{x: {border}, y: {border}, z: {border}, w: {border}}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationMethod: 0
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: 
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
    path = os.path.join(OUT_DIR, name + ".png.meta")
    if not os.path.exists(path):   # 이미 있으면 GUID 를 지켜 스크립트 연결이 끊기지 않게 한다
        with open(path, "w", newline="\n") as f:
            f.write(text)


SLICED = {"ui_book_card": 6, "ui_book_card_lock": 6, "ui_book_card_sel": 6, "ui_book_chip": 6, "ui_book_chip_sel": 6, "ui_book_box": 6}
TURN_NAMES = [f"ui_book_turn_{i}" for i in range(1, 7)] + [f"ui_book_turn_tall_{i}" for i in range(1, 7)]
NAMES = ["ui_book_frame", "ui_book_frame_tall", "ui_book_tab", "ui_book_tab_sel", "ui_book_tab_top", "ui_book_tab_top_sel", "ui_book_badge"] + list(SLICED) + TURN_NAMES

if __name__ == "__main__":
    os.makedirs(OUT_DIR, exist_ok=True)
    frame()
    tab(False)
    tab(True)
    frame_tall()
    turns()
    tab_top(False)
    tab_top(True)
    badge()
    cards()
    for n in NAMES:
        meta(n, SLICED.get(n, 0))
    print("wrote", len(NAMES), "sprites to", os.path.normpath(OUT_DIR))
