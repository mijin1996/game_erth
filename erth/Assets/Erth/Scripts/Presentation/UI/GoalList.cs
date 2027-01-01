using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Erth.UI {
    public enum GoalKind { Done, Current, Upcoming, More }

    /// <summary>목표 창의 한 줄. Detail 은 지금 목표 아래에 붙는 힌트.</summary>
    public readonly struct GoalLine {
        public readonly GoalKind Kind;
        public readonly string Title, Detail;

        public GoalLine(GoalKind kind, string title, string detail = "") {
            Kind = kind;
            Title = title;
            Detail = detail;
        }
    }

    /// <summary>
    /// 목표 창 목록 규칙(화면 없이 계산): 끝낸 목표(초록 ☑) → 지금 목표(□) → 남은 쪽(흐린 □)을 모두 나열한다.
    /// 접고 펴는 화살표는 없고, 지금 목표 아래에 힌트가 늘 보인다(진행 점은 보이지 않는다).
    /// </summary>
    public static class GoalList {
        public const int MaxDoneShown = 3;
        public const float HeadHeight = 22f;   // 위 제목 띠
        public const float BottomPad = 4f;
        public const int HintSize = 9;
        private static readonly Color Muted = new Color(0.58f, 0.69f, 0.76f, 1f);

        /// <param name="done">끝낸 목표(오래된 것이 앞)</param>
        /// <param name="title">지금 목표의 진행 표시(●○ 또는 "숲의 이야기 2/4")</param>
        /// <param name="objective">지금 목표 글. 둘째 줄부터는 힌트</param>
        /// <param name="upcoming">남은 목표</param>
        public static List<GoalLine> Build(IReadOnlyList<string> done, string title, string objective, IReadOnlyList<string> upcoming) {
            var lines = new List<GoalLine>();
            int hidden = done.Count - MaxDoneShown;
            if (hidden > 0) {
                lines.Add(new GoalLine(GoalKind.More, $"앞서 {hidden}개 끝냄"));
            }
            for (int i = Mathf.Max(0, hidden); i < done.Count; i++) {
                lines.Add(new GoalLine(GoalKind.Done, done[i]));
            }
            int cut = objective.IndexOf('\n');
            string main = cut < 0 ? objective : objective.Substring(0, cut);
            string hint = cut < 0 ? "" : Regex.Replace(objective.Substring(cut + 1), "<.*?>", "").Trim();
            lines.Add(new GoalLine(GoalKind.Current, main, hint));
            foreach (var next in upcoming) {
                lines.Add(new GoalLine(GoalKind.Upcoming, next));
            }
            return lines;
        }

        // 체크박스는 글과 따로 한 칸에 그려 줄마다 같은 자리에 온다
        public const float MarkWidth = 14f;

        public static string Mark(GoalKind kind) {
            switch (kind) {
                case GoalKind.Done: return "☑";
                case GoalKind.More: return "";
                default: return "□";
            }
        }

        // 글꼴의 □ 는 ☑ 보다 커서(9칸 대 8칸쯤) 글자를 줄여 같은 크기로 보이게 한다 (Game.Guide 의 Small 과 같은 비율)
        public const int MarkFontSize = 11, EmptyMarkFontSize = 9;

        public static int MarkSize(GoalKind kind) {
            return kind == GoalKind.Done ? MarkFontSize : EmptyMarkFontSize;
        }

        public static string RowText(GoalLine line) {
            if (line.Kind != GoalKind.Current || line.Detail.Length == 0) {
                return line.Title;
            }
            return line.Title + $"\n<size={HintSize}>" + line.Detail.Replace("\n", $"</size>\n<size={HintSize}>") + "</size>";
        }

        /// <param name="onPaper">나무 틀 창(크림 종이 바탕)이면 종이 위에서 읽히는 색</param>
        public static Color RowColor(GoalKind kind, bool onPaper = false) {
            switch (kind) {
                case GoalKind.Done: return HudWood.Readable(UiKit.Good, onPaper);
                case GoalKind.Current: return HudWood.Readable(UiKit.Paper, onPaper);
                default: return onPaper ? HudWood.InkMuted : Muted;
            }
        }

        /// <summary>줄 높이들을 받아 창 높이를 만든다.</summary>
        public static float PanelHeight(IReadOnlyList<float> rowHeights) {
            float sum = 0f;
            foreach (var h in rowHeights) {
                sum += h;
            }
            return HeadHeight + sum + BottomPad;
        }
    }
}
