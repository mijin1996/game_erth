using Erth.Input;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    public class PointerTargetTests {
        [Test]
        public void 키보드로_누르면_거리만_보고_클릭은_대상_위여야_한다() {
            var npc = new Vector2(10f, 12f);

            Assert.IsTrue(PointerTarget.Hits(null, npc, 1.2f));
            Assert.IsTrue(PointerTarget.Hits(npc + new Vector2(1.2f, 0f), npc, 1.2f));
            Assert.IsFalse(PointerTarget.Hits(npc + new Vector2(4f, 0f), npc, 1.2f));
        }
    }
}
