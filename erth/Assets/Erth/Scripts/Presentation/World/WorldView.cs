using System.Collections.Generic;
using Erth.Art;
using UnityEngine;

namespace Erth.World {
    /// <summary>바닥(한 장), 나무·바위, 폐허·동굴, 균열, 모닥불을 만든다.</summary>
    public sealed class WorldView : MonoBehaviour {
        private SpriteRenderer ground;
        private bool gateShownOpen;
        private Transform content;
        private readonly List<SpriteRenderer> rifts = new List<SpriteRenderer>();
        private readonly List<GameObject> riftLights = new List<GameObject>();
        private SpriteRenderer fire;

        public void Build() {
            var g = Game.I;
            if (content != null) {
                Destroy(content.gameObject);
            }
            Pickup.ClearAll();
            rifts.Clear();
            riftLights.Clear();
            content = new GameObject("Content").transform;
            content.SetParent(transform, false);
            var groundGo = new GameObject("Ground");
            groundGo.transform.SetParent(content, false);
            ground = groundGo.AddComponent<SpriteRenderer>();
            ground.sortingOrder = -30000;
            gateShownOpen = false;
            ground.sprite = WorldArt.Ground(g.Data.World, false);
            BuildNodes(g);
            var w = g.Data.World;
            Static("Ruin", WorldArt.Ruin(), g.Map.Tile(w.Ruin.X, w.Ruin.Y), false, false);   // 기둥 둘이 멀리 떨어진 넓은 그림이라 가운데 그림자가 어색하다
            Static("Cave", WorldArt.Cave(), g.Map.Tile(w.Cave.X, w.Cave.Y), true);
            foreach (var r in w.Rifts) {
                var sr = Static("Rift", WorldArt.Rift(0), g.Map.Tile(r.X, r.Y), false, false);
                rifts.Add(sr);
                riftLights.Add(g.DayNight.AddPointLight(sr.transform, new Color(0.7f, 0.42f, 1f), 2.2f, 0.9f));
            }
            fire = Static("Campfire", WorldArt.Campfire(0), g.Map.Fire + Vector2.down * 0.4f, false);
            g.DayNight.AddPointLight(fire.transform, new Color(1f, 0.6f, 0.25f), 4f, 1.3f, FlameFlicker);
            AmbientCritters.Spawn(content, g.Map.Fire);
            DecorView.Build(content, g.Map, w, LivingWorld.PondTile);
            StartCues.Spawn(content, g.Map, w);
        }

        private const float FlameFlicker = 0.08f;   // 모닥불 불빛이 흔들리는 폭 (아주 약하게)

        // 씬에 놓인 나무 · 바위 표식(맵 편집)이 있으면 그 자리 그대로, 없으면 기본 자리
        private void BuildNodes(Game g) {
            var placed = PlacedNodes();
            foreach (var s in placed.Count > 0 ? placed : NodeSpots(g.Map)) {
                ResourceNode.Create(content, s.pos, s.tree);
            }
        }

        private static List<(Vector2 pos, bool tree)> PlacedNodes() {
            var list = new List<(Vector2 pos, bool tree)>();
            foreach (var m in MapMarker.FindAll(MapMarkerKind.Tree)) {
                list.Add(((Vector2)m.transform.position, true));
            }
            foreach (var m in MapMarker.FindAll(MapMarkerKind.Rock)) {
                list.Add(((Vector2)m.transform.position, false));
            }
            return list;
        }

        /// <summary>웹 미리보기와 같은 씨앗(7)으로 같은 자리에 나무 · 바위를 둔다 (편집 미리보기도 같은 자리를 쓴다).</summary>
        public static List<(Vector2 pos, bool tree)> NodeSpots(Map map) {
            long seed = 7;
            float Rnd() {
                seed = seed * 16807 % 2147483647;
                return seed / 2147483647f;
            }
            var spots = new List<(float x, float y, bool tree)>();
            for (int i = 0; i < 24; i++) {
                spots.Add(((19.5f + Rnd() * 16f) * 16f, (2.5f + Rnd() * 27f) * 16f, true));
            }
            for (int i = 0; i < 16; i++) {
                spots.Add(((19.5f + Rnd() * 16f) * 16f, (2.5f + Rnd() * 27f) * 16f, false));
            }
            var result = new List<(Vector2 pos, bool tree)>();
            foreach (var s in spots) {
                if (Mathf.Abs(s.y - 16f * 16f) <= 20f) {
                    continue;
                }
                result.Add((map.Tile(s.x / 16f, s.y / 16f), s.tree));
            }
            return result;
        }

        private SpriteRenderer Static(string name, Sprite sprite, Vector2 pos, bool top, bool shadow = true) {
            var go = new GameObject(name);
            go.transform.SetParent(content, false);
            go.transform.position = pos;
            var body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            var sr = body.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            go.AddComponent<YSort>().isStatic = true;
            if (shadow) {
                DepthLook.Shade(go, top);
            }
            return sr;
        }

        public void RefreshGate() {
            var g = Game.I;
            bool open = g.Village.GateOpen;
            if (open == gateShownOpen) {
                return;
            }
            gateShownOpen = open;
            ground.sprite = WorldArt.Ground(g.Data.World, open);
            if (open) {
                g.Fx.Play("gate", g.Map.Tile(g.Data.World.GateX + 1f, g.Map.Height / 2f));
            }
        }

        private void Update() {
            var g = Game.I;
            if (g == null || g.Story == null) {
                return;
            }
            if (fire != null) {
                fire.sprite = WorldArt.Campfire(Mathf.FloorToInt(Time.time * 10f) % 3);
                if (!g.Paused && Random.value < 0.4f) {
                    g.Fx.Ember(fire.transform.position + Vector3.up * 0.4f);
                }
            }
            bool open = g.Story.RiftsOpen;
            for (int i = 0; i < rifts.Count; i++) {
                rifts[i].sprite = open ? WorldArt.Rift(Mathf.RoundToInt(Mathf.Sin(Time.time * 3f + i) * 1.5f + 1.5f)) : WorldArt.RiftScar();
                riftLights[i].SetActive(open);
                if (open && !g.Paused && Random.value < 0.25f) {
                    g.Fx.RiftMote(rifts[i].transform.position + Vector3.up * 0.6f);
                }
            }
        }
    }
}
