using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.UI;

namespace Erth {
    /// <summary>Game 의 첫 1시간 안내: 목표 판단 · 보상 · 목표 글 (규칙은 GuideService).</summary>
    public sealed partial class Game {
        public GuideState GuideProgress { get; private set; } = new GuideState(GuideStep.Off, 1);
        private bool soldToday, showBigGoal;

        // 새 게임의 큰 목표는 인트로와 조작 안내가 끝난 뒤 한 번
        private void ShowBigGoal() {
            if (showBigGoal && !Guide.IsOpen) {
                showBigGoal = false;
                Overlays.ShowBigGoal();
            }
        }

        /// <summary>목표를 다시 볼 때, 마을 Lv 가 모자라면 무엇을 지을지 알려 준다.</summary>
        public void ShowGoalHint() {
            int page = Story.NextPageIndex;
            if (GuideService.IsActive(GuideProgress) || Story.Stage != StoryStage.Book || page < 0 || Village.GateOpen
                || Data.Story.Pages[page].Type != PageType.PurifyBoss) {
                return;
            }
            Hud.Toast("추천: 제재소 나무5·돌5 / 채석장 나무8·골드6 / 대장간 나무4·돌8·골드10");
        }

        private void AdvanceGuide() {
            if (!GuideService.IsActive(GuideProgress)) {
                return;
            }
            var (next, done) = GuideService.Advance(GuideProgress, Facts());
            if (done.Count == 0) {
                return;
            }
            GuideProgress = next;
            foreach (var step in done) {
                Reward(step);
            }
            Save();
        }

        private void Reward(GuideStep step) {
            string gift = GiveClothes(GuideService.GiftOf(step));
            switch (step) {
                case GuideStep.Flower:
                    Hud.Toast("완료! 할머니: 밤이슬은 피해야지. 나무를 해 와서 집부터 짓자.");
                    break;
                case GuideStep.Forest:
                    break;   // 만남 대화와 새 마법 알림이 대신한다
                case GuideStep.Raid:
                    Wallet.Add("gold", Data.Invasion.Practice.Reward);
                    Hud.Toast($"연습 침공을 막았어요! +{Data.Invasion.Practice.Reward}골드 · 밤 침공도 이렇게 막아요{gift}");
                    break;
                case GuideStep.Fields:
                    Wallet.Add("gold", GuideService.SeedGift);
                    Hud.Toast($"완료! +{GuideService.SeedGift}골드 · 할머니: 씨앗값이다. 굶으면 아무것도 못 해.");
                    break;
                default:
                    Hud.Toast("완료!" + gift);
                    break;
            }
            Sfx.Play(Erth.Fx.SoundBank.Reward);
        }

        private GuideFacts Facts() {
            int watered = 0, dry = 0;
            foreach (var p in Life.Plots) {
                if (p.Watered) {
                    watered++;
                } else if (!LifeService.IsRipe(p)) {
                    dry++;
                }
            }
            int crops = 0, dishes = 0;
            foreach (ItemId id in System.Enum.GetValues(typeof(ItemId))) {
                if (LifeService.IsDish(id)) {
                    dishes += LifeService.CountOf(Life, id);
                } else if (!LifeService.IsFish(id)) {
                    crops += LifeService.CountOf(Life, id);
                }
            }
            return new GuideFacts(Story.Stage >= StoryStage.PlantFlower, Village.Count("flower"), Village.Count("house"),
                Village.Count(LifeService.FieldId), watered, dry, Story.Stage >= StoryStage.Book, crops, dishes,
                Village.Count("shop"), soldToday, DayNight.Clock.Day, practiceDone);
        }

        // 끝낸 안내의 이름 (GuideService 순서). 진행 수는 지난 뒤에 달라져서 뺀다
        private static readonly string[] DoneNames = {
            "할머니에게 말 걸기", "꽃밭 심기", "집 짓기", "이야기 속 숲 찾기", "연습 침공 막기", "밭 4칸 만들기",
            "작물 4칸 심고 물 주기", "첫 잠자기", "밭에 물 주기", "하루 더 자기", "작물 거두기", "요리하기", "상점 짓기", "물건 진열해 팔기"
        };

        /// <summary>끝낸 목표: 지나온 안내 다음에 완성한 이야기 쪽. 오래된 것이 앞.</summary>
        public static List<string> DoneObjectives(GuideStep step, IReadOnlyList<string> pageTitles, IReadOnlyList<bool> pageDone) {
            var list = new List<string>();
            for (int i = 0; i < DoneNames.Length && i + 1 < GuideService.NumberOf(step); i++) {
                list.Add(DoneNames[i]);
            }
            for (int i = 0; i < pageTitles.Count; i++) {
                if (pageDone[i]) {
                    list.Add(pageTitles[i]);
                }
            }
            return list;
        }

