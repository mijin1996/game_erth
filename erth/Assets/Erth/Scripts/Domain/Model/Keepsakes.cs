namespace Erth.Domain.Model {
    /// <summary>보상으로 옷장에 넣어 주는 옷 한 벌 (부위의 몇 번).</summary>
    public sealed record WardrobeGift(LookPart Part, int Index);

    /// <summary>행사에서 받는 기념품. CompletesYear = 이것으로 네 종이 다 모인다.</summary>
    public sealed record Keepsake(int Season, string Name, WardrobeGift Gift, bool CompletesYear);
}
