using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;
using Erth.UI;
using NUnit.Framework;

namespace Erth.Tests.UI {
    public class BuildShopInfoTests {
        private static readonly IReadOnlyList<BuildingSpec> All = TestConfig.Load().Buildings;

        private static BuildingSpec Spec(string id) => All.First(b => b.Id == id);

        private static System.Func<string, int> Have(int wood, int stone, int gold) {
            return res => res == "wood" ? wood : res == "stone" ? stone : gold;
        }

        // ---------- 카드
        [Test]
        public void 카드는_이름과_필요한_재료를_보이고_모자란_재료만_표시된다() {
            var card = BuildShopInfo.Card(Spec("smith"), 0, Have(12, 5, 20));   // 대장간: 나무 4 · 돌 8 · 금 10

            Assert.AreEqual("대장간", card.Name);
            CollectionAssert.AreEqual(new[] { "wood", "stone", "gold" }, card.Costs.Select(c => c.Res).ToArray());
            CollectionAssert.AreEqual(new[] { 4, 8, 10 }, card.Costs.Select(c => c.Need).ToArray());
            CollectionAssert.AreEqual(new[] { true, false, true }, card.Costs.Select(c => c.IsEnough).ToArray());
            Assert.IsTrue(card.IsShort, "모자라는 카드는 그림을 흐리게");
            Assert.IsFalse(card.IsMax);
        }

        [Test]
        public void 재료가_충분하면_카드는_모자람이_아니다() {
            var card = BuildShopInfo.Card(Spec("house"), 0, Have(6, 0, 0));

            Assert.IsFalse(card.IsShort);
            Assert.AreEqual(1, card.Costs.Length);
        }

        [Test]
        public void 딱_필요한_만큼_가졌으면_충분하다_하나_모자라면_모자람이다() {
            Assert.IsFalse(BuildShopInfo.Card(Spec("house"), 0, Have(6, 0, 0)).IsShort);
            Assert.IsTrue(BuildShopInfo.Card(Spec("house"), 0, Have(5, 0, 0)).IsShort);
            Assert.IsTrue(BuildShopInfo.Card(Spec("house"), 0, Have(0, 0, 0)).IsShort, "하나도 없을 때");
        }

        [Test]
        public void 이미_지은_건물의_카드는_한_단계_올리는_값을_보인다() {
            var card = BuildShopInfo.Card(Spec("house"), 1, Have(99, 0, 0));

            Assert.AreEqual(12, card.Costs[0].Need, "집 기본 6 × (단계 1 + 1)");
        }

        [Test]
        public void 최대_단계_카드는_재료_없이_최대로_표시된다() {
            var spec = Spec("house");
            var card = BuildShopInfo.Card(spec, spec.MaxLevel, Have(0, 0, 0));

            Assert.IsTrue(card.IsMax);
            Assert.AreEqual(0, card.Costs.Length);
            Assert.IsFalse(card.IsShort, "최대 단계는 재료 탓이 아니다");
        }

        [Test]
        public void 꾸미기_건물은_몇_개를_놓았든_늘_같은_값이고_최대_단계가_없다() {
            var spec = Spec("flower");
            var card = BuildShopInfo.Card(spec, 1, Have(0, 0, 0));   // 꾸미기는 레벨 대신 개수 — 레벨 값이 와도 배수가 붙지 않는다

            Assert.IsFalse(card.IsMax);
            Assert.AreEqual(spec.BaseCost[0].Amount, card.Costs[0].Need);
        }

        // ---------- 자세한 내용 · 짓기 버튼 글
        [Test]
        public void 재료가_충분하면_짓기_버튼이_눌린다() {
            var d = BuildShopInfo.Detail(Spec("smith"), 0, 0, Have(12, 8, 20));

            Assert.AreEqual("짓기", d.ButtonText);
            Assert.IsTrue(d.CanBuild);
            Assert.IsFalse(d.IsUpgrade);
            Assert.IsTrue(d.Rows.All(r => r.IsEnough));
        }

        [Test]
        public void 돌이_모자라면_이유를_버튼에_적는다() {
            var d = BuildShopInfo.Detail(Spec("smith"), 0, 0, Have(12, 5, 20));

            Assert.AreEqual("돌이 3개 모자라요", d.ButtonText);
            Assert.IsFalse(d.CanBuild);
        }

        [Test]
        public void 이유_글은_받침에_맞게_이_가를_고른다() {
            Assert.AreEqual("나무가 6개 모자라요", BuildShopInfo.Detail(Spec("house"), 0, 0, Have(0, 0, 0)).ButtonText);
            Assert.AreEqual("돌이 2개 모자라요", BuildShopInfo.Detail(Spec("lamp"), 0, 0, Have(0, 0, 0)).ButtonText);
            Assert.AreEqual("금이 12개 모자라요", BuildShopInfo.Detail(Spec("spring"), 0, 0, Have(0, 6, 0)).ButtonText);
        }

