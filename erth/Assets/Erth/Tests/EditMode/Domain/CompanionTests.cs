using Erth.Domain.Model;
using NUnit.Framework;

namespace Erth.Tests.Domain {
    public class CompanionTests {
        [Test]
        public void 만나기_전에는_없고_켜고_끌_것도_없다() {
            var none = new CompanionState(false, false);

            Assert.IsFalse(none.IsActive);
            Assert.AreEqual(none, none.Toggle());
        }

        [Test]
        public void 만난_뒤에는_함께하고_누를_때마다_쉬기와_함께가_바뀐다() {
            var joined = new CompanionState(false, false).Join();

            Assert.IsTrue(joined.IsActive);
            Assert.IsFalse(joined.Toggle().IsActive);
            Assert.IsTrue(joined.Toggle().Joined, "쉬어도 만난 것은 남아야 함");
            Assert.IsTrue(joined.Toggle().Toggle().IsActive);
        }
    }
}
