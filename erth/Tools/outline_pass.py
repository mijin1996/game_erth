"""월드 그림(건물 · 주민 · 몬스터 · 소품)에 1px 짙은 테두리를 입힌다. 원래 색은 그대로 두고 바깥 한 줄만 더한다.

쓰기
  python Tools/outline_pass.py                         목록 · 대조 점검만 (아무것도 쓰지 않음)
  python Tools/outline_pass.py --preview 폴더           전/후 미리보기 PNG 를 폴더에 낸다 (게임 파일은 그대로)
  python Tools/outline_pass.py --group building,npc ... 일부 묶음만 (building npc monster prop)
  python Tools/outline_pass.py --apply                 게임 그림 파일에 덮어쓴다 (승인 후에만)
  python Tools/outline_pass.py --exclude b_fence,souv_candle   이름이 이 글자로 시작하는 그림은 뺀다 (쉼표로 여러 개)
  python Tools/outline_pass.py --grow-preview 폴더 [--from-git 커밋]   시안만: 잘림(지금) 대 확장(좌·우·위 1px 여백) 나란히 + 울타리 틈 살리기. 파일은 안 바꾼다
  python Tools/outline_pass.py --audit [표.md]          물체 그림 전부를 완전 / 부분(끊김) / 없음으로 분류 (제외 목록과 이유 포함). 파일은 안 바꾼다
  python Tools/outline_pass.py --fix                    없음 → 입히고, 부분 → 좌·우·위 1px 여백을 붙여 끝까지 잇는다 (.meta 피벗 보정 포함)
  python Tools/outline_pass.py --restore --yes         적용한 파일을 git 에서 원래대로 (git checkout -- 파일들)

규칙
- 테두리 색: 가장자리 이웃 색을 어둡게 한 색 + 따뜻한 짙은 갈색을 섞은 색 (파란 물건은 푸른 기운이 도는 갈색).
- 위 · 아래 · 옆 이웃만 본다(모서리는 둥글게 남는다). 반투명(알파 128 미만)은 빈 칸으로 본다.
- 그림 크기는 바꾸지 않는다. 그림 가장자리에 닿은 부분의 테두리는 잘린다 (땅에 닿는 아랫면은 보통 그대로 두는 편이 낫다).
- 이미 테두리가 있는 그림은 건너뛴다 (두 번 덮지 않는다).
- 겹쳐 합치는 주인공 부품(hero/*.png)과 UI · 타일 · 이펙트는 대상이 아니다.
"""
import os
import subprocess
import sys

from PIL import Image, ImageDraw

ART = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Erth", "Resources", "Art")

GROUPS = {
    "building": ["b_"],
    "npc": ["npc_", "bori_", "grandma_"],
    "monster": ["enemy_", "slime_", "boss_"],
    "prop": ["tree", "rock", "stump", "ruin", "tent_", "stall_", "boat_", "pier_", "lantern_", "plaza_",
             "cave_chest", "cave_door", "cave_spike", "cave_spring", "pickup_", "item_", "souv_"],
}
EXCLUDE = {"b_spring_moon.png"}          # 샘 위에 겹치는 달 그림
WARM = (74, 50, 40)                      # 따뜻한 짙은 갈색
ALPHA_MIN = 128
MIX_SPRITE = 0.35                        # 테두리 색에 섞이는 이웃 색의 몫
DARKEN = 0.45

GRASS = (205, 238, 176)
DARK_BG = (46, 42, 58)

CONTRAST_MIN = 2.0                       # 테두리 대 가장자리 색 밝기 대비 (이보다 낮으면 테두리가 안 보임)
SMALL_MIN_SIDE = 7                       # 이보다 작으면 테두리가 뭉개질 수 있음
SMALL_EDGE_SHARE = 0.60                  # 불투명 칸 중 가장자리 칸 몫이 이보다 크면 뭉개짐 후보
ALREADY_DARK = 0.22                      # 가장자리 칸 밝기가 이보다 낮고
BAND_STEP = 0.02                         # 안쪽 칸보다 이만큼 더 어두운 칸이 70% 이상이면 이미 테두리
CLIP_WARN = 4                            # 잘리는 테두리 칸이 이보다 많으면 알림


def luminance(c):
    def f(v):
        v /= 255.0
        return v / 12.92 if v <= 0.03928 else ((v + 0.055) / 1.055) ** 2.4
    return 0.2126 * f(c[0]) + 0.7152 * f(c[1]) + 0.0722 * f(c[2])


