using System.Collections.Generic;

namespace Erth.Domain.Service {
    /// <summary>첫 1시간의 목표 (명세 add-first-hour 1~13번). Off = 예전 저장이라 안내 없음. 숫자는 저장값.</summary>
    public enum GuideStep {
        Off, Grandma, Flower, House, Fields, Plant, Sleep1, Water, Forest, Sleep2, Harvest, Cook, Shop, Sell, Done
    }

    /// <summary>지금 목표와 그 목표가 시작된 날.</summary>
    public sealed record GuideState(GuideStep Step, int Day);

    /// <summary>목표를 판단하는 데 필요한 지금 상태.</summary>
    public sealed record GuideFacts(bool Talked, int Flowers, int Houses, int Fields, int WateredPlots, int DryPlots,
        bool MetHaru, int Crops, int Dishes, int Shops, bool Sold, int Day);

    /// <summary>목표는 늘 하나. 조건을 이미 채운 목표는 이어서 넘긴다.</summary>
    public static class GuideService {
        public const int FieldGoal = 4;
        public const int CropGoal = 4;
        public const int SeedGift = 12;   // 새 게임은 0골드라 딸기 4칸(3G씩) 값을 준다

        public static bool IsActive(GuideState s) => s.Step != GuideStep.Off && s.Step != GuideStep.Done;

        public static (GuideState state, IReadOnlyList<GuideStep> completed) Advance(GuideState s, GuideFacts f) {
            var done = new List<GuideStep>();
            while (IsActive(s) && IsMet(s, f)) {
                done.Add(s.Step);
                s = new GuideState(s.Step + 1, f.Day);
            }
            return (s, done);
        }

        private static bool IsMet(GuideState s, GuideFacts f) {
            switch (s.Step) {
                case GuideStep.Grandma: return f.Talked;
                case GuideStep.Flower: return f.Flowers >= 1;
                case GuideStep.House: return f.Houses >= 1;
                case GuideStep.Fields: return f.Fields >= FieldGoal;
                case GuideStep.Plant: return f.WateredPlots >= FieldGoal;
                case GuideStep.Sleep1:
                case GuideStep.Sleep2: return f.Day > s.Day;
                case GuideStep.Water: return f.DryPlots == 0;
                case GuideStep.Forest: return f.MetHaru;
                // 이미 팔아 버렸으면 거두기 · 요리는 지난 것으로 친다
                case GuideStep.Harvest: return f.Sold || f.Crops + 2 * f.Dishes >= CropGoal;
                case GuideStep.Cook: return f.Sold || f.Dishes >= 1;
                case GuideStep.Shop: return f.Shops >= 1;
                case GuideStep.Sell: return f.Sold;
                default: return false;
            }
        }
    }
}
