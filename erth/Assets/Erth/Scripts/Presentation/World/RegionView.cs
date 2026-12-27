using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Story;
using UnityEngine;

namespace Erth.World {
    /// <summary>다른 지역(바다)의 바닥 · 물 · 갯벌과 나루터 · 배를 그린다. 집(숲 섬)은 WorldView 가 그린다.</summary>
    public sealed class RegionView : MonoBehaviour {
        private const int GroundOrder = -30000;
        private const string BoatHint = "BOAT";
        private const string LampId = "lamp";
        private static readonly Color Sand = new Color32(0xe6, 0xcf, 0x9a, 0xff);
        private static readonly Color Water = new Color32(0x3b, 0x82, 0xc4, 0xff);
        private static readonly Color Snow = new Color32(0xe8, 0xef, 0xf7, 0xff);
        private static readonly Color Ash = new Color32(0x6b, 0x68, 0x70, 0xff);
        private static readonly Color Mud = new Color32(0x9a, 0x82, 0x68, 0xff);

        private sealed class Built {
            public readonly List<SpriteRenderer> Flats = new List<SpriteRenderer>();
            public GameObject Root;
        }

        private readonly Dictionary<string, Built> built = new Dictionary<string, Built>();
        private readonly List<(RegionSpec place, RegionSpec target, GameObject pier, TextMesh prompt)> piers = new List<(RegionSpec, RegionSpec, GameObject, TextMesh)>();
        private readonly List<(RegionSpec region, Npc npc)> sues = new List<(RegionSpec, Npc)>();
        // 시장 주민: 구해야 하는 주민은 지역판과 섬판 둘을 만든다 (isHome = 섬판)
        private readonly List<(RegionSpec place, string id, bool isHome, bool isRescue, Npc npc)> people = new List<(RegionSpec, string, bool, bool, Npc)>();
        private Sprite flatWater, flatSand, flatMud, flatSnow, flatAsh;
        // 어두운 지역의 덮개: 한 칸을 VeilPerTile 칸으로 쪼갠 낮은 해상도 그림을 부드럽게 늘려 쓴다
        private const int VeilPerTile = 2;
        private const float VeilMaxAlpha = 0.94f;
        private const int VeilOrder = 20000;
        private static readonly Color32 VeilColor = new Color32(0x07, 0x0a, 0x1e, 0xff);
        private sealed class Veil {
            public RegionSpec Region;
            public Texture2D Texture;
            public Color32[] Pixels;
            public GameObject Root;
            public int LanternCount = -1;
            public Vector2 LastHero = new Vector2(-999f, -999f);
        }
        private readonly List<Veil> veils = new List<Veil>();
        // 켠 등불 그림: 전용 그림이 없으면 가로등 그림을 재사용한다
        private readonly List<GameObject> lanterns = new List<GameObject>();
        private int shownLanterns = -1;
        private bool isShownHigh;

        public void Build() {
            var g = Game.I;
            foreach (Transform child in transform) {
                Destroy(child.gameObject);
            }
            built.Clear();
            piers.Clear();
            sues.Clear();
            people.Clear();
            veils.Clear();
            lanterns.Clear();
            shownLanterns = -1;
            flatWater = FileArt.TileWater() ?? Flat(Water);
            flatSand = FileArt.TileSand() ?? Flat(Sand);
            flatMud = FileArt.TileMud() ?? Flat(Mud);
            flatAsh = Flat(Ash);   // 재의 왕국 타일 그림이 없을 때의 평면 색
            flatSnow = Flat(Snow);   // 눈 타일 그림이 없을 때의 평면 색
            foreach (var region in g.Data.Regions.List) {
                if (CaveService.IsRoom(region.Id)) {
                    continue;   // 동굴 방은 들어갈 때 CaveRoomView 가 만든다
                }
                if (region.Land != null && region.Land.Count > 0) {
                    BuildGround(g, region);
                }
                BuildProps(g, region);
                if (region.IsDark) {
                    BuildVeil(g, region);
                }
                foreach (var target in g.Data.Regions.List) {
                    var dock = target.Id == region.Id || CaveService.IsRoom(target.Id) ? null : RegionService.DockFor(g.Data.Regions, region, target);
                    if (dock != null && IsPierBetween(region, target)) {
                        BuildPier(g, region, target, dock);
                    }
                }
                if (region.Npc != null) {
                    BuildSue(g, region);
                }
                foreach (var spot in region.Npcs ?? new RegionNpc[0]) {
                    BuildPerson(g, region, spot, false, spot.At);
                    if (spot.HomeAt != null) {
                        BuildPerson(g, g.Data.Regions.Home, spot, true, spot.HomeAt);
                    }
                }
            }
            g.TideChanged -= ShowTide;
            g.TideChanged += ShowTide;
        }

