using System;
using System.Collections.Generic;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    /// <summary>하루 사건 규칙 (순수 함수, 명세 add-daily-events). 게임 안의 일차만 쓴다.</summary>
    public static class DailyEventService {
        private const int WINTER = 3;
        private const uint EVENT_SEED = 2246822519u;
        private const uint RIFT_SEED = 3266489917u;

        /// <summary>그날의 사건. 이미 정한 날이면 그대로, 전날 것은 다른 후보가 있으면 뺀다.</summary>
        /// <param name="pick">후보 수를 받아 고른 번호를 돌려주는 랜덤 (테스트는 가짜를 넣는다).</param>
        public static DailyEventState Roll(DailyEventState previous, int day, DailyEventSpec spec, bool hasShop,
            bool hasField, Func<int, int> pick) {
            if (previous.Day == day) {
                return previous;
            }
            if (day < spec.FirstDay) {
                return new DailyEventState(day, DailyEventKind.None, false);
            }
            var pool = new List<DailyEventKind>();
            if (hasShop) {
                pool.Add(DailyEventKind.Merchant);
            }
            pool.Add(DailyEventKind.GoldenSlime);
            if (hasField && DayClockService.SeasonIndex(day) != WINTER) {
                pool.Add(DailyEventKind.Rain);
            }
            pool.Add(DailyEventKind.RiftTreasure);
            if (pool.Count > 1) {
                pool.Remove(previous.Kind);
            }
            int i = Math.Max(0, Math.Min(pool.Count - 1, pick(pool.Count)));
            return new DailyEventState(day, pool[i], false);
        }

        /// <summary>일차로 정해지는 랜덤 (같은 일차 → 같은 값).</summary>
        public static Func<int, int> PickByDay(int day) {
            return count => Scramble(day, EVENT_SEED, count);
        }

        /// <summary>보물이 놓인 균열 번호. 균열이 없으면 -1.</summary>
        public static int RiftIndex(int day, int riftCount) {
            return riftCount <= 0 ? -1 : Scramble(day, RIFT_SEED, riftCount);
        }

        /// <summary>판 값: 상인이 온 날은 올려 받는다 (올림).</summary>
        public static int SaleGold(int gold, DailyEventState today, DailyEventSpec spec) {
            return today.Kind == DailyEventKind.Merchant ? (gold * spec.MerchantPricePercent + 99) / 100 : gold;
        }

        public static bool WatersFields(DailyEventState today) {
            return today.Kind == DailyEventKind.Rain;
        }

        /// <summary>황금 잿방울 · 균열 보물의 보상은 그날 한 번.</summary>
        public static Result<DailyEventState, DailyEventError> Claim(DailyEventState today, DailyEventKind kind) {
            if (today.Kind != kind) {
                return Result<DailyEventState, DailyEventError>.Fail(DailyEventError.NotToday);
            }
            return today.IsClaimed
                ? Result<DailyEventState, DailyEventError>.Fail(DailyEventError.AlreadyClaimed)
                : Result<DailyEventState, DailyEventError>.Ok(today.Claimed());
        }

        private static int Scramble(int day, uint seed, int count) {
            uint h = (uint)day * 2654435761u + seed;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            return (int)(h % (uint)Math.Max(1, count));
        }
    }
}
