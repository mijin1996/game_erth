using UnityEngine;

namespace Erth.UI {
    /// <summary>'기록' 창의 탭 — 이야기 · 마법 · 수집 · 재능.</summary>
    public enum RecordTab { Story, Magic, Collection, Talent }

    /// <summary>기록 창의 탭 이름 · 순서 · 이동 규칙과 탭 줄의 자리 (기준 화면 640×360, 아래 가운데 기준).</summary>
    public static class RecordLayout {
        public const int TabCount = 4;
        public const RecordTab FirstTab = RecordTab.Story;
        public static readonly string[] TabNames = { "이야기", "마법", "수집", "재능" };

        public const float TabWidth = 84f;
        public const float TabHeight = 18f;
        public const float TabGap = 4f;
        public const float StripBottom = 1f;

        /// <summary>탭 줄 전체 폭 — 가운데에 놓는다.</summary>
        public static float StripWidth => TabCount * TabWidth + (TabCount - 1) * TabGap;

        /// <summary>줄 안에서 탭 한 칸의 가운데 x (줄 왼쪽 끝이 0).</summary>
        public static float TabCenterX(int index) {
            return TabWidth * 0.5f + index * (TabWidth + TabGap);
        }

        /// <summary>옆 탭으로 — 양 끝은 반대편으로 이어진다 (step: 오른쪽 +1, 왼쪽 -1).</summary>
        public static RecordTab Step(RecordTab current, int step) {
            int next = ((int)current + step) % TabCount;
            return (RecordTab)(next < 0 ? next + TabCount : next);
        }

        /// <summary>펼침 줄이 화면 폭보다 넓지 않게 줄이는 배율 (좁은 창에서도 안 잘린다).</summary>
        public static float FitScale(float screenWidth) {
            return Mathf.Min(1f, screenWidth / (StripWidth + 8f));
        }
    }
}
