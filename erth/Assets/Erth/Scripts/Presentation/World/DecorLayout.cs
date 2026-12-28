using System.Collections.Generic;
using Erth.Domain.Model;
using UnityEngine;

namespace Erth.World {
    public enum DecorKind { TreeSmall, Tree, TreeBig, Mushroom, Pebbles, Stump, Grass }

    /// <summary>장식 하나: 종류와 칸 좌표 (y는 위에서 아래로).</summary>
    public readonly struct DecorItem : System.IEquatable<DecorItem> {
        public readonly DecorKind Kind;
        public readonly Vector2 Tile;

        public DecorItem(DecorKind kind, Vector2 tile) {
            Kind = kind;
            Tile = tile;
        }

        public bool Equals(DecorItem other) => Kind == other.Kind && Tile == other.Tile;
        public override bool Equals(object obj) => obj is DecorItem other && Equals(other);
        public override int GetHashCode() => (int)Kind * 31 + Tile.GetHashCode();
        public static bool operator ==(DecorItem a, DecorItem b) => a.Equals(b);
        public static bool operator !=(DecorItem a, DecorItem b) => !a.Equals(b);
    }

    /// <summary>
    /// 길가 · 마을 가장자리의 나무 군락과 작은 소품 배치 (화면 없이 계산 — 같은 씨앗은 늘 같은 배치).
    /// 값은 아래 상수로 고친다. 규칙과 무관한 장식이라 부딪히지도, 저장되지도 않는다.
    /// </summary>
    public static class DecorLayout {
        public const float AvoidRadius = 2f;     // 모닥불 · 폐허 · 동굴 · 균열 · 연못 · 기존 표식 둘레 (칸)
        public const float MinGap = 0.9f;        // 장식끼리 최소 간격 (칸)
        private const int Edge = 2;              // 바다 가장자리에서 띄우는 칸
        private const float PathTop = 15f, PathBottom = 17f;   // 가로 길 (타일 줄)
        private const float TreeClearTop = 14f, TreeClearBottom = 18f;
        private const int ClusterCount = 9;
        private const int ClusterMin = 3, ClusterSpan = 3;     // 군락 나무 수 = 3 ~ 5
        private const float ClusterRadius = 1.5f;
        private const int PropTarget = 40;
        private const int PropTries = 600;
        private const int ClusterTries = 40;
        private const int TreeTries = 12;
        private const int SmallTreePercent = 35, BigTreePercent = 25;   // 나머지는 보통

        // (x0, x1, y0, y1): 나무 군락을 둘 곳 — 마을 위 · 아래, 숲 길 위 · 아래
        private static readonly float[][] TreeBands = {
            new[] { 3f, 17f, 2.5f, 6.5f }, new[] { 3f, 17f, 24.5f, 29.5f },
            new[] { 18.5f, 35f, 10f, 13.5f }, new[] { 18.5f, 35f, 18.5f, 22f },
        };

        // 소품을 둘 곳 — 길 양옆과 마을 가장자리 한 줄
        private static readonly float[][] PropBands = {
            new[] { 17.8f, 35f, 13.2f, 14.8f }, new[] { 17.8f, 35f, 17.2f, 18.8f },
            new[] { 3f, 17f, 6.8f, 7.8f }, new[] { 3f, 17f, 23.2f, 24.4f },
            new[] { 2f, 2.9f, 8f, 23f },
        };

        private static readonly DecorKind[] PropKinds = { DecorKind.Mushroom, DecorKind.Pebbles, DecorKind.Stump, DecorKind.Grass };

        /// <summary>장식 나무는 베어지지 않는다 — 자원 나무와 겉모습으로 구별되게 살짝 차분한 색을 입힌다.</summary>
        public static readonly Color DecorTreeTint = new Color(0.72f, 0.82f, 0.78f, 1f);

        public static Color TintOf(DecorKind kind) => IsTree(kind) ? DecorTreeTint : Color.white;

        public static bool IsTree(DecorKind kind) {
            return kind == DecorKind.TreeSmall || kind == DecorKind.Tree || kind == DecorKind.TreeBig;
        }