def ratio(a, b):
    la, lb = luminance(a), luminance(b)
    hi, lo = max(la, lb), min(la, lb)
    return (hi + 0.05) / (lo + 0.05)


def files_of(groups):
    out = []
    for name in sorted(os.listdir(ART)):
        if not name.endswith(".png") or name in EXCLUDE:
            continue
        for g in groups:
            if any(name.startswith(p) for p in GROUPS[g]):
                out.append((g, name))
                break
    return out


def solid(px, w, h, x, y):
    return 0 <= x < w and 0 <= y < h and px[x, y][3] >= ALPHA_MIN


NEIGH = ((1, 0), (-1, 0), (0, 1), (0, -1))


def analyse(im):
    """(테두리 칸 {좌표: 색}, 잘리는 칸 수, 가장자리 칸 색 목록, 불투명 칸 수, 가장자리 칸 수, 이미 테두리인가)"""
    w, h = im.size
    px = im.load()
    opaque = edge = 0
    edge_colors = []
    for y in range(h):
        for x in range(w):
            if px[x, y][3] < ALPHA_MIN:
                continue
            opaque += 1
            if any(not solid(px, w, h, x + dx, y + dy) for dx, dy in NEIGH):
                edge += 1
                edge_colors.append(px[x, y][:3])
    # 이미 테두리: 가장자리 칸이 어둡고, 바로 안쪽 칸보다 눈에 띄게 더 어두운 경우가 대부분
    dark_band = total = 0
    for y in range(h):
        for x in range(w):
            if px[x, y][3] < ALPHA_MIN or all(solid(px, w, h, x + dx, y + dy) for dx, dy in NEIGH):
                continue
            inner = [px[x + dx, y + dy][:3] for dx, dy in NEIGH if solid(px, w, h, x + dx, y + dy)
                     and all(solid(px, w, h, x + dx + ex, y + dy + ey) for ex, ey in NEIGH)]
            if not inner:
                continue
            total += 1
            le = luminance(px[x, y][:3])
            if le < ALREADY_DARK and min(luminance(c) for c in inner) - le > BAND_STEP:
                dark_band += 1
    already = total > 0 and dark_band >= 0.7 * total
    ring = {}
    clipped = 0
    for y in range(-1, h + 1):
        for x in range(-1, w + 1):
            if solid(px, w, h, x, y):
                continue
            near = [px[x + dx, y + dy][:3] for dx, dy in NEIGH if solid(px, w, h, x + dx, y + dy)]
            if not near:
                continue
            if not (0 <= x < w and 0 <= y < h):
                clipped += 1
                continue
            if px[x, y][3] >= ALPHA_MIN:
                continue
            avg = tuple(sum(c[i] for c in near) / len(near) for i in range(3))
            col = tuple(int(avg[i] * DARKEN * MIX_SPRITE + WARM[i] * (1 - MIX_SPRITE)) for i in range(3))
            ring[(x, y)] = col + (255,)
    return ring, clipped, edge_colors, opaque, edge, already


def outlined(im, ring):
    out = im.copy()
    for p, c in ring.items():
        out.putpixel(p, c)
    return out


def inspect(name, im):
    ring, clipped, edge_colors, opaque, edge, already = analyse(im)
    w, h = im.size
    flags = []
    mean_ratio = 0.0
    if ring:
        rs = []
        for (x, y), c in ring.items():
            near = [im.getpixel((x + dx, y + dy))[:3] for dx, dy in NEIGH
                    if 0 <= x + dx < w and 0 <= y + dy < h and im.getpixel((x + dx, y + dy))[3] >= ALPHA_MIN]
            if near:
                rs.append(min(ratio(c[:3], n) for n in near))
        mean_ratio = sum(rs) / len(rs) if rs else 0.0
    bg_ratio = min(ratio(next(iter(ring.values()))[:3], GRASS), ratio(next(iter(ring.values()))[:3], DARK_BG)) if ring else 0.0
    xs = [p[0] for p in ring] or [0]
    ys = [p[1] for p in ring] or [0]
    bw, bh = (max(xs) - min(xs) + 1), (max(ys) - min(ys) + 1)
    share = edge / opaque if opaque else 0
    if already:
        flags.append("이미 테두리 (건너뜀)")
    else:
        if mean_ratio and mean_ratio < CONTRAST_MIN:
            flags.append("테두리가 가장자리 색과 비슷해 안 보임 (%.1f)" % mean_ratio)
        if min(bw, bh) - 2 < SMALL_MIN_SIDE or share > SMALL_EDGE_SHARE:
            flags.append("작아서 뭉개질 수 있음 (가장자리 %d%%)" % round(share * 100))
        if clipped > CLIP_WARN:
            flags.append("그림 가장자리에서 테두리 %d칸 잘림" % clipped)
    return dict(name=name, size="%dx%d" % (w, h), ring=ring, already=already, clipped=clipped,
                ratio=mean_ratio, share=share, flags=flags, bg=bg_ratio)


