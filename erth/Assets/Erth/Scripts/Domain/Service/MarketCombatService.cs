using System;
using System.Collections.Generic;

namespace Erth.Domain.Service {
    public enum MarketAttack { Coins, Dash }

    /// <summary>시장 전투 규칙 (순수 함수): 저울 도깨비의 공격 순서 · 동전 낙하 판정과 자리.</summary>
    public static class MarketCombatService {
        /// <summary>동전 낙하와 돌진이 번갈아 온다.</summary>
        public static MarketAttack AttackOf(int phase) {
            return phase % 2 == 0 ? MarketAttack.Coins : MarketAttack.Dash;
        }

        /// <summary>떨어지는 동전의 원(중심, 반지름) 안이면 맞는다 (경계 포함).</summary>
        public static bool IsInDrop(float cx, float cy, float radius, float px, float py) {
            float dx = px - cx, dy = py - cy;
            return dx * dx + dy * dy <= radius * radius;
        }

        /// <summary>동전 자리: 첫 동전은 플레이어 바로 위, 나머지는 둘레 ring 거리에 고르게.</summary>
        public static IReadOnlyList<(float X, float Y)> DropSpots(float px, float py, int count, float ring) {
            var list = new List<(float X, float Y)>();
            for (int i = 0; i < count; i++) {
                if (i == 0) {
                    list.Add((px, py));
                    continue;
                }
                double angle = Math.PI * 2.0 * (i - 1) / Math.Max(1, count - 1);
                list.Add((px + (float)Math.Cos(angle) * ring, py + (float)Math.Sin(angle) * ring));
            }
            return list;
        }
    }
}
