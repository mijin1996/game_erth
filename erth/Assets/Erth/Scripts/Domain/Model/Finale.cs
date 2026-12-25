using System.Collections.Generic;

namespace Erth.Domain.Model {
    /// <summary>웨이브 하나: 이 몬스터를 Count 마리.</summary>
    public sealed record WaveSpec(string Enemy, int Count);

    /// <summary>
    /// 마지막 장(재의 왕국) 수치 (명세 add-final-chapter). 불씨는 Ember 칸에 있고 체력 EmberHp, 둘레 EmberReach 칸 안의 몬스터가
    /// DrainSeconds 마다 1씩 깎는다. 왕은 WalkEvery 초마다 WalkSeconds 동안 불씨로 걸어오고,
    /// 불씨 앞에 StandSeconds 서 있으면 방어막이 ShieldOffSeconds 꺼진다.
    /// </summary>
    public sealed record FinaleSpec(GridPoint Ember, int EmberHp, float DrainSeconds, float EmberReach,
        IReadOnlyList<WaveSpec> Waves, float StandSeconds, float ShieldOffSeconds, float WalkEvery, float WalkSeconds) {
        public static FinaleSpec Default { get; } = new FinaleSpec(new GridPoint(24f, 17f), 10, 2f, 2.5f,
            new[] { new WaveSpec("slime", 4), new WaveSpec("red", 6), new WaveSpec("wraith", 8) }, 3f, 8f, 20f, 6f);
    }

    public sealed record EmberState(int Hp, float Timer);

    /// <summary>방어막: Stand 는 끊기지 않고 선 시간, OffLeft 는 꺼져 있는 남은 시간(0이면 켜짐).</summary>
    public sealed record ShieldState(float Stand, float OffLeft) {
        public static ShieldState Start { get; } = new ShieldState(0f, 0f);
    }

    /// <summary>왕의 걸어오기: Timer 는 쉬는 동안 센 시간, Progress 는 걸어온 정도 0~1.</summary>
    public sealed record KingWalkState(float Timer, bool IsWalking, float Progress) {
        public static KingWalkState Start { get; } = new KingWalkState(0f, false, 0f);
    }
}