def preview(rows, folder, scale=6):
    os.makedirs(folder, exist_ok=True)
    by = {}
    for g, name, im, info in rows:
        by.setdefault(g, []).append((name, im, info))
    pad = 3
    for g, items in by.items():
        for part, chunk in enumerate([items[i:i + 14] for i in range(0, len(items), 14)]):
            cw = max(im.width for _, im, _ in chunk)
            ch = max(im.height for _, im, _ in chunk)
            cellw, cellh = cw + pad * 2, ch + pad * 2
            sheet = Image.new("RGBA", (cellw * 3 * scale, (cellh + 8) * len(chunk) * scale // 1), (255, 255, 255, 255))
            d = ImageDraw.Draw(sheet)
            for r, (name, im, info) in enumerate(chunk):
                after = outlined(im, info["ring"])
                y0 = r * (cellh + 8) * scale
                for k, (src, bg) in enumerate(((im, GRASS), (after, GRASS), (after, DARK_BG))):
                    cell = Image.new("RGBA", (cellw, cellh), bg + (255,))
                    cell.alpha_composite(src, (pad, cellh - pad - src.height))
                    cell = cell.resize((cellw * scale, cellh * scale), Image.NEAREST)
                    sheet.paste(cell, (k * cellw * scale, y0 + 8 * scale // 2))
                # 기본 글꼴은 한글이 안 나오므로 짧은 영문 표시 (CLIP=가장자리에서 잘림, SMALL=뭉개짐 후보, LOWCON=테두리 안 보임)
                codes = ["CLIP %d" % info["clipped"] if info["clipped"] > CLIP_WARN else "",
                         "SMALL" if any("작아서" in f for f in info["flags"]) else "",
                         "LOWCON" if any("비슷해" in f for f in info["flags"]) else ""]
                label = name + "  " + " ".join(c for c in codes if c)
                d.text((4, y0 + 2), label, fill=(0, 0, 0, 255))
            sheet.convert("RGB").save(os.path.join(folder, "outline_%s_%d.png" % (g, part + 1)))


ICON_PREFIXES = ("hat_", "item_", "weapon_", "talent_", "souv_", "pickup_")   # 땅에 서지 않고 떠 있는 그림: 아래도 테두리를 닫는다


def is_icon(name):
    return name.startswith(ICON_PREFIXES)


def open_pixel(px, x, y):
    c = px[x, y]
    return c[3] >= ALPHA_MIN and luminance(c[:3]) >= ALREADY_DARK


def grown(im, bottom=False):
    """테두리가 아닌 그림이 가장자리(좌 · 우 · 위, bottom 이면 아래도)에 닿은 쪽에만 1px 여백을 붙인 새 그림과 (왼, 오른, 위, 아래) 늘어난 칸 수.
    서 있는 그림의 아래는 땅에 닿게 둔다."""
    w, h = im.size
    px = im.load()
    left = any(open_pixel(px, 0, y) for y in range(h))
    right = any(open_pixel(px, w - 1, y) for y in range(h))
    top = any(open_pixel(px, x, 0) for x in range(w))
    low = bottom and any(open_pixel(px, x, h - 1) for x in range(w))
    out = Image.new("RGBA", (w + left + right, h + top + low), (0, 0, 0, 0))
    out.paste(im, (int(left), int(top)))
    return out, int(left), int(right), int(top), int(low)


def keep_gaps(im, ring):
    """울타리처럼 틈이 있는 그림: 바깥 모양만 테두리 — 칸마다 그 위(또는 아래)에 그림이 하나도 없는 줄, 줄마다 맨 왼쪽 · 맨 오른쪽 끝.
    널 사이 틈과 가로대 사이 빈칸은 비워 둔다."""
    w, h = im.size
    px = im.load()
    out = {}
    for (x, y), c in ring.items():
        col = [solid(px, w, h, x, yy) for yy in range(h)]
        row = [solid(px, w, h, xx, y) for xx in range(w)]
        if not any(col[:max(y, 0)]) or not any(col[y + 1:]) or not any(row[:max(x, 0)]) or not any(row[x + 1:]):
            out[(x, y)] = c
    return out


def git_image(rev, name):
    import io
    path = "./Assets/Erth/Resources/Art/" + name
    data = subprocess.check_output(["git", "show", "%s:%s" % (rev, path)], cwd=os.path.join(ART, "..", "..", "..", ".."))
    return Image.open(io.BytesIO(data)).convert("RGBA")


def meta_pivot(name):
    import re
    text = open(os.path.join(ART, name + ".meta"), encoding="utf-8").read()
    piv = re.search(r"spritePivot: \{x: ([\d.]+), y: ([\d.]+)\}", text)
    ali = re.search(r"alignment: (\d+)", text)
    return float(piv.group(1)), float(piv.group(2)), int(ali.group(1))


def grow_preview(folder, rev, scale=8):
    """잘림(지금 적용한 그림) 대 확장 시안, 울타리 틈 시안. 원본은 rev 의 그림."""
    os.makedirs(folder, exist_ok=True)
    pad = 3
    rows, report = [], []
    for g, name in files_of(list(GROUPS)) + [("building", "b_fence_1.png")]:
        if name.startswith(("souv_candle", "cave_spike_", "cave_door_0")) or (name == "b_fence_1.png" and any(r[1] == name for r in rows)):
            continue
        base = git_image(rev, name)
        info = inspect(name, base)
        if info["already"] or info["clipped"] <= 0 and name != "b_fence_1.png":
            continue
        cut = outlined(base, info["ring"])
        big, l, r, t, _ = grown(base)
        ginfo = analyse(big)
        grown_im = outlined(big, ginfo[0])
        rows.append((name, cut, grown_im, l, r, t, info["clipped"]))
        px, py, al = meta_pivot(name)
        w, h = base.size
        report.append((name, "%dx%d" % (w, h), "%dx%d" % grown_im.size, "+%d좌 +%d우 +%d상" % (l, r, t), "%.3g,%.3g/정렬%d" % (px, py, al), info["clipped"]))
    # 울타리 틈 시안
    fence = git_image(rev, "b_fence_1.png")
    fi = analyse(fence)
    plain = outlined(fence, fi[0])
    gaps = outlined(fence, keep_gaps(fence, fi[0]))
    cw = max(r[1].width for r in rows) + pad * 2
    for part, chunk in enumerate([rows[i:i + 12] for i in range(0, len(rows), 12)]):
        heights = [c[2].height + 2 + pad * 2 for c in chunk]
        sheet = Image.new("RGB", (cw * 3 * scale, (sum(heights) + 8 * len(chunk)) * scale), (255, 255, 255))
        d = ImageDraw.Draw(sheet)
        y0 = 0
        for i, (name, cut, big, l, r, t, clipped) in enumerate(chunk):
            ch = heights[i]
            if i:
                y0 += (heights[i - 1] + 8) * scale
            d.text((4, y0 + 2), "%s  grow L%d R%d T%d  clip %d" % (name, l, r, t, clipped), fill=(0, 0, 0))
            for k, (src, ox, oy) in enumerate(((cut, 0, 0), (big, 0, 0))):
                cell = Image.new("RGBA", (cw, ch), GRASS + (255,))
                cell.alpha_composite(src, (pad, ch - pad - src.height))
                cell = cell.resize((cw * scale, ch * scale), Image.NEAREST)
                sheet.paste(cell.convert("RGB"), (k * cw * scale, y0 + 4 * scale))
            cell = Image.new("RGBA", (cw, ch), DARK_BG + (255,))
            cell.alpha_composite(big, (pad, ch - pad - big.height))
            sheet.paste(cell.resize((cw * scale, ch * scale), Image.NEAREST).convert("RGB"), (2 * cw * scale, y0 + 4 * scale))
        sheet.save(os.path.join(folder, "grow_before_after_%d.png" % (part + 1)))
    f = Image.new("RGBA", (fence.width * 3 + 14, fence.height + 4), GRASS + (255,))
    for k, im in enumerate((fence, plain, gaps)):
        f.alpha_composite(im, (k * (fence.width + 4) + 2, 2))
    f = f.resize((f.width * 14, f.height * 14), Image.NEAREST)
    f.convert("RGB").save(os.path.join(folder, "fence_gaps_before_after.png"))
    with open(os.path.join(folder, "grow_report.txt"), "w", encoding="utf-8") as fh:
        fh.write("파일\t크기\t확장 뒤\t늘어난 곳\t피벗(x,y)/정렬\t잘리던 칸\n")
        for row in report:
            fh.write("\t".join(str(c) for c in row) + "\n")
    print("시안:", folder, "(%d장)" % len(rows))


# ---------- 감사 · 고치기 (물체 그림 전부) ----------
# 물체가 아닌 것: (이름 시작, 이유)
NOT_OBJECT = [
    ("tile_", "바닥 타일(꽉 찬 칸)"), ("ground", "바닥"), ("zone_fog", "안개(반투명 덩어리)"), ("zone_nametag", "구역 이름표(UI 글자 바탕)"),
    ("fx_", "이펙트"), ("bullet_", "탄환(이펙트)"), ("spell_", "마법 탄 · 타격 이펙트"), ("mark_", "상태 표식(이펙트)"),
    ("shadow", "그림자"), ("pixel", "1px 점(재료)"), ("spot_", "밤 조명"), ("ember", "불씨 이펙트"), ("fire_", "모닥불 불꽃 이펙트"),
    ("rift_", "균열 포털(반투명 틀 + 빛, 자체 윤곽)"), ("stump", "그림자 조각(반투명)"), ("cave_spike", "바닥 조각(꽉 찬 칸)"), ("ending_art", "엔딩 한 장면(전면 그림)"),
    ("arrow", "방향 표시"), ("marker", "표시 선"), ("portrait_", "초상(UI)"), ("hero_default_", "주인공 합성 결과(조합 뒤 처리로 따로)"),
    ("b_spring_moon", "샘 위에 겹치는 달"), ("ui_", "UI 아이콘(자체 남색 1px 규칙 유지)"),
]
SOURCE_REV = "46b594c~1"   # 1차 테두리를 입히기 전 그림 (그 뒤 안 바뀐 파일만 여기서 다시 만든다)
SOURCE_COMMIT = "46b594c"


def not_object_reason(name):
    for prefix, why in NOT_OBJECT:
        if name.startswith(prefix):
            return why
    return None


def border_touch(im, bottom=False):
    """왼쪽 · 오른쪽 · 위 가장자리에 닿은, 테두리가 아닌(어둡지 않은) 불투명 칸 수. 아래는 땅에 닿는 면이라 안 센다."""
    w, h = im.size
    px = im.load()

    def open_px(x, y):
        c = px[x, y]
        return c[3] >= ALPHA_MIN and luminance(c[:3]) >= ALREADY_DARK
    low = sum(1 for x in range(w) if open_px(x, h - 1)) if bottom else 0
    return (sum(1 for y in range(h) if open_px(0, y)), sum(1 for y in range(h) if open_px(w - 1, y)),
            sum(1 for x in range(w) if open_px(x, 0)) + low)


def outlined_share(im, icon=False):
    """가장자리 칸 중 테두리처럼 어두운(안쪽보다 눈에 띄게 어두운) 칸의 몫과 가장자리 칸 수."""
    w, h = im.size
    px = im.load()
    total = dark = 0
    for y in range(h if icon else h - 1):    # 서 있는 그림의 맨 아랫줄은 땅에 닿는 면이라 뺀다
        for x in range(w):
            if px[x, y][3] < ALPHA_MIN:
                continue
            if all(solid(px, w, h, x + dx, y + dy) or not (0 <= x + dx < w and 0 <= y + dy < h) for dx, dy in NEIGH):
                continue
            total += 1
            le = luminance(px[x, y][:3])
            inner = [luminance(px[x + dx, y + dy][:3]) for dx, dy in NEIGH if solid(px, w, h, x + dx, y + dy)]
            if le < ALREADY_DARK and (not inner or max(inner) - le > BAND_STEP or le < 0.06):
                dark += 1
    return (dark / total if total else 0.0), total


GAP_BY_DESIGN = {"b_fence_1.png"}   # 널 사이 틈을 살리려고 바깥 윤곽만 그린 그림


def classify(im, name=""):
    share, edge = outlined_share(im, is_icon(name))
    l, r, t = border_touch(im, is_icon(name))
    if edge == 0:
        return "해당 없음", share, (l, r, t)
    if name in GAP_BY_DESIGN:
        return "완전(틈 유지)", share, (l, r, t)
    if share < 0.25:
        return "없음", share, (l, r, t)
    if share >= 0.9 and l + r + t == 0:
        return "완전", share, (l, r, t)
    return "부분", share, (l, r, t)


def original_source(name):
    """1차에서 테두리를 입힌 그림은 입히기 전 원본에서 다시 만든다 (두 겹이 되지 않게)."""
    path = "./Assets/Erth/Resources/Art/" + name
    cwd = os.path.join(ART, "..", "..", "..", "..")
    mine = subprocess.run(["git", "diff", "--quiet", SOURCE_REV, SOURCE_COMMIT, "--", path], cwd=cwd).returncode != 0
    if mine and subprocess.run(["git", "diff", "--quiet", SOURCE_COMMIT, "HEAD", "--", path], cwd=cwd).returncode == 0:
        return git_image(SOURCE_REV, name), True
    return Image.open(os.path.join(ART, name)).convert("RGBA"), False


def fix_one(name, keep_gap=False):
    """(새 그림, 늘어난 칸 (왼, 오른, 위, 아래), 입히기 전 원본에서 만들었나)."""
    src, fresh = original_source(name)
    big, l, r, t, b = grown(src, is_icon(name))
    ring = analyse(big)[0]
    if not fresh and classify(src, name)[1] >= 0.5:
        # 이미 테두리가 있는 그림: 새로 붙인 여백 줄에만 더한다 (두 겹 방지)
        w, h = big.size
        ring = {p: c for p, c in ring.items() if p[0] in (0, w - 1) or p[1] == 0 or (b and p[1] == h - 1)}
    if keep_gap:
        ring = keep_gaps(big, ring)
    return outlined(big, ring), (l, r, t, b), fresh


def update_meta(name, old_size, new_size, grow_by, fresh):
    """그림이 커져도 같은 자리에 서도록 피벗을 다시 계산한다 (정렬은 사용자 지정 9).
    fresh(입히기 전 원본에서 다시 만든 그림)면 .meta 도 원본 것을 기준으로 삼는다."""
    import re
    path = os.path.join(ART, name + ".meta")
    if fresh:
        cwd = os.path.join(ART, "..", "..", "..", "..")
        text = subprocess.check_output(["git", "show", "%s:./Assets/Erth/Resources/Art/%s.meta" % (SOURCE_REV, name)], cwd=cwd).decode("utf-8")
    else:
        text = open(path, encoding="utf-8", newline="").read()
    ow, oh = old_size
    nw, nh = new_size
    l, r, t, b = grow_by
    px = float(re.search(r"spritePivot: \{x: ([\d.eE+-]+)", text).group(1))
    py = float(re.search(r"spritePivot: \{x: [\d.eE+-]+, y: ([\d.eE+-]+)", text).group(1))
    if int(re.search(r"alignment: (\d+)", text).group(1)) == 0:
        px, py = 0.5, 0.5
    nx, ny = (px * ow + l) / nw, (py * oh + b) / nh     # 새 그림에서 피벗 위치 (아래 · 왼쪽 기준)
    text = re.sub(r"spritePivot: \{x: [\d.eE+-]+, y: [\d.eE+-]+\}", "spritePivot: {x: %.9g, y: %.9g}" % (nx, ny), text, count=1)
    text = re.sub(r"(?m)^(  alignment: )\d+", r"\g<1>9", text, count=1)
    text = re.sub(r"(      alignment: )\d+", r"\g<1>9", text)
    text = re.sub(r"(      pivot: )\{x: [\d.eE+-]+, y: [\d.eE+-]+\}", lambda m: "%s{x: %.9g, y: %.9g}" % (m.group(1), nx, ny), text)
    open(path, "w", encoding="utf-8", newline="").write(text)


def audit(md_path=None):
    rows, skipped = [], []
    for name in sorted(os.listdir(ART)):
        if not name.endswith(".png"):
            continue
        why = not_object_reason(name)
        if why:
            skipped.append((name, why))
            continue
        im = Image.open(os.path.join(ART, name)).convert("RGBA")
        cls, share, (l, r, t) = classify(im, name)
        rows.append((name, "%dx%d" % im.size, cls, round(share * 100), l, r, t))
    count = {}
    for r in rows:
        count[r[2]] = count.get(r[2], 0) + 1
    lines = ["# 그림 테두리 감사", "", "물체 그림 %d장: %s" % (len(rows), ", ".join("%s %d" % kv for kv in sorted(count.items()))), "",
             "| 파일 | 크기 | 분류 | 테두리 칸 몫 % | 닿은 칸 좌/우/위 |", "|---|---|---|---|---|"]
    for r in rows:
        lines.append("| %s | %s | %s | %d | %d/%d/%d |" % r)
    lines += ["", "## 물체가 아니라 제외", "", "| 파일 | 이유 |", "|---|---|"] + ["| %s | %s |" % s for s in skipped]
    text = "\n".join(lines) + "\n"
    if md_path:
        open(md_path, "w", encoding="utf-8").write(text)
    print("물체 %d장: %s / 제외 %d장" % (len(rows), ", ".join("%s %d" % kv for kv in sorted(count.items())), len(skipped)))
    return rows


def fix_all():
    done = []
    for name, size, cls, share, l, r, t in audit():
        if cls.startswith("완전") or cls == "해당 없음":
            continue
        src, _ = original_source(name)
        im, grow_by, fresh = fix_one(name, keep_gap=name.startswith("b_fence"))
        im.save(os.path.join(ART, name))
        if im.size != src.size:
            update_meta(name, src.size, im.size, grow_by, fresh)
        elif fresh:
            update_meta(name, src.size, im.size, grow_by, fresh)
        done.append((name, cls, src.size, im.size))
    print("고침 %d장 (크기 바뀐 것 %d장)" % (len(done), sum(1 for d in done if d[2] != d[3])))
    return done


def main():
    argv = sys.argv[1:]
    groups = list(GROUPS)
    if "--group" in argv:
        groups = argv[argv.index("--group") + 1].split(",")
    if "--grow-preview" in argv:
        rev = argv[argv.index("--from-git") + 1] if "--from-git" in argv else "HEAD"
        grow_preview(argv[argv.index("--grow-preview") + 1], rev)
        return
    if "--audit" in argv:
        i = argv.index("--audit")
        audit(argv[i + 1] if i + 1 < len(argv) and not argv[i + 1].startswith("--") else None)
        return
    if "--fix" in argv:
        fix_all()
        return
    prev = argv[argv.index("--preview") + 1] if "--preview" in argv else None
    targets = files_of(groups)
    if "--exclude" in argv:
        skip = tuple(argv[argv.index("--exclude") + 1].split(","))
        targets = [(g, n) for g, n in targets if not n.startswith(skip)]
    if "--restore" in argv:
        paths = [os.path.join(ART, n) for _, n in targets]
        if "--yes" not in argv:
            print("되돌릴 파일 %d개 (git checkout -- 로 마지막 커밋 상태로). 이 파일들에 커밋 안 한 다른 수정이 있으면 사라진다." % len(paths))
            print("진행하려면 --restore --yes. 직접 하려면: git checkout -- Assets/Erth/Resources/Art/<파일>")
            return
        subprocess.check_call(["git", "checkout", "--"] + paths)
        print("되돌림:", len(paths), "개")
        return
    rows, applied = [], 0
    print("%-26s %-7s %-7s %-6s %s" % ("파일", "크기", "대비", "잘림", "알림"))
    for g, name in targets:
        im = Image.open(os.path.join(ART, name)).convert("RGBA")
        info = inspect(name, im)
        rows.append((g, name, im, info))
        print("%-26s %-7s %-7.1f %-6d %s" % (name, info["size"], info["ratio"], info["clipped"], " / ".join(info["flags"])))
        if "--apply" in argv and not info["already"] and info["ring"]:
            outlined(im, info["ring"]).save(os.path.join(ART, name))
            applied += 1
    if prev:
        preview(rows, prev)
        print("미리보기:", prev)
    if "--apply" in argv:
        print("적용:", applied, "개 (되돌리기: python Tools/outline_pass.py --restore --yes)")
    else:
        print("파일은 바꾸지 않았다. 적용은 --apply")


if __name__ == "__main__":
    main()
