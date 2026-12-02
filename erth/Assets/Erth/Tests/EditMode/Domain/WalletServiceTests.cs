using NUnit.Framework;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Tests.Domain {
    public class WalletServiceTests {
        private static Cost[] Costs(params (string res, int amount)[] parts) {
            var list = new Cost[parts.Length];
            for (int i = 0; i < parts.Length; i++) {
                list[i] = new Cost(parts[i].res, parts[i].amount);
            }
            return list;
        }

        [Test]
        public void AddAndGet() {
            var w = new WalletService();
            w.Add("wood", 5);
            w.Add("gold", 2);
            Assert.AreEqual(5, w.Get("wood"));
            Assert.AreEqual(0, w.Get("stone"));
            Assert.AreEqual(2, w.Get("gold"));
        }

        [Test]
        public void SpendUsesMultiplierAndReportsShortage() {
            // Arrange
            var w = new WalletService();
            w.Add("wood", 12);
            var cost = Costs(("wood", 6));
            // Act + Assert
            Assert.IsTrue(w.CanAfford(cost, 2));
            Assert.IsFalse(w.CanAfford(cost, 3));
            Assert.IsInstanceOf<Result<Unit, WalletError>.Success>(w.Spend(cost, 2));
            Assert.AreEqual(0, w.Get("wood"));
            var fail = w.Spend(cost, 1);
            Assert.AreEqual(WalletError.NotEnough, ((Result<Unit, WalletError>.Failure)fail).Error);
        }

        [Test]
        public void NeverGoesNegative() {
            var w = new WalletService();
            w.Add("gold", 3);
            w.Add("gold", -10);
            Assert.AreEqual(0, w.Get("gold"));
        }

        [Test]
        public void LoseFractionFloorsAndReturnsLoss() {
            var w = new WalletService();
            w.Add("gold", 19);
            Assert.AreEqual(1, w.LoseFraction("gold", 0.1f));
            Assert.AreEqual(18, w.Get("gold"));
        }

        [Test]
        public void UnknownResourceIsIgnoredAndChangedFires() {
            var w = new WalletService();
            int changes = 0;
            w.Changed += () => changes++;
            w.Add("mana", 3);
            w.Add("wood", 1);
            Assert.AreEqual(0, w.Get("mana"));
            Assert.AreEqual(1, changes);
        }
    }
}
