using System.Collections.Generic;
using UnityEngine;

namespace Erth.UI {
    /// <summary>
    /// 일시정지 창의 칸 나누기 — 왼쪽 이야기 카드, 오른쪽 두 줄 카드 격자.
    /// 기준 화면(640×360, 가운데 기준) 안에서 계산해 좁은 창에서도 Expand 가 통째로 줄여 준다.
    /// </summary>
    public static class PauseLayout {
        public const float HalfWidth = 320f;
        public const float HalfHeight = 180f;

        public static readonly Vector2 BookCenter = new Vector2(-150f, 0f);
        public static readonly Vector2 BookSize = new Vector2(276f, 190f);
        public static readonly Vector2 GrowthPos = new Vector2(-150f, -114f);

        private const float CardWidth = 136f;
        private const float CardHeight = 30f;
        private const float GapX = 8f;
        private const float GapY = 6f;
        private const float GridTop = 78f;
        private const float GridCenterX = 150f;

        /// <summary>격자에 놓는 차례. 넓은 카드는 한 줄을 다 쓴다.</summary>
        private static readonly string[] Order = { "Book", "Codex", "Settings", "Dex", "Photo", "Branch", "Haru", "Talent", "Title" };
        private static readonly HashSet<string> Wide = new HashSet<string> { "Talent", "Title" };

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

        public static List<Slot> Cards(ISet<string> visible) {
            var result = new List<Slot>();
            float y = GridTop - CardHeight * 0.5f;
            int column = 0;
            foreach (var key in Order) {
                if (!visible.Contains(key)) {
                    continue;
                }
                if (Wide.Contains(key)) {
                    if (column != 0) {
                        column = 0;
                        y -= CardHeight + GapY;
                    }
                    result.Add(new Slot(key, new Vector2(GridCenterX, y), new Vector2(CardWidth * 2f + GapX, CardHeight)));
                    y -= CardHeight + GapY;
                    continue;
                }
                float x = GridCenterX + (column == 0 ? -1f : 1f) * (CardWidth + GapX) * 0.5f;
                result.Add(new Slot(key, new Vector2(x, y), new Vector2(CardWidth, CardHeight)));
                column++;
                if (column == 2) {
                    column = 0;
                    y -= CardHeight + GapY;
                }
            }
            return result;
        }

        /// <summary>방향키로 옮길 다음 카드 번호 (dir: 위 · 아래 · 왼 · 오른). 그 방향에 없으면 -1. 줄이 같은 카드를 먼저, 없으면 가까운 줄로.</summary>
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
                float score = across * 4f + along;   // 옆으로 벗어난 것은 크게 벌점
                if (score < bestScore) {
                    bestScore = score;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>이야기책 카드를 누를 때 다음 화면 — 0 요약 → 1.. 각 권(groupCount 권) → 다시 요약.</summary>
        public static int NextBookGroup(int current, int groupCount) {
            return current >= groupCount ? 0 : current + 1;
        }

        /// <summary>이야기 카드 첫 화면 — 글 나열 대신 진행 · 지금 목표 · 세상의 색.</summary>
        public static string Summary(int donePages, int totalPages, string objective, int colorPercent, int charm, int combos, string zones = "") {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("할머니의 이야기책");
            sb.AppendLine($"이야기  {donePages}/{totalPages}");
            sb.AppendLine();
            sb.AppendLine(donePages >= totalPages ? "이야기를 다 읽었어요" : "지금 할 일");
            if (donePages < totalPages) {
                sb.AppendLine(objective);
            }
            sb.AppendLine();
            if (!string.IsNullOrEmpty(zones)) {
                sb.AppendLine(zones);
            }
            sb.Append($"세상의 색 {colorPercent}%  ·  매력 {charm}  ·  조합 {combos}회");
            return sb.ToString();
        }
    }
}
