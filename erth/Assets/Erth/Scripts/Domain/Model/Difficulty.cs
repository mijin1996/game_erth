namespace Erth.Domain.Model {
    /// <summary>저장 파일에 숫자로 남는다. 0 = 보통이라 칸이 없는 옛 저장도 보통이다.</summary>
    public enum DifficultyId {
        Normal = 0,
        Story = 1,
        Challenge = 2
    }

    /// <summary>난이도 하나: 졌을 때 무엇을 잃나, 전투가 얼마나 센가 (배율 1 = 데이터 그대로). XpScale 은 얻는 경험치 배율.</summary>
    public sealed record DifficultySpec(DifficultyId Id, string Name, bool DamagesBuildings, float GoldLossScale,
        float DamageTakenScale = 1f, float BulletSpeedScale = 1f, float MonsterHpScale = 1f, float XpScale = 1f);
}
