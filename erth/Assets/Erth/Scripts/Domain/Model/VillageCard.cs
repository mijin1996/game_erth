namespace Erth.Domain.Model {
    /// <summary>`우리 마을 카드` 에 적는 값.</summary>
    public sealed record VillageCard(string Title, int Day, int VillageLevel, int BuildingCount, int DecoCount, int Charm, int ColorPercent);
}