        private void OnDestroy() {
            if (Game.I != null) {
                Game.I.TideChanged -= ShowTide;
            }
        }

        private void BuildGround(Game g, RegionSpec region) {
            var b = new Built { Root = new GameObject("Ground_" + region.Id) };
            b.Root.transform.SetParent(transform, false);
            for (int ty = 0; ty < region.Height; ty++) {
                for (int tx = 0; tx < region.Width; tx++) {
                    bool isFlat = Contains(region.Flats, tx, ty);
                    bool isLand = !isFlat && Contains(region.Land, tx, ty);
                    var tile = new GameObject("T");
                    tile.transform.SetParent(b.Root.transform, false);
                    tile.transform.position = g.RegionTile(region, tx + 0.5f, ty + 0.5f);
                    var sr = tile.AddComponent<SpriteRenderer>();
                    sr.sprite = isLand ? (FileArt.TileGround(region.Ground) ?? (region.Ground == "snow" ? flatSnow : region.Ground == "ash" ? flatAsh : flatSand)) : flatWater;
                    sr.sortingOrder = GroundOrder;
                    if (isFlat) {
                        b.Flats.Add(sr);
                    }
                }
            }
            built[region.Id] = b;
            ShowFlats(b, false);
        }

        // 가판 · 천막: 그림이 없으면 놓지 않는다 (놓은 자리는 막지 않는 장식)
        private void BuildProps(Game g, RegionSpec region) {
            foreach (var prop in region.Props ?? new RegionProp[0]) {
                var sprite = FileArt.Prop(prop.Id);
                if (sprite == null) {
                    continue;
                }
                var go = new GameObject("Prop_" + prop.Id);
                go.transform.SetParent(transform, false);
                go.transform.position = g.RegionTile(region, prop.At.X, prop.At.Y) + Vector2.up * FootLift(sprite);
                go.AddComponent<SpriteRenderer>().sprite = sprite;
                go.AddComponent<YSort>().isStatic = true;
                DepthLook.Shade(go, true);
            }
        }

        // 그림마다 기준점이 달라서, 발이 바닥에 닿게 올린다
        private static float FootLift(Sprite sprite) {
            return -sprite.bounds.min.y;
        }

        private void BuildVeil(Game g, RegionSpec region) {
            int w = region.Width * VeilPerTile, h = region.Height * VeilPerTile;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var root = new GameObject("Veil_" + region.Id);
            root.transform.SetParent(transform, false);
            root.transform.position = g.RegionOrigin(region);
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(texture, new Rect(0, 0, w, h), Vector2.zero, VeilPerTile);
            sr.sortingOrder = VeilOrder;
            veils.Add(new Veil { Region = region, Texture = texture, Pixels = new Color32[w * h], Root = root });
        }

        // 등불 수가 바뀌었거나 주인공이 움직였을 때만 다시 칠한다
        private void UpdateVeils(Game g, string current) {
            foreach (var v in veils) {
                bool shown = v.Region.Id == current;
                v.Root.SetActive(shown);
                if (!shown) {
                    continue;
                }
                var heroes = new List<GridPoint>();
                foreach (var p in g.ActivePlayers()) {
                    if (!p.IsDown) {
                        heroes.Add(g.RegionLocal(p.Position));
                    }
                }
                var first = heroes.Count > 0 ? new Vector2(heroes[0].X, heroes[0].Y) : Vector2.zero;
                int count = g.Light.CountIn(v.Region.Id);
                if (count == v.LanternCount && (first - v.LastHero).sqrMagnitude < 0.0025f) {
                    continue;
                }
                v.LanternCount = count;
                v.LastHero = first;
                PaintVeil(g, v, heroes);
            }
        }

