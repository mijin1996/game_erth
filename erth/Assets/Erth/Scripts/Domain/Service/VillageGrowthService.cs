using System;
using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    /// <summary>다음 단계까지의 진행률. 최고 단계이면 IsMax.</summary>
    public sealed record VillageProgress(int Percent, bool IsMax, string NextName);

    /// <summary>점수를 다시 셈한 결과: 새 상태, 단계가 올랐나, 새로 얻은 칭호.</summary>
    public sealed record VillageUpdate(VillageState State, bool IsStageUp, IReadOnlyList<EarnedTitle> NewTitles);

    /// <summary>정산에 보여 줄 한 줄. Percent 가 0 이상이면 진행률 막대. Kind 는 quiet · stage · guest · build · friend · title · progress · max.</summary>
    public sealed record VillageLine(string Kind, string Text, int Percent = -1);

    public sealed record AffinityGain(string Id, int Gain);

    /// <summary>
    /// 마을 성장 · 인정 규칙 (명세 add-village-recognition). 순수 함수 — 정산 · 게시판 · 편지가 모두 이 값을 쓴다.
    /// (건물 배치 규칙은 따로 VillageService 에 있다.)
    /// </summary>
    public static class VillageGrowthService {
        public const int BuildingWeight = 5;
        public const int AffinityDivisor = 4;
        public const int AwayDays = 3;
        public const int NameMax = 8;
        public const int RecentTitleCount = 3;
        private const string Suffix = "마을";
        private const string DefaultName = "우리 마을";
        private const string DefaultYou = "너";
        private const string QuietLine = "조용한 하루였어요";
        private const string MaxLine = "가장 큰 마을이에요";
        private const int FullPercent = 100;
        private const uint LetterSeed = 2654435761u;

        // ---------- 점수 · 단계 ----------
        public static int Score(int buildingLevels, NeighborState neighbors, int totalGuests) {
            int affinity = 0;
            foreach (var f in neighbors.Friends) {
                affinity += f.Affinity;
            }
            return buildingLevels * BuildingWeight + affinity / AffinityDivisor + totalGuests;
        }

        public static int StageOf(int score, VillageSpec spec) {
            int stage = 0;
            for (int i = 0; i < spec.Stages.Count; i++) {
                if (score >= spec.Stages[i].MinScore) {
                    stage = i;
                }
            }
            return stage;
        }

        /// <summary>점수가 속한 단계 시작 ~ 다음 단계 시작 사이의 비율.</summary>
        public static VillageProgress Progress(int score, VillageSpec spec) {
            int stage = StageOf(score, spec);
            if (stage >= spec.Stages.Count - 1) {
                return new VillageProgress(FullPercent, true, "");
            }
            int from = spec.Stages[stage].MinScore, to = spec.Stages[stage + 1].MinScore;
            int percent = to <= from ? 0 : Math.Max(0, Math.Min(FullPercent - 1, (score - from) * FullPercent / (to - from)));
            return new VillageProgress(percent, false, spec.Stages[stage + 1].Name);
        }

        /// <summary>
        /// 점수 · 호감 · 손님을 다시 보고 단계와 칭호를 갱신한다. 단계는 올라가기만 한다.
        /// isRetro 는 옛 저장에 칸이 없을 때: 조건을 채운 칭호를 소급해 주되 오른 날 · 얻은 날은 0 으로 둔다.
        /// </summary>
        public static VillageUpdate Refresh(VillageState state, VillageSpec spec, int buildingLevels, NeighborState neighbors, int day, bool isRetro, int openedRegions = 0) {
            int score = Score(buildingLevels, neighbors, state.TotalGuests);
            int stage = Math.Max(state.Stage, StageOf(score, spec));
            bool isUp = stage > state.Stage;
            var stageDays = new List<int>(state.StageDays);
            while (stageDays.Count <= stage) {
                stageDays.Add(0);
            }
            if (isUp && !isRetro) {
                for (int i = state.Stage + 1; i <= stage; i++) {
                    stageDays[i] = day;
                }
            }
            var next = state with { Stage = stage, StageDays = stageDays, SeasonMask = day > 0 ? state.SeasonMask | (1 << DayClockService.SeasonIndex(day)) : state.SeasonMask };
            var earned = new List<EarnedTitle>(next.Titles);
            var added = new List<EarnedTitle>();
            foreach (var title in spec.Titles) {
                if (!next.Has(title.Id) && IsMet(title, next, neighbors, buildingLevels, openedRegions)) {
                    var t = new EarnedTitle(title.Id, isRetro ? 0 : day);
                    earned.Add(t);
                    added.Add(t);
                }
            }
            return new VillageUpdate(next with { Titles = earned }, isUp && !isRetro, added);
        }

        private static bool IsMet(VillageTitleSpec title, VillageState state, NeighborState neighbors, int buildingLevels, int openedRegions) {
            switch (title.Rule) {
                case VillageTitleRules.Affinity:
                    return neighbors.Friends.Count(f => f.Affinity >= title.Need) >= title.Count;
                case VillageTitleRules.DayGuests:
                    return state.DayGuests >= title.Count;
                case VillageTitleRules.Stage:
                    return state.Stage >= title.Count;
                case VillageTitleRules.BuildingLevels:
                    return buildingLevels >= title.Count;
                case VillageTitleRules.TotalGuests:
                    return state.TotalGuests >= title.Count;
                case VillageTitleRules.Thanks:
                    return neighbors.Friends.Count(f => f.IsThanksGot) >= title.Count;
                case VillageTitleRules.Furniture:
                    return neighbors.Friends.Count(f => f.IsFurnitureGot) >= title.Count;
                case VillageTitleRules.Gifts:
                    return state.GiftCount >= title.Count;
                case VillageTitleRules.Seasons:
                    return state.SeasonsSeen >= title.Count;
                case VillageTitleRules.Regions:
                    return openedRegions >= title.Count;
                default:
                    return false;
            }
        }

        public static IReadOnlyList<EarnedTitle> RecentTitles(VillageState state, int count) {
            var list = new List<EarnedTitle>(state.Titles);
            list.Reverse();
            return list.Take(count).ToList();
        }

        // ---------- 기록 ----------
        public static VillageState AddGuest(VillageState s) {
            return s with { DayGuests = s.DayGuests + 1, TotalGuests = s.TotalGuests + 1 };
        }

        public static VillageState AddGift(VillageState s) {
            return s with { GiftCount = s.GiftCount + 1 };
        }

        /// <summary>오늘 새로 지었거나 강화한 건물을 적는다 ("id:레벨"). 같은 것은 한 번만.</summary>
        public static VillageState AddBuild(VillageState s, string id, int level) {
            string note = id + ":" + level;
            if (s.DayBuilds.Contains(note)) {
                return s;
            }
            return s with { DayBuilds = new List<string>(s.DayBuilds) { note } };
        }

        /// <summary>새 하루: 오늘이 어제가 되고, 오늘 기록은 비우고, 호감 기준을 새로 잡는다.</summary>
        public static VillageState BeginDay(VillageState s, NeighborState neighbors) {
            var marks = neighbors.Friends.Select(f => new AffinityMark(f.Id, f.Affinity)).ToList();
            return s with { PrevGuests = s.DayGuests, PrevBuilds = s.DayBuilds, DayGuests = 0, DayBuilds = new string[0], Baseline = marks };
        }

        /// <summary>호감 기준이 비었을 때(새 게임 · 옛 저장)만 지금 값으로 잡는다.</summary>
        public static VillageState EnsureBaseline(VillageState s, NeighborState neighbors) {
            return s.Baseline.Count > 0 ? s : s with { Baseline = neighbors.Friends.Select(f => new AffinityMark(f.Id, f.Affinity)).ToList() };
        }

        public static VillageState Seen(VillageState s, int realDay) {
            return s with { SeenReal = realDay };
        }

        /// <summary>오늘 호감이 가장 많이 오른 주민 (오른 주민이 없으면 null).</summary>
        public static AffinityGain TopAffinityGain(VillageState s, NeighborState neighbors) {
            AffinityGain best = null;
            foreach (var f in neighbors.Friends) {
                int before = s.BaselineOf(f.Id);
                int gain = f.Affinity - (before < 0 ? f.Affinity : before);
                if (gain > 0 && (best == null || gain > best.Gain)) {
                    best = new AffinityGain(f.Id, gain);
                }
            }
            return best;
        }

        // ---------- 이름 ----------
        public static string CleanName(string raw) {
            string name = (raw ?? "").Trim();
            return name.Length > NameMax ? name.Substring(0, NameMax).Trim() : name;
        }

        public static VillageState Rename(VillageState s, string raw) {
            return s with { Name = CleanName(raw) };
        }

        /// <summary>화면에 나오는 마을 이름: 지었으면 "달빛 마을", 건너뛰었으면 "하루의 마을".</summary>
        public static string DisplayName(VillageState s, string nickname) {
            if (!string.IsNullOrEmpty(s.Name)) {
                return s.Name.EndsWith(Suffix) ? s.Name : s.Name + " " + Suffix;
            }
            return string.IsNullOrWhiteSpace(nickname) ? DefaultName : nickname.Trim() + "의 " + Suffix;
        }

        /// <summary>{이름} 은 닉네임으로, {마을} 은 마을 이름으로. 값이 없으면 "너" · "우리 마을". (옛 {me} 도 같이 바꾼다.)</summary>
        public static string Fill(string text, string nickname, string village) {
            string you = string.IsNullOrWhiteSpace(nickname) ? DefaultYou : nickname.Trim();
            string home = string.IsNullOrWhiteSpace(village) ? DefaultName : village;
            return (text ?? "").Replace("{이름}", you).Replace("{me}", you).Replace("{마을}", home);
        }

        // ---------- 아침 편지 ----------
        /// <summary>마지막 저장(현실 날짜 번호)에서 3일 이상 지났나. 기록이 없는 저장(0)은 아니다.</summary>
        public static bool IsAway(int seenReal, int nowReal) {
            return seenReal > 0 && nowReal - seenReal >= AwayDays;
        }

        public static bool HasUnread(VillageState s) {
            return s.Letter != null && !s.Letter.IsRead;
        }

        public static VillageState ReadLetter(VillageState s) {
            return s.Letter == null ? s : s with { Letter = s.Letter with { IsRead = true } };
        }

        /// <summary>day 일 아침 편지를 한 통 고른다. 이미 오늘 편지가 있으면 그대로 (하루 한 통).</summary>
        public static VillageState IssueLetter(VillageState s, VillageSpec spec, int day, IReadOnlyList<NeighborSpec> residents, bool isAway) {
            // 하루 한 통. 다만 오랜만에 켠 날은 오늘 받은 편지가 안부가 아니면 안부로 바꾼다 (통 수는 그대로 한 통)
            if (s.Letter != null && s.Letter.Day == day && !(isAway && s.Letter.Kind != VillageLetterKinds.Away)) {
                return s;
            }
            string kind;
            string arg = "";
            int risen = RisenStage(s, day - 1);
            if (risen > 0) {
                kind = VillageLetterKinds.Stage;
                arg = risen.ToString();
            } else if (isAway) {
                kind = VillageLetterKinds.Away;
            } else {
                (kind, arg) = PickRoutineLetter(s, day);
            }
            int same = spec.Letters.Count(l => l.Kind == kind);
            int pick = same == 0 ? 0 : (int)((uint)day * LetterSeed >> 8) % same;
            string sender = residents.Count == 0 ? "" : residents[(int)((uint)day * LetterSeed >> 12) % residents.Count].Id;
            return s with { Letter = new VillageLetter(day, kind, sender, pick, arg, false) };
        }

        // 손님 → 건물 → 일상 순이되, 어제도 같은 종류 편지였으면 다음 종류로 넘겨 매일 같은 편지가 오지 않게 한다
        private static (string kind, string arg) PickRoutineLetter(VillageState s, int day) {
            var options = new List<(string kind, string arg)>();
            if (s.PrevGuests > 0) {
                options.Add((VillageLetterKinds.Guest, s.PrevGuests.ToString()));
            }
            if (s.PrevBuilds.Count > 0) {
                options.Add((VillageLetterKinds.Build, s.PrevBuilds[s.PrevBuilds.Count - 1]));
            }
            options.Add((VillageLetterKinds.Daily, ""));
            bool isYesterday = s.Letter != null && s.Letter.Day == day - 1;
            foreach (var option in options) {
                if (!isYesterday || option.kind != s.Letter.Kind) {
                    return option;
                }
            }
            return options[0];
        }

        private static int RisenStage(VillageState s, int day) {
            for (int i = s.StageDays.Count - 1; i >= 1; i--) {
                if (s.StageDays[i] == day && day > 0) {
                    return i;
                }
            }
            return 0;
        }

        /// <summary>편지 글 ({이름} · {마을} · {손님} · {건물} · {단계} 를 바꾼 것).</summary>
        public static string LetterText(VillageLetter letter, VillageSpec spec, VillageState s, string nickname, Func<string, string> buildingName) {
            var pool = spec.Letters.Where(l => l.Kind == letter.Kind).ToList();
            if (pool.Count == 0) {
                return "";
            }
            string text = pool[letter.Pick % pool.Count].Text;
            string village = DisplayName(s, nickname);
            return Fill(text, nickname, village)
                .Replace("{손님}", letter.Kind == VillageLetterKinds.Guest ? letter.Arg : "")
                .Replace("{건물}", letter.Kind == VillageLetterKinds.Build ? BuildNote(letter.Arg, buildingName, false) : "")
                .Replace("{단계}", letter.Kind == VillageLetterKinds.Stage ? StageName(spec, letter.Arg) : "");
        }

        private static string StageName(VillageSpec spec, string arg) {
            return int.TryParse(arg, out int i) && i >= 0 && i < spec.Stages.Count ? spec.Stages[i].Name : "";
        }

        // "bakery:2" → "빵집 2단계" (withLevel) 또는 "빵집"
        private static string BuildNote(string note, Func<string, string> buildingName, bool withLevel) {
            int cut = note.LastIndexOf(':');
            string id = cut < 0 ? note : note.Substring(0, cut);
            string name = buildingName(id);
            return withLevel && cut >= 0 ? name + " " + note.Substring(cut + 1) + "단계" : name;
        }

        // ---------- 하루 끝 정산 ----------
        /// <summary>정산 줄. 값 없는 줄은 만들지 않고, 모두 없으면 "조용한 하루였어요" 한 줄. 끝에는 진행률(또는 최고 단계) 줄.</summary>
        public static IReadOnlyList<VillageLine> Settlement(VillageState s, VillageSpec spec, int score, NeighborState neighbors, int day,
            Func<string, string> buildingName, Func<string, string> personName) {
            var lines = new List<VillageLine>();
            if (s.StageDay(s.Stage) == day && s.Stage > 0) {
                lines.Add(new VillageLine("stage", spec.Stages[s.Stage].Name + "로 자랐어요!"));
            }
            if (s.DayGuests > 0) {
                lines.Add(new VillageLine("guest", GuestLine(s)));
            }
            foreach (var note in s.DayBuilds) {
                lines.Add(new VillageLine("build", BuildNote(note, buildingName, true)));
            }
            var gain = TopAffinityGain(s, neighbors);
            if (gain != null) {
                lines.Add(new VillageLine("friend", $"{personName(gain.Id)} +{gain.Gain}"));
            }
            foreach (var t in s.Titles) {
                if (t.Day == day && day > 0) {
                    lines.Add(new VillageLine("title", "새 칭호 " + (spec.FindTitle(t.Id)?.Name ?? t.Id)));
                }
            }
            if (lines.Count == 0) {
                lines.Add(new VillageLine("quiet", QuietLine));
            }
            var p = Progress(score, spec);
            lines.Add(p.IsMax ? new VillageLine("max", MaxLine) : new VillageLine("progress", $"{p.NextName}까지 {p.Percent}%", p.Percent));
            return lines;
        }
        // 어제와 견줘 줄 글을 바꾼다: 같으면 매일 같은 말 대신 짧게 누적 손님과 함께, 늘었으면 늘어난 수 (어제 기록이 없으면 견주지 않는다)
        private static string GuestLine(VillageState s) {
            if (s.PrevGuests > 0 && s.DayGuests == s.PrevGuests) {
                return $"손님 {s.DayGuests}명 · 모두 {s.TotalGuests}명";
            }
            if (s.PrevGuests > 0 && s.DayGuests > s.PrevGuests) {
                return $"새 손님 +{s.DayGuests}명 (어제보다 +{s.DayGuests - s.PrevGuests})";
            }
            return $"새 손님 +{s.DayGuests}명";
        }

        // ---------- 광장 게시판 · 비석 ----------
        private const string NoTitleLine = "첫 칭호를 기다리고 있어요";

        /// <summary>게시판의 줄 (항상 4줄: 단계 · 오늘 온 손님 · 건물 · 주민 호감 평균).</summary>
        public static IReadOnlyList<VillageLine> Board(VillageState s, VillageSpec spec, int buildingCount, NeighborState neighbors, IReadOnlyList<string> residentIds) {
            int total = 0;
            foreach (var id in residentIds) {
                total += neighbors.Of(id).Affinity;
            }
            int average = residentIds.Count == 0 ? 0 : total / residentIds.Count;
            string stage = spec.Stages.Count > s.Stage ? spec.Stages[s.Stage].Name : "";
            return new[] {
                new VillageLine("stage", "마을 단계 " + stage),
                new VillageLine("guest", $"오늘 온 손님 {s.DayGuests}명"),
                new VillageLine("build", $"지은 건물 {buildingCount}개"),
                new VillageLine("friend", $"주민 호감 평균 {average}")
            };
        }

        /// <summary>비석의 줄: 최근 칭호 3개(이름 · 조건 설명)와 단계를 이룬 날. 칭호가 없으면 한 줄만.</summary>
        public static IReadOnlyList<VillageLine> Monument(VillageState s, VillageSpec spec) {
            var lines = new List<VillageLine>();
            foreach (var t in RecentTitles(s, RecentTitleCount)) {
                var title = spec.FindTitle(t.Id);
                lines.Add(new VillageLine("title", title == null ? t.Id : title.Name));
            }
            if (lines.Count == 0) {
                return new[] { new VillageLine("none", NoTitleLine) };
            }
            for (int i = 1; i < spec.Stages.Count && i < s.StageDays.Count; i++) {
                if (s.StageDays[i] > 0) {
                    lines.Add(new VillageLine("stageDay", $"{spec.Stages[i].Name} {s.StageDays[i]}일째"));
                }
            }
            return lines;
        }
    }
}
