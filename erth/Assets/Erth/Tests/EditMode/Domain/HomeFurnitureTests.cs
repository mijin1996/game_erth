using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    public sealed class HomeFurnitureTests {
        private static readonly HomeSpec Room = new HomeSpec(10, 8, 3, 5);
        private static readonly FurnitureSpec Bed = new FurnitureSpec("bed", "침대", 2, 2, new[] { new Cost("wood", 8) });
        private static readonly FurnitureSpec Lamp = new FurnitureSpec("lamp", "스탠드", 1, 1, new[] { new Cost("gold", 5) });
        private static readonly FurnitureSpec Chest = new FurnitureSpec("chest", "보관함", 1, 1, new[] { new Cost("wood", 4) });
        private static readonly IReadOnlyList<FurnitureSpec> Specs = new[] { Bed, Lamp, Chest };

        private static HomeState Owning(params string[] ids) {
            var state = HomeState.Empty;
            foreach (var id in ids) {
                state = Ok(HomeService.Craft(Specs, state, id));
            }
            return state;
        }

        private static HomeState Ok(Result<HomeState, HomeError> r) {
            Assert.IsInstanceOf<Result<HomeState, HomeError>.Success>(r);
            return ((Result<HomeState, HomeError>.Success)r).Data;
        }

        private static HomeError Err(Result<HomeState, HomeError> r) {
            Assert.IsInstanceOf<Result<HomeState, HomeError>.Failure>(r);
            return ((Result<HomeState, HomeError>.Failure)r).Error;
        }

        [Test]
        public void 내_가구에_있는_가구를_방_안에_놓으면_놓이고_내_가구에서_줄어든다() {
            var state = Owning("bed");

            var placed = Ok(HomeService.Place(Room, Specs, state, "bed", 3, 2));

            Assert.AreEqual(new PlacedFurniture("bed", 3, 2), placed.Placed.Single());
            Assert.AreEqual(0, placed.StockOf("bed"));
        }

        [Test]
        public void 내_가구에_없으면_놓지_못한다() {
            Assert.AreEqual(HomeError.NotInStock, Err(HomeService.Place(Room, Specs, HomeState.Empty, "bed", 0, 0)));
        }

        [Test]
        public void 모르는_가구는_놓지_못한다() {
            Assert.AreEqual(HomeError.NoSuchFurniture, Err(HomeService.Place(Room, Specs, HomeState.Empty, "piano", 0, 0)));
            Assert.AreEqual(HomeError.NoSuchFurniture, Err(HomeService.Craft(Specs, HomeState.Empty, "piano")));
        }

        [TestCase(0, 0, true)]
        [TestCase(8, 6, true)]    // 2x2 가 오른쪽 아래 끝 칸에 딱 맞는다
        [TestCase(9, 0, false)]   // 오른쪽으로 한 칸 넘침
        [TestCase(0, 7, false)]   // 아래로 한 칸 넘침
        [TestCase(-1, 0, false)]
        [TestCase(0, -1, false)]
        public void 방_경계(int x, int y, bool fits) {
            var result = HomeService.Place(Room, Specs, Owning("bed"), "bed", x, y);

            if (fits) {
                Ok(result);
            } else {
                Assert.AreEqual(HomeError.OutOfRoom, Err(result));
            }
        }

        [Test]
        public void 겹치면_놓지_못하고_맞닿기만_하면_놓인다() {
            var state = Ok(HomeService.Place(Room, Specs, Owning("bed", "bed", "lamp"), "bed", 2, 2));

            Assert.AreEqual(HomeError.Overlap, Err(HomeService.Place(Room, Specs, state, "bed", 3, 3)));
            Assert.AreEqual(HomeError.Overlap, Err(HomeService.Place(Room, Specs, state, "lamp", 2, 2)));
            Ok(HomeService.Place(Room, Specs, state, "bed", 4, 2));    // 오른쪽에 맞닿음
            Ok(HomeService.Place(Room, Specs, state, "lamp", 2, 4));   // 아래에 맞닿음
        }

        [Test]
        public void 실패하면_상태는_그대로다() {
            var state = Owning("bed");

            HomeService.Place(Room, Specs, state, "bed", 9, 9);

            Assert.AreEqual(1, state.StockOf("bed"));
            Assert.IsEmpty(state.Placed);
        }

        [Test]
        public void 가구는_최대_개수까지만_놓는다() {
            var state = Owning("lamp", "lamp", "lamp", "lamp");
            for (int i = 0; i < Room.MaxFurniture; i++) {
                state = Ok(HomeService.Place(Room, Specs, state, "lamp", i, 0));
            }

            Assert.AreEqual(HomeError.TooMany, Err(HomeService.Place(Room, Specs, state, "lamp", 5, 5)));
        }

        [Test]
        public void 옮기면_자리가_바뀌고_자기_자리_위로는_옮길_수_있다() {
            var state = Ok(HomeService.Place(Room, Specs, Owning("bed"), "bed", 0, 0));

            var moved = Ok(HomeService.Move(Room, Specs, state, 0, 1, 0));   // 자기 칸과 겹치지만 자기 자신이다

            Assert.AreEqual(new PlacedFurniture("bed", 1, 0), moved.Placed.Single());
        }

        [Test]
        public void 옮길_때도_겹침과_경계와_없는_번호는_실패한다() {
            var state = Ok(HomeService.Place(Room, Specs, Owning("bed", "lamp"), "bed", 0, 0));
            state = Ok(HomeService.Place(Room, Specs, state, "lamp", 5, 5));

            Assert.AreEqual(HomeError.Overlap, Err(HomeService.Move(Room, Specs, state, 0, 5, 5)));
            Assert.AreEqual(HomeError.OutOfRoom, Err(HomeService.Move(Room, Specs, state, 0, 9, 0)));
            Assert.AreEqual(HomeError.NoSuchPlaced, Err(HomeService.Move(Room, Specs, state, 2, 0, 0)));
        }

        [Test]
        public void 치우면_내_가구로_돌아오고_다시_공짜로_놓는다() {
            var state = Ok(HomeService.Place(Room, Specs, Owning("bed"), "bed", 0, 0));

            var removed = Ok(HomeService.Remove(state, 0));

            Assert.IsEmpty(removed.Placed);
            Assert.AreEqual(1, removed.StockOf("bed"));
            Ok(HomeService.Place(Room, Specs, removed, "bed", 4, 4));
            Assert.AreEqual(HomeError.NoSuchPlaced, Err(HomeService.Remove(removed, 0)));
        }

        [Test]
        public void 칸으로_가구를_찾는다() {
            var state = Ok(HomeService.Place(Room, Specs, Owning("bed"), "bed", 3, 3));

            Assert.AreEqual(0, HomeService.IndexAt(Specs, state, 4, 4));
            Assert.AreEqual(-1, HomeService.IndexAt(Specs, state, 5, 4));
        }

        [Test]
        public void 보관함이_없으면_넣고_꺼낼_수_없다() {
            Assert.AreEqual(HomeError.NoChest, Err(HomeService.Store(Room, HomeState.Empty, 0, 3, 22)));
            Assert.AreEqual(HomeError.NoChest, Err(HomeService.Take(HomeState.Empty, 0, 22)));
        }

        private static HomeState WithChest() {
            return Ok(HomeService.Place(Room, Specs, Owning("chest"), "chest", 0, 0));
        }

        [Test]
        public void 넣고_꺼내면_개수가_맞다() {
            var state = Ok(HomeService.Store(Room, WithChest(), 1, 2, 22));
            state = Ok(HomeService.Store(Room, state, 1, 1, 22));

            Assert.AreEqual(2, state.StoredOf(1));

            state = Ok(HomeService.Take(state, 1, 22));

            Assert.AreEqual(1, state.StoredOf(1));
        }

        [Test]
        public void 가진_것이_없거나_번호가_틀리면_넣지_못한다() {
            Assert.AreEqual(HomeError.NothingToStore, Err(HomeService.Store(Room, WithChest(), 0, 0, 22)));
            Assert.AreEqual(HomeError.NothingToStore, Err(HomeService.Store(Room, WithChest(), 22, 5, 22)));
            Assert.AreEqual(HomeError.NothingToStore, Err(HomeService.Store(Room, WithChest(), -1, 5, 22)));
        }

        [Test]
        public void 창고가_가득_차면_넣지_못한다() {
            var state = WithChest();
            for (int i = 0; i < Room.StorageCapacity; i++) {
                state = Ok(HomeService.Store(Room, state, 0, 99, 22));
            }

            Assert.AreEqual(HomeError.StorageFull, Err(HomeService.Store(Room, state, 0, 99, 22)));
        }

        [Test]
        public void 없는_것은_꺼내지_못한다() {
            Assert.AreEqual(HomeError.NotStored, Err(HomeService.Take(WithChest(), 3, 22)));
        }

        [Test]
        public void 보관함을_치워도_창고_내용은_남는다() {
            var state = Ok(HomeService.Store(Room, WithChest(), 2, 1, 22));

            state = Ok(HomeService.Remove(state, 0));

            Assert.AreEqual(1, state.StoredOf(2));
            Assert.AreEqual(HomeError.NoChest, Err(HomeService.Take(state, 2, 22)));
        }

        [Test]
        public void 불러온_값은_고른다_모르는_가구_방_밖_겹침_초과분은_내_가구로() {
            var placed = new[] {
                new PlacedFurniture("bed", 0, 0),
                new PlacedFurniture("bed", 1, 1),     // 겹침
                new PlacedFurniture("lamp", 20, 0),   // 방 밖
                new PlacedFurniture("piano", 3, 3)    // 모르는 가구
            };
            var stock = new[] { new FurnitureStock("lamp", 2), new FurnitureStock("piano", 5), new FurnitureStock("bed", -3) };

            var state = HomeService.Sanitize(Room, Specs, placed, stock, new[] { 3, -2, 9 }, 22);

            Assert.AreEqual(1, state.Placed.Count);
            Assert.AreEqual(1, state.StockOf("bed"));
            Assert.AreEqual(3, state.StockOf("lamp"));
            Assert.AreEqual(0, state.StockOf("piano"));
            Assert.AreEqual(22, state.Storage.Count);
            Assert.AreEqual(3, state.StoredOf(0));
            Assert.AreEqual(0, state.StoredOf(1));
            Assert.AreEqual(2, state.StoredOf(2));   // 용량 5 까지만
        }

        [Test]
        public void 빈_저장값은_빈_방이다() {
            var state = HomeService.Sanitize(Room, Specs, null, null, null, 22);

            Assert.IsEmpty(state.Placed);
            Assert.IsEmpty(state.Stock);
            Assert.AreEqual(0, state.StoredTotal);
        }

        [Test]
        public void 데이터에는_가구_24종_만드는_12종과_선물_12종과_10x8_방이_있다() {
            var config = TestConfig.Load();

            Assert.AreEqual(24, config.Furniture.Count);
            Assert.AreEqual(10, config.Home.Width);
            Assert.AreEqual(8, config.Home.Height);
            Assert.AreEqual(40, config.Home.MaxFurniture);
            Assert.IsNotNull(HomeService.Find(config.Furniture, FurnitureIds.Chest));
            foreach (var f in config.Furniture) {
                Assert.LessOrEqual(f.Width, config.Home.Width);
                Assert.LessOrEqual(f.Height, config.Home.Height);
                if (!f.IsGift) {
                    Assert.IsNotEmpty(f.Cost, f.Id + " 만드는 값이 없다");
                }
            }
            Assert.AreEqual(24, config.Furniture.Select(f => f.Id).Distinct().Count());
        }
    }
}
