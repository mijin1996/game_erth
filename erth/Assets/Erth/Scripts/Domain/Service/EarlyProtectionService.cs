using System;

namespace Erth.Domain.Service {
    /// <summary>초반 보호: 숲의 이야기 1페이지를 끝낼 때까지 몬스터를 약하고 적게 (모든 난이도).</summary>
    public static class EarlyProtectionService {
        private const int MAX_ENEMIES = 2;
        private const float BULLET_SCALE = 0.7f;
        private const float SPEED_SCALE = 0.7f;
        private const float HP_SCALE = 0.7f;
        private const float DAMAGE_TAKEN_SCALE = 0.5f;
        private const float SPAWN_INTERVAL_SCALE = 1.5f;
        private const int MIN_MONSTER_HP = 1;
        private const string WEAKEST_ENEMY_ID = "slime";

        public static bool IsActive(bool isFirstPageDone) {
            return !isFirstPageDone;
        }

        public static int Cap(int baseCap, bool isActive) {
            return isActive ? Math.Min(baseCap, MAX_ENEMIES) : baseCap;
        }

        public static string EnemyId(string wanted, bool isActive) {
            return isActive ? WEAKEST_ENEMY_ID : wanted;
        }

        public static float BulletScale(bool isActive) {
            return isActive ? BULLET_SCALE : 1f;
        }

        /// <summary>몬스터 이동 · 공격 속도 배율.</summary>
        public static float SpeedScale(bool isActive) {
            return isActive ? SPEED_SCALE : 1f;
        }

        /// <summary>내가 받는 피해 배율 (난이도 배율과 곱한다).</summary>
        public static float DamageScale(bool isActive) {
            return isActive ? DAMAGE_TAKEN_SCALE : 1f;
        }

        public static float SpawnInterval(float baseSeconds, bool isActive) {
            return isActive ? baseSeconds * SPAWN_INTERVAL_SCALE : baseSeconds;
        }

        public static int MonsterHp(int hp, bool isActive) {
            if (!isActive) {
                return hp;
            }
            return Math.Max(MIN_MONSTER_HP, (int)Math.Round(hp * HP_SCALE, MidpointRounding.AwayFromZero));
        }
    }
}
