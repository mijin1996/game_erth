using System;

namespace Erth.Domain.Service {
    public enum TurtleAttack { Wave, Bubbles }

    /// <summary>바다 전투 규칙 (순수 함수): 번개 선 판정 · 파도 넘기 · 거북의 공격 순서.</summary>
    public static class SeaCombatService {
        /// <summary>번개: 원점(ox, oy)에서 방향(dx, dy, 길이 1)으로 length 만큼, 반폭 halfWidth 안이면 맞는다.</summary>
        public static bool IsInBolt(float ox, float oy, float dx, float dy, float length, float halfWidth, float px, float py) {
            float rx = px - ox, ry = py - oy;
            float along = rx * dx + ry * dy;
            float across = Math.Abs(rx * dy - ry * dx);
            return along >= 0f && along <= length && across <= halfWidth;
        }

        /// <summary>파도(중심 waveCoord, 반폭 halfBand)가 닿은 플레이어가 높이 jumpHeight 이하로 땅에 있으면 맞는다.</summary>
        public static bool WaveHits(float waveCoord, float halfBand, float playerCoord, float playerHeight, float clearHeight) {
            return Math.Abs(playerCoord - waveCoord) <= halfBand && playerHeight < clearHeight;
        }

        /// <summary>파도와 물방울이 번갈아 온다.</summary>
        public static TurtleAttack AttackOf(int phase) {
            return phase % 2 == 0 ? TurtleAttack.Wave : TurtleAttack.Bubbles;
        }
    }
}
