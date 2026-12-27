using System.Collections.Generic;
using Erth.Art;
using UnityEngine;

namespace Erth.World {
    /// <summary>밤에 숲에 생기는 야간 재료 채집 지점. 가까이 가면 1개를 줍고 사라진다 (낮이 되면 남은 것도 사라진다).</summary>
    public sealed class NightSpot : MonoBehaviour {
        private const float PickReach = 14f;   // 도트 (한 칸 안쪽)
        private const float BobPx = 1f;
        private static readonly List<NightSpot> Live = new List<NightSpot>();

        private int kind;
        private Vector2 home;
        private SpriteRenderer sr;

        public static int Count => Live.Count;

        public static void Spawn(Vector2 pos, int kind) {
            var go = new GameObject("NightSpot_" + kind);
            go.transform.position = pos;
            var spot = go.AddComponent<NightSpot>();
            spot.kind = kind;
            spot.home = pos;
            spot.sr = go.AddComponent<SpriteRenderer>();
            spot.sr.sprite = FileArt.NightSpot(kind);
            go.AddComponent<YSort>();
            DepthLook.Shade(go, false);
        }

        private void OnEnable() {
            Live.Add(this);
        }

        private void OnDisable() {
            Live.Remove(this);
        }

        private void Update() {
            var g = Game.I;
            if (g == null || g.Paused) {
                return;
            }
            transform.position = home + Vector2.up * (Mathf.Round(Mathf.Sin(Time.time * 3f + home.x)) * BobPx * Map.Px);
            var p = g.NearestActive(home);
            if (p != null && Vector2.Distance(p.Position, home) < PickReach * Map.Px) {
                g.PickNightSpot(kind, home);
                Destroy(gameObject);
            }
        }

        public static void ClearAll() {
            foreach (var s in Live.ToArray()) {
                Destroy(s.gameObject);
            }
        }
    }
}
