using System;
using System.Collections.Generic;

namespace Erth.Domain.Service {
    /// <summary>이웃 소식 · 생일 규칙 (순수 함수). 주민은 이름으로 가리킨다.</summary>
    public static class NeighborService {
        public const int NewsAffinity = 3;
        public const int BirthdayAffinity = 20;
        public const int MaxAffinity = 100;

        // 계절(0 봄~3 겨울)마다 2 · 4 · 6일차에 한 명씩
        private static readonly string[,] BIRTHDAYS = {
            { "쿰", "탄", "수" },
            { "소라", "파랑", "도리" },
            { "모리", "루루", "콘" },
            { "삐삐", "두두", "별" },
        };

        private static readonly string[] GIFTS = {
            "빵 바구니", "모루 장식", "낚싯대 거치대", "작은 닻", "우체통", "장부 책상",
            "톱질 작업대", "털실 바구니", "이젤", "작은 무대", "허수아비", "별자리 천구의",
        };

        private static readonly string[] ORDER = {
            "쿰", "탄", "수", "소라", "파랑", "도리", "모리", "루루", "콘", "삐삐", "두두", "별",
        };

        /// <summary>그날이 생일인 주민 (없으면 null). 마을에 있는 주민만 쇤다.</summary>
        public static string BirthdayOf(int day, ISet<string> inVillage) {
            int dayOfSeason = DayClockService.DayOfSeason(day);
            if (dayOfSeason % 2 != 0 || dayOfSeason > 6) {
                return null;
            }
            string who = BIRTHDAYS[DayClockService.SeasonIndex(day), dayOfSeason / 2 - 1];
            return inVillage.Contains(who) ? who : null;
        }

        /// <summary>내일이 생일인 주민 (하루 전 알림). 해가 바뀌어도 이어서 센다.</summary>
        public static string BirthdayTomorrow(int day, ISet<string> inVillage) {
            return BirthdayOf(day + 1, inVillage);
        }

        public static string BirthdayGiftOf(string villager) {
            int i = Array.IndexOf(ORDER, villager);
            return i < 0 ? null : GIFTS[i];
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
            int gain = isBirthday ? BirthdayAffinity : isFavorite ? 8 : 3;
            return Math.Min(MaxAffinity, current + gain);
        }

        public static int AffinityAfterNews(int current) {
            return Math.Min(MaxAffinity, current + NewsAffinity);
        }
    }
}
