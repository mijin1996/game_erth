using Erth.Domain.Service;

namespace Erth {
    /// <summary>첫 1시간 안내의 할 일 글. 목표 글에는 괄호를 쓰지 않고, 재료 · 자리 같은 덧말은 작은 안내 줄로 아래에 붙인다.</summary>
    public static class GuideText {
        private const int HintSize = 10;

        /// <summary>패널 본문 — 키 이름(press 공격 · cook 속성 · magic 마법)과 작물 이름은 지금 기기에 맞게 받는다.</summary>
        public static string Objective(GuideStep step, GuideFacts f, string press, string cook, string magic, string crop) {
            switch (step) {
                case GuideStep.Grandma: return "할머니에게 말 걸기";
                case GuideStep.Flower: return "마을 땅에 꽃밭 1개 심기";
                case GuideStep.House: return "집 짓기 — 나무는 결계 밖 동쪽";
                case GuideStep.Fields: return $"밭 4칸 만들기 {System.Math.Min(f.Fields, GuideService.FieldGoal)}/{GuideService.FieldGoal}";
                case GuideStep.Plant: return $"{crop} 4칸 심고 물 주기 {System.Math.Min(f.WateredPlots, GuideService.FieldGoal)}/{GuideService.FieldGoal}";
                case GuideStep.Sleep1:
                case GuideStep.Sleep2: return $"집 앞에서 {press} → 잠자기";
                case GuideStep.Water: return "밭에 물 주기";
                case GuideStep.Forest: return "동쪽 폐허에서 이야기 속 숲 찾기";
                case GuideStep.Raid: return $"연습 침공 막기 — {magic} 마법을 하루와 섞기";
                case GuideStep.Harvest: return $"작물 거두기 {System.Math.Min(f.Crops + 2 * f.Dishes, GuideService.CropGoal)}/{GuideService.CropGoal}";
                case GuideStep.Cook: return $"모닥불에서 {cook} → 요리하기";
                case GuideStep.Shop: return "상점 짓기";
                case GuideStep.Sell: return $"상점에서 {press} → 팔기 → 진열하기";
                default: return "";
            }
        }

        /// <summary>목표 아래 작은 줄 — 괄호 안에 있던 재료 · 자리. 없으면 빈 글.</summary>
        public static string Hint(GuideStep step) {
            switch (step) {
                case GuideStep.Grandma: return "모닥불 왼쪽에 계세요";
                case GuideStep.Flower: return "건설 모드에서 골라요";
                case GuideStep.House: return "나무 6개가 들어요";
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
