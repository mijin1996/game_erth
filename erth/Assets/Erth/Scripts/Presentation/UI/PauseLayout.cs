using System.Collections.Generic;
using UnityEngine;

namespace Erth.UI {
    /// <summary>
    /// 일시정지 창의 칸 나누기 — 가운데 한 장의 창(바깥 틀 + 안 틀), 위에서 아래로 제목 → 계속하기 → 요약 → 두 줄 카드 격자 → 맨 아래 타이틀.
    /// 기준 화면(640×360, 가운데 기준) 안에서 계산해 좁은 창에서도 Expand 가 통째로 줄여 준다.
    /// </summary>
    public static class PauseLayout {
        public const float HalfWidth = 320f;
        public const float HalfHeight = 180f;

        public static readonly Vector2 WindowSize = new Vector2(400f, 300f);
        public static readonly Vector2 InnerSize = new Vector2(388f, 288f);
        public const float ContentWidth = 372f;

        public static readonly Vector2 TitlePos = new Vector2(0f, 130f);
        public static readonly Vector2 TitleSize = new Vector2(ContentWidth, 24f);
        public const float DividerY = 114f;
        public static readonly Vector2 SummaryPos = new Vector2(0f, 64f);
        public static readonly Vector2 SummarySize = new Vector2(ContentWidth, 14f);

        private const float ResumeHeight = 34f;
        private const float ResumeY = 90f;
        private const float CardHeight = 30f;
        private const float GapX = 6f;
        private const float GapY = 6f;
        private const float GridTop = 52f;
        private const float CardWidth = (ContentWidth - GapX) * 0.5f;

        /// <summary>격자에 놓는 차례 (계속하기 · 타이틀은 따로 맨 위 · 맨 아래).</summary>
        private static readonly string[] Order = { "Book", "Codex", "Settings", "Dex", "Photo", "Branch", "Haru", "Talent" };

        public readonly struct Slot {
            public readonly string key;
            public readonly Vector2 pos;
            public readonly Vector2 size;

            public Slot(string key, Vector2 pos, Vector2 size) {
                this.key = key;
                this.pos = pos;
                this.size = size;
            }
        }

        /// <summary>보이는 카드의 자리 — 위에서 아래 차례로 계속하기, 격자 카드들, 타이틀.</summary>
        public static List<Slot> Cards(ISet<string> visible) {
            var result = new List<Slot>();
            if (visible.Contains("Resume")) {
                result.Add(new Slot("Resume", new Vector2(0f, ResumeY), new Vector2(ContentWidth, ResumeHeight)));
            }
            float y = GridTop - CardHeight * 0.5f;
            int column = 0;
            foreach (var key in Order) {
                if (!visible.Contains(key)) {
                    continue;
                }
                float x = (column == 0 ? -1f : 1f) * (CardWidth + GapX) * 0.5f;
                result.Add(new Slot(key, new Vector2(x, y), new Vector2(CardWidth, CardHeight)));
                column++;
                if (column == 2) {
                    column = 0;
                    y -= CardHeight + GapY;
                }
            }
            if (visible.Contains("Title")) {
                // 마지막 줄 바로 아래 (줄이 덜 차면 빈 칸을 건너뛰지 않고 바짝 붙인다)
                float titleY = column == 0 ? y : y - CardHeight - GapY;
                result.Add(new Slot("Title", new Vector2(0f, titleY), new Vector2(ContentWidth, CardHeight)));
            }
            return result;
        }

        /// <summary>창 틀 — 보이는 카드 높이에 맞춰 줄인 바깥 · 안 크기와, 창을 화면 가운데에 놓으려고 모든 조각에 더할 세로 이동.</summary>
        public readonly struct Frame {
            public readonly Vector2 outer, inner;
            public readonly float shiftY;

            public Frame(Vector2 outer, Vector2 inner, float shiftY) {
                this.outer = outer;
                this.inner = inner;
                this.shiftY = shiftY;
            }
        }

        public const float WindowTop = 154f;   // 제목 위 여백까지
        private const float BottomMargin = 14f;
        private const float BorderWidth = 6f;

        public static Frame FrameFor(IList<Slot> slots) {
            float bottom = WindowTop - WindowSize.y;   // 카드가 없을 때는 기본 높이
            if (slots.Count > 0) {
                bottom = float.MaxValue;
                foreach (var s in slots) {
                    bottom = Mathf.Min(bottom, s.pos.y - s.size.y * 0.5f);
                }
                bottom -= BottomMargin;
            }
            float height = WindowTop - bottom;
            var outer = new Vector2(WindowSize.x, height);
            return new Frame(outer, outer - new Vector2(BorderWidth * 2f, BorderWidth * 2f), -(WindowTop + bottom) * 0.5f);
        }

        /// <summary>방향키로 옮길 다음 카드 번호 (dir: 위 · 아래 · 왼 · 오른). 그 방향에 없으면 -1. 같은 줄을 먼저.</summary>
        public static int Neighbor(IList<Slot> slots, int from, Vector2Int dir) {
            int best = -1;
            float bestScore = float.MaxValue;
            var origin = slots[from].pos;
            for (int i = 0; i < slots.Count; i++) {
                if (i == from) {
                    continue;
                }
                var d = slots[i].pos - origin;
                float along = d.x * dir.x + d.y * dir.y;
                if (along <= 0.01f) {
                    continue;
                }
                float across = Mathf.Abs(d.x * dir.y) + Mathf.Abs(d.y * dir.x);
                // 위 · 아래는 가까운 줄이 먼저(넓은 카드에서도 바로 옆 줄로), 왼 · 오른은 옆으로 벗어난 것에 큰 벌점
                float score = dir.y != 0 ? along * 1000f + across : across * 4f + along;
                if (score < bestScore) {
                    bestScore = score;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>이야기책의 권 바꾸기 — 0 숲의 이야기 → 열린 각 권 → 다시 처음.</summary>
        public static int NextBookGroup(int current, int groupCount) {
            return groupCount <= 0 ? 0 : (current + 1) % groupCount;
        }

        /// <summary>요약 한 줄 — 레벨 · XP, 계절 날짜, 시각.</summary>
        public static string Status(string levelText, string season, int dayOfSeason, int hour, int minute) {
            return $"{levelText}  ·  {season} {dayOfSeason}일 · {hour:00}:{minute:00}";
        }
    }
}
