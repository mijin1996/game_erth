using System;
using System.Linq;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth {
    /// <summary>Game 의 개인 집 방: 가구 놓기 · 옮기기 · 치우기 · 보관함 (명세 add-home-furniture-stage1). 규칙은 HomeService.</summary>
    public sealed partial class Game {
        private static readonly int ItemKinds = Enum.GetValues(typeof(ItemId)).Length;

        private HomeState home = HomeState.Empty;

        public HomeState Home => home;
        public HomeSpec HomeRoom => Data.Home;

        // 불러온 값은 방 크기 · 가구 목록에 맞게 고른다 (옛 저장 · 손댄 저장도 안전하게)
        private void RestoreHome(HomeState state) {
            home = state == null
                ? HomeState.Empty
                : HomeService.Sanitize(Data.Home, Data.Furniture, state.Placed, state.Stock, state.Storage, ItemKinds);
        }

        /// <summary>가구를 놓는다. 내 가구에 없으면 만드는 값을 내고 놓는다 (놓이지 않으면 값도 내지 않는다).</summary>
        public Result<Unit, HomeError> PlaceFurniture(string id, int x, int y) {
            var spec = HomeService.Find(Data.Furniture, id);
            if (spec == null) {
                return Result<Unit, HomeError>.Fail(HomeError.NoSuchFurniture);
            }
            var state = home;
            bool isCrafted = state.StockOf(id) <= 0;
            if (isCrafted) {
                if (spec.IsGift) {
                    return Result<Unit, HomeError>.Fail(HomeError.GiftOnly);   // 주민에게 받아야 한다
                }
                if (!Wallet.CanAfford(spec.Cost)) {
                    return Result<Unit, HomeError>.Fail(HomeError.NotEnoughMaterials);
                }
                state = ((Result<HomeState, HomeError>.Success)HomeService.Craft(Data.Furniture, state, id)).Data;
            }
            var placed = HomeService.Place(Data.Home, Data.Furniture, state, id, x, y);
            if (placed is Result<HomeState, HomeError>.Failure fail) {
                return Result<Unit, HomeError>.Fail(fail.Error);
            }
            if (isCrafted) {
                Wallet.Spend(spec.Cost);
                Sfx.Play("coin");
            }
            Commit(((Result<HomeState, HomeError>.Success)placed).Data);
            return Result<Unit, HomeError>.Ok(Unit.Value);
        }

        public Result<Unit, HomeError> MoveFurniture(int index, int x, int y) {
            return Apply(HomeService.Move(Data.Home, Data.Furniture, home, index, x, y));
        }

        public Result<Unit, HomeError> RemoveFurniture(int index) {
            return Apply(HomeService.Remove(home, index));
        }

        /// <summary>가진 것 하나를 보관 창고에 넣는다.</summary>
        public Result<Unit, HomeError> StoreItem(ItemId item) {
            int have = LifeService.CountOf(Life, item);
            var stored = HomeService.Store(Data.Home, home, (int)item, have, ItemKinds);
            if (stored is Result<HomeState, HomeError>.Failure fail) {
                return Result<Unit, HomeError>.Fail(fail.Error);
            }
            Life = LifeService.Give(Life, item);
            Commit(((Result<HomeState, HomeError>.Success)stored).Data);
            return Result<Unit, HomeError>.Ok(Unit.Value);
        }

        /// <summary>보관 창고에서 하나 꺼내 가진 것에 더한다.</summary>
        public Result<Unit, HomeError> TakeItem(ItemId item) {
            var taken = HomeService.Take(home, (int)item, ItemKinds);
            if (taken is Result<HomeState, HomeError>.Failure fail) {
                return Result<Unit, HomeError>.Fail(fail.Error);
            }
            Life = LifeService.Gain(Life, item);
            Commit(((Result<HomeState, HomeError>.Success)taken).Data);
            return Result<Unit, HomeError>.Ok(Unit.Value);
        }

        public int StockOfFurniture(string id) => home.StockOf(id);

        private Result<Unit, HomeError> Apply(Result<HomeState, HomeError> result) {
            if (result is Result<HomeState, HomeError>.Failure fail) {
                return Result<Unit, HomeError>.Fail(fail.Error);
            }
            Commit(((Result<HomeState, HomeError>.Success)result).Data);
            return Result<Unit, HomeError>.Ok(Unit.Value);
        }

        private void Commit(HomeState next) {
            home = next;
            Sfx.Play(Erth.Fx.SoundBank.Place);
            Save();
        }
    }
}
