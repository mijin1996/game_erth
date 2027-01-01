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


def frame():
    im, d = new(640, 360)
    # 그림자 (바닥에 깔리는 어두운 반투명)
    sh = Image.new("RGBA", (640, 360), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sh)
    shape(sd, 64, 32, 588, 348, 12, (0, 0, 0))
    sh.putalpha(sh.getchannel("A").point(lambda v: 70 if v else 0))
    im.alpha_composite(sh)
    d = ImageDraw.Draw(im)
    # 표지
    rr(d, 56, 18, 584, 338, 12, WOOD)
    d.line([(68, 19), (572, 19)], fill=rgba(WHI))
    d.line([(68, 336), (572, 336)], fill=rgba(WSH))
    # 모서리 금색 덧댐
    for cx, cy, sx, sy in [(58, 20, 1, 1), (582, 20, -1, 1), (58, 336, 1, -1), (582, 336, -1, -1)]:
        for k in range(9):
            d.line([(cx + sx * k, cy), (cx, cy + sy * k)], fill=rgba(GOLD))
        d.point((cx + sx * 3, cy + sy * 3), fill=rgba(OUT))
    # 종이 두께 (아래 · 좌우)
    for i in range(10):
        c = PAPER if i % 2 == 0 else PAPER2
        d.line([(X0 + 2 + i // 2, Y1 + i + 2), (X1 - 2 - i // 2, Y1 + i + 2)], fill=rgba(c if i < 9 else OUT))
    for x in range(X0 + 4, X1 - 3):
        d.point((x, Y1 - dip(x) + 2), fill=rgba(WSH))
    d.rectangle((X0 - 2, Y1 + 13, X1 + 2, Y1 + 19), fill=rgba(WSH))
    d.line([(X0 - 2, Y1 + 13), (X1 + 2, Y1 + 13)], fill=rgba(OUT))
    for i in range(6):
        c = PAPER if i % 2 == 0 else PAPER2
        d.line([(X0 - i + 3, Y0 + 3 + i * 2), (X0 - i + 3, Y1 + 4 + i)], fill=rgba(c))
        d.line([(X1 + i - 3, Y0 + 3 + i * 2), (X1 + i - 3, Y1 + 4 + i)], fill=rgba(c))
        d.point((X0 - i + 3, Y0 + 3 + i * 2), fill=rgba(OUT))
        d.point((X1 + i - 3, Y0 + 3 + i * 2), fill=rgba(OUT))
    # 두 쪽 (가운데로 갈수록 휘며 그늘이 진다)
    for x in range(X0, X1 + 1):
        t = abs(x - XM) / (XM - X0 if x < XM else X1 - XM)
        shade = lerp(PAPER, lerp(PAPER2, WSH, 0.4), max(0, 1 - t * 2.4) ** 1.8)
        d.line([(x, Y0 + dip(x)), (x, Y1 - dip(x))], fill=rgba(shade))
    d.line([(X0, Y0 + dip(X0)), (X0, Y1)], fill=rgba(WSH))
    d.line([(X1, Y0 + dip(X1)), (X1, Y1)], fill=rgba(WSH))
    for x in range(X0, X1 + 1):
        d.point((x, Y0 + dip(x) - 1), fill=rgba(OUT))
        d.point((x, Y1 - dip(x) + 1), fill=rgba(OUT))
    # 접힘선과 제본 홈 4개
    d.line([(XM, Y0 + 3), (XM, Y1 - 3)], fill=rgba(WSH))
    d.line([(XM - 1, Y0 + 8), (XM - 1, Y1 - 8)], fill=rgba(PAPER2))
    for yy in (Y0 + 12, Y0 + 40, Y1 - 40, Y1 - 12):
        d.rectangle((XM - 2, yy, XM + 2, yy + 3), fill=rgba(WSH), outline=rgba(OUT))
    # 빨간 리본 책갈피
    d.polygon([(XM + 2, Y1 - 6), (XM + 12, Y1 - 6), (XM + 12, Y1 + 30), (XM + 7, Y1 + 24), (XM + 2, Y1 + 30)], fill=rgba(RED), outline=rgba(OUT))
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
    d = ImageDraw.Draw(im)
    rr(d, 0, 30, TW - 7, TH - 12, 12, WOOD)
    d.line([(12, 31), (TW - 20, 31)], fill=rgba(WHI))
    d.line([(12, TH - 14), (TW - 20, TH - 14)], fill=rgba(WSH))
    for cx, cy, sx, sy in [(2, 32, 1, 1), (TW - 9, 32, -1, 1), (2, TH - 14, 1, -1), (TW - 9, TH - 14, -1, -1)]:
        for k in range(9):
            d.line([(cx + sx * k, cy), (cx, cy + sy * k)], fill=rgba(GOLD))
    # 아래 종이 두께
    for i in range(8):
        c = PAPER if i % 2 == 0 else PAPER2
        d.line([(TX0 + 2, TY1 + i + 2), (TX1 - 2, TY1 + i + 2)], fill=rgba(c if i < 7 else OUT))
    for y in range(TY0, TY1 + 1):
        t = abs(y - TYM) / (TYM - TY0 if y < TYM else TY1 - TYM)
        shade = lerp(PAPER, lerp(PAPER2, WSH, 0.4), max(0, 1 - t * 3.2) ** 1.8)
        d.line([(TX0 + tdip(y), y), (TX1 - tdip(y), y)], fill=rgba(shade))
    d.line([(TX0, TY0), (TX0, TY1)], fill=rgba(WSH))
    d.line([(TX1, TY0), (TX1, TY1)], fill=rgba(WSH))
    d.line([(TX0, TY0 - 1), (TX1, TY0 - 1)], fill=rgba(OUT))
    d.line([(TX0, TY1 + 1), (TX1, TY1 + 1)], fill=rgba(OUT))
    # 접힘선과 제본 홈
    d.line([(TX0 + 3, TYM), (TX1 - 3, TYM)], fill=rgba(WSH))
    d.line([(TX0 + 8, TYM - 1), (TX1 - 8, TYM - 1)], fill=rgba(PAPER2))
    for xx in (TX0 + 12, TX0 + 40, TX1 - 40, TX1 - 12):
        d.rectangle((xx, TYM - 2, xx + 3, TYM + 2), fill=rgba(WSH), outline=rgba(OUT))
    # 리본 (아래로)
    d.polygon([(TW // 2 - 6, TY1 - 4), (TW // 2 + 6, TY1 - 4), (TW // 2 + 6, TY1 + 26), (TW // 2, TY1 + 20), (TW // 2 - 6, TY1 + 26)], fill=rgba(RED), outline=rgba(OUT))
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
