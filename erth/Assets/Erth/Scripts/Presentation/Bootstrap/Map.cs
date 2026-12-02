using Erth.Domain.Model;
using UnityEngine;

namespace Erth {
    /// <summary>
    /// 좌표 변환. 데이터·웹은 "칸(타일), 위에서 아래로 y 증가", 유니티는 "1유닛 = 1칸, 아래에서 위로 y 증가".
    /// 데이터의 거리·속도는 픽셀 단위라 Px를 곱해 유닛으로 바꾼다.
    /// </summary>
    public sealed class Map {
        public const float Px = 1f / 16f;

        public readonly WorldSpec World;
        public readonly int Width;
        public readonly int Height;

        public Map(WorldSpec world) {
            World = world;
            Width = world.Width;
            Height = world.Height;
        }

        /// <summary>칸 좌표(소수 가능) → 유니티 위치.</summary>
        public Vector2 Tile(float tx, float ty) {
            return new Vector2(tx, Height - ty);
        }

        public Vector2 TileCenter(float tx, float ty) {
            return Tile(tx + 0.5f, ty + 0.5f);
        }

        public Vector2Int ToTile(Vector2 p) {
            return new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(Height - p.y));
        }

        public Vector2 Fire => TileCenter(World.Fire.X, World.Fire.Y);

        public bool InVillage(Vector2 p) {
            var t = ToTile(p);
            return World.Village.Contains(t.x, t.y, 1);
        }

        public bool InForest(Vector2 p) {
            return p.x > 18f && p.x < World.GateX;
        }

        public Vector2 ClampToWorld(Vector2 p, bool gateOpen) {
            float m = 6f * Px;
            p.x = Mathf.Clamp(p.x, 1f + m, Width - 1f - m);
            p.y = Mathf.Clamp(p.y, 1f + m, Height - 1f - 8f * Px);
            if (!gateOpen) {
                p.x = Mathf.Min(p.x, World.GateX - m);
            }
            return p;
        }
    }
}