        /// <summary>avoid: 이미 무언가 있는 자리(칸 좌표) — 맵 표식 · 나무 · 바위 · 연못. 월드의 모닥불 · 폐허 · 동굴 · 균열은 여기서 더한다.</summary>
        public static List<DecorItem> Plan(WorldSpec w, IReadOnlyList<Vector2> avoid, int seed) {
            var avoidAll = new List<Vector2>(avoid) { new Vector2(w.Fire.X, w.Fire.Y), new Vector2(w.Ruin.X, w.Ruin.Y), new Vector2(w.Cave.X, w.Cave.Y) };
            foreach (var r in w.Rifts) {
                avoidAll.Add(new Vector2(r.X, r.Y));
            }
            var rnd = new Rnd(seed);
            var items = new List<DecorItem>();
            for (int c = 0; c < ClusterCount; c++) {
                PlaceCluster(w, avoidAll, items, rnd, TreeBands[c % TreeBands.Length]);
            }
            int tries = 0;
            while (CountProps(items) < PropTarget && tries++ < PropTries) {
                var band = PropBands[rnd.Next(PropBands.Length)];
                var p = new Vector2(rnd.Range(band[0], band[1]), rnd.Range(band[2], band[3]));
                var kind = PropKinds[rnd.Next(PropKinds.Length)];
                if (IsFree(w, avoidAll, items, p, false)) {
                    items.Add(new DecorItem(kind, p));
                }
            }
            return items;
        }

        private static void PlaceCluster(WorldSpec w, List<Vector2> avoid, List<DecorItem> items, Rnd rnd, float[] band) {
            for (int t = 0; t < ClusterTries; t++) {
                var center = new Vector2(rnd.Range(band[0], band[1]), rnd.Range(band[2], band[3]));
                if (!IsFree(w, avoid, items, center, true)) {
                    continue;
                }
                int want = ClusterMin + rnd.Next(ClusterSpan);
                items.Add(new DecorItem(PickTree(rnd), center));
                for (int placed = 1, tr = 0; placed < want && tr < TreeTries * want; tr++) {
                    var p = center + new Vector2(rnd.Range(-ClusterRadius, ClusterRadius), rnd.Range(-ClusterRadius, ClusterRadius));
                    if (IsFree(w, avoid, items, p, true)) {
                        items.Add(new DecorItem(PickTree(rnd), p));
                        placed++;
                    }
                }
                return;
            }
        }

        private static DecorKind PickTree(Rnd rnd) {
            int roll = rnd.Next(100);
            return roll < SmallTreePercent ? DecorKind.TreeSmall : roll < SmallTreePercent + BigTreePercent ? DecorKind.TreeBig : DecorKind.Tree;
        }

        private static int CountProps(List<DecorItem> items) {
            int n = 0;
            foreach (var i in items) {
                if (!IsTree(i.Kind)) {
                    n++;
                }
            }
            return n;
        }

        private static bool IsFree(WorldSpec w, List<Vector2> avoid, List<DecorItem> items, Vector2 p, bool tree) {
            if (p.x < Edge || p.y < Edge || p.x > w.GateX - 1f || p.y > w.Height - Edge) {
                return false;
            }
            var v = w.Village;
            if (p.x >= v.X0 && p.x <= v.X1 && p.y >= v.Y0 && p.y <= v.Y1) {
                return false;
            }
            bool onPath = tree ? p.y > TreeClearTop && p.y < TreeClearBottom : p.y >= PathTop && p.y < PathBottom;
            if (onPath) {
                return false;
            }
            foreach (var a in avoid) {
                if (Vector2.Distance(p, a) <= AvoidRadius) {
                    return false;
                }
            }
            foreach (var i in items) {
                if (Vector2.Distance(p, i.Tile) <= MinGap) {
                    return false;
                }
            }
            return true;
        }

        // 같은 씨앗 → 같은 수열 (UnityEngine.Random 은 전역 상태라 쓰지 않는다)
        private sealed class Rnd {
            private long state;
            public Rnd(int seed) {
                state = seed * 2654435761L % 2147483647L + 1;
            }
            private float Next01() {
                state = state * 16807 % 2147483647;
                return state / 2147483647f;
            }
            public int Next(int max) {
                return Mathf.Min(max - 1, (int)(Next01() * max));
            }
            public float Range(float a, float b) {
                return a + (b - a) * Next01();
            }
        }
    }
}
