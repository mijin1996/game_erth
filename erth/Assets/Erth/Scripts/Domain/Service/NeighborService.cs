using System;
using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public sealed record NeighborTalk(NeighborState State, string News);

    public enum RewardKind { Thanks, Furniture }

    /// <summary>호감 보상 칸의 모습: 아직 멀다 · 받을 수 있다 · 받았다.</summary>
    public enum RewardStatus { Locked, Ready, Got }

    /// <summary>받은 보상. Thanks 는 Item 을 Count 개, Furniture 는 FurnitureId 한 개.</summary>
    public sealed record RewardClaim(NeighborState State, RewardKind Kind, ItemId Item, int Count, string FurnitureId);

    public sealed record GiftOutcome(NeighborState State, int Gain, bool IsBirthday, bool IsFavorite, bool IsFirstBirthday);

    /// <summary>이웃 소식 · 생일 · 선물 규칙 (순수 함수). 주민 표는 데이터(NeighborSpec)에서 받는다.</summary>
    public static class NeighborService {
        public const int NewsAffinity = 3;
        public const int BirthdayAffinity = 20;
        public const int MaxAffinity = 100;

        public const int ChatAffinity = 1;
        /// <summary>친구(호감 10) 이상과의 대화: 선물 없이 말만 걸어도 30일 안에 40에 닿게 한다.</summary>
        public const int CloseChatAffinity = 2;
        public const int FavoriteAffinity = 8;
        public const int GiftAffinity = 3;
        public const int FriendAffinity = 10;

        public const int ThanksAffinity = 30;
        public const int FurnitureAffinity = 80;
        public const int ThanksCount = 3;
        /// <summary>이웃집 건물 id. 집 한 채에 이웃 한 명이 이사 온다.</summary>
        public const string HouseId = "neighborhouse";
        public const int HouseAffinity = 10;

        // 호감 단계: 처음 만난 사이 → 친구 → 가까운 친구 → 둘도 없는 사이 (각 단계가 시작하는 호감)
        private static readonly int[] StageStarts = { 0, FriendAffinity, 40, 80 };
        private static readonly string[] StageNames = { "처음 만난 사이", "친구", "가까운 친구", "둘도 없는 사이" };
        public static int StageCount => StageStarts.Length;

        /// <summary>호감 막대의 눈금: 친구 · 가까운 친구 · 둘도 없는 사이가 시작하는 호감.</summary>
        public static IReadOnlyList<int> StageMarks => new[] { StageStarts[1], StageStarts[2], StageStarts[3] };

        /// <summary>호감 점수가 속한 단계 (0 ~ StageCount-1). 범위 밖 점수는 끝 단계로 맞춘다.</summary>
        public static int StageOf(int affinity) {
            int stage = 0;
            for (int i = 1; i < StageStarts.Length; i++) {
                if (affinity >= StageStarts[i]) {
                    stage = i;
                }
            }
            return stage;
        }

        public static string StageName(int stage) {
            return StageNames[Math.Max(0, Math.Min(StageNames.Length - 1, stage))];
        }

        /// <summary>호감이 친구 기준 이상인 주민 수 (4권 3장).</summary>
        public static int FriendCount(NeighborState state) {
            int n = 0;
            foreach (var f in state.Friends) {
                n += f.Affinity >= FriendAffinity ? 1 : 0;
            }
            return n;
        }

        /// <summary>그날이 생일인 주민 (없으면 null). 마을에 있는 주민만 쇤다.</summary>
        public static NeighborSpec BirthdayOf(int day, IReadOnlyList<NeighborSpec> specs, IReadOnlyCollection<string> inVillage) {
            foreach (var spec in specs) {
                if (IsBirthday(spec, day) && inVillage.Contains(spec.Id)) {
                    return spec;
                }
            }
            return null;
        }

        public static bool IsBirthday(NeighborSpec spec, int day) {
            return DayClockService.SeasonIndex(day) == spec.Season && DayClockService.DayOfSeason(day) == spec.Day;
        }

        /// <summary>새 날이면 소식 주민을 정한다. 같은 날이면 그대로.</summary>
        public static NeighborState Roll(NeighborState state, int day, IReadOnlyList<string> inVillage) {
            if (state.Day == day) {
                return state;
            }
            return state with { Day = day, News = PickNews(day, inVillage, state.News), IsNewsHeard = false };
        }

        /// <summary>말 걸기. 안 들은 소식이 있으면 News 에 한 줄, 아니면 null (그날 첫 대화만 호감 +1).</summary>
        public static NeighborTalk Talk(NeighborState state, NeighborSpec spec, int day) {
            var friend = state.Of(spec.Id);
            if (state.News == spec.Id && state.Day == day && !state.IsNewsHeard && spec.News.Count > 0) {
                var heard = state.With(friend with { Affinity = AffinityAfterNews(friend.Affinity), TalkedDay = day });
                return new NeighborTalk(heard with { IsNewsHeard = true }, spec.News[day % spec.News.Count]);
            }
            if (friend.TalkedDay == day) {
                return new NeighborTalk(state, null);
            }
            int chat = friend.Affinity >= FriendAffinity ? CloseChatAffinity : ChatAffinity;
            int affinity = Math.Min(MaxAffinity, friend.Affinity + chat);
            return new NeighborTalk(state.With(friend with { Affinity = affinity, TalkedDay = day }), null);
        }

        /// <summary>마을에 나중에 온 이웃(하는 일이 적힌 이웃)의 도착 장면이 남아 있나. 이미 말을 나눴거나 호감이 있는 옛 저장의 이웃은 이미 본 것으로 친다.</summary>
        public static bool IsWelcomePending(NeighborState state, NeighborSpec spec) {
            var friend = state.Of(spec.Id);
            return !string.IsNullOrEmpty(spec.Role) && !friend.IsWelcomed && friend.Affinity == 0 && friend.TalkedDay == 0;
        }

        public static NeighborState Welcome(NeighborState state, NeighborSpec spec) {
            return state.With(state.Of(spec.Id) with { IsWelcomed = true });
        }

        /// <summary>도착 대사: 인사 · 쓸 수 있는 것(있을 때만) · 친해지자는 말.</summary>
        public static IReadOnlyList<string> WelcomeLines(NeighborSpec spec) {
            var lines = new List<string>();
            lines.Add($"안녕, 나는 {spec.Name}. {spec.Role}이야. 오늘부터 이 마을에서 살게 됐어!");
            if (!string.IsNullOrEmpty(spec.Perk)) {
                lines.Add($"이제 나한테서 할 수 있는 것: {spec.Perk}");
            }
            lines.Add("마을에 이웃집을 하나 지어 주면 내가 이사 올 수 있어. 부탁해!");
            return lines;
        }

        /// <summary>집을 기다리는 이웃(마을에 있고 하는 일이 있고 아직 이사 안 함), 표의 차례대로.</summary>
        private static IEnumerable<NeighborSpec> Waiting(NeighborState state, IReadOnlyList<NeighborSpec> specs, IReadOnlyCollection<string> inVillage) {
            return specs.Where(s => !string.IsNullOrEmpty(s.Role) && inVillage.Contains(s.Id) && !state.Of(s.Id).IsHoused);
        }

        public static int WaitingCount(NeighborState state, IReadOnlyList<NeighborSpec> specs, IReadOnlyCollection<string> inVillage) {
            return Waiting(state, specs, inVillage).Count();
        }

        /// <summary>지금 이사할 이웃. 지은 이웃집이 이사한 이웃 수보다 많을 때만, 기다리는 이웃 중 먼저 온 쪽. 없으면 null.</summary>
        public static NeighborSpec NextToHouse(NeighborState state, IReadOnlyList<NeighborSpec> specs, IReadOnlyCollection<string> inVillage, int housesBuilt) {
            int housed = state.Friends.Count(f => f.IsHoused);
            return housesBuilt > housed ? Waiting(state, specs, inVillage).FirstOrDefault() : null;
        }

        public static NeighborState MoveIn(NeighborState state, NeighborSpec spec) {
            var friend = state.Of(spec.Id);
            return state.With(friend with { IsHoused = true, Affinity = Math.Min(MaxAffinity, friend.Affinity + HouseAffinity) });
        }

        public static IReadOnlyList<string> MoveInLines(NeighborSpec spec) {
            return new[] {
                $"와, 내 집이다! 고마워. 나 {spec.Name}, 오늘부터 여기서 살게.",
                "창문으로 마을이 다 보여. 이제 진짜 이웃이 된 기분이야.",
                "집들이는 다음에 할게. 놀러 와, 선물도 환영이야!"
            };
        }

        /// <summary>도착 알림 한 줄. 새로 쓸 수 있는 것이 없으면 null.</summary>
        public static string PerkToast(NeighborSpec spec) {
            return string.IsNullOrEmpty(spec.Perk) ? null : $"새 이웃 {spec.Name} — {spec.Perk}";
        }

        public static RewardStatus ThanksStatus(Friend friend) {
            return Status(friend.IsThanksGot, friend.Affinity, ThanksAffinity);
        }

        public static RewardStatus FurnitureStatus(Friend friend) {
            return Status(friend.IsFurnitureGot, friend.Affinity, FurnitureAffinity);
        }

        private static RewardStatus Status(bool isGot, int affinity, int need) {
            return isGot ? RewardStatus.Got : affinity >= need ? RewardStatus.Ready : RewardStatus.Locked;
        }

        /// <summary>지금 받을 수 있는 보상이 있나 (말을 걸면 받는다).</summary>
        public static bool HasPendingReward(NeighborState state, NeighborSpec spec, IReadOnlyList<FurnitureSpec> furniture) {
            return ClaimReward(state, spec, furniture) is Result<RewardClaim, NeighborError>.Success;
        }

        /// <summary>받을 보상 하나(답례 먼저, 그다음 가구). 없으면 NoReward. 가구는 그 주민 전용 가구가 있을 때만.</summary>
        public static Result<RewardClaim, NeighborError> ClaimReward(NeighborState state, NeighborSpec spec, IReadOnlyList<FurnitureSpec> furniture) {
            var friend = state.Of(spec.Id);
            if (ThanksStatus(friend) == RewardStatus.Ready) {
                return Result<RewardClaim, NeighborError>.Ok(new RewardClaim(state.With(friend with { IsThanksGot = true }),
                    RewardKind.Thanks, spec.Likes, ThanksCount, null));
            }
            var gift = HomeService.GiftFor(furniture, spec.Id);
            if (gift != null && FurnitureStatus(friend) == RewardStatus.Ready) {
                return Result<RewardClaim, NeighborError>.Ok(new RewardClaim(state.With(friend with { IsFurnitureGot = true }),
                    RewardKind.Furniture, spec.Likes, 0, gift.Id));
            }
            return Result<RewardClaim, NeighborError>.Fail(NeighborError.NoReward);
        }

        /// <summary>건넬 것: 좋아하는 것이 있으면 그것, 없으면 가장 많이 가진 것. 아무것도 없으면 null.</summary>
        public static ItemId? GiftChoice(NeighborSpec spec, Func<ItemId, int> countOf) {
            if (countOf(spec.Likes) > 0) {
                return spec.Likes;
            }
            ItemId? best = null;
            int most = 0;
            foreach (ItemId id in Enum.GetValues(typeof(ItemId))) {
                if (countOf(id) > most) {
                    most = countOf(id);
                    best = id;
                }
            }
            return best;
        }

        public static Result<GiftOutcome, NeighborError> Give(NeighborState state, NeighborSpec spec, ItemId item, int day) {
            var friend = state.Of(spec.Id);
            if (friend.GiftDay == day) {
                return Result<GiftOutcome, NeighborError>.Fail(NeighborError.AlreadyGifted);
            }
            bool birthday = IsBirthday(spec, day);
            bool favorite = item == spec.Likes;
            int affinity = AffinityAfterGift(friend.Affinity, birthday, favorite);
            var next = state.With(friend with {
                Affinity = affinity, GiftDay = day, IsBirthdayGifted = friend.IsBirthdayGifted || birthday
            });
            return Result<GiftOutcome, NeighborError>.Ok(new GiftOutcome(next, affinity - friend.Affinity, birthday, favorite,
                birthday && !friend.IsBirthdayGifted));
        }

        /// <summary>오늘 소식이 있는 주민. 어제 그 주민은 제외(1명뿐이면 그 주민). 날짜로 정해진다.</summary>
        public static string PickNews(int day, IReadOnlyList<string> inVillage, string yesterday) {
            if (inVillage.Count == 0) {
                return null;
            }
            var pool = new List<string>(inVillage);
            if (pool.Count > 1) {
                pool.Remove(yesterday);
            }
            uint seed = (uint)day * 2246822519u + 777u;
            seed = seed * 1664525u + 1013904223u;
            return pool[(int)((seed >> 8) % (uint)pool.Count)];
        }

        /// <summary>선물로 오르는 호감. 생일이면 +20, 아니면 선물 값(좋아하는 선물 8 · 그 밖 3). 최대 100.</summary>
        public static int AffinityAfterGift(int current, bool isBirthday, bool isFavorite) {
            int gain = isBirthday ? BirthdayAffinity : isFavorite ? FavoriteAffinity : GiftAffinity;
            return Math.Min(MaxAffinity, current + gain);
        }

        public static int AffinityAfterNews(int current) {
            return Math.Min(MaxAffinity, current + NewsAffinity);
        }
    }
}
