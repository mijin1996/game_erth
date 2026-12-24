using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public enum WardrobeError {
        NoSuchItem,
        AlreadyOwned,
        ShopLevelTooLow,
        NotEnoughGold
    }

    /// <summary>옷장 규칙: 부위별 값 · 열리는 상점 레벨, 살 수 있는지 판단 (화면은 이 결과만 보여 준다).</summary>
    public static class WardrobeService {
        public static int PriceOf(LookPart part) {
            switch (part) {
                case LookPart.Skin: return 20;
                case LookPart.HairColor: return 15;
                case LookPart.TopColor: return 10;
                case LookPart.Eyes: return 20;
                case LookPart.Hair: return 30;
                case LookPart.Top: return 40;
                case LookPart.Bottom: return 40;
                case LookPart.Hat: return 60;
                default: return 50;   // 소품
            }
        }

        public static int ShopLevelOf(LookPart part) {
            switch (part) {
                case LookPart.Hair:
                case LookPart.Top:
                case LookPart.Bottom: return 2;
                case LookPart.Hat:
                case LookPart.Accessory: return 3;
                default: return 1;
            }
        }

        /// <summary>재봉(염색)이 파는 부위: 색만.</summary>
        public static bool IsTailorPart(LookPart part) {
            return part == LookPart.TopColor || part == LookPart.HairColor;
        }

        /// <summary>재봉의 값: 옷장 값의 반 (올림).</summary>
        public static int TailorPriceOf(LookPart part) => (PriceOf(part) + 1) / 2;

        /// <summary>재봉에서 살 수 있으면 값, 아니면 이유. 상점 레벨은 따지지 않는다.</summary>
        public static Result<int, WardrobeError> CheckTailor(LookPart part, int index, OwnedLooks owned, int gold,
            int count = OwnedLooks.MaxIndex + 1) {
            if (!IsTailorPart(part) || index < 0 || index >= count) {
                return Result<int, WardrobeError>.Fail(WardrobeError.NoSuchItem);
            }
            if (owned.Has(part, index)) {
                return Result<int, WardrobeError>.Fail(WardrobeError.AlreadyOwned);
            }
            int price = TailorPriceOf(part);
            return gold < price ? Result<int, WardrobeError>.Fail(WardrobeError.NotEnoughGold) : Result<int, WardrobeError>.Ok(price);
        }

        /// <summary>살 수 있으면 값(골드), 아니면 이유. count = 그 부위의 번호 개수.</summary>
        public static Result<int, WardrobeError> Check(LookPart part, int index, OwnedLooks owned, int gold, int shopLevel,
            int count = OwnedLooks.MaxIndex + 1) {
            if (index < 0 || index >= count) {
                return Result<int, WardrobeError>.Fail(WardrobeError.NoSuchItem);
            }
            if (owned.Has(part, index)) {
                return Result<int, WardrobeError>.Fail(WardrobeError.AlreadyOwned);
            }
            if (shopLevel < ShopLevelOf(part)) {
                return Result<int, WardrobeError>.Fail(WardrobeError.ShopLevelTooLow);
            }
            int price = PriceOf(part);
            if (gold < price) {
                return Result<int, WardrobeError>.Fail(WardrobeError.NotEnoughGold);
            }
            return Result<int, WardrobeError>.Ok(price);
        }
    }
}
