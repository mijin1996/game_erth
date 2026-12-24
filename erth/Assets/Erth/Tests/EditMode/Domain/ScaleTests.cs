using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    public sealed class ScaleTests {
        private static readonly ScaleSpec Spec = TestConfig.Load().Scale;
        private const int Days = 30;

        [Test]
        public void 데이터에_세_비율이_있다() {
            Assert.AreEqual(150, Spec.HighPercent);
            Assert.AreEqual(100, Spec.MidPercent);
            Assert.AreEqual(70, Spec.LowPercent);
        }

        [Test]
        public void 하루에_비싼_갈래_하나_보통_하나_싼_갈래_하나다() {
            for (int day = 1; day <= Days; day++) {
                var p = ScaleService.PercentsOf(day, Spec);
                CollectionAssert.AreEquivalent(new[] { 150, 100, 70 }, p, $"{day}일차");
            }
        }

        [Test]
        public void 어제와_같은_짝이_이어지지_않는다() {
            for (int day = 1; day < Days; day++) {
                CollectionAssert.AreNotEqual(ScaleService.PercentsOf(day, Spec), ScaleService.PercentsOf(day + 1, Spec), $"{day}일차");
            }
        }

        [Test]
        public void 엿새_동안_모든_갈래가_같은_횟수로_비싸다() {
            for (int start = 1; start <= 12; start++) {
                var high = Enumerable.Range(start, 6).Select(d => ScaleService.HighKind(d, Spec)).ToList();
                foreach (ScaleKind kind in System.Enum.GetValues(typeof(ScaleKind))) {
                    Assert.AreEqual(2, high.Count(k => k == kind), $"{start}일차부터 {kind}");
                }
            }
        }

        [Test]
        public void 값은_일차만으로_정해진다() {
            CollectionAssert.AreEqual(ScaleService.PercentsOf(17, Spec), ScaleService.PercentsOf(17, Spec));
        }

        [Test]
        public void 품목은_작물_요리_물고기로_나뉜다() {
            Assert.AreEqual(ScaleKind.Crop, ScaleService.KindOf(ItemId.Strawberry));
            Assert.AreEqual(ScaleKind.Crop, ScaleService.KindOf(ItemId.FrostRadish));
            Assert.AreEqual(ScaleKind.Dish, ScaleService.KindOf(ItemId.Jam));
            Assert.AreEqual(ScaleKind.Dish, ScaleService.KindOf(ItemId.Pie));
            Assert.AreEqual(ScaleKind.Fish, ScaleService.KindOf(ItemId.Minnow));
            Assert.AreEqual(ScaleKind.Fish, ScaleService.KindOf(ItemId.Cherrysalmon));
        }

        [Test]
        public void 비싼_날_20골드_요리는_30골드다() {
            int day = Enumerable.Range(1, 6).First(d => ScaleService.HighKind(d, Spec) == ScaleKind.Dish);

            Assert.AreEqual(30, ScaleService.Price(20, ItemId.Soup, day, Spec));
            Assert.AreEqual(150, ScaleService.PercentOf(ItemId.Soup, day, Spec));
        }

        [Test]
        public void 싼_날은_깎이고_최소_1골드다() {
            int day = Enumerable.Range(1, 6).First(d => ScaleService.PercentsOf(d, Spec)[(int)ScaleKind.Crop] == 70);

            Assert.AreEqual(14, ScaleService.Price(20, ItemId.Strawberry, day, Spec));
            Assert.AreEqual(1, ScaleService.Price(1, ItemId.Strawberry, day, Spec));
            Assert.AreEqual(0, ScaleService.Price(0, ItemId.Strawberry, day, Spec));
        }

        [Test]
        public void 시세가_없는_일차는_늘_백_퍼센트다() {
            Assert.AreEqual(100, ScaleService.PercentOf(ItemId.Jam, 0, Spec));
            Assert.AreEqual(20, ScaleService.Price(20, ItemId.Jam, 0, Spec));
        }

        [Test]
        public void 안내_글에_오늘과_내일이_나온다() {
            int day = Enumerable.Range(1, 6).First(d => ScaleService.HighKind(d, Spec) == ScaleKind.Dish);

            string text = ScaleService.Summary(day, Spec);

            StringAssert.Contains("오늘 저울", text);
            StringAssert.Contains("요리 비싸요", text);
            StringAssert.Contains("내일", text);
            Assert.AreEqual(ScaleService.Summary(day, Spec), text);
        }

        [Test]
        public void 같은_갈래도_비싸요_보통이에요_싸요로_읽는다() {
            Assert.AreEqual("비싸요", ScaleService.Word(150, Spec));
            Assert.AreEqual("보통이에요", ScaleService.Word(100, Spec));
            Assert.AreEqual("싸요", ScaleService.Word(70, Spec));
        }
    }
}
