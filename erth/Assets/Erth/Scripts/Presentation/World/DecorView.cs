using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Model;
using UnityEngine;

namespace Erth.World {
    /// <summary>
    /// 길가 나무 군락 · 소품을 월드에 세운다. 맵 배치 표식(나무 · 바위 · 모닥불 · 폐허 · 동굴 · 균열)과 연못 둘레는 피한다 — 표식은 덮어쓰지 않는다.
    /// 규칙과 무관한 장식이다 (부딪히지 않고 저장도 안 한다).
    /// </summary>
    public static class DecorView {
        private const int PlanSeed = 11;
        private const float PondAvoidSpread = 2.5f;   // 연못이 넓어 중심 둘레 여러 점을 피함 (칸)

        public static void Build(Transform parent, Map map, WorldSpec world, Vector2 pondTile) {
            var root = new GameObject("Decor");
            root.transform.SetParent(parent, false);
            foreach (var item in DecorLayout.Plan(world, AvoidSpots(map, pondTile), PlanSeed)) {
                var go = new GameObject(item.Kind.ToString());
                go.transform.SetParent(root.transform, false);
                go.transform.position = map.Tile(item.Tile.x, item.Tile.y);
                var body = new GameObject("Body");
                body.transform.SetParent(go.transform, false);
                var bodyRenderer = body.AddComponent<SpriteRenderer>();
                bodyRenderer.sprite = DecorArt.Of(item.Kind);
                bodyRenderer.color = DecorLayout.TintOf(item.Kind);
                go.AddComponent<YSort>().isStatic = true;
                if (DecorLayout.IsTree(item.Kind)) {
                    DepthLook.Shade(go, true);
                }
            }
        }

        // 이미 놓인 나무 · 바위(씬 표식 또는 기본 자리)와 모든 맵 표식, 연못 둘레
        private static List<Vector2> AvoidSpots(Map map, Vector2 pondTile) {
            var spots = new List<Vector2>();
            foreach (var n in ResourceNode.All) {
                spots.Add(ToTile(map, n.transform.position));
            }
            foreach (MapMarkerKind kind in System.Enum.GetValues(typeof(MapMarkerKind))) {
                foreach (var m in MapMarker.FindAll(kind)) {
                    spots.Add(ToTile(map, m.transform.position));
                }
            }
            spots.Add(pondTile);
            foreach (var d in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down }) {
                spots.Add(pondTile + d * PondAvoidSpread);
            }
            return spots;
        }

        private static Vector2 ToTile(Map map, Vector2 world) {
            return new Vector2(world.x, map.Height - world.y);
        }
    }
}
