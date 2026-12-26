using UnityEngine;

namespace Erth.UI {
    /// <summary>'기록' 창의 탭 — 이야기 · 목표 · 마법 · 수집 · 재능.</summary>
    public enum RecordTab { Story, Goal, Magic, Collection, Talent }

    /// <summary>기록 창의 탭 이름 · 순서 · 이동 규칙과 탭 줄의 자리 (기준 화면 640×360, 아래 가운데 기준).</summary>
    public static class RecordLayout {
        public const int TabCount = 5;
        public const RecordTab FirstTab = RecordTab.Story;
        public static readonly string[] TabNames = { "이야기", "목표", "마법", "수집", "재능" };

        public const float TabWidth = 70f;
        public const float TabHeight = 16f;   // 이야기 창 아래 끝(화면 아래에서 24)보다 낮게
        public const float TabGap = 4f;
        public const float StripBottom = 4f;

        /// <summary>탭 줄 전체 폭 — 가운데에 놓는다.</summary>
        public static float StripWidth => TabCount * TabWidth + (TabCount - 1) * TabGap;

        /// <summary>탭 줄 오른쪽의 작은 단추 (하루와 함께) — 하루가 합류했을 때만 보인다.</summary>
        public const float ExtraWidth = 118f;
        public const float ExtraHeight = 16f;

        /// <summary>단추의 가운데 x (줄 가운데 기준, 오른쪽 +).</summary>
        public static float ExtraCenterX => StripWidth * 0.5f + TabGap + ExtraWidth * 0.5f;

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
