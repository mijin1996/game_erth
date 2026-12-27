namespace Erth.UI {
    /// <summary>글자 크기 토큰 — 화면마다 따로 고르지 않고 네 단계에서만 고른다 (기준 해상도 640×360).</summary>
    public static class UiType {
        public const int Title = 14;     // 창 · 큰 제목
        public const int Name = 12;      // 카드 이름 · 줄 이름 · 숫자
        public const int Body = 10;      // 본문 · 설명
        public const int Caption = 9;    // 카드 안 한 줄 · 작은 표시 (이보다 작게 쓰지 않는다)

        public static readonly int[] All = { Title, Name, Body, Caption };
    }
}
