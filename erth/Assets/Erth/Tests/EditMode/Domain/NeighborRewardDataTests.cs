using System.Linq;
using Erth.Art;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    /// <summary>주민 12명과 전용 가구 12종의 데이터 (명세 add-neighbor-rewards).</summary>
    public sealed class NeighborRewardDataTests {
        private static readonly GameConfig Config = TestConfig.Load();

        [Test]
        public void 주민은_열두_명이고_권마다_조금씩_있다() {
            Assert.AreEqual(12, Config.Neighbors.Count);
            var sora = Config.Neighbors.First(n => n.Id == "sora");
            Assert.AreEqual("소라", sora.Name);
            Assert.AreEqual(ItemId.Sweetfish, sora.Likes);
            Assert.IsNotEmpty(sora.News);
        }

        [Test]
        public void 나중에_오는_주민은_하는_일이_있고_처음부터_있던_주민은_비어_있다() {
            foreach (var id in new[] { "sue", "sora", "dori", "mori", "ruru", "con", "pipi", "dudu", "byeol" }) {
                Assert.IsNotEmpty(Config.Neighbors.First(n => n.Id == id).Role, id);
            }
            foreach (var id in new[] { "grandma", "bori", "momo" }) {
                Assert.IsEmpty(Config.Neighbors.First(n => n.Id == id).Role, id);
            }
            Assert.AreEqual("씨앗 · 가구 사기", Config.Neighbors.First(n => n.Id == "dori").Perk);
        }

        [Test]
        public void 주민마다_전용_가구가_정확히_하나_있고_만들_값이_없다() {
            foreach (var n in Config.Neighbors) {
                var gifts = Config.Furniture.Where(f => f.GiftOf == n.Id).ToList();
                Assert.AreEqual(1, gifts.Count, n.Id);
                Assert.IsEmpty(gifts[0].Cost, n.Id + " 만들 값");
            }
        }

        [Test]
        public void 전용_가구가_아닌_가구는_열두_종이고_만들_값이_있다() {
            var craftable = Config.Furniture.Where(f => f.GiftOf == null).ToList();
            Assert.AreEqual(12, craftable.Count);
            Assert.IsTrue(craftable.All(f => f.Cost.Count > 0));
        }

        [Test]
        public void 전용_가구는_그림이_있다() {
            foreach (var f in Config.Furniture.Where(f => f.GiftOf != null)) {
                Assert.IsTrue(FurnitureArt.Has(f.Id), f.Id);
            }
        }

        [Test]
        public void 소라는_바다_땅_위에서_만난다() {
            var sea = Config.Regions.Find("sea");
            var spot = sea.Npcs.Single(n => n.Id == "sora");
            Assert.IsNull(spot.HomeAt, "바다에서만 만난다");
            Assert.IsTrue(sea.Land.Any(r => spot.At.X >= r.X0 && spot.At.X < r.X1 && spot.At.Y >= r.Y0 && spot.At.Y < r.Y1));
        }
    }
}
