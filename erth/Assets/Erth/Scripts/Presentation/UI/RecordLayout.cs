namespace Erth.UI {
    /// <summary>'기록' 창의 탭 — 이야기 · 목표 · 수집 · 마법 · 재능 (책갈피 위에서 아래 순서).</summary>
    public enum RecordTab { Story, Goal, Collection, Magic, Talent }

    /// <summary>기록 창의 탭 이름 · 순서 · 이동 규칙. 책의 자리는 RecordBookLayout.</summary>
    public static class RecordLayout {
        public const int TabCount = 5;
        public const RecordTab FirstTab = RecordTab.Story;
        public static readonly string[] TabNames = { "이야기", "목표", "수집", "마법", "재능" };

        /// <summary>옆 탭으로 — 양 끝은 반대편으로 이어진다 (step: 아래 +1, 위 -1).</summary>
        public static RecordTab Step(RecordTab current, int step) {
            int next = ((int)current + step) % TabCount;
            return (RecordTab)(next < 0 ? next + TabCount : next);
        }
    }
}
