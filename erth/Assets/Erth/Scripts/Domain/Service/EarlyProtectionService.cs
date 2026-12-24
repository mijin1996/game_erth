using System;

namespace Erth.Domain.Service {
    /// <summary>초반 보호: 숲의 이야기 1페이지를 끝낼 때까지 몬스터를 약하고 적게 (모든 난이도).</summary>
    public static class EarlyProtectionService {
        private const int MAX_ENEMIES = 2;
        private const float BULLET_SCALE = 0.8f;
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
    }
}
