using Erth.Enemies;
using NUnit.Framework;

namespace Erth.Tests.UI {
    public class EnemyMarkTests {
        [Test]
        public void 속성_구슬은_머리_위_일정_높이에_고정이고_보스는_더_높다() {
            Assert.AreEqual(0.95f, Enemy.MarkHeight(false), 0.0001f);
            Assert.AreEqual(2.4f, Enemy.MarkHeight(true), 0.0001f);
            Assert.AreEqual(Enemy.MarkHeight(false), Enemy.MarkHeight(false));
        }
    }
}
