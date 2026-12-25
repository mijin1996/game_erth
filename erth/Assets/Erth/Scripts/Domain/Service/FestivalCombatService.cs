using System;
using System.Collections.Generic;

namespace Erth.Domain.Service {
    /// <summary>축제 전투 규칙 (순수 함수): 눈먼 광대의 진짜 · 분신 자리와 회전 탄막.</summary>
    public static class FestivalCombatService {
        /// <summary>분신 3개 + 진짜 1개.</summary>
        public const int Decoys = 3;
        public const int Figures = Decoys + 1;
        /// <summary>한 번에 쏘는 고리 수.</summary>
        public const int VolleyRings = 3;
        private const float SpinStep = 0.21f;
        private const int RealStride = 3;   // 자리 수와 서로소여서 모든 자리를 돌고 같은 자리에 연달아 서지 않는다

        /// <summary>이번 주기에 진짜가 서는 자리 번호.</summary>
        public static int RealIndex(int phase, int figures) {
            int n = Math.Max(2, figures);
            return (int)((phase * (long)RealStride + 1) % n);
        }

        /// <summary>경기장 가운데 기준 자리(칸): 타원 위에 고르게. 첫 자리가 오른쪽이고 반시계로 돈다.</summary>
        public static IReadOnlyList<(float X, float Y)> FigureSpots(float rx, float ry, int count) {
            var list = new List<(float X, float Y)>();
            for (int i = 0; i < count; i++) {
                double a = Math.PI * 2.0 * i / Math.Max(1, count);
                list.Add(((float)Math.Cos(a) * rx, (float)Math.Sin(a) * ry));
            }
            return list;
        }

        /// <summary>고리 번호마다 돌아가는 각도(라디안).</summary>
        public static float SpinOffset(int ring) => ring * SpinStep;

        /// <summary>한 고리의 탄 수. 체력이 절반 아래면 늘어난다.</summary>
        public static int RingCount(bool isRage) => isRage ? 14 : 10;
    }
}
