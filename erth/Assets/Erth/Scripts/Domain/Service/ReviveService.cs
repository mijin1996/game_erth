using System;

namespace Erth.Domain.Service {
    /// <summary>부활 · 마을에서 일어난 직후의 체력과 무적 (같은 자리에서 연속 사망 방지).</summary>
    public static class ReviveService {
        private const float HP_RATIO = 0.75f;
        private const int MIN_HP = 1;

        public const float InvulnSeconds = 3f;

        public static int Hp(int maxHp) {
            return Math.Max(MIN_HP, (int)Math.Ceiling(maxHp * HP_RATIO - 1e-4f));
        }
    }
}