        /// <summary>숲의 이야기 전체: 끝낸 쪽 ☑ · 지금 쪽 ▶(진행) · 남은 쪽 □.</summary>
        public static string StoryLines(IReadOnlyList<string> titles, IReadOnlyList<bool> done, int current, string objective) {
            var lines = new string[titles.Count];
            for (int i = 0; i < titles.Count; i++) {
                lines[i] = done[i] ? "☑ " + titles[i] : i == current ? Small("▶") + " " + objective : Small("□") + " " + titles[i];
            }
            return string.Join("\n", lines);
        }

        // 글꼴의 ▶ · □ 는 ☑ 보다 커서(11 · 9칸) 글자 12 안에서 10 으로 줄여 크기를 맞춘다
        private static string Small(string mark) {
            return "<size=10>" + mark + "</size>";
        }

        /// <summary>숲의 이야기를 진행 중이면 true 와 전체 목록.</summary>
        public bool TryStoryLines(string objective, out string lines) {
            lines = null;
            if (GuideService.IsActive(GuideProgress) || Story.Stage != StoryStage.Book) {
                return false;
            }
            var pages = Data.Story.Pages;
            var titles = new string[pages.Count];
            var done = new bool[pages.Count];
            for (int i = 0; i < pages.Count; i++) {
                titles[i] = pages[i].Title;
                done[i] = Story.IsPageDone(i);
            }
            lines = StoryLines(titles, done, Story.NextPageIndex, objective);
            return true;
        }

        public List<string> DoneObjectives() {
            var pages = Data.Story.Pages;
            var titles = new string[pages.Count];
            var done = new bool[pages.Count];
            for (int i = 0; i < pages.Count; i++) {
                titles[i] = pages[i].Title;
                done[i] = Story.IsPageDone(i);
            }
            return DoneObjectives(GuideProgress.Step, titles, done);
        }

        /// <summary>안내 중이면 왼쪽 위 목표를 이것으로 바꾼다.</summary>
        public bool TryGuideText(out (string title, string objective) text) {
            text = default;
            if (!GuideService.IsActive(GuideProgress)) {
                return false;
            }
            text = ($"할 일 {GuideService.NumberOf(GuideProgress.Step)}/{GuideService.Count}", GuideObjective(GuideProgress.Step));
            return true;
        }

        private string GuideObjective(GuideStep step) {
            var f = Facts();
            string press = ControlHints.Name(GuideAction.Attack, TouchControls.Enabled, "F", "공격");
            string cook = ControlHints.Name(GuideAction.Element, TouchControls.Enabled, "E", "속성");
            string crop = LifeService.NameOf(SeedCrop);
            switch (step) {
                case GuideStep.Grandma: return "할머니에게 말 걸기 (모닥불 왼쪽)";
                case GuideStep.Flower: return "마을 땅에 꽃밭 1개 심기 (건설)";
                case GuideStep.House: return "집 짓기 (나무 6) — 나무는 결계 밖 동쪽";
                case GuideStep.Fields: return $"밭 4칸 만들기 {System.Math.Min(f.Fields, GuideService.FieldGoal)}/{GuideService.FieldGoal}";
                case GuideStep.Plant: return $"{crop} 4칸 심고 물 주기 {System.Math.Min(f.WateredPlots, GuideService.FieldGoal)}/{GuideService.FieldGoal}";
                case GuideStep.Sleep1:
                case GuideStep.Sleep2: return $"집 앞에서 {press} → 잠자기";
                case GuideStep.Water: return "밭에 물 주기";
                case GuideStep.Forest: return "동쪽 폐허에서 이야기 속 숲 찾기";
                case GuideStep.Raid: return $"연습 침공 막기 — {ControlHints.Name(GuideAction.Magic, TouchControls.Enabled, "V", "마법")} 마법을 하루와 섞기";
                case GuideStep.Harvest: return $"작물 거두기 {System.Math.Min(f.Crops + 2 * f.Dishes, GuideService.CropGoal)}/{GuideService.CropGoal}";
                case GuideStep.Cook: return $"모닥불에서 {cook} → 요리하기";
                case GuideStep.Shop: return "상점 짓기 (나무 8 · 돌 4)";
                default: return $"상점에서 {press} → 팔기 → 진열하기 (손님이 사 가요)";
            }
        }
    }
}
