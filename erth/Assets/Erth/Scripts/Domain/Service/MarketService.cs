using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public sealed record DoriSale(LifeState State, int Gold);

    /// <summary>시장 규칙 (순수 함수): 도리 상점 · 재봉이 열리는 때와 도리의 사들이는 값.</summary>
    public static class MarketService {
        public const string RegionId = "market";

        /// <summary>도리의 상점과 재봉은 저울 도깨비를 정화하면 열린다.</summary>
        public static bool IsShopOpen(RegionState regions) => regions.HasCleared(RegionId);

        /// <summary>도리가 하나 사들인다: 상점 레벨 값에 오늘 시세를 곱한다. 가진 것이 없으면 그대로(골드 0).</summary>
        public static DoriSale SellToDori(LifeState state, ItemId item, int shopLevel, int day, ScaleSpec scale) {
            if (LifeService.CountOf(state, item) <= 0) {
                return new DoriSale(state, 0);
            }
            int gold = ScaleService.Price(LifeService.SellPrice(item, shopLevel), item, day, scale);
            return new DoriSale(LifeService.Give(state, item), gold);
        }
    }
}
