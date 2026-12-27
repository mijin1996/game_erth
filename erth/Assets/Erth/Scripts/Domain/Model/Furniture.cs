using System.Collections.Generic;

namespace Erth.Domain.Model {
    /// <summary>개인 집 방의 수치 (칸 단위). 데이터로 정한다.</summary>
    public sealed record HomeSpec(int Width, int Height, int MaxFurniture, int StorageCapacity) {
        public static HomeSpec Default { get; } = new HomeSpec(10, 8, 40, 60);
    }

    /// <summary>가구 한 종류. Width · Height 는 차지하는 칸, Cost 는 만드는 값, GiftOf 는 이 가구를 주는 주민 id (없으면 만들 수 있는 가구).</summary>
    public sealed record FurnitureSpec(string Id, string Name, int Width, int Height, IReadOnlyList<Cost> Cost, string GiftOf = null) {
        public bool IsChest => Id == FurnitureIds.Chest;

        /// <summary>호감 80 보상으로만 얻는 주민 전용 가구인가 (만들 수 없다).</summary>
        public bool IsGift => !string.IsNullOrEmpty(GiftOf);
    }

    /// <summary>코드가 아는 가구 이름표 (보관함만 특별하다).</summary>
    public static class FurnitureIds {
        public const string Chest = "chest";
    }

    /// <summary>방에 놓인 가구 하나. (X, Y) 는 왼쪽 위 칸.</summary>
    public sealed record PlacedFurniture(string Id, int X, int Y);

    /// <summary>안 놓은 채 가진 가구 개수 (치웠거나 만든 것).</summary>
    public sealed record FurnitureStock(string Id, int Count);

    /// <summary>
    /// 집 상태 (불변): 놓은 가구 · 내 가구(안 놓은 것) · 보관 창고.
    /// Storage 는 ItemId 순서의 개수 (없으면 비어 있다).
    /// </summary>
    public sealed record HomeState(IReadOnlyList<PlacedFurniture> Placed, IReadOnlyList<FurnitureStock> Stock, IReadOnlyList<int> Storage) {
        public static HomeState Empty { get; } = new HomeState(new PlacedFurniture[0], new FurnitureStock[0], new int[0]);

        public int StockOf(string id) {
            foreach (var s in Stock) {
                if (s.Id == id) {
                    return s.Count;
                }
            }
            return 0;
        }

        public int StoredOf(int itemIndex) {
            return itemIndex >= 0 && itemIndex < Storage.Count ? Storage[itemIndex] : 0;
        }

        public int StoredTotal {
            get {
                int sum = 0;
                foreach (var n in Storage) {
                    sum += n;
                }
                return sum;
            }
        }

        public bool HasChest {
            get {
                foreach (var p in Placed) {
                    if (p.Id == FurnitureIds.Chest) {
                        return true;
                    }
                }
                return false;
            }
        }
    }
}
