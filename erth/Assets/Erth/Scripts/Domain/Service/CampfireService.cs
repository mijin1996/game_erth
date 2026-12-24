namespace Erth.Domain.Service {
    /// <summary>마을 모닥불 옆에 서 있으면 체력이 1 회복된다 (순수 함수).</summary>
    public static class CampfireService {
        private const float HEAL_SECONDS = 2f;

        /// <summary>다쳤고 가까이 있을 때만 시간을 센다. 회복하면 처음부터 다시 센다.</summary>
        public static (float seconds, bool heal) Tick(float seconds, bool isNear, bool isHurt, float dt) {
            if (!isNear || !isHurt) {
                return (0f, false);
            }
            float total = seconds + dt;
            return total >= HEAL_SECONDS - 0.0001f ? (0f, true) : (total, false);
        }
    }
}
