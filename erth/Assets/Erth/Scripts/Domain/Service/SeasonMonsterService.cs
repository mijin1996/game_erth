using System;
using System.Collections.Generic;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    /// <summary>계절 몬스터 · 야간 재료 규칙 (순수 함수). 계절 번호는 봄 0 · 여름 1 · 가을 2 · 겨울 3.</summary>
    public static class SeasonMonsterService {
        public const int SpotsPerNight = 3;
        public const float SpotGap = 4f;
        public const int EliteMaterials = 1;
        private const int SeasonCount = 4;
        private const int SpotTries = 24;
        private const long SpotSeedMul = 2654435761L;
        private const long SpotSeedAdd = 40503L;

        private static readonly string[] Monsters = { "spore", "wisp", "boar", "wraith" };
        private static readonly string[] Materials = { "달빛 이슬", "번개 결정", "별 광석", "서리 심장" };

        private static int Wrap(int season) => ((season % SeasonCount) + SeasonCount) % SeasonCount;

        public static string MonsterId(int season) => Monsters[Wrap(season)];

        public static string MaterialName(int season) => Materials[Wrap(season)];

        /// <summary>침공 웨이브의 i번째 몬스터: 짝수는 잿방울, 홀수는 계절 몬스터 (절반씩).</summary>
        public static string InvasionEnemyId(int season, int index) => index % 2 == 0 ? "slime" : MonsterId(season);

        /// <summary>침공 성공으로 받는 야간 재료 수.</summary>
        public static int InvasionMaterials(ThreatLevel level) => (int)level + 1;

        /// <summary>그날 밤 채집 지점 자리(칸): 날짜로 정해 같은 날은 같다. 서로 SpotGap 이상 떨어지게 하되, 좁으면 겹쳐도 세 곳을 낸다.</summary>
        public static IReadOnlyList<GridPoint> NightSpots(int day, float x0, float y0, float x1, float y1) {
            long state = day * SpotSeedMul + SpotSeedAdd;
            float Next() {
                state = (state * 1103515245L + 12345L) & 0x7fffffffL;
                return state / (float)0x80000000L;
            }
            var spots = new List<GridPoint>();
            while (spots.Count < SpotsPerNight) {
                GridPoint candidate = null;
                for (int t = 0; t < SpotTries; t++) {
                    var c = new GridPoint(x0 + Next() * (x1 - x0), y0 + Next() * (y1 - y0));
                    candidate = c;
                    if (IsApart(spots, c)) {
                        break;
                    }
                }
                spots.Add(candidate);
            }
            return spots;
        }

        private static bool IsApart(List<GridPoint> spots, GridPoint c) {
            foreach (var s in spots) {
                float dx = s.X - c.X, dy = s.Y - c.Y;
                if (dx * dx + dy * dy < SpotGap * SpotGap) {
                    return false;
                }
            }
            return true;
        }
    }
}
