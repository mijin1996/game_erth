using Erth.Art;
using Erth.Story;
using UnityEngine;
using NUnit.Framework;

namespace Erth.Tests.UI {
    public class NpcBubbleTests {
        [Test]
        public void 말풍선은_머리에서_반_칸_떠_있다() {
            Assert.GreaterOrEqual(Npc.BubbleLift, 0.4f);
            Assert.LessOrEqual(Npc.BubbleLift, 0.6f);
        }

        [Test]
        public void 말풍선은_움직이지_않고_머리_위_일정_높이에_고정이다() {
            // 흔들림이 없으니 높이는 머리 높이 + 띄운 높이 하나뿐이다 (시간에 따라 변하지 않는다)
            Assert.AreEqual(1.2f + Npc.BubbleLift, Npc.MarkerHeight(1.2f), 0.0001f);
            Assert.AreEqual(Npc.MarkerHeight(1.2f), Npc.MarkerHeight(1.2f));
            Assert.AreEqual(0.9f + Npc.BubbleLift, Npc.MarkerHeight(0.9f), 0.0001f);
        }

        [Test]
        public void 알림_그림이_없으면_일반_말풍선으로_대신한다() {
            // Arrange
            SpriteStore.PreferFiles = false;
            try {
                // Act · Assert
                Assert.IsNotNull(Npc.MarkerSprite());
                Assert.IsNull(FileArt.BubbleNotice());
            } finally {
                SpriteStore.PreferFiles = true;
                SpriteStore.Clear();
            }
        }

        [Test]
        public void 말_걸_수_있거나_가까이_가면_느낌표_말풍선이_뜬다() {
            Assert.IsTrue(Npc.ShowsMarker(true, false), "할 말이 있으면 멀리서도 보인다");
            Assert.IsTrue(Npc.ShowsMarker(true, true));
            Assert.IsTrue(Npc.ShowsMarker(false, true), "할 말이 없어도 가까이 가면 보인다");
            Assert.IsFalse(Npc.ShowsMarker(false, false), "멀고 할 말도 없으면 없다");
        }

        [Test]
        public void 말풍선은_늘_느낌표_그림이다() {
            Assert.AreSame(FileArt.BubbleNotice() ?? FileArt.TalkBubble() ?? WorldArt.Marker(), Npc.MarkerSprite());
        }
    }
}
