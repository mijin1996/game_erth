using Erth.Story;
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
    }
}
