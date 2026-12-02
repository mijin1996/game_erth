using System.Collections.Generic;
using Erth.Domain.Model;
using UnityEngine;

namespace Erth.World {
    /// <summary>
    /// 맵 데이터(칸, 위→아래 y) ↔ 편집 화면 위치(1유닛 = 1칸, 아래→위 y) 변환.
    /// 편집 미리보기의 마커가 쓰며, 게임 쪽 Map과 같은 규칙을 따른다.
    /// </summary>
    public static class MapLayout {
        // 폐허 · 동굴 · 균열은 0.1칸 단위로 저장 (기존 값 24.5, 8.6 같은 소수를 그대로 지키려고)
        private const float PointSnap = 10f;
        private const int MinVillageSize = 2;

        public static Vector2 FireToWorld(WorldSpec w) {
            return new Vector2(w.Fire.X + 0.5f, w.Height - w.Fire.Y - 0.5f);
        }

        public static Vector2 PointToWorld(WorldSpec w, GridPoint p) {
            return new Vector2(p.X, w.Height - p.Y);
        }

        public static Vector2 VillageTopLeft(WorldSpec w) {
            return new Vector2(w.Village.X0, w.Height - w.Village.Y0);
        }

        public static Vector2 VillageBottomRight(WorldSpec w) {
            return new Vector2(w.Village.X1, w.Height - w.Village.Y1);
        }

        // 바위문은 GateX, GateX+1 두 칸이라 가운데 선은 GateX+1
        public static Vector2 GateToWorld(WorldSpec w) {
            return new Vector2(w.GateX + 1f, w.Height / 2f);
        }

        public static Vector2 BossToWorld(WorldSpec w) {
            return new Vector2(w.BossX, w.Height / 2f);
        }

        public static GridPoint FireFromWorld(WorldSpec w, Vector2 p) {
            int x = Mathf.Clamp(Mathf.FloorToInt(p.x), 1, w.Width - 2);
            int y = Mathf.Clamp(Mathf.FloorToInt(w.Height - p.y), 1, w.Height - 2);
            return new GridPoint(x, y);
        }

        public static GridPoint PointFromWorld(WorldSpec w, Vector2 p) {
            float x = Snap(Mathf.Clamp(p.x, 1f, w.Width - 1f));
            float y = Snap(Mathf.Clamp(w.Height - p.y, 1f, w.Height - 1f));
            return new GridPoint(x, y);
        }

        /// <summary>두 모서리를 어느 쪽으로 끌어도 올바른 사각형(X0 &lt; X1, Y0 &lt; Y1)이 되게 한다.</summary>
        public static GridArea VillageFromWorld(WorldSpec w, Vector2 a, Vector2 b) {
            int x0 = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(a.x, b.x)), 1, w.Width - 1 - MinVillageSize);
            int x1 = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(a.x, b.x)), x0 + MinVillageSize, w.Width - 1);
            int y0 = Mathf.Clamp(Mathf.RoundToInt(w.Height - Mathf.Max(a.y, b.y)), 1, w.Height - 1 - MinVillageSize);
            int y1 = Mathf.Clamp(Mathf.RoundToInt(w.Height - Mathf.Min(a.y, b.y)), y0 + MinVillageSize, w.Height - 1);
            return new GridArea(x0, y0, x1, y1);
        }

        public static int GateFromWorld(WorldSpec w, Vector2 p) {
            return Mathf.Clamp(Mathf.RoundToInt(p.x - 1f), 2, w.Width - 3);
        }

        public static int BossFromWorld(WorldSpec w, Vector2 p) {
            return Mathf.Clamp(Mathf.RoundToInt(p.x), 2, w.Width - 2);
        }

        /// <summary>크기 · 바위문 레벨은 그대로 두고 배치만 바꾼 세계.</summary>
        public static WorldSpec WithLayout(WorldSpec w, GridPoint fire, GridPoint ruin, GridPoint cave,
            IReadOnlyList<GridPoint> rifts, GridArea village, int gateX, int bossX) {
            return new WorldSpec(w.Tile, w.Width, w.Height, gateX, bossX, w.GateVillageLevel, village, fire, ruin, cave, rifts);
        }

        /// <summary>바닥 그림에 영향을 주는 값(마을 · 바위문 · 보스 지역)이 같은가.</summary>
        public static bool SameGround(WorldSpec a, WorldSpec b) {
            return a != null && b != null && a.Village == b.Village && a.GateX == b.GateX && a.BossX == b.BossX
                && a.Width == b.Width && a.Height == b.Height;
        }

        /// <summary>배치 전체가 같은가 (균열 목록은 순서대로 비교).</summary>
        public static bool SameLayout(WorldSpec a, WorldSpec b) {
            if (!SameGround(a, b) || a.Fire != b.Fire || a.Ruin != b.Ruin || a.Cave != b.Cave || a.Rifts.Count != b.Rifts.Count) {
                return false;
            }
            for (int i = 0; i < a.Rifts.Count; i++) {
                if (a.Rifts[i] != b.Rifts[i]) {
                    return false;
                }
            }
            return true;
        }

        private static float Snap(float v) {
            return Mathf.Round(v * PointSnap) / PointSnap;
        }
    }
}
