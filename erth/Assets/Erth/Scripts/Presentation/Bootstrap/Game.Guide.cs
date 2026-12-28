using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.UI;
using UnityEngine;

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

        // 큰 두 단어와 효과음이 보상의 얼굴, 골드 · 옷은 짧은 알림으로만
        private void Reward(GuideStep step) {
            string gift = GiveClothes(GuideService.GiftOf(step));
            FirstMinutes.ShowReward(GuideService.RewardWord(step));
            switch (step) {
                case GuideStep.Raid:
                    Wallet.Add("gold", Data.Invasion.Practice.Reward);
                    Hud.Toast($"+{Data.Invasion.Practice.Reward}골드{gift}");
                    break;
                case GuideStep.Fields:
                    Wallet.Add("gold", GuideService.SeedGift);
                    Hud.Toast($"씨앗값 +{GuideService.SeedGift}골드");
                    break;
                default:
                    if (gift.Length > 0) {
                        Hud.Toast("선물" + gift);
                    }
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

        /// <summary>숲의 이야기 중 아직 안 끝낸 쪽(지금 쪽은 뺀다). 안내 중이거나 이야기 밖이면 비어 있다.</summary>
        public List<string> UpcomingObjectives() {
            var list = new List<string>();
            if (GuideService.IsActive(GuideProgress) || Story.Stage != StoryStage.Book) {
                return list;
            }
            var pages = Data.Story.Pages;
            for (int i = 0; i < pages.Count; i++) {
                if (!Story.IsPageDone(i) && i != Story.NextPageIndex) {
                    list.Add(pages[i].Title);
                }
            }
            return list;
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

        /// <summary>안내 중이면 왼쪽 위 목표를 이것으로 바꾼다: 제목은 진행 점, 내용은 12자 안팎 한 줄.</summary>
        public bool TryGuideText(out (string title, string objective) text) {
            text = default;
            if (!GuideService.IsActive(GuideProgress)) {
                return false;
            }
            var step = GuideProgress.Step;
            text = (GuideService.Dots(step), GuideText.WithHint(GuideText.Objective(step, Facts()), GuideText.Hint(step)));
            return true;
        }

        /// <summary>화살표가 가리킬 월드 자리. 없으면 null.</summary>
        private const float PlaceRise = 1.2f;   // 말풍선이 없는 곳(집 · 모닥불)은 이만큼 위를 가리킨다 (칸)

        public Vector2? GuideTargetPosition(GuideTarget target) {
            switch (target) {
                case GuideTarget.Grandma: return Director.GrandmaMarkTop;
                case GuideTarget.Ruin: return Director.HaruMarkTop;
                case GuideTarget.Campfire: return Map.Fire + Vector2.up * PlaceRise;
                case GuideTarget.Home:
                    var house = Village.Find(HouseId);
                    if (house == null) {
                        return Map.Fire + Vector2.up * PlaceRise;
                    }
                    int size = Data.FindBuilding(HouseId).Size;
                    return Map.Tile(house.X, house.Y + size) + new Vector2(size / 2f, -0.3f + PlaceRise);
                default: return null;
            }
        }

        /// <summary>잠자기 키 그림을 보일 자리: 집 문 앞.</summary>
        public bool IsAtSleepSpot(Vector2 pos) => HouseNear(pos) != null;
    }
}
