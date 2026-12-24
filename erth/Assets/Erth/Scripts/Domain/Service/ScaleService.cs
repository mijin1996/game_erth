using System;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public enum ScaleKind { Crop, Dish, Fish }

    /// <summary>저울 시세 (순수 함수, 명세 add-volume-3-market-story). 값은 게임 일차만으로 정해져 저장하지 않는다.</summary>
    public static class ScaleService {
        private const int KindCount = 3;
        private const int OrderCount = 6;     // 세 갈래를 늘어놓는 방법 3! 가지
        private const int OrderStep = 5;      // 6과 서로소라 하루씩 건너도 같은 짝이 이어지지 않고 6일에 모두 한 번씩 돈다
        private static readonly int[][] Orders = {
            new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 }
        };
        private static readonly string[] KindNames = { "작물", "요리", "물고기" };

        public static ScaleKind KindOf(ItemId item) {
            if (LifeService.IsDish(item)) {
                return ScaleKind.Dish;
            }
            return LifeService.IsFish(item) ? ScaleKind.Fish : ScaleKind.Crop;
        }

        /// <summary>그날 갈래별 비율(%) — 작물 · 요리 · 물고기 순. 일차가 1보다 작으면 모두 보통.</summary>
        public static int[] PercentsOf(int day, ScaleSpec spec) {
            if (day < 1) {
                return new[] { spec.MidPercent, spec.MidPercent, spec.MidPercent };
            }
            var order = Orders[day * OrderStep % OrderCount];
            var rates = new[] { spec.HighPercent, spec.MidPercent, spec.LowPercent };
            var result = new int[KindCount];
            for (int rank = 0; rank < KindCount; rank++) {
                result[order[rank]] = rates[rank];
            }
            return result;
        }

        public static ScaleKind HighKind(int day, ScaleSpec spec) {
            var p = PercentsOf(day, spec);
            for (int i = 0; i < KindCount; i++) {
                if (p[i] == spec.HighPercent) {
                    return (ScaleKind)i;
                }
            }
            return ScaleKind.Crop;
        }

        public static int PercentOf(ItemId item, int day, ScaleSpec spec) {
            return PercentsOf(day, spec)[(int)KindOf(item)];
        }

        /// <summary>기본값에 비율을 곱해 반올림. 팔 값이 있으면 최소 1골드.</summary>
        public static int Price(int basePrice, ItemId item, int day, ScaleSpec spec) {
            if (basePrice <= 0) {
                return 0;
            }
            return Math.Max(1, (basePrice * PercentOf(item, day, spec) + 50) / 100);
        }

        public static string Word(int percent, ScaleSpec spec) {
            if (percent >= spec.HighPercent) {
                return "비싸요";
            }
            return percent <= spec.LowPercent ? "싸요" : "보통이에요";
        }

        /// <summary>아침 알림 글: 오늘과 내일 시세.</summary>
        public static string Summary(int day, ScaleSpec spec) {
            return $"오늘 저울: {Line(day, spec)}\n내일 저울: {Line(day + 1, spec)}";
        }

        private static string Line(int day, ScaleSpec spec) {
            var p = PercentsOf(day, spec);
            var parts = new string[KindCount];
            for (int i = 0; i < KindCount; i++) {
                parts[i] = KindNames[i] + " " + Word(p[i], spec);
            }
            return string.Join(" · ", parts);
        }
    }
}
