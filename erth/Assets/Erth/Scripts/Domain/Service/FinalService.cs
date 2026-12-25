using System;
using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public enum FinalAttack { Fan, Ring, Coins, Spin }

    public sealed record KingWalkStep(KingWalkState State, bool Reached);

    /// <summary>마지막 장 규칙 (순수 함수, 명세 add-final-chapter): 열림 · 웨이브 · 왕의 공격 순서.</summary>
    public static class FinalService {
        public const string RegionId = "ash";

        /// <summary>숲과 모든 권을 끝내면 열린다.</summary>
        public static bool IsOpen(IReadOnlyList<VolumeSpec> specs, VolumeState state, bool bookOneDone) {
            return bookOneDone && specs.All(s => VolumeService.IsComplete(s, state));
        }

        public static bool IsCleared(RegionState regions) => regions.HasCleared(RegionId);

        /// <summary>그 웨이브의 몬스터가 다 나왔고 다 쓰러졌으면 끝.</summary>
        public static bool IsWaveDone(int spawned, int count, int alive) => spawned >= count && alive <= 0;

        public static bool IsLastWave(FinaleSpec spec, int waveIndex) => waveIndex >= spec.Waves.Count - 1;

        /// <summary>왕의 공격: 숲 부채탄 → 바다 고리탄 → 시장 동전 → 축제 회전탄 순환.</summary>
        public static FinalAttack AttackOf(int phase) {
            return (FinalAttack)(((phase % 4) + 4) % 4);
        }
    }

    public static class EmberService {
        public static EmberState Start(FinaleSpec spec) => new EmberState(spec.EmberHp, 0f);

        /// <summary>불씨 둘레 몬스터(attackers)가 있는 동안만 시간을 세어 깎는다.</summary>
        public static EmberState Tick(FinaleSpec spec, EmberState s, int attackers, float dt) {
            if (attackers <= 0) {
                return s with { Timer = 0f };
            }
            float timer = s.Timer + dt;
            int hp = s.Hp;
            while (timer >= spec.DrainSeconds && hp > 0) {
                timer -= spec.DrainSeconds;
                hp--;
            }
            return new EmberState(hp, hp > 0 ? timer : 0f);
        }

        public static bool IsOut(EmberState s) => s.Hp <= 0;
    }

    public static class ShieldService {
        public static bool IsOn(ShieldState s) => s.OffLeft <= 0f;

        /// <summary>켜져 있을 때 끊기지 않고 StandSeconds 서면 ShieldOffSeconds 꺼진다. 꺼진 동안은 세지 않는다.</summary>
        public static ShieldState Tick(FinaleSpec spec, ShieldState s, bool isStanding, float dt) {
            if (!IsOn(s)) {
                return new ShieldState(0f, Math.Max(0f, s.OffLeft - dt));
            }
            if (!isStanding) {
                return ShieldState.Start;
            }
            float stand = s.Stand + dt;
            return stand >= spec.StandSeconds ? new ShieldState(0f, spec.ShieldOffSeconds) : new ShieldState(stand, 0f);
        }
    }

    public static class KingWalkService {
        /// <summary>방어막이 꺼지면 처음부터. 켜져 있으면 WalkEvery 뒤 걷기 시작해 WalkSeconds 만에 불씨에 닿는다.</summary>
        public static KingWalkStep Tick(FinaleSpec spec, KingWalkState s, bool isShieldOn, float dt) {
            if (!isShieldOn) {
                return new KingWalkStep(KingWalkState.Start, false);
            }
            if (!s.IsWalking) {
                float timer = s.Timer + dt;
                if (timer < spec.WalkEvery) {
                    return new KingWalkStep(s with { Timer = timer }, false);
                }
                s = new KingWalkState(0f, true, 0f);
                dt = timer - spec.WalkEvery;
            }
            float progress = s.Progress + dt / Math.Max(0.01f, spec.WalkSeconds);
            return progress >= 1f ? new KingWalkStep(KingWalkState.Start, true) : new KingWalkStep(s with { Progress = progress }, false);
        }
    }
}
