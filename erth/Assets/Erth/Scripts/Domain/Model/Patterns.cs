namespace Erth.Domain.Model {
    /// <summary>콘이 파는 옷 무늬 하나 (값은 골드).</summary>
    public sealed record PatternSpec(string Id, string Name, int Price);

    /// <summary>산 무늬(비트)와 입은 무늬(번호, 없으면 -1).</summary>
    public sealed record PatternState(int Owned, int Worn) {
        public const int NoneWorn = -1;

        public static PatternState None { get; } = new PatternState(0, NoneWorn);

        public bool Has(int index) {
            return index >= 0 && index < 31 && (Owned & (1 << index)) != 0;
        }
    }
}
