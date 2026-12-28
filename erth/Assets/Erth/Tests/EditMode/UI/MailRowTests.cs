using Erth.UI;
using NUnit.Framework;

namespace Erth.Tests.UI {
    public class MailRowTests {
        [Test]
        public void 안_읽은_편지는_봉투_표시와_점이_붙고_읽으면_체크로_바뀐다() {
            var unread = Hud.LetterRowText("할머니의 편지", false);
            var read = Hud.LetterRowText("할머니의 편지", true);
            StringAssert.Contains("✉", unread);
            StringAssert.Contains("●", unread);
            StringAssert.Contains("✓", read);
            StringAssert.DoesNotContain("●", read);
            StringAssert.Contains("할머니의 편지", read);
        }

        [Test]
        public void 편지함은_편지나_의뢰가_하나라도_있으면_열린다() {
            Assert.IsTrue(Hud.IsMailOpenable(true, false));
            Assert.IsTrue(Hud.IsMailOpenable(false, true));
            Assert.IsFalse(Hud.IsMailOpenable(false, false));
        }

        [Test]
        public void 알림_점은_안_읽은_편지가_있을_때만_켜진다() {
            Assert.IsTrue(Hud.MailDotShown(true));
            Assert.IsFalse(Hud.MailDotShown(false));
        }

        [Test]
        public void 편지_줄은_의뢰_줄_바로_아래에_놓인다() {
            Assert.AreEqual(Hud.MailRowTop + 3 * Hud.MailRowHeight, Hud.LetterRowY(3), 0.001f);
            Assert.AreEqual(Hud.MailRowTop, Hud.LetterRowY(0), 0.001f);
        }
    }
}