        [Test]
        public void 모자란_재료가_여럿이면_모두_적는다() {
            var d = BuildShopInfo.Detail(Spec("smith"), 0, 0, Have(12, 5, 8));

            Assert.AreEqual("돌 3개 · 금 2개 모자라요", d.ButtonText);
        }

        [Test]
        public void 재료_줄은_가진_수와_필요_수와_충분_여부를_준다() {
            var d = BuildShopInfo.Detail(Spec("smith"), 0, 0, Have(12, 5, 20));

            Assert.AreEqual(3, d.Rows.Length);
            Assert.AreEqual(("나무", 12, 4, true), (d.Rows[0].Name, d.Rows[0].Have, d.Rows[0].Need, d.Rows[0].IsEnough));
            Assert.AreEqual(("돌", 5, 8, false), (d.Rows[1].Name, d.Rows[1].Have, d.Rows[1].Need, d.Rows[1].IsEnough));
            Assert.AreEqual(("금", 20, 10, true), (d.Rows[2].Name, d.Rows[2].Have, d.Rows[2].Need, d.Rows[2].IsEnough));
        }

        [Test]
        public void 이미_지은_건물은_강화_버튼과_다음_단계_값을_보인다() {
            var d = BuildShopInfo.Detail(Spec("house"), 1, 0, Have(12, 0, 0));

            Assert.AreEqual("강화", d.ButtonText);
            Assert.IsTrue(d.IsUpgrade);
            Assert.AreEqual(12, d.Rows[0].Need);
            var lacking = BuildShopInfo.Detail(Spec("house"), 1, 0, Have(10, 0, 0));
            Assert.AreEqual("나무가 2개 모자라요", lacking.ButtonText, "강화도 모자라면 이유");
        }

        [Test]
        public void 최대_단계면_회색_최대_단계예요다() {
            var spec = Spec("smith");
            var d = BuildShopInfo.Detail(spec, spec.MaxLevel, 0, Have(99, 99, 99));

            Assert.AreEqual("최대 단계예요", d.ButtonText);
            Assert.IsFalse(d.CanBuild);
            Assert.AreEqual(0, d.Rows.Length);
            Assert.AreEqual(spec.MaxLevel, d.DotsFilled);
        }

        [Test]
        public void 단계_점은_최대_단계까지_그리고_지은_만큼_채운다() {
            var none = BuildShopInfo.Detail(Spec("smith"), 0, 0, Have(0, 0, 0));
            var two = BuildShopInfo.Detail(Spec("smith"), 2, 0, Have(0, 0, 0));

            Assert.AreEqual((3, 0), (none.DotsTotal, none.DotsFilled));
            Assert.AreEqual((3, 2), (two.DotsTotal, two.DotsFilled));
        }

        [Test]
        public void 꾸미기와_이웃집은_단계_점_대신_놓은_개수를_보인다() {
            var d = BuildShopInfo.Detail(Spec("flower"), 0, 2, Have(9, 9, 9));

            Assert.AreEqual(0, d.DotsTotal);
            Assert.AreEqual("놓은 것 2개", d.Stage);
            Assert.AreEqual("짓기", d.ButtonText, "꾸미기는 여러 개 지을 수 있어 늘 짓기");
            Assert.AreEqual("", BuildShopInfo.Detail(Spec("flower"), 0, 0, Have(9, 9, 9)).Stage);
        }

        // ---------- 효과 글
        [Test]
        public void 모든_건물에_쉬운_말_효과_두_줄이_있다() {
            foreach (var spec in All) {
                var (one, two) = BuildShopInfo.Effect(spec);
                Assert.IsNotEmpty(one, spec.Id);
                Assert.IsNotEmpty(two, spec.Id);
                foreach (var line in new[] { one, two }) {
                    StringAssert.DoesNotContain("/Lv", line, spec.Id + " — 어려운 표기");
                    StringAssert.DoesNotContain("+", line, spec.Id);
                }
            }
        }

        [Test]
        public void 대장간_효과_글은_시안과_같다() {
            var (one, two) = BuildShopInfo.Effect(Spec("smith"));

            Assert.AreEqual("무기를 단련해서 공격력이 올라요.", one);
            Assert.AreEqual("더 높은 단계로 올리면 더 세져요.", two);
        }

        [Test]
        public void 정해_둔_문장이_없는_새_건물은_데이터_설명을_쓴다() {
            var unknown = Spec("house") with { Id = "tent", Desc = "쉬는 곳" };

            Assert.AreEqual("쉬는 곳", BuildShopInfo.Effect(unknown).one);
        }
    }
}
