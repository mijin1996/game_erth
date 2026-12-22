using System.Collections.Generic;

namespace Erth.Domain.Model {
    public enum ThreatLevel { Calm, Normal, Fierce }

    /// <summary>위협도 하나: 웨이브 수, 웨이브당 몬스터, 엘리트가 나오는 마지막 웨이브 수, 성공 골드.</summary>
    public sealed record ThreatSpec(int Waves, int PerWave, int EliteWaves, int Reward);

    public sealed record InvasionSpec(float FirstWaveDelay, float WaveGap, int DamagedCount, float RepairRate,
        float EliteHpMultiplier, IReadOnlyList<ThreatSpec> Threats);
}