        private void UpdateLanterns(Game g, string current) {
            var all = g.Light.Lanterns;
            if (all.Count != shownLanterns) {
                foreach (var old in lanterns) {
                    Destroy(old);
                }
                lanterns.Clear();
                foreach (var l in all) {
                    var region = g.Data.Regions.Find(l.RegionId);
                    if (region == null) {
                        continue;
                    }
                    var go = new GameObject("Lantern_" + l.RegionId);
                    go.transform.SetParent(transform, false);
                    var lit = FileArt.LanternLit();
                    var picture = lit != null ? lit : WorldArt.Building(LampId, 1);
                    go.transform.position = g.RegionTile(region, l.At.X, l.At.Y) + Vector2.up * (lit != null ? FootLift(lit) : 0f);
                    go.AddComponent<SpriteRenderer>().sprite = picture;
                    go.AddComponent<YSort>().isStatic = true;
                    go.name = "Lantern_" + l.RegionId;
                    lanterns.Add(go);
                }
                shownLanterns = all.Count;
            }
            for (int i = 0; i < lanterns.Count; i++) {
                lanterns[i].SetActive(all[i].RegionId == current);
            }
        }

        private static void PaintVeil(Game g, Veil v, IReadOnlyList<GridPoint> heroes) {
            int w = v.Region.Width * VeilPerTile, h = v.Region.Height * VeilPerTile;
            for (int py = 0; py < h; py++) {
                float ty = v.Region.Height - (py + 0.5f) / VeilPerTile;   // 글 좌표(위에서 아래로)
                for (int px = 0; px < w; px++) {
                    float dark = g.DarknessAt((px + 0.5f) / VeilPerTile, ty, heroes);
                    var c = VeilColor;
                    c.a = (byte)(255f * VeilMaxAlpha * dark);
                    v.Pixels[py * w + px] = c;
                }
            }
            v.Texture.SetPixels32(v.Pixels);
            v.Texture.Apply();
        }

        // 섬은 다른 지역마다, 다른 지역은 섬으로만 나루터가 있다
        private static bool IsPierBetween(RegionSpec place, RegionSpec target) {
            return place.Id == RegionState.HomeId || target.Id == RegionState.HomeId;
        }

        private void BuildPier(Game g, RegionSpec region, RegionSpec target, GridPoint dock) {
            var root = new GameObject("Pier_" + region.Id + "_" + target.Id);
            root.transform.SetParent(transform, false);
            root.transform.position = g.RegionTile(region, dock.X, dock.Y);
            var body = new GameObject("Body");
            body.transform.SetParent(root.transform, false);
            var pier = body.AddComponent<SpriteRenderer>();
            pier.sprite = FileArt.Pier() ?? flatSand;
            var boat = new GameObject("Boat");
            boat.transform.SetParent(root.transform, false);
            boat.transform.localPosition = new Vector3(0.9f, -0.3f, 0f);
            var boatSr = boat.AddComponent<SpriteRenderer>();
            boatSr.sprite = FileArt.Boat();
            boatSr.enabled = boatSr.sprite != null;
            root.AddComponent<YSort>().isStatic = true;
            var prompt = new GameObject("Prompt");
            prompt.transform.SetParent(root.transform, false);
            prompt.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            var text = prompt.AddComponent<TextMesh>();
            text.font = g.Font;
            prompt.GetComponent<MeshRenderer>().sharedMaterial = g.Font.material;
            prompt.GetComponent<MeshRenderer>().sortingOrder = 31000;
            text.text = BoatHint;
            text.fontSize = 48;
            text.characterSize = 0.035f;
            text.anchor = TextAnchor.MiddleCenter;
            text.color = Pal.Hex("#ffd23f");
            piers.Add((region, target, root, text));
        }

        // 바다에서는 구하기 전의 수, 집에서는 구한 뒤의 수
        private void BuildSue(Game g, RegionSpec region) {
            var frames = new[] { FileArt.Sue(0) ?? WorldArt.Grandma(0), FileArt.Sue(1) ?? WorldArt.Grandma(1) };
            var npc = Npc.Create(transform, "sue", frames, g.RegionTile(region, region.Npc.X, region.Npc.Y), 1.4f);
            sues.Add((region, npc));
        }

        // 그림 파일이 없으면 할머니 그림에 주민 색만 입힌다
        private static readonly Dictionary<string, Color> PersonTint = new Dictionary<string, Color> {
            { "sora", new Color(0.6f, 0.9f, 0.6f) }, { "pipi", new Color(0.95f, 0.8f, 0.55f) }, { "dudu", new Color(0.7f, 0.7f, 0.75f) }, { "byeol", new Color(0.7f, 0.65f, 1f) },
            { "dori", new Color(0.85f, 0.65f, 0.45f) }, { "mori", new Color(0.55f, 0.85f, 0.55f) }, { "ruru", new Color(1f, 0.7f, 0.85f) }
        };

