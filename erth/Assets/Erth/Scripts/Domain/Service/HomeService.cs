using System;
using System.Collections.Generic;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public enum HomeError {
        NoSuchFurniture,
        NotInStock,
        OutOfRoom,
        Overlap,
        TooMany,
        NoSuchPlaced,
        NoChest,
        StorageFull,
        NothingToStore,
        NotStored,
        NotEnoughMaterials,
        GiftOnly
    }

    /// <summary>
    /// 개인 집 규칙 (순수 함수, 명세 add-home-furniture-stage1): 놓기 · 옮기기 · 치우기 · 만들기 · 보관.
    /// 화면은 이 결과만 보여 준다. 실패하면 상태는 바뀌지 않는다.
    /// </summary>
    public static class HomeService {
        public static FurnitureSpec Find(IReadOnlyList<FurnitureSpec> specs, string id) {
            foreach (var s in specs) {
                if (s.Id == id) {
                    return s;
                }
            }
            return null;
        }

        /// <summary>가구가 (x, y) 에 놓일 수 있나. skipIndex 는 옮기는 중인 자기 자신(-1 은 없음).</summary>
        public static Result<Unit, HomeError> CanFit(HomeSpec home, IReadOnlyList<FurnitureSpec> specs, HomeState state,
            string id, int x, int y, int skipIndex = -1) {
            var spec = Find(specs, id);
            if (spec == null) {
                return Result<Unit, HomeError>.Fail(HomeError.NoSuchFurniture);
            }
            if (x < 0 || y < 0 || x + spec.Width > home.Width || y + spec.Height > home.Height) {
                return Result<Unit, HomeError>.Fail(HomeError.OutOfRoom);
            }
            for (int i = 0; i < state.Placed.Count; i++) {
                if (i == skipIndex) {
                    continue;
                }
                var other = Find(specs, state.Placed[i].Id);
                if (other == null) {
                    continue;
                }
                var p = state.Placed[i];
                bool apartX = x + spec.Width <= p.X || p.X + other.Width <= x;
                bool apartY = y + spec.Height <= p.Y || p.Y + other.Height <= y;
                if (!apartX && !apartY) {
                    return Result<Unit, HomeError>.Fail(HomeError.Overlap);
                }
            }
            return Result<Unit, HomeError>.Ok(Unit.Value);
        }

        /// <summary>내 가구에서 꺼내 놓는다. 내 가구에 없으면 NotInStock (먼저 Craft).</summary>
        public static Result<HomeState, HomeError> Place(HomeSpec home, IReadOnlyList<FurnitureSpec> specs, HomeState state, string id, int x, int y) {
            if (Find(specs, id) == null) {
                return Result<HomeState, HomeError>.Fail(HomeError.NoSuchFurniture);
            }
            if (state.StockOf(id) <= 0) {
                return Result<HomeState, HomeError>.Fail(HomeError.NotInStock);
            }
            if (state.Placed.Count >= home.MaxFurniture) {
                return Result<HomeState, HomeError>.Fail(HomeError.TooMany);
            }
            if (CanFit(home, specs, state, id, x, y) is Result<Unit, HomeError>.Failure fit) {
                return Result<HomeState, HomeError>.Fail(fit.Error);
            }
            var placed = new List<PlacedFurniture>(state.Placed) { new PlacedFurniture(id, x, y) };
            return Result<HomeState, HomeError>.Ok(state with { Placed = placed, Stock = WithStock(state.Stock, id, -1) });
        }

        /// <summary>새로 만든 가구를 내 가구에 더한다 (값은 부르는 쪽이 낸다). 주민 전용 가구는 만들 수 없다.</summary>
        public static Result<HomeState, HomeError> Craft(IReadOnlyList<FurnitureSpec> specs, HomeState state, string id) {
            var spec = Find(specs, id);
            if (spec == null) {
                return Result<HomeState, HomeError>.Fail(HomeError.NoSuchFurniture);
            }
            if (spec.IsGift) {
                return Result<HomeState, HomeError>.Fail(HomeError.GiftOnly);
            }
            return Result<HomeState, HomeError>.Ok(state with { Stock = WithStock(state.Stock, id, 1) });
        }

        /// <summary>받은 가구(주민 보상)를 내 가구에 더한다. 값은 없다.</summary>
        public static Result<HomeState, HomeError> Grant(IReadOnlyList<FurnitureSpec> specs, HomeState state, string id) {
            if (Find(specs, id) == null) {
                return Result<HomeState, HomeError>.Fail(HomeError.NoSuchFurniture);
            }
            return Result<HomeState, HomeError>.Ok(state with { Stock = WithStock(state.Stock, id, 1) });
        }

        /// <summary>그 주민이 호감 80 에 주는 전용 가구 (없으면 null).</summary>
        public static FurnitureSpec GiftFor(IReadOnlyList<FurnitureSpec> specs, string neighborId) {
            foreach (var s in specs) {
                if (s.GiftOf == neighborId) {
                    return s;
                }
            }
            return null;
        }

        public static Result<HomeState, HomeError> Move(HomeSpec home, IReadOnlyList<FurnitureSpec> specs, HomeState state, int index, int x, int y) {
            if (index < 0 || index >= state.Placed.Count) {
                return Result<HomeState, HomeError>.Fail(HomeError.NoSuchPlaced);
            }
            var current = state.Placed[index];
            if (CanFit(home, specs, state, current.Id, x, y, index) is Result<Unit, HomeError>.Failure fit) {
                return Result<HomeState, HomeError>.Fail(fit.Error);
            }
            var placed = new List<PlacedFurniture>(state.Placed);
            placed[index] = current with { X = x, Y = y };
            return Result<HomeState, HomeError>.Ok(state with { Placed = placed });
        }

        /// <summary>치운 가구는 내 가구로 돌아온다. 보관 창고의 내용은 그대로 남는다.</summary>
        public static Result<HomeState, HomeError> Remove(HomeState state, int index) {
            if (index < 0 || index >= state.Placed.Count) {
                return Result<HomeState, HomeError>.Fail(HomeError.NoSuchPlaced);
            }
            var placed = new List<PlacedFurniture>(state.Placed);
            string id = placed[index].Id;
            placed.RemoveAt(index);
            return Result<HomeState, HomeError>.Ok(state with { Placed = placed, Stock = WithStock(state.Stock, id, 1) });
        }

        /// <summary>그 칸을 덮는 가구의 번호. 없으면 -1.</summary>
        public static int IndexAt(IReadOnlyList<FurnitureSpec> specs, HomeState state, int x, int y) {
            for (int i = state.Placed.Count - 1; i >= 0; i--) {
                var p = state.Placed[i];
                var spec = Find(specs, p.Id);
                if (spec != null && x >= p.X && x < p.X + spec.Width && y >= p.Y && y < p.Y + spec.Height) {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>보관 창고에 하나 넣는다. 가진 것을 빼는 일은 부르는 쪽이 한다 (have = 지금 가진 개수).</summary>
        public static Result<HomeState, HomeError> Store(HomeSpec home, HomeState state, int itemIndex, int have, int itemCount) {
            if (!state.HasChest) {
                return Result<HomeState, HomeError>.Fail(HomeError.NoChest);
            }
            if (itemIndex < 0 || itemIndex >= itemCount || have <= 0) {
                return Result<HomeState, HomeError>.Fail(HomeError.NothingToStore);
            }
            if (state.StoredTotal >= home.StorageCapacity) {
                return Result<HomeState, HomeError>.Fail(HomeError.StorageFull);
            }
            return Result<HomeState, HomeError>.Ok(state with { Storage = WithItem(state.Storage, itemIndex, itemCount, 1) });
        }

        public static Result<HomeState, HomeError> Take(HomeState state, int itemIndex, int itemCount) {
            if (!state.HasChest) {
                return Result<HomeState, HomeError>.Fail(HomeError.NoChest);
            }
            if (itemIndex < 0 || itemIndex >= itemCount || state.StoredOf(itemIndex) <= 0) {
                return Result<HomeState, HomeError>.Fail(HomeError.NotStored);
            }
            return Result<HomeState, HomeError>.Ok(state with { Storage = WithItem(state.Storage, itemIndex, itemCount, -1) });
        }

        /// <summary>
        /// 불러온 값을 고른다: 모르는 가구 · 방 밖 · 겹침 · 초과분은 내 가구로 돌려 놓고, 음수는 0, 창고는 용량까지.
        /// </summary>
        public static HomeState Sanitize(HomeSpec home, IReadOnlyList<FurnitureSpec> specs, IEnumerable<PlacedFurniture> placed,
            IEnumerable<FurnitureStock> stock, IEnumerable<int> storage, int itemCount) {
            var state = HomeState.Empty;
            foreach (var s in stock ?? new FurnitureStock[0]) {
                if (s != null && s.Count > 0 && Find(specs, s.Id) != null) {
                    state = state with { Stock = WithStock(state.Stock, s.Id, s.Count) };
                }
            }
            foreach (var p in placed ?? new PlacedFurniture[0]) {
                if (p == null || Find(specs, p.Id) == null) {
                    continue;
                }
                var next = state with { Stock = WithStock(state.Stock, p.Id, 1) };
                var result = Place(home, specs, next, p.Id, p.X, p.Y);
                state = result is Result<HomeState, HomeError>.Success ok ? ok.Data : next;
            }
            var items = new int[itemCount];
            int room = home.StorageCapacity;
            int i = 0;
            foreach (var n in storage ?? new int[0]) {
                if (i >= itemCount) {
                    break;
                }
                int keep = Math.Max(0, Math.Min(n, room));
                items[i++] = keep;
                room -= keep;
            }
            return state with { Storage = items };
        }

        public static string Notice(HomeError error) {
            switch (error) {
                case HomeError.OutOfRoom: return "방 밖이에요";
                case HomeError.Overlap: return "다른 가구가 있어요";
                case HomeError.TooMany: return "가구가 너무 많아요";
                case HomeError.NotInStock: return "내 가구에 없어요";
                case HomeError.NoChest: return "보관함이 있어야 해요";
                case HomeError.StorageFull: return "보관함이 가득 찼어요";
                case HomeError.NothingToStore: return "넣을 것이 없어요";
                case HomeError.NotStored: return "보관한 것이 없어요";
                case HomeError.NotEnoughMaterials: return "재료가 모자라요";
                case HomeError.GiftOnly: return "주민에게 선물받는 가구예요";
                default: return "그런 가구는 없어요";
            }
        }

        private static IReadOnlyList<FurnitureStock> WithStock(IReadOnlyList<FurnitureStock> stock, string id, int delta) {
            var list = new List<FurnitureStock>();
            bool found = false;
            foreach (var s in stock) {
                if (s.Id == id) {
                    found = true;
                    int count = s.Count + delta;
                    if (count > 0) {
                        list.Add(new FurnitureStock(id, count));
                    }
                } else {
                    list.Add(s);
                }
            }
            if (!found && delta > 0) {
                list.Add(new FurnitureStock(id, delta));
            }
            return list;
        }

        private static IReadOnlyList<int> WithItem(IReadOnlyList<int> storage, int index, int itemCount, int delta) {
            var items = new int[itemCount];
            for (int i = 0; i < itemCount && i < storage.Count; i++) {
                items[i] = storage[i];
            }
            items[index] += delta;
            return items;
        }
    }
}
