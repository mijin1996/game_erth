using System.Linq;
using NUnit.Framework;
using Erth.Domain.Model;
using Erth.UI;

namespace Erth.Tests.UI {
    public class RecordStatusTests {
        private static readonly string[] Weapons = { "검", "망치", "활", "창", "지팡이", "쌍단검" };

        [Test]
        public void 동굴이_열리기_전에는_자물쇠와_조건_한_줄이다() {
            var s = RecordStatus.Cave(false, CaveRecord.None, 5);

            Assert.IsTrue(s.IsLocked);
            Assert.AreEqual("틈새 동굴", s.Title);
            StringAssert.Contains("이야기책 1권", s.Line);
            Assert.IsFalse(s.Line.Contains("?"));
        }

        [Test]
        public void 열린_동굴은_최고_방_수와_클리어_횟수를_보여_준다() {
            var s = RecordStatus.Cave(true, CaveRecord.Restore(3, 2), 5);

            Assert.IsFalse(s.IsLocked);
            StringAssert.Contains("최고 3/5방", s.Line);
            StringAssert.Contains("클리어 2회", s.Line);
        }

        [Test]
        public void 열렸지만_아직_안_들어간_동굴은_0으로_보인다() {
            var s = RecordStatus.Cave(true, CaveRecord.None, 5);

            StringAssert.Contains("최고 0/5방", s.Line);
            StringAssert.Contains("클리어 0회", s.Line);
        }

        [Test]
        public void 야간_재료_네_칸은_가진_것만_열리고_못_가진_것은_자물쇠와_얻는_곳이다() {
            var cards = CodexCards.Night(ForgeState.Restore(new[] { 0, 3, 0, 0 }, null, -1));

            Assert.AreEqual(4, cards.Count);
            Assert.IsTrue(cards[1].IsFound);
            StringAssert.Contains("3", cards[1].Line);
            Assert.IsTrue(cards[0].IsLocked);
            Assert.AreEqual("", cards[0].Title, "못 가진 재료는 이름을 가린다");
            StringAssert.Contains("봄", cards[0].Line);
            Assert.IsFalse(cards.Any(c => c.Line.Contains("?") || c.Title == "?"));
        }

        [Test]
        public void 강화_줄은_강화한_무기만_단계와_함께_보이고_없으면_안내한다() {
            var none = RecordStatus.Forge(ForgeState.None, Weapons);
            StringAssert.Contains("대장간", none);

            var some = RecordStatus.Forge(ForgeState.Restore(null, new[] { 3, 0, 10, 0, 0, 0 }, -1), Weapons);
            StringAssert.Contains("검 +3", some);
            StringAssert.Contains("활 +10", some);
            Assert.IsFalse(some.Contains("망치"));
        }

        [Test]
        public void 주문한_무기가_있으면_강화_줄에_내일_완성이라고_알린다() {
            var line = RecordStatus.Forge(ForgeState.Restore(null, new[] { 3, 0, 0, 0, 0, 0 }, 0), Weapons);

            StringAssert.Contains("검 +4", line);
            StringAssert.Contains("내일", line);
        }

        [Test]
        public void 화면의_무기_이름은_강화한_무기만_단계가_붙는다() {
            Assert.AreEqual("검", RecordStatus.WeaponLabel("검", 0));
            Assert.AreEqual("쌍단검 +10", RecordStatus.WeaponLabel("쌍단검", 10));
            Assert.AreEqual("활", RecordStatus.WeaponLabel("활", -1));
        }

        [Test]
        public void 대장간_앞_안내는_다음_단계와_드는_값을_한눈에_보여_준다() {
            var (action, info) = RecordStatus.ForgePrompt("검", 2, false, 10);
            Assert.AreEqual("검 +3 강화", action);
            Assert.AreEqual("골드 30 · 돌 6", info);

            var (_, rare) = RecordStatus.ForgePrompt("검", 6, false, 10);
            StringAssert.Contains("야간 재료 2", rare);
            StringAssert.Contains("(가진 10)", rare);
        }

        [Test]
        public void 대장간_앞_안내는_주문_중이거나_최고_단계면_그대로_알린다() {
            var ordered = RecordStatus.ForgePrompt("검", 2, true, 0);
            StringAssert.Contains("내일", ordered.Item1 + ordered.Item2);
            var max = RecordStatus.ForgePrompt("검", 10, false, 0);
            StringAssert.Contains("최대", max.Item1);
            Assert.AreEqual("", max.Item2);
        }

        [Test]
        public void 야간_재료_개수_줄은_네_계절_이름과_개수다() {
            var line = RecordStatus.Materials(ForgeState.Restore(new[] { 1, 0, 2, 0 }, null, -1));

            StringAssert.Contains("달빛 이슬 1", line);
            StringAssert.Contains("별 광석 2", line);
        }
    }
}
