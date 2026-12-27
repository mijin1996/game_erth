using System.Linq;
using Erth.Data.Dto;
using Erth.Data.Mapper;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests {
    public sealed class HomeSaveTests {
        private static readonly GameConfig Config = TestConfig.Load();

        private static SaveState Empty() {
            return new SaveDto { version = 2 }.ToModel();
        }

        [Test]
        public void 칸이_없는_옛_저장은_빈_방이다() {
            var state = Empty();

            Assert.IsEmpty(state.Home.Placed);
            Assert.IsEmpty(state.Home.Stock);
            Assert.AreEqual(0, state.Home.StoredTotal);
        }

        [Test]
        public void 놓은_가구와_내_가구와_창고가_저장_뒤_그대로_돌아온다() {
            var home = new HomeState(
                new[] { new PlacedFurniture("bed", 2, 3), new PlacedFurniture("chest", 0, 0) },
                new[] { new FurnitureStock("lamp", 2) },
                new[] { 0, 4, 0, 1 });
            var save = Empty() with { Home = home };

            var json = JsonUtility.ToJson(save.ToDto());
            var back = JsonUtility.FromJson<SaveDto>(json).ToModel();

            CollectionAssert.AreEqual(home.Placed, back.Home.Placed.ToArray());
            Assert.AreEqual(2, back.Home.StockOf("lamp"));
            Assert.AreEqual(4, back.Home.StoredOf(1));
            Assert.AreEqual(1, back.Home.StoredOf(3));
        }

        [Test]
        public void 방_밖이거나_겹치는_저장값은_고르면_내_가구로_돌아온다() {
            var dto = new SaveDto {
                homeFurnitureId = new[] { "bed", "bed" },
                homeFurnitureX = new[] { 0, 0 },
                homeFurnitureY = new[] { 0, 99 }
            };

            var raw = dto.ToModel().Home;
            var state = HomeService.Sanitize(Config.Home, Config.Furniture, raw.Placed, raw.Stock, raw.Storage, 22);

            Assert.AreEqual(1, state.Placed.Count);
            Assert.AreEqual(1, state.StockOf("bed"));
        }

        [Test]
        public void 길이가_안_맞는_배열도_읽힌다() {
            var dto = new SaveDto { homeFurnitureId = new[] { "bed", "lamp" }, homeFurnitureX = new[] { 1, 2 }, homeFurnitureY = new[] { 1 }, homeStockId = new[] { "bed" } };

            var state = dto.ToModel().Home;

            Assert.AreEqual(1, state.Placed.Count);
            Assert.IsEmpty(state.Stock);
        }
    }
}
