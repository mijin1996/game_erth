using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.UI;
using NUnit.Framework;

namespace Erth.Tests.UI {
    public class BuildInfoTests {
        private static BuildingSpec Spec(int max = 3, BuildingEffect effect = BuildingEffect.MaxHp) {
            return new BuildingSpec("saw", "제재소", 2, new List<Cost> { new Cost("wood", 5), new Cost("stone", 5) }, max, effect, "", 1f, 0f, 0f, 0, "벨 때 나무를 더 얻어요");
        }

        private static System.Func<string, int> Have(int wood, int stone) => r => r == "wood" ? wood : r == "stone" ? stone : 0;

        [Test]
        public void 재료가_충분하면_지을_수_있고_빨간_글자가_없다() {
            var info = BuildInfo.Of(Spec(), 0, 0, Have(5, 5));

            Assert.AreEqual("제재소", info.Name);
            Assert.AreEqual("벨 때 나무를 더 얻어요", info.Desc);
            Assert.AreEqual("나무 5 · 돌 5", info.Cost);
            Assert.AreEqual("지을 수 있어요", info.Status);
            Assert.AreEqual("짓기", info.Action);
            Assert.IsTrue(info.CanAct);
        }

        [Test]
        public void 부족한_재료만_빨간_글자로_보유량과_함께_보인다() {
            var info = BuildInfo.Of(Spec(), 0, 0, Have(9, 2));

            StringAssert.StartsWith("나무 5 · <color=", info.Cost);
            StringAssert.Contains("돌 5 (보유 2)</color>", info.Cost);
            StringAssert.DoesNotContain("나무 5 (보유", info.Cost);
            Assert.AreEqual("재료가 부족해요", info.Status);
            Assert.IsFalse(info.CanAct);
        }

        [Test]
        public void 이미_지었으면_지금_단계와_다음_단계_효과와_강화_비용이_보인다() {
            var info = BuildInfo.Of(Spec(), 2, 1, Have(99, 99));

            StringAssert.Contains("지금 Lv2 → 다음 Lv3", info.Stage);
            Assert.AreEqual("나무 15 · 돌 15", info.Cost);
            Assert.AreEqual("강화", info.Action);
            Assert.AreEqual("강화할 수 있어요", info.Status);
        }

        [Test]
        public void 최대_단계면_버튼과_비용이_없다() {
            var info = BuildInfo.Of(Spec(), 3, 1, Have(99, 99));

            Assert.AreEqual("", info.Action);
            Assert.AreEqual("", info.Cost);
            Assert.AreEqual("최대 단계예요", info.Status);
            Assert.IsFalse(info.CanAct);
        }

        [Test]
        public void 꾸미기_건물은_놓은_개수만_보이고_늘_처음_비용이다() {
            var info = BuildInfo.Of(Spec(1, BuildingEffect.Deco), 0, 2, Have(99, 99));

            Assert.AreEqual("지금 2개 놓았어요", info.Stage);
            Assert.AreEqual("나무 5 · 돌 5", info.Cost);
            Assert.AreEqual("짓기", info.Action);
        }
    }
}
