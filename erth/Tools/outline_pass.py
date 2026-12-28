"""월드 그림(건물 · 주민 · 몬스터 · 소품)에 1px 짙은 테두리를 입힌다. 원래 색은 그대로 두고 바깥 한 줄만 더한다.

쓰기
  python Tools/outline_pass.py                         목록 · 대조 점검만 (아무것도 쓰지 않음)
  python Tools/outline_pass.py --preview 폴더           전/후 미리보기 PNG 를 폴더에 낸다 (게임 파일은 그대로)
  python Tools/outline_pass.py --group building,npc ... 일부 묶음만 (building npc monster prop)
  python Tools/outline_pass.py --apply                 게임 그림 파일에 덮어쓴다 (승인 후에만)
  python Tools/outline_pass.py --exclude b_fence,souv_candle   이름이 이 글자로 시작하는 그림은 뺀다 (쉼표로 여러 개)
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


def main():
    argv = sys.argv[1:]
    groups = list(GROUPS)
    if "--group" in argv:
        groups = argv[argv.index("--group") + 1].split(",")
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
