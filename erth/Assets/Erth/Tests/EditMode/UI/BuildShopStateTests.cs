using System.Linq;
using Erth.UI;
using NUnit.Framework;

namespace Erth.Tests.UI {
    public class BuildShopStateTests {
        private static readonly Erth.Domain.Model.BuildingSpec[] All = TestConfig.Load().Buildings.ToArray();

        private static string[] Ids(ShopTab tab) {
            return BuildShopTabs.BuildingsOf(tab, All).Select(b => b.Id).ToArray();
        }

        // ---------- 분류
        [Test]
        public void 분류_탭은_살림_생산_방어마법_꾸미기_네_개다() {
            Assert.AreEqual(new[] { "살림", "생산", "방어·마법", "꾸미기" }, BuildShopTabs.Names);
            Assert.AreEqual(BuildShopTabs.Count, BuildShopTabs.Names.Length);
        }

        [Test]
        public void 분류별_건물은_정해진_순서로_올라온다() {
            Assert.AreEqual(new[] { "house", "shop", "smith", "neighborhouse" }, Ids(ShopTab.Living));
            Assert.AreEqual(new[] { "mill", "quarry" }, Ids(ShopTab.Produce));
            Assert.AreEqual(new[] { "tower", "spring", "library" }, Ids(ShopTab.Defense));
            Assert.AreEqual(new[] { "fountain", "flower", "lamp", "flag", "fence", "field" }, Ids(ShopTab.Decor));
        }

        [Test]
        public void 데이터의_건물_열다섯_종이_네_분류에_빠짐없이_한_번씩_들어간다() {
            var listed = Enumerable.Range(0, BuildShopTabs.Count).SelectMany(t => Ids((ShopTab)t)).ToList();
            Assert.AreEqual(All.Length, listed.Count);
            CollectionAssert.AreEquivalent(All.Select(b => b.Id), listed);
        }

        [Test]
        public void 분류에_없는_새_건물은_꾸미기_끝에_붙어_사라지지_않는다() {
            var extra = All.Concat(new[] { All[0] with { Id = "tent", Name = "천막" } }).ToArray();

            Assert.AreEqual(ShopTab.Decor, BuildShopTabs.Of("tent"));
            Assert.AreEqual("tent", BuildShopTabs.BuildingsOf(ShopTab.Decor, extra).Last().Id);
            Assert.AreEqual(4, BuildShopTabs.BuildingsOf(ShopTab.Living, extra).Count, "다른 분류는 그대로");
        }

        [Test]
        public void 데이터에_없는_건물은_건너뛴다() {
            var few = All.Where(b => b.Id != "smith").ToArray();

            Assert.AreEqual(new[] { "house", "shop", "neighborhouse" }, BuildShopTabs.BuildingsOf(ShopTab.Living, few).Select(b => b.Id).ToArray());
        }

        [Test]
        public void 탭_이동은_양_끝이_반대편으로_이어진다() {
            Assert.AreEqual(ShopTab.Produce, BuildShopTabs.Step(ShopTab.Living, 1));
            Assert.AreEqual(ShopTab.Decor, BuildShopTabs.Step(ShopTab.Living, -1));
            Assert.AreEqual(ShopTab.Living, BuildShopTabs.Step(ShopTab.Decor, 1));
        }

        // ---------- 카드 고르기 · 쪽
        [Test]
        public void 탭을_바꾸면_첫_카드가_골라진다() {
            var state = new BuildShopState();
            state.Select(2, 4);

            state.SelectTab(ShopTab.Defense);

            Assert.AreEqual(ShopTab.Defense, state.Tab);
            Assert.AreEqual(0, state.Index);
        }

        [Test]
        public void 방향키는_두_열_격자에서_카드를_옮기고_없는_칸이나_줄_끝에서는_멈춘다() {
            var state = new BuildShopState();

            state.Move(1, 0, 4);
            Assert.AreEqual(1, state.Index);
            state.Move(1, 0, 4);
            Assert.AreEqual(1, state.Index, "오른쪽 끝에서 다음 줄로 넘어가지 않는다");
            state.Move(0, 1, 4);
            Assert.AreEqual(3, state.Index);
            state.Move(0, 1, 4);
            Assert.AreEqual(3, state.Index, "맨 아래에서 멈춘다");
            state.Move(-1, 0, 4);
            Assert.AreEqual(2, state.Index);
            state.Move(-1, 0, 4);
            Assert.AreEqual(2, state.Index, "왼쪽 끝에서 윗줄로 넘어가지 않는다");
            state.Move(0, -1, 4);
            Assert.AreEqual(0, state.Index);
        }

        [Test]
        public void 카드가_세_장이면_없는_네번째_칸으로는_가지_않는다() {
            var state = new BuildShopState();
            state.Select(1, 3);

            state.Move(0, 1, 3);

            Assert.AreEqual(1, state.Index);
        }

        [Test]
        public void 카드_여섯_장은_두_쪽이고_쪽을_넘기면_그_쪽_첫_카드가_골라진다() {
            Assert.AreEqual(2, BuildShopState.PageCount(6));
            Assert.AreEqual(1, BuildShopState.PageCount(4));
            Assert.AreEqual(1, BuildShopState.PageCount(0), "빈 분류도 한 쪽");
            var state = new BuildShopState();

            state.Turn(1, 6);

            Assert.AreEqual(1, state.Page);
            Assert.AreEqual(4, state.Index);
            state.Turn(1, 6);
            Assert.AreEqual(4, state.Index, "끝을 넘어가지 않는다");
            state.Turn(-1, 6);
            Assert.AreEqual(0, state.Page);
            Assert.AreEqual(0, state.Index);
        }

        [Test]
        public void 아래_방향키로_쪽_끝을_넘어가면_다음_쪽으로_따라간다() {
            var state = new BuildShopState();
            state.Select(2, 6);

            state.Move(0, 1, 6);

            Assert.AreEqual(4, state.Index);
            Assert.AreEqual(1, state.Page);
        }
    }
}
