using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.UI;
using NUnit.Framework;

namespace Erth.Tests.UI {
    public class CodexCardsTests {
        [Test]
        public void 수집_도감은_작물_요리_물고기_행사_기념_26칸이다() {
            var cards = CodexCards.Collection(0, 0);

            Assert.AreEqual(LivingService.CollectionSize + 4, cards.Count);
        }

        [Test]
        public void 아무것도_얻지_않으면_모든_칸이_실루엣이고_단서가_한_줄_있다() {
            var cards = CodexCards.Collection(0, 0);

            foreach (var card in cards) {
                Assert.IsFalse(card.IsFound, card.Title);
                Assert.IsNotEmpty(card.Line, card.Title);
                StringAssert.DoesNotContain("?", card.Title + card.Line);
            }
        }

        [Test]
        public void 딸기를_얻으면_딸기_칸만_이름이_보인다() {
            var cards = CodexCards.Collection(1 << (int)ItemId.Strawberry, 0);

            var found = cards.Where(c => c.IsFound).ToList();
            Assert.AreEqual(1, found.Count);
            Assert.AreEqual(LifeService.NameOf(ItemId.Strawberry), found[0].Title);
            Assert.AreEqual(ItemId.Strawberry, found[0].Item);
        }

        [Test]
        public void 행사_기념은_계절_비트로_얻은_칸이_정해진다() {
            var cards = CodexCards.Collection(0, 1 << 2);

            var keepsakes = cards.Where(c => c.Item == null).ToList();
            Assert.AreEqual(4, keepsakes.Count);
            Assert.AreEqual(new[] { false, false, true, false }, keepsakes.Select(c => c.IsFound).ToArray());
            Assert.AreEqual(SeasonEventService.KeepsakeName(2), keepsakes[2].Title);
        }

        [Test]
        public void 모두_얻으면_전부_이름이_보인다() {
            var cards = CodexCards.Collection(int.MaxValue, 0xF);

            Assert.IsTrue(cards.All(c => c.IsFound));
        }

        [Test]
        public void 물고기_단서에는_계절과_낮_밤이_들어_있다() {
            var cards = CodexCards.Collection(0, 0);

            var night = cards.First(c => c.Item == LivingService.FishOf(0, true));
            StringAssert.Contains("밤", night.Line);
            StringAssert.Contains("봄", night.Line);
        }

        [Test]
        public void 조작_카드는_키와_한_줄_설명을_가진다() {
            var cards = CodexCards.Controls(false);

            Assert.GreaterOrEqual(cards.Count, 8);
            foreach (var card in cards) {
                Assert.IsNotEmpty(card.Key);
                Assert.IsNotEmpty(card.Line);
            }
        }
    
        [Test]
        public void 바다_물고기_칸은_바다가_단서다() {
            var cards = CodexCards.Collection(0, 0);
            var sea = cards.First(c => c.Item == ItemId.Seafish);
            StringAssert.Contains("바다", sea.Line);
        }
    }
}
