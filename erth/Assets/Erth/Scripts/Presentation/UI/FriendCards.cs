using System;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.UI {
    /// <summary>이웃 카드 한 칸의 내용 (그리는 일은 FriendsScreen). 못 만난 이웃은 이름을 가리고 한 줄만 둔다.</summary>
    public sealed class FriendCard {
        public string Name, StageText, NewsLine, LikesLine, BirthdayLine, LockedLine;
        public string ThanksText, FurnitureText;   // 호감 30 · 80 보상 칸 (전용 가구가 없으면 FurnitureText 는 빈 글)
        public RewardStatus ThanksStatus, FurnitureStatus;
        public bool IsMet;
        public int Stage, Affinity;
    }

    public static class FriendCards {
        private const string SeaRegionId = "sea";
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
                case "sora":
                    return PlaceHint(regionName, SeaRegionId);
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
        public static FriendCard Of(NeighborSpec spec, bool isHere, NeighborState state, int day, Func<string, string> regionName = null,
            bool hasGiftFurniture = true) {
            if (!isHere) {
                return new FriendCard { Name = "", LockedLine = MeetHint(spec.Id, regionName) };
            }
            var friend = state.Of(spec.Id);
            int stage = NeighborService.StageOf(friend.Affinity);
            var thanks = NeighborService.ThanksStatus(friend);
            var furniture = NeighborService.FurnitureStatus(friend);
            string birthday = $"생일: {DayClockService.SeasonNameOfIndex(spec.Season)} {spec.Day}일";
            return new FriendCard {
                Name = string.IsNullOrEmpty(spec.Role) ? spec.Name : $"{spec.Name} · {spec.Role}",
                IsMet = true,
                Stage = stage,
                Affinity = friend.Affinity,
                ThanksStatus = thanks,
                FurnitureStatus = furniture,
                ThanksText = "답례 " + RewardWord(thanks, NeighborService.ThanksAffinity),
                FurnitureText = hasGiftFurniture ? "가구 " + RewardWord(furniture, NeighborService.FurnitureAffinity) : "",
                StageText = NeighborService.StageName(stage),
                LikesLine = "좋아하는 것: " + LifeService.NameOf(spec.Likes),
                BirthdayLine = NeighborService.IsBirthday(spec, day) ? birthday + " · 오늘!" : birthday,
                NewsLine = News(spec, state, day, friend.IsHoused),
            };
        }

        // 받음 · 받을 수 있음 · "N에서" (그 호감부터)
        private static string RewardWord(RewardStatus status, int need) {
            return status == RewardStatus.Got ? "받음" : status == RewardStatus.Ready ? "받을 수 있음" : $"{need}에서";
        }

        private static string News(NeighborSpec spec, NeighborState state, int day, bool isHoused) {
            bool isToday = state.News == spec.Id && state.Day == day;
            if (!isToday) {
                return NoNews(spec, isHoused);
            }
            if (!state.IsNewsHeard) {
                return "새 소식이 있어요! 말을 걸어 보세요";
            }
            return spec.News.Count > 0 ? "소식: " + spec.News[day % spec.News.Count] : NoNews(spec, isHoused);
        }

        // 소식이 없는 날 빈 자리에는 집이 필요하다는 말, 이사한 뒤엔 쓸 수 있는 것을 보여 준다 (카드 줄을 늘리지 않으려고)
        private static string NoNews(NeighborSpec spec, bool isHoused) {
            if (!string.IsNullOrEmpty(spec.Role) && !isHoused) {
                return "집이 필요해요 — 이웃집을 지어 주세요";
            }
            return string.IsNullOrEmpty(spec.Perk) ? "오늘은 새 소식이 없어요" : "쓸 수 있는 것: " + spec.Perk;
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
