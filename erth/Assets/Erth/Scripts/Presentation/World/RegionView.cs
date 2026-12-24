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
        private static readonly Color Sand = new Color32(0xe6, 0xcf, 0x9a, 0xff);
        private static readonly Color Water = new Color32(0x3b, 0x82, 0xc4, 0xff);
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
        private Sprite flatWater, flatSand, flatMud;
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
            flatWater = FileArt.TileWater() ?? Flat(Water);
            flatSand = FileArt.TileSand() ?? Flat(Sand);
            flatMud = FileArt.TileMud() ?? Flat(Mud);
            foreach (var region in g.Data.Regions.List) {
                if (region.Land != null && region.Land.Count > 0) {
                    BuildGround(g, region);
                }
                foreach (var target in g.Data.Regions.List) {
                    var dock = target.Id == region.Id ? null : RegionService.DockFor(g.Data.Regions, region, target);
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
                    sr.sprite = isLand ? flatSand : flatWater;
                    sr.sortingOrder = GroundOrder;
                    if (isFlat) {
                        b.Flats.Add(sr);
                    }
                }
            }
            built[region.Id] = b;
            ShowFlats(b, false);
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
            foreach (var (region, npc) in sues) {
                bool isHome = region.Id == RegionState.HomeId;
                bool shown = region.Id == current && (isHome ? g.IsSueRescued : !g.IsSueRescued);
                npc.gameObject.SetActive(shown);
                npc.Wants = shown && (isHome ? g.HasNews("sue") : true);
            }
            foreach (var (place, id, isHome, isRescue, npc) in people) {
                bool rescued = g.IsRegionCleared(id);
                bool shown = place.Id == current && (!isRescue || isHome == rescued);
                npc.gameObject.SetActive(shown);
                npc.Wants = shown && (isRescue && !rescued || g.HasNews(id));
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
