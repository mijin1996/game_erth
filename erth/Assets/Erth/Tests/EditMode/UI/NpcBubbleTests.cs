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
        public void 말풍선_흔들림은_영에서_최대_칸_사이를_왕복한다() {
            int min = int.MaxValue;
            int max = int.MinValue;

            for (float t = 0f; t < 4f; t += 0.01f) {
                int step = Npc.BobStep(t);
                min = System.Math.Min(min, step);
                max = System.Math.Max(max, step);
            }

            Assert.AreEqual(0, min);
            Assert.AreEqual(Npc.BobSteps, max);
        }
    
        [Test]
        public void 새_소식이_있으면_알림_말풍선_그림을_쓴다() {
            // Arrange · Act
            var notice = Npc.MarkerSprite(true);
            var talk = Npc.MarkerSprite(false);
            // Assert
            Assert.AreSame(FileArt.BubbleNotice(), notice);
            Assert.AreNotSame(notice, talk);
        }

        [Test]
        public void 알림_그림이_없으면_일반_말풍선으로_대신한다() {
            // Arrange
            SpriteStore.PreferFiles = false;
            try {
                // Act · Assert
                Assert.IsNotNull(Npc.MarkerSprite(true));
                Assert.IsNull(FileArt.BubbleNotice());
            } finally {
                SpriteStore.PreferFiles = true;
                SpriteStore.Clear();
            }
        }
    }
}
