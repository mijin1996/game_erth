using UnityEngine;

namespace Erth.UI {
    /// <summary>이웃 창의 칸 나누기 — 가운데 기준 640×360 안에서 세 열 카드 격자.</summary>
    public static class FriendsLayout {
        public const int Columns = 3;
        public const float Width = 600f;
        public const float Top = 48f;          // 위에서 내려온 거리 (제목 아래)
        public const float CardHeight = 70f;
        public const float Gap = 4f;
        public const float Pad = 4f;           // 카드 안쪽 여백
        public const float NameHeight = 13f;
        public const float LineHeight = 10f;
        public const float NewsHeight = 22f;   // 소식은 두 줄까지
        public const float BarWidth = 96f;     // 호감 막대 (단계 줄 오른쪽 끝)
        public const float BarHeight = 4f;
        public const string BarName = "AffinityBar";
        public const string BarFillName = "Fill";

        public static int Rows(int count) {
            return Mathf.Max(1, (count + Columns - 1) / Columns);
        }

        public static float CardWidth => (Width - Gap * (Columns - 1)) / Columns;

        /// <summary>격자 전체 높이 (닫기 버튼 위에 끝나야 한다).</summary>
        public static float GridHeight(int count) {
            int rows = Rows(count);
            return rows * CardHeight + (rows - 1) * Gap;
        }
    }
}
