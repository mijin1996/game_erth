using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests.Domain {
    public class WardrobeTests {
        [Test]
        public void 기본_모습은_처음부터_가지고_있다() {
            var owned = OwnedLooks.Default;

            foreach (LookPart part in System.Enum.GetValues(typeof(LookPart))) {
                Assert.IsTrue(owned.Has(part, 0), part.ToString());
                Assert.IsFalse(owned.Has(part, 1), part + " 1");
            }
        }

        [Test]
        public void 산_것을_더해도_원본은_그대로다() {
            var owned = OwnedLooks.Default;

            var more = owned.With(LookPart.Hat, 3);

            Assert.IsTrue(more.Has(LookPart.Hat, 3));
            Assert.IsFalse(owned.Has(LookPart.Hat, 3));
        }

        [Test]
        public void 입고_있는_모습은_모두_가진_것으로_친다() {
            var look = Look.Default.With(LookPart.Eyes, 2).With(LookPart.Top, 1);

            var owned = OwnedLooks.Default.WithLook(look);

            Assert.IsTrue(owned.Has(LookPart.Eyes, 2));
            Assert.IsTrue(owned.Has(LookPart.Top, 1));
        }

        [Test]
        public void 배열로_저장하고_불러와도_같다() {
            var owned = OwnedLooks.Default.With(LookPart.Skin, 2).With(LookPart.Accessory, 3);

            var back = OwnedLooks.FromArray(owned.ToArray());

            Assert.IsTrue(back.Has(LookPart.Skin, 2));
            Assert.IsTrue(back.Has(LookPart.Accessory, 3));
            Assert.IsFalse(back.Has(LookPart.Skin, 1));
        }

        [Test]
        public void 저장이_비었거나_잘못되면_기본만_가진다() {
            Assert.IsFalse(OwnedLooks.FromArray(null).Has(LookPart.Hat, 1));
            Assert.IsTrue(OwnedLooks.FromArray(new long[] { 1, 2 }).Has(LookPart.Hat, 0));
        }

        [TestCase(LookPart.Skin, 20, 1)]
        [TestCase(LookPart.HairColor, 15, 1)]
        [TestCase(LookPart.TopColor, 10, 1)]
        [TestCase(LookPart.Eyes, 20, 1)]
        [TestCase(LookPart.Hair, 30, 2)]
        [TestCase(LookPart.Top, 40, 2)]
        [TestCase(LookPart.Bottom, 40, 2)]
        [TestCase(LookPart.Hat, 60, 3)]
        [TestCase(LookPart.Accessory, 50, 3)]
        public void 값과_상점_레벨은_표대로다(LookPart part, int price, int level) {
            Assert.AreEqual(price, WardrobeService.PriceOf(part));
            Assert.AreEqual(level, WardrobeService.ShopLevelOf(part));
        }

        [Test]
        public void 골드와_레벨이_되면_살_수_있다() {
            var r = WardrobeService.Check(LookPart.Eyes, 1, OwnedLooks.Default, gold: 20, shopLevel: 1);

            Assert.IsTrue(r.IsSuccess);
            Assert.AreEqual(20, ((Erth.Domain.Common.Result<int, WardrobeError>.Success)r).Data);
        }

        [Test]
        public void 골드가_모자라면_못_산다() {
            var r = WardrobeService.Check(LookPart.Eyes, 1, OwnedLooks.Default, gold: 19, shopLevel: 1);

            Assert.AreEqual(WardrobeError.NotEnoughGold, ((Erth.Domain.Common.Result<int, WardrobeError>.Failure)r).Error);
        }

        [Test]
        public void 상점_레벨이_모자라면_못_산다() {
            var r = WardrobeService.Check(LookPart.Hat, 1, OwnedLooks.Default, gold: 999, shopLevel: 2);

            Assert.AreEqual(WardrobeError.ShopLevelTooLow, ((Erth.Domain.Common.Result<int, WardrobeError>.Failure)r).Error);
        }

        [Test]
        public void 이미_가진_것은_다시_사지_않는다() {
            var owned = OwnedLooks.Default.With(LookPart.Eyes, 1);

            var r = WardrobeService.Check(LookPart.Eyes, 1, owned, gold: 999, shopLevel: 3);

            Assert.AreEqual(WardrobeError.AlreadyOwned, ((Erth.Domain.Common.Result<int, WardrobeError>.Failure)r).Error);
        }

        [Test]
        public void 없는_번호는_살_수_없다() {
            var r = WardrobeService.Check(LookPart.Hat, -1, OwnedLooks.Default, gold: 999, shopLevel: 3);

            Assert.AreEqual(WardrobeError.NoSuchItem, ((Erth.Domain.Common.Result<int, WardrobeError>.Failure)r).Error);
        }
    }
}
