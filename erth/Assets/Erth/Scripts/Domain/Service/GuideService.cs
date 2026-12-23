using Erth.Domain.Model;
using System.Collections.Generic;

namespace Erth.Domain.Service {
    /// <summary>첫 1시간의 목표 (명세 add-first-hour 1~13번). Off = 예전 저장이라 안내 없음. 숫자는 저장값.</summary>
    public enum GuideStep {
        Off, Grandma, Flower, House, Fields, Plant, Sleep1, Water, Forest, Sleep2, Harvest, Cook, Shop, Sell, Done,
        Raid   // 연습 침공. 저장값을 지키려고 뒤에 더했고, 나오는 순서는 GuideService.ORDER 가 정한다
    }

    /// <summary>지금 목표와 그 목표가 시작된 날.</summary>
    public sealed record GuideState(GuideStep Step, int Day);

    /// <summary>목표를 판단하는 데 필요한 지금 상태.</summary>
    public sealed record GuideFacts(bool Talked, int Flowers, int Houses, int Fields, int WateredPlots, int DryPlots,
        bool MetHaru, int Crops, int Dishes, int Shops, bool Sold, int Day, bool PracticeDone = false);

    /// <summary>목표는 늘 하나. 조건을 이미 채운 목표는 이어서 넘긴다.</summary>
    public static class GuideService {
        public const int FieldGoal = 4;
        public const int CropGoal = 4;
        public const int SeedGift = 12;   // 새 게임은 0골드라 딸기 4칸(3G씩) 값을 준다

        private static readonly GuideStep[] ORDER = {
            GuideStep.Grandma, GuideStep.Flower, GuideStep.House, GuideStep.Forest, GuideStep.Raid, GuideStep.Fields,
            GuideStep.Plant, GuideStep.Sleep1, GuideStep.Water, GuideStep.Sleep2, GuideStep.Harvest, GuideStep.Cook,
            GuideStep.Shop, GuideStep.Sell
        };

        public static int Count => ORDER.Length;

        /// <summary>그 목표를 끝내면 받는 옷. 없으면 null.</summary>
        public static WardrobeGift GiftOf(GuideStep step) {
            switch (step) {
                case GuideStep.House: return new WardrobeGift(LookPart.Hat, 3);      // 새싹
                case GuideStep.Raid: return new WardrobeGift(LookPart.Accessory, 1); // 목도리
                case GuideStep.Harvest: return new WardrobeGift(LookPart.Hat, 2);    // 밀짚
                default: return null;
            }
        }

        /// <summary>나오는 순서 (1부터). Done 은 Count+1, Off 는 0.</summary>
        public static int NumberOf(GuideStep step) {
            return step == GuideStep.Done ? ORDER.Length + 1 : System.Array.IndexOf(ORDER, step) + 1;
        }

        /// <summary>
        /// 저장값을 읽는다. 모르는 값은 안내 없음. 하루를 못 만난 채 "숲 찾기" 뒤에 있던 예전 저장은
        /// 숲 찾기부터 잇는다 (이미 채운 목표는 이어서 넘어간다).
        /// </summary>
        public static GuideState Restore(int saved, int day, bool metHaru) {
            var step = System.Enum.IsDefined(typeof(GuideStep), saved) ? (GuideStep)saved : GuideStep.Off;
            var state = new GuideState(step, day);
            bool skippedForest = IsActive(state) && !metHaru && NumberOf(step) > NumberOf(GuideStep.Forest);
            return skippedForest ? new GuideState(GuideStep.Forest, day) : state;
        }

        public static bool IsActive(GuideState s) => s.Step != GuideStep.Off && s.Step != GuideStep.Done;

        public static (GuideState state, IReadOnlyList<GuideStep> completed) Advance(GuideState s, GuideFacts f) {
            var done = new List<GuideStep>();
            while (IsActive(s) && IsMet(s, f)) {
                done.Add(s.Step);
                int next = NumberOf(s.Step);   // 번호는 1부터라 그대로 다음 칸의 자리
                s = new GuideState(next < ORDER.Length ? ORDER[next] : GuideStep.Done, f.Day);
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
                case GuideStep.Raid: return f.PracticeDone;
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
