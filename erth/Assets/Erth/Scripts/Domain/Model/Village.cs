using System.Collections.Generic;

namespace Erth.Domain.Model {
    /// <summary>마을 단계 하나: 이름과 그 단계가 시작하는 마을 점수.</summary>
    public sealed record VillageStageSpec(string Name, int MinScore);

    /// <summary>칭호 조건 이름표 (데이터의 rule 값).</summary>
    public static class VillageTitleRules {
        /// <summary>호감 Need 이상인 주민이 Count 명.</summary>
        public const string Affinity = "affinity";
        /// <summary>하루 손님이 Count 명.</summary>
        public const string DayGuests = "dayGuests";
        /// <summary>마을 단계가 Count 이상.</summary>
        public const string Stage = "stage";
        /// <summary>건물 레벨 합이 Count 이상 (건물 8개 × 3단계 = 24).</summary>
        public const string BuildingLevels = "buildingLevels";
        /// <summary>지금까지 온 손님이 Count 명 이상.</summary>
        public const string TotalGuests = "totalGuests";
        /// <summary>호감 30 답례를 받은 주민이 Count 명 이상.</summary>
        public const string Thanks = "thanks";
        /// <summary>호감 80 가구를 받은 주민이 Count 명 이상.</summary>
        public const string Furniture = "furniture";
        /// <summary>선물을 Count 번 이상 건넸다.</summary>
        public const string Gifts = "gifts";
        /// <summary>봄 · 여름 · 가을 · 겨울 중 Count 개를 겪었다.</summary>
        public const string Seasons = "seasons";
        /// <summary>나루터를 고쳐 연 지역이 Count 곳 이상 (집 제외).</summary>
        public const string Regions = "regions";
    }

    /// <summary>칭호 하나. 능력치는 올리지 않는다.</summary>
    public sealed record VillageTitleSpec(string Id, string Name, string Rule, int Need, int Count, string Note);

    /// <summary>편지 한 문장. Kind 는 stage · away · guest · build · daily. {이름} {마을} {손님} {건물} {단계} 를 바꿔 쓴다.</summary>
    public sealed record VillageLetterSpec(string Kind, string Text);

    public static class VillageLetterKinds {
        public const string Stage = "stage";
        public const string Away = "away";
        public const string Guest = "guest";
        public const string Build = "build";
        public const string Daily = "daily";
    }

    /// <summary>마을 성장 표 (공유 JSON 의 village).</summary>
    public sealed record VillageSpec(IReadOnlyList<VillageStageSpec> Stages, IReadOnlyList<VillageTitleSpec> Titles, IReadOnlyList<VillageLetterSpec> Letters) {
        public static VillageSpec None { get; } = new VillageSpec(new VillageStageSpec[0], new VillageTitleSpec[0], new VillageLetterSpec[0]);

        public VillageTitleSpec FindTitle(string id) {
            foreach (var t in Titles) {
                if (t.Id == id) {
                    return t;
                }
            }
            return null;
        }
    }

    /// <summary>얻은 칭호와 얻은 날 (0 = 옛 저장에서 소급해 준 것).</summary>
    public sealed record EarnedTitle(string Id, int Day);

    /// <summary>하루 시작에 호감을 적어 둔 값 (오늘 오른 호감을 구하는 기준).</summary>
    public sealed record AffinityMark(string Id, int Affinity);

    /// <summary>편지함의 편지 한 통. 글은 저장하지 않고 Kind · Pick · Arg 로 그때그때 만든다 (마을 이름을 바꿔도 따라간다).</summary>
    public sealed record VillageLetter(int Day, string Kind, string Sender, int Pick, string Arg, bool IsRead);

    /// <summary>
    /// 마을의 성장 기록 (불변). Name 은 지은 이름(비면 기본 이름), Stage 는 올라가기만 한다.
    /// StageDays[i] 는 i 단계가 된 날(0 = 모름). Day* 는 오늘, Prev* 는 어제 (아침 편지의 재료).
    /// SeenReal 은 마지막으로 저장한 현실 날짜 번호 — 안부 편지에만 쓰고 보상은 없다.
    /// </summary>
    public sealed record VillageState(string Name, int Stage, IReadOnlyList<int> StageDays, IReadOnlyList<EarnedTitle> Titles,
        int TotalGuests, int DayGuests, int PrevGuests, IReadOnlyList<string> DayBuilds, IReadOnlyList<string> PrevBuilds,
        IReadOnlyList<AffinityMark> Baseline, VillageLetter Letter, int SeenReal, int GiftCount = 0, int SeasonMask = 0) {
        public static VillageState Fresh { get; } = new VillageState("", 0, new int[0], new EarnedTitle[0], 0, 0, 0,
            new string[0], new string[0], new AffinityMark[0], null, 0);

        /// <summary>겪은 계절 수 (SeasonMask 의 켜진 비트 수. 비트 0 봄 ~ 3 겨울).</summary>
        public int SeasonsSeen {
            get {
                int n = 0;
                for (int m = SeasonMask; m != 0; m &= m - 1) {
                    n++;
                }
                return n;
            }
        }

        public bool Has(string titleId) {
            foreach (var t in Titles) {
                if (t.Id == titleId) {
                    return true;
                }
            }
            return false;
        }

        public int StageDay(int stage) {
            return stage >= 0 && stage < StageDays.Count ? StageDays[stage] : 0;
        }

        public int BaselineOf(string id) {
            foreach (var m in Baseline) {
                if (m.Id == id) {
                    return m.Affinity;
                }
            }
            return -1;
        }
    }
}