        private void BuildPerson(Game g, RegionSpec place, RegionNpc spot, bool isHome, GridPoint at) {
            var frames = new[] { FileArt.Neighbor(spot.Id, 0) ?? WorldArt.Grandma(0), FileArt.Neighbor(spot.Id, 1) ?? WorldArt.Grandma(1) };
            var npc = Npc.Create(transform, spot.Id, frames, g.RegionTile(place, at.X, at.Y), 1.4f);
            if (FileArt.Neighbor(spot.Id, 0) == null && PersonTint.TryGetValue(spot.Id, out var tint)) {
                npc.Tint = tint;
            }
            people.Add((place, spot.Id, isHome, spot.HomeAt != null, npc));
        }

        /// <summary>말 걸 거리 안의 수 · 시장 주민 (없으면 null).</summary>
        public Npc NpcNear(Vector2 pos) {
            foreach (var (_, npc) in sues) {
                if (npc.gameObject.activeSelf && npc.IsNear(pos)) {
                    return npc;
                }
            }
            foreach (var p in people) {
                if (p.npc.gameObject.activeSelf && p.npc.IsNear(pos)) {
                    return p.npc;
                }
            }
            return null;
        }

        private static bool Contains(IReadOnlyList<GridArea> areas, int tx, int ty) {
            if (areas == null) {
                return false;
            }
            foreach (var a in areas) {
                if (tx >= a.X0 && tx < a.X1 && ty >= a.Y0 && ty < a.Y1) {
                    return true;
                }
            }
            return false;
        }

        private void ShowFlats(Built b, bool isHigh) {
            foreach (var sr in b.Flats) {
                sr.sprite = isHigh ? flatWater : flatMud;
            }
        }

        private void ShowTide() {
            var g = Game.I;
            if (g != null && built.TryGetValue(g.CurrentRegion.Id, out var b)) {
                ShowFlats(b, g.IsHighTide);
                isShownHigh = g.IsHighTide;
            }
        }

        private void Update() {
            var g = Game.I;
            if (g == null || g.Players[0] == null) {
                return;
            }
            string current = g.Regions.CurrentId;
            foreach (var kv in built) {
                kv.Value.Root.SetActive(kv.Key == current);
            }
            // 도착한 첫 프레임에는 알림 없이 지금 물때 그대로 그린다
            if (g.IsAway && built.TryGetValue(current, out var b) && isShownHigh != g.IsHighTide) {
                ShowFlats(b, g.IsHighTide);
                isShownHigh = g.IsHighTide;
            }
            UpdateVeils(g, current);
            UpdateLanterns(g, current);
            foreach (var (region, npc) in sues) {
                bool isHome = region.Id == RegionState.HomeId;
                bool shown = region.Id == current && (isHome ? g.IsSueRescued : !g.IsSueRescued);
                npc.gameObject.SetActive(shown);
                npc.Wants = shown && (isHome ? g.HasNews("sue") || g.HasReward("sue") : true);
                npc.HasNotice = isHome && (g.HasNews("sue") || g.HasReward("sue"));
            }
            foreach (var (place, id, isHome, isRescue, npc) in people) {
                bool rescued = g.IsRegionCleared(id);
                bool shown = place.Id == current && (!isRescue || isHome == rescued);
                npc.gameObject.SetActive(shown);
                npc.Wants = shown && (isRescue && !rescued || g.HasNews(id) || g.HasReward(id));
                npc.HasNotice = g.HasNews(id) || g.HasReward(id);
            }
            foreach (var (place, target, pier, prompt) in piers) {
                bool shown = g.IsPierVisible(place, target);
                pier.SetActive(shown);
                if (shown) {
                    prompt.gameObject.SetActive(Vector2.Distance(g.Players[0].Position, pier.transform.position) < Npc.TalkRadius);
                }
            }
        }

        private static Sprite Flat(Color color) {
            var canvas = new PixelCanvas(16, 16);
            canvas.Rect(0, 0, 16, 16, color);
            return canvas.ToSprite(new Vector2(0.5f, 0.5f));
        }
    }
}
