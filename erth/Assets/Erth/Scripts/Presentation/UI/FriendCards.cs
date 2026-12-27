using System;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.UI {
    /// <summary>이웃 카드 한 칸의 내용 (그리는 일은 FriendsScreen). 못 만난 이웃은 이름을 가리고 한 줄만 둔다.</summary>
    public sealed class FriendCard {
        public string Name, StageText, NewsLine, LikesLine, BirthdayLine, LockedLine;
        public bool IsMet;
        public int Stage;
    }

    public static class FriendCards {
        public const string DefaultHint = "이야기를 진행하면 만나요";
        private const string FilledHeart = "♥";
        private const string EmptyHeart = "♡";

        /// <summary>못 만난 주민을 어디서 만나는지 한 줄. regionName 은 지역 id → 이름 (모르면 null 을 돌려주는 함수).</summary>
        public static string MeetHint(string id, Func<string, string> regionName) {
            switch (id) {
                case "bori":
                    return "숲에서 보리를 찾아 마을로 데려오면 만나요";
                case "mori":
                case "ruru":
                    return PlaceHint(regionName, MarketService.RegionId);
                case "con":
                case "dudu":
                case "byeol":
                    return PlaceHint(regionName, PatternService.RegionId);
                default:
                    return DefaultHint;
            }
        }

        private static string PlaceHint(Func<string, string> regionName, string regionId) {
            string name = regionName?.Invoke(regionId);
            return string.IsNullOrEmpty(name) || name == regionId ? DefaultHint : $"{name}에 가면 만나요";
        }

        /// <summary>주민 하나의 카드. isHere = 지금 마을에 있는 주민(만난 주민). day = 오늘 일차. 못 만난 주민은 이름 없이 만나는 곳 힌트만.</summary>
        public static FriendCard Of(NeighborSpec spec, bool isHere, NeighborState state, int day, Func<string, string> regionName = null) {
            if (!isHere) {
                return new FriendCard { Name = "", LockedLine = MeetHint(spec.Id, regionName) };
            }
            int stage = NeighborService.StageOf(state.Of(spec.Id).Affinity);
            string birthday = $"생일: {DayClockService.SeasonNameOfIndex(spec.Season)} {spec.Day}일";
            return new FriendCard {
                Name = spec.Name,
                IsMet = true,
                Stage = stage,
                StageText = NeighborService.StageName(stage),
                LikesLine = "좋아하는 것: " + LifeService.NameOf(spec.Likes),
                BirthdayLine = NeighborService.IsBirthday(spec, day) ? birthday + " · 오늘!" : birthday,
                NewsLine = News(spec, state, day),
            };
        }

        private static string News(NeighborSpec spec, NeighborState state, int day) {
            bool isToday = state.News == spec.Id && state.Day == day;
            if (!isToday) {
                return "오늘은 새 소식이 없어요";
            }
            if (!state.IsNewsHeard) {
                return "새 소식이 있어요! 말을 걸어 보세요";
            }
            return spec.News.Count > 0 ? "소식: " + spec.News[day % spec.News.Count] : "오늘은 새 소식이 없어요";
        }

        /// <summary>단계만큼 채운 하트 줄 (처음 단계는 0개, 끝 단계는 전부).</summary>
        public static string Hearts(int stage) {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < NeighborService.StageCount - 1; i++) {
                sb.Append(i < stage ? FilledHeart : EmptyHeart);
            }
            return sb.ToString();
        }
    }
}
