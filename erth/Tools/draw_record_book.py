"""기록 창 '펼친 책' 도트 그림 — python Tools/draw_record_book.py
640x360 기준 화면에 1도트 = 1칸으로 그린다 (시안 B: 진한 호두색 나무 + 크림 종이).
만드는 파일 (Assets/Erth/Resources/Art): ui_book_frame, ui_book_tab, ui_book_tab_sel, ui_book_badge,
ui_book_card, ui_book_card_lock, ui_book_card_sel, ui_book_chip, ui_book_chip_sel, ui_book_box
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

# 책 몸통 (표지 56..584 x 18..338, 쪽 72..568 x 30..318, 접힘선 x=320)
X0, X1, Y0, Y1, XM = 72, 568, 30, 318, 320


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


def dip(x):
    t = abs(x - XM) / (XM - X0)
    return round(9 * (1 - t) ** 2)


# 표지 가죽 (기존 리본 빨강보다 조금 어둡게) · 종이 단면 · 책등
LEATHER = (0x9c, 0x2f, 0x3b)
LEATHER_HI = (0xb9, 0x45, 0x4e)
LEATHER_SH = (0x72, 0x20, 0x2c)
EDGE_APRICOT = (0xf0, 0xc8, 0x98)
EDGE_TAN = (0xc8, 0x96, 0x5a)
EDGE_DARK = (0x8a, 0x5a, 0x34)
STACK_BASE = (0x3a, 0x22, 0x14)
SPINE = (0x4a, 0x24, 0x1c)
SPINE_EDGE = (0x9a, 0x66, 0x3e)
EDGE_CYCLE = [EDGE_APRICOT, EDGE_TAN, EDGE_DARK, EDGE_TAN]


def noise(x, y):
    """같은 자리는 늘 같은 값 (그림이 매번 똑같이 그려지게)"""
    return (x * 73856093 ^ y * 19349663) % 97


def cover_and_stack(im, cv, st, pg):
    """붉은 가죽 표지 + 쪽 바깥에 여러 겹 쌓인 종이 단면. cv 표지, st 단면 바깥 사각, pg 쪽 사각"""
    d = ImageDraw.Draw(im)
    rr(d, cv[0], cv[1], cv[2], cv[3], 12, LEATHER)
    for y in range(cv[1] + 1, cv[3]):
        for x in range(cv[0] + 1, cv[2]):
            if im.getpixel((x, y))[:3] != LEATHER:
                continue
            n = noise(x, y)
            if n < 5:
                im.putpixel((x, y), rgba(LEATHER_HI))
            elif n > 91:
                im.putpixel((x, y), rgba(LEATHER_SH))
    d.line([(cv[0] + 12, cv[1] + 1), (cv[2] - 12, cv[1] + 1)], fill=rgba(LEATHER_HI))
    d.line([(cv[0] + 12, cv[3] - 1), (cv[2] - 12, cv[3] - 1)], fill=rgba(LEATHER_SH))
    # 모서리 금색 덧댐 (붉은 테두리 위에 ㄱ 모양)
    for cx, cy, sx, sy in [(cv[0] + 1, cv[1] + 1, 1, 1), (cv[2] - 1, cv[1] + 1, -1, 1),
                           (cv[0] + 1, cv[3] - 1, 1, -1), (cv[2] - 1, cv[3] - 1, -1, -1)]:
        for k in range(11):
            d.point((cx + sx * k, cy), fill=rgba(GOLD))
            d.point((cx, cy + sy * k), fill=rgba(GOLD))
            d.point((cx + sx * k, cy + sy), fill=rgba(GOLD_DARK))
            d.point((cx + sx, cy + sy * k), fill=rgba(GOLD_DARK))
        d.rectangle((min(cx, cx + sx * 2), min(cy, cy + sy * 2), max(cx, cx + sx * 2), max(cy, cy + sy * 2)), fill=rgba(GOLD))
    d.rectangle((st[0] - 1, st[1] - 1, st[2] + 1, st[3] + 1), outline=rgba(OUT), fill=rgba(STACK_BASE))
    for y in range(st[1], st[3] + 1):
        for x in range(st[0], st[2] + 1):
            dx = max(pg[0] - x, x - pg[2], 0)
            dy = max(pg[1] - y, y - pg[3], 0)
            dist = max(dx, dy)
            if dist > 0:
                im.putpixel((x, y), rgba(EDGE_CYCLE[(dist - 1) % 4]))


def faint_lines(im, x0, x1, y0, y1, skip_x):
    """쪽에 흐릿한 글줄 무늬 (글자 칸 뒤라 아주 약하게)"""
    for y in range(y0, y1, 7):
        x = x0
        while x < x1:
            n = noise(x, y)
            w = 6 + n % 14
            if n % 5 != 0:
                for xx in range(x, min(x + w, x1)):
                    if skip_x(xx):
                        continue
                    r, g, b, a = im.getpixel((xx, y))
                    if a:
                        im.putpixel((xx, y), rgba(lerp((r, g, b), WSH, 0.10)))
            x += w + 3 + n % 4


def frame():
    im, d = new(640, 360)
    # 그림자 (바닥에 깔리는 어두운 반투명)
    sh = Image.new("RGBA", (640, 360), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sh)
    shape(sd, 64, 32, 588, 348, 12, (0, 0, 0))
    sh.putalpha(sh.getchannel("A").point(lambda v: 70 if v else 0))
    im.alpha_composite(sh)
    cover_and_stack(im, (56, 18, 584, 338), (62, 23, 578, 330), (X0, Y0, X1, Y1))
    d = ImageDraw.Draw(im)
    # 두 쪽 (가운데로 갈수록 휘며 그늘이 진다)
    for x in range(X0, X1 + 1):
        t = abs(x - XM) / (XM - X0 if x < XM else X1 - XM)
        shade = lerp(PAPER, lerp(PAPER2, WSH, 0.4), max(0, 1 - t * 2.4) ** 1.8)
        d.line([(x, Y0 + dip(x)), (x, Y1 - dip(x))], fill=rgba(shade))
    faint_lines(im, X0 + 6, X1 - 6, Y0 + 12, Y1 - 8, lambda x: abs(x - XM) < 10)
    d = ImageDraw.Draw(im)
    d.line([(X0, Y0 + dip(X0)), (X0, Y1)], fill=rgba(WSH))
    d.line([(X1, Y0 + dip(X1)), (X1, Y1)], fill=rgba(WSH))
    for x in range(X0, X1 + 1):
        d.point((x, Y0 + dip(x) - 1), fill=rgba(OUT))
        d.point((x, Y1 - dip(x) + 1), fill=rgba(OUT))
    # 책등 (어두운 갈색 제본 골) + 꿰맨 자리
    d.rectangle((XM - 4, Y0 - 5, XM + 4, Y1 + 11), fill=rgba(SPINE_EDGE), outline=rgba(OUT))
    d.rectangle((XM - 2, Y0 - 4, XM + 2, Y1 + 10), fill=rgba(SPINE))
    for yy in range(Y0 + 6, Y1 + 4, 24):
        d.rectangle((XM - 1, yy, XM + 1, yy + 5), fill=rgba(OUT))
    # 아래로 살짝 튀어나온 책등 장식 + 리본 책갈피
    rr(d, XM - 22, 331, XM + 22, 351, 5, LEATHER_SH)
    d.rectangle((XM - 16, 341, XM + 16, 343), fill=rgba(GOLD), outline=None)
    d.line([(XM - 16, 344), (XM + 16, 344)], fill=rgba(GOLD_DARK))
    d.polygon([(XM + 5, Y1 - 6), (XM + 15, Y1 - 6), (XM + 15, 357), (XM + 10, 351), (XM + 5, 357)], fill=rgba(RED), outline=rgba(OUT))
    # 오른쪽 아래 말린 모서리
    d.polygon([(X1 - 1, Y1 - 24), (X1 - 1, Y1 - 1), (X1 - 24, Y1 - 1)], fill=rgba((0xe8, 0xd2, 0xa0)), outline=rgba(WSH))
    d.polygon([(X1 - 1, Y1 - 24), (X1 - 24, Y1 - 1), (X1 - 24, Y1 - 22)], fill=rgba((0xfb, 0xf0, 0xd2)), outline=rgba(WSH))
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


# ---- 세로 화면용: 두 쪽이 위아래로 쌓인 책 (344x590) + 위쪽에 튀어나온 책갈피 탭
TW, TH = 344, 590
TX0, TX1, TY0, TY1, TYM = 14, 330, 42, 556, 299


def tdip(y):
    t = abs(y - TYM) / (TYM - TY0)
    return round(7 * (1 - t) ** 2)


def frame_tall():
    im, d = new(TW, TH)
    sh = Image.new("RGBA", (TW, TH), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sh)
    shape(sd, 6, 36, TW - 2, TH - 2, 12, (0, 0, 0))
    sh.putalpha(sh.getchannel("A").point(lambda v: 70 if v else 0))
    im.alpha_composite(sh)
    cover_and_stack(im, (1, 30, 343, 578), (7, 35, 337, 570), (TX0, TY0, TX1, TY1))
    d = ImageDraw.Draw(im)
    for y in range(TY0, TY1 + 1):
        t = abs(y - TYM) / (TYM - TY0 if y < TYM else TY1 - TYM)
        shade = lerp(PAPER, lerp(PAPER2, WSH, 0.4), max(0, 1 - t * 3.2) ** 1.8)
        d.line([(TX0 + tdip(y), y), (TX1 - tdip(y), y)], fill=rgba(shade))
    faint_lines(im, TX0 + 8, TX1 - 8, TY0 + 12, TY1 - 8, lambda x: False)
    # 두 쪽 사이 가운데 줄은 가로줄이라 세로로 가르는 글줄 무늬를 지운다
    d = ImageDraw.Draw(im)
    for y in range(TYM - 9, TYM + 10):
        for x in range(TX0 + 1, TX1):
            r, g, b, a = im.getpixel((x, y))
            t = abs(y - TYM) / (TYM - TY0)
            base = lerp(PAPER, lerp(PAPER2, WSH, 0.4), max(0, 1 - t * 3.2) ** 1.8)
            im.putpixel((x, y), rgba(base))
    d.line([(TX0, TY0), (TX0, TY1)], fill=rgba(WSH))
    d.line([(TX1, TY0), (TX1, TY1)], fill=rgba(WSH))
    d.line([(TX0, TY0 - 1), (TX1, TY0 - 1)], fill=rgba(OUT))
    d.line([(TX0, TY1 + 1), (TX1, TY1 + 1)], fill=rgba(OUT))
    # 책등 (가운데 가로 골) + 꿰맨 자리
    d.rectangle((TX0 - 8, TYM - 4, TX1 + 8, TYM + 4), fill=rgba(SPINE_EDGE), outline=rgba(OUT))
    d.rectangle((TX0 - 7, TYM - 2, TX1 + 7, TYM + 2), fill=rgba(SPINE))
    for xx in range(TX0 + 6, TX1 - 4, 28):
        d.rectangle((xx, TYM - 1, xx + 5, TYM + 1), fill=rgba(OUT))
    # 아래로 튀어나온 장식 + 리본
    cx = TW // 2
    rr(d, cx - 22, 568, cx + 22, TH - 1, 5, LEATHER_SH)
    d.rectangle((cx - 16, 575, cx + 16, 577), fill=rgba(GOLD))
    d.line([(cx - 16, 578), (cx + 16, 578)], fill=rgba(GOLD_DARK))
    d.polygon([(cx + 5, TY1 - 4), (cx + 15, TY1 - 4), (cx + 15, TH - 1), (cx + 10, TH - 7), (cx + 5, TH - 1)], fill=rgba(RED), outline=rgba(OUT))
    # 말린 모서리
    d.polygon([(TX1 - 1, TY1 - 24), (TX1 - 1, TY1 - 1), (TX1 - 24, TY1 - 1)], fill=rgba((0xe8, 0xd2, 0xa0)), outline=rgba(WSH))
    d.polygon([(TX1 - 1, TY1 - 24), (TX1 - 24, TY1 - 1), (TX1 - 24, TY1 - 22)], fill=rgba((0xfb, 0xf0, 0xd2)), outline=rgba(WSH))
    save(im, "ui_book_frame_tall")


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
NAMES = ["ui_book_frame", "ui_book_frame_tall", "ui_book_tab", "ui_book_tab_sel", "ui_book_tab_top", "ui_book_tab_top_sel", "ui_book_badge"] + list(SLICED)

if __name__ == "__main__":
    os.makedirs(OUT_DIR, exist_ok=True)
    frame()
    tab(False)
    tab(True)
    frame_tall()
    tab_top(False)
    tab_top(True)
    badge()
    cards()
    for n in NAMES:
        meta(n, SLICED.get(n, 0))
    print("wrote", len(NAMES), "sprites to", os.path.normpath(OUT_DIR))
