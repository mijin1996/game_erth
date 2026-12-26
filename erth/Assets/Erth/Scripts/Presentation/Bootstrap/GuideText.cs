using Erth.Domain.Service;

namespace Erth {
    /// <summary>첫 1시간 안내의 할 일 글. 목표 글에는 괄호를 쓰지 않고, 재료 · 자리 같은 덧말은 작은 안내 줄로 아래에 붙인다.</summary>
    public static class GuideText {
        private const int HintSize = 10;

        /// <summary>패널 본문 — 12자 안팎 한 줄 (규칙은 GuideService.GoalLine). 누를 키는 글이 아니라 키 그림이 보여 준다.</summary>
        public static string Objective(GuideStep step, GuideFacts f) {
            return GuideService.GoalLine(step, CountOf(step, f));
        }

        // 개수가 있는 목표의 지금 개수
        private static int CountOf(GuideStep step, GuideFacts f) {
            switch (step) {
                case GuideStep.Fields: return f.Fields;
                case GuideStep.Plant: return f.WateredPlots;
                case GuideStep.Harvest: return f.Crops + 2 * f.Dishes;
                default: return 0;
            }
        }

        /// <summary>목표 아래 작은 줄 — 괄호 안에 있던 재료 · 자리. 없으면 빈 글.</summary>
        public static string Hint(GuideStep step) {
            switch (step) {
                case GuideStep.Grandma: return "모닥불 왼쪽에 계세요";
                case GuideStep.Flower: return "건설 모드에서 골라요";
                case GuideStep.House: return "나무 6개 · 결계 밖 동쪽에서 구해요";
                case GuideStep.Raid: return "마법을 하루와 섞어 막아요";
                case GuideStep.Shop: return "나무 8개 · 돌 4개가 들어요";
                case GuideStep.Sell: return "진열하면 손님이 사 가요";
                default: return "";
            }
        }

        public static string WithHint(string objective, string hint) {
            return hint.Length == 0 ? objective : $"{objective}\n<size={HintSize}>{hint}</size>";
        }
    }
}
