using System;
using System.Collections.Generic;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    /// <summary>난이도에 따른 손해 · 전투 규칙 (순수 함수).</summary>
    public static class DifficultyService {
        /// <summary>0.6 + 0.4 같은 소수 합이 1 에 살짝 못 미치는 것을 메운다.</summary>
        private const float ROUNDING_SLACK = 0.0001f;
        private const int MIN_MONSTER_HP = 1;

        public static readonly IReadOnlyList<DifficultySpec> Defaults = new[] {
            new DifficultySpec(DifficultyId.Normal, "보통", true, 1f),
            new DifficultySpec(DifficultyId.Story, "이야기", false, 0.2f, 0.5f, 0.7f, 0.6f),
            new DifficultySpec(DifficultyId.Challenge, "도전", true, 1.5f, 1.5f, 1.2f, 1.5f, 1.25f)
        };

        public static DifficultySpec Find(IReadOnlyList<DifficultySpec> table, DifficultyId id) {
            var list = table == null || table.Count == 0 ? Defaults : table;
            var normal = list[0];
            foreach (var spec in list) {
                if (spec.Id == id) {
                    return spec;
                }
                if (spec.Id == DifficultyId.Normal) {
                    normal = spec;
                }
            }
            return normal;
        }

        /// <summary>보통 → 이야기 → 도전 → 보통. 표에 없는 단계는 건너뛴다.</summary>
        public static DifficultyId Next(IReadOnlyList<DifficultySpec> table, DifficultyId id) {
            var order = new[] { DifficultyId.Normal, DifficultyId.Story, DifficultyId.Challenge };
            int from = Array.IndexOf(order, id);
            for (int step = 1; step <= order.Length; step++) {
                var next = order[(from + step) % order.Length];
                if (Find(table, next).Id == next) {
                    return next;
                }
            }
            return DifficultyId.Normal;
        }

        /// <summary>얻는 경험치. 배율을 곱해 반올림하고, 얻는 게 있었다면 최소 1.</summary>
        public static int Xp(DifficultySpec spec, int baseXp) {
            if (baseXp <= 0) {
                return 0;
            }
            return Math.Max(1, (int)Math.Round(baseXp * spec.XpScale, MidpointRounding.AwayFromZero));
        }

        public static int DamagedCount(DifficultySpec spec, int baseCount) {
            return spec.DamagesBuildings ? baseCount : 0;
        }

        public static (int damage, float carry) Damage(DifficultySpec spec, int amount, float carry, float extraScale = 1f) {
            float total = carry + amount * spec.DamageTakenScale * extraScale;
            int damage = (int)Math.Floor(total + ROUNDING_SLACK);
            return (damage, Math.Max(0f, total - damage));
        }

        public static float BulletSpeed(DifficultySpec spec, float baseSpeed) {
            return baseSpeed * spec.BulletSpeedScale;
        }

        public static int MonsterHp(DifficultySpec spec, int baseHp, bool isBoss) {
            if (isBoss) {
                return baseHp;
            }
            int scaled = (int)Math.Round(baseHp * spec.MonsterHpScale, MidpointRounding.AwayFromZero);
            return Math.Max(MIN_MONSTER_HP, scaled);
        }

        public static float GoldLoss(DifficultySpec spec, float baseFraction) {
            return baseFraction * spec.GoldLossScale;
        }
    }
}
