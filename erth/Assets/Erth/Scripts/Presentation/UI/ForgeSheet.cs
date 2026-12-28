using System.Collections.Generic;
using Erth.Domain.Service;

namespace Erth.UI {
    /// <summary>대장간 창 한 쪽의 내용 (순수 계산 — 값은 ForgeService 가 정한 그대로, 여기서는 보여 줄 글과 모자람만 만든다).</summary>
    public sealed class ForgeSheet {
        public readonly struct Line {
            public readonly string Label;
            public readonly int Need;
            public readonly int Have;

            public Line(string label, int need, int have) {
                Label = label;
                Need = need;
                Have = have;
            }

            public bool IsEnough => Have >= Need;
        }

        private const string OrderedStatus = "내일 아침 완성";
        private const string LackStatus = "모자라요";

        public string Title { get; private set; } = "";
        public string AttackLine { get; private set; } = "";
        public string Status { get; private set; } = "";
        public bool CanOrder { get; private set; }
        public IReadOnlyList<Line> Lines { get; private set; } = new List<Line>();

        private ForgeSheet() { }

        /// <summary>들고 있는 무기(name · level)의 다음 강화 쪽. 주문 중이면 그 주문(pendingName · pendingLevel)을 보인다.</summary>
        public static ForgeSheet For(string name, int level, bool hasOrder, string pendingName, int pendingLevel, int gold, int stone, int rare) {
            var sheet = new ForgeSheet();
            if (hasOrder) {
                sheet.Title = $"{pendingName} +{pendingLevel + 1} 강화 중";
                sheet.Status = OrderedStatus;
                return sheet;
            }
            int next = level + 1;
            if (next > ForgeService.MaxLevel) {
                sheet.Title = $"{name} +{level}";
                sheet.Status = $"더 올릴 수 없어요 (+{ForgeService.MaxLevel})";
                return sheet;
            }
            var cost = ForgeService.CostFor(next);
            var lines = new List<Line> { new Line("골드", cost.Gold, gold), new Line("돌", cost.Stone, stone) };
            if (cost.Rare > 0) {
                lines.Add(new Line("야간 재료", cost.Rare, rare));
            }
            sheet.Lines = lines;
            sheet.Title = $"{name} +{level} → +{next}";
            sheet.AttackLine = AttackText(level, next);
            sheet.CanOrder = lines.TrueForAll(l => l.IsEnough);
            sheet.Status = sheet.CanOrder ? "" : LackStatus;
            return sheet;
        }

        private static string AttackText(int level, int next) {
            int from = ForgeService.AttackBonus(level);
            int to = ForgeService.AttackBonus(next);
            return from == to ? $"공격력 +{from} (그대로)" : $"공격력 +{from} → +{to}";
        }
    }
}
