using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Erth.UI {
    public enum GoalKind { Done, Current, Upcoming, More }

    /// <summary>목표 창의 한 줄. Detail 은 지금 목표 아래에 붙는 진행 점 · 힌트.</summary>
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
    /// 접고 펴는 화살표는 없고, 지금 목표 아래에 진행 점(●○)과 힌트가 늘 보인다.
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
            lines.Add(new GoalLine(GoalKind.Current, main, hint.Length == 0 ? title : title + "\n" + hint));
            foreach (var next in upcoming) {
                lines.Add(new GoalLine(GoalKind.Upcoming, next));
            }
            return lines;
        }

        // 글꼴의 □ 는 ☑ 보다 작아 보여 글자 크기를 맞춘 채 줄 맨 앞에 둔다
        public const string EmptyBox = "<size=10>□</size>";
        private const string DetailIndent = "    ";

        public static string RowText(GoalLine line) {
            switch (line.Kind) {
                case GoalKind.Done: return "☑ " + line.Title;
                case GoalKind.Upcoming: return EmptyBox + " " + line.Title;
                case GoalKind.More: return "   " + line.Title;
                default:
                    string head = EmptyBox + " " + line.Title;
                    return line.Detail.Length == 0 ? head : head + $"\n{DetailIndent}<size={HintSize}>" + line.Detail.Replace("\n", $"</size>\n{DetailIndent}<size={HintSize}>") + "</size>";
            }
        }

        public static Color RowColor(GoalKind kind) {
            switch (kind) {
                case GoalKind.Done: return UiKit.Good;
                case GoalKind.Current: return UiKit.Paper;
                default: return Muted;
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
