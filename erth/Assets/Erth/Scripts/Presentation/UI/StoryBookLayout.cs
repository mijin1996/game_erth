using System.Collections.Generic;
using UnityEngine;

namespace Erth.UI {
    /// <summary>
    /// 이야기책 창의 칸 나누기 — 위에서 아래로 쪽 제목 → 이야기 진행(쪽 칸 + 막대) → 지금 할 일 → 능력치 다섯 칸 + XP 막대 → 바닥 한 줄.
    /// 기준 화면(640×360, 가운데 기준) 안에서 계산한다.
    /// </summary>
    public static class StoryBookLayout {
        public static readonly Vector2 WindowSize = new Vector2(440f, 312f);
        public static readonly Vector2 InnerSize = new Vector2(428f, 300f);
        public const float ContentWidth = 404f;
        private const float Lift = -8f;   // 내용 높이에 맞춰 창을 줄이고 위아래 여백을 같게 — 모든 세로 자리에 더한다
        private static Vector2 At(float x, float y) {
            return new Vector2(x, y + Lift);
        }

        public static readonly Vector2 TitlePos = At(0f, 144f);
        public static readonly Vector2 TitleSize = new Vector2(180f, 24f);
        public static readonly float DividerY = 128f + Lift;

        public static readonly Vector2 LabelSize = new Vector2(ContentWidth, 14f);
        public static readonly Vector2 ProgressLabelPos = At(0f, 114f);
        public static readonly Vector2 PageRowPos = At(0f, 82f);
        public static readonly Vector2 PageRowSize = new Vector2(ContentWidth, 46f);
        public static readonly Vector2 BarSize = new Vector2(ContentWidth, 8f);
        public static readonly Vector2 ProgressBarPos = At(0f, 52f);

        public static readonly Vector2 NowPos = At(0f, 14f);
        public static readonly Vector2 NowSize = new Vector2(ContentWidth, 46f);

        public static readonly Vector2 StatRowPos = At(0f, -40f);
        public static readonly Vector2 StatRowSize = new Vector2(ContentWidth, 44f);
        public static readonly Vector2 XpLabelPos = At(0f, -76f);
        public static readonly Vector2 XpBarPos = At(0f, -92f);

        public static readonly Vector2 FooterPos = At(0f, -112f);
        public static readonly Vector2 FooterSize = new Vector2(ContentWidth, 14f);
        public static readonly Vector2 ZonesPos = At(0f, -130f);
        public static readonly Vector2 SwitchPos = At(-ContentWidth * 0.5f + 52f, 144f);
        public static readonly Vector2 SwitchSize = new Vector2(104f, 24f);
        public static readonly Vector2 ClosePos = At(ContentWidth * 0.5f - 12f, 144f);
        public static readonly Vector2 CloseSize = new Vector2(24f, 24f);

        private const float CellGap = 6f;
        private const float StatGap = 8f;
        private const int StatCount = 5;

        public readonly struct Cell {
            public readonly Vector2 pos;
            public readonly Vector2 size;

            public Cell(Vector2 pos, Vector2 size) {
                this.pos = pos;
                this.size = size;
            }
        }

        /// <summary>쪽 칸 — 한 줄에 count 개, 폭이 같다 (가운데 기준 위치).</summary>
        public static List<Cell> PageCells(int count) {
            return Row(count, CellGap, PageRowPos.y, PageRowSize.y);
        }

        /// <summary>능력치 칸 다섯 개.</summary>
        public static List<Cell> StatCells() {
            return Row(StatCount, StatGap, StatRowPos.y, StatRowSize.y);
        }

        private static List<Cell> Row(int count, float gap, float y, float height) {
            var cells = new List<Cell>();
            if (count <= 0) {
                return cells;
            }
            float width = (ContentWidth - gap * (count - 1)) / count;
            for (int i = 0; i < count; i++) {
                float x = -ContentWidth * 0.5f + width * 0.5f + i * (width + gap);
                cells.Add(new Cell(new Vector2(x, y), new Vector2(width, height)));
            }
            return cells;
        }

        /// <summary>막대를 채울 비율 (0~1).</summary>
        public static float Fill(int done, int total) {
            return total <= 0 ? 0f : Mathf.Clamp01((float)done / total);
        }
    }
}
