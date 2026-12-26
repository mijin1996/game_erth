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

    /// <summary>안내 화살표가 가리킬 곳. 어디인지(좌표)는 화면이 안다.</summary>
    public enum GuideTarget { None, Grandma, Ruin, Home, Campfire }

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

        // ---------- 첫 5분 안내 (글자는 적게, 한 장면에 한 마디) ----------
        /// <summary>HUD 모서리 한 줄 목표 (12자 안팎). count 는 개수 목표의 지금 개수.</summary>
        public static string GoalLine(GuideStep step, int count) {
            switch (step) {
                case GuideStep.Grandma: return "할머니와 이야기하기";
                case GuideStep.Flower: return "꽃밭 1개 심기";
                case GuideStep.House: return "집 짓기";
                case GuideStep.Forest: return "동쪽 폐허 찾기";
                case GuideStep.Raid: return "연습 침공 막기";
                case GuideStep.Fields: return $"밭 만들기 {System.Math.Min(count, FieldGoal)}/{FieldGoal}";
                case GuideStep.Plant: return $"심고 물 주기 {System.Math.Min(count, FieldGoal)}/{FieldGoal}";
                case GuideStep.Sleep1:
                case GuideStep.Sleep2: return "집 앞에서 잠자기";
                case GuideStep.Water: return "밭에 물 주기";
                case GuideStep.Harvest: return $"작물 거두기 {System.Math.Min(count, CropGoal)}/{CropGoal}";
                case GuideStep.Cook: return "모닥불에서 요리";
                case GuideStep.Shop: return "상점 짓기";
                case GuideStep.Sell: return "물건 팔기";
                default: return "";
            }
        }

        /// <summary>단계를 시작할 때 한 번 알려 주는 짧은 곁말 (없으면 빈 글).</summary>
        public static string StepHint(GuideStep step) {
            switch (step) {
                case GuideStep.House: return "나무는 결계 밖 동쪽에 있어요 (나무 6)";
                case GuideStep.Shop: return "상점: 나무 8 · 돌 4";
                case GuideStep.Raid: return "마법을 하루와 섞어 막아요";
                case GuideStep.Sell: return "팔고, 진열하면 손님이 사 가요";
                default: return "";
            }
        }

        /// <summary>단계를 마칠 때 크게 보일 두 단어.</summary>
        public static string RewardWord(GuideStep step) {
            switch (step) {
                case GuideStep.Grandma: return "만남 +1";
                case GuideStep.Flower: return "꽃밭 +1";
                case GuideStep.House: return "우리집 +1";
                case GuideStep.Forest: return "숲 발견!";
                case GuideStep.Raid: return "침공 막음!";
                case GuideStep.Fields: return $"밭 +{FieldGoal}";
                case GuideStep.Plant: return $"작물 +{FieldGoal}";
                case GuideStep.Sleep1:
                case GuideStep.Sleep2: return "아침 +1";
                case GuideStep.Water: return "촉촉 +1";
                case GuideStep.Harvest: return "수확 +1";
                case GuideStep.Cook: return "요리 +1";
                case GuideStep.Shop: return "상점 +1";
                case GuideStep.Sell: return "첫 판매!";
                default: return "";
            }
        }

        /// <summary>그 단계에서 노란 화살표가 가리킬 곳.</summary>
        public static GuideTarget TargetOf(GuideStep step) {
            switch (step) {
                case GuideStep.Grandma: return GuideTarget.Grandma;
                case GuideStep.Forest: return GuideTarget.Ruin;
                case GuideStep.Sleep1:
                case GuideStep.Sleep2: return GuideTarget.Home;
                case GuideStep.Cook: return GuideTarget.Campfire;
                default: return GuideTarget.None;
            }
        }

        /// <summary>진행 점: 끝낸 단계만큼 ●, 나머지 ○ (Count 개).</summary>
        public static string Dots(GuideStep step) {
            int done = step == GuideStep.Done ? ORDER.Length : System.Math.Max(0, NumberOf(step) - 1);
            return new string('●', done) + new string('○', ORDER.Length - done);
        }

        /// <summary>움직이기 그림: 새 게임이고 안내를 아직 안 본 사람에게만. 예전 저장 · 이어 하기에는 안 나온다.</summary>
        public static bool ShouldHintMove(bool isNewGame, bool helpSeen) {
            return isNewGame && !helpSeen;
        }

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
