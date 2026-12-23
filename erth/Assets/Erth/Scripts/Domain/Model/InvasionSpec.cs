using System.Collections.Generic;

namespace Erth.Domain.Model {
    public enum ThreatLevel { Calm, Normal, Fierce }

    /// <summary>위협도 하나: 웨이브 수, 웨이브당 몬스터, 엘리트가 나오는 마지막 웨이브 수, 성공 골드.</summary>
    public sealed record ThreatSpec(int Waves, int PerWave, int EliteWaves, int Reward);

    public sealed record InvasionSpec(float FirstWaveDelay, float WaveGap, int DamagedCount, float RepairRate,
        float EliteHpMultiplier, IReadOnlyList<ThreatSpec> Threats, PracticeSpec Practice);

    /// <summary>첫날 연습 침공: 잿방울 수, 탄 간격 배수(클수록 느림), 나오기까지(초), 막으면 받는 골드.</summary>
    public sealed record PracticeSpec(int Count, float ShootRate, float Delay, int Reward) {
        /// <summary>practice 값이 없던 옛 데이터용.</summary>
        public static readonly PracticeSpec Default = new PracticeSpec(3, 2f, 5f, 10);
    }
}
