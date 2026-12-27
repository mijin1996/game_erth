using UnityEngine;

namespace Erth.UI {
    /// <summary>집 안 방 화면의 칸 계산 (기준 해상도 640x360, 한 칸 32 = 바닥 그림 16도트의 2배).</summary>
    public static class HomeLayout {
        public const float Cell = 32f;
        public static readonly Vector2 GridCenter = new Vector2(-150f, -8f);
        public static readonly Vector2 RightCenter = new Vector2(165f, 0f);

        public static Vector2 GridSize(int width, int height) => new Vector2(width * Cell, height * Cell);

        /// <summary>격자 왼쪽 위 모서리에서 칸 (x, y) 의 왼쪽 위 모서리까지 (아래로 갈수록 음수).</summary>
        public static Vector2 CellCorner(int x, int y) => new Vector2(x * Cell, -y * Cell);

        /// <summary>가구 폭 · 높이(칸)의 화면 크기.</summary>
        public static Vector2 FootprintSize(int width, int height) => new Vector2(width * Cell, height * Cell);
    }
}
