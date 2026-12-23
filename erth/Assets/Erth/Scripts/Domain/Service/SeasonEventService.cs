using System;
using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public enum FestivalError { NotFestivalTime, AlreadyOwned }

    /// <summary>계절 7일차 행사 · 기념품 · 행사 날 할인 규칙 (순수 함수).</summary>
    public static class SeasonEventService {
        public const int EventDayOfSeason = 7;
        public const int DiscountPercent = 20;
        public const string SeasonHat = "사계절 모자";

        private static readonly string[] EVENTS = { "꽃맞이 장터", "한여름 밤 축제", "수확 감사제", "모닥불의 밤" };
        private static readonly string[] KEEPSAKES = { "꽃맞이 화환", "한여름 등불", "짚단 인형", "모닥불 별초" };

        // 전용 그림이 생기기 전까지 기념품마다 지금 있는 옷 하나 (봄 볼터치 · 여름 안경 · 가을 비니 · 겨울 후드)
        private static readonly WardrobeGift[] GIFTS = {
            new WardrobeGift(LookPart.Accessory, 3), new WardrobeGift(LookPart.Accessory, 2),
            new WardrobeGift(LookPart.Hat, 1), new WardrobeGift(LookPart.Top, 1)
        };

        /// <summary>네 종을 모두 모으면 (사계절 모자 그림이 생기기 전까지 왕관).</summary>
        public static WardrobeGift YearGift { get; } = new WardrobeGift(LookPart.Hat, 4);

        public static bool IsFestivalTime(int day, DayPhase phase) => IsEventDay(day) && phase != DayPhase.Night;

        public static bool Has(int mask, int season) => (mask & (1 << season)) != 0;

        public static int With(int mask, int season) => mask | (1 << season);

        public static Result<Keepsake, FestivalError> Receive(int day, DayPhase phase, int mask) {
            if (!IsFestivalTime(day, phase)) {
                return Result<Keepsake, FestivalError>.Fail(FestivalError.NotFestivalTime);
            }
            var owned = new HashSet<int>(Enumerable.Range(0, KEEPSAKES.Length).Where(i => Has(mask, i)));
            if (!CanReceiveKeepsake(day, owned)) {
                return Result<Keepsake, FestivalError>.Fail(FestivalError.AlreadyOwned);
            }
            int season = DayClockService.SeasonIndex(day);
            owned.Add(season);
            return Result<Keepsake, FestivalError>.Ok(new Keepsake(season, KeepsakeName(season), GIFTS[season], HasAllKeepsakes(owned)));
        }

        public static string EventName(int season) {
            return EVENTS[season];
        }

        public static string KeepsakeName(int season) {
            return KEEPSAKES[season];
        }

        public static bool IsEventDay(int day) {
            return DayClockService.DayOfSeason(day) == EventDayOfSeason;
        }

        /// <summary>행사까지 남은 일수. 행사 날이면 0.</summary>
        public static int DaysUntilEvent(int day) {
            return EventDayOfSeason - DayClockService.DayOfSeason(day);
        }

        /// <summary>기념품은 행사 날에, 아직 없을 때만 받는다 (계절마다 영구히 1개).</summary>
        public static bool CanReceiveKeepsake(int day, ISet<int> ownedSeasons) {
            return IsEventDay(day) && !ownedSeasons.Contains(DayClockService.SeasonIndex(day));
        }

        /// <summary>네 계절의 기념품을 모두 가졌나 (사계절 모자를 받는 조건).</summary>
        public static bool HasAllKeepsakes(ISet<int> ownedSeasons) {
            return ownedSeasons.Count >= KEEPSAKES.Length;
        }

        /// <summary>행사 날에는 계절 가구가 20% 싸다 (값은 올림).</summary>
        public static int FurniturePrice(int basePrice, int day) {
            if (!IsEventDay(day)) {
                return basePrice;
            }
            return (int)Math.Ceiling(basePrice * (100 - DiscountPercent) / 100.0);
        }
    }
}
