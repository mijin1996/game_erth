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

        [Test]
        public void 말_걸_수_있는_주민은_가까이_가도_느낌표_말풍선이_남는다() {
            Assert.IsTrue(Npc.ShowsMarker(true));
            Assert.IsFalse(Npc.ShowsMarker(false));
            Assert.IsTrue(Npc.MarkerIsNotice(false, true), "가까이 가면 '!' 그림");
            Assert.IsFalse(Npc.MarkerIsNotice(false, false), "멀리선 일반 말풍선");
            Assert.IsTrue(Npc.MarkerIsNotice(true, false), "새 소식은 늘 '!'");
        }

        [Test]
        public void 말_걸기_글자는_말풍선과_겹치지_않게_할_말_없는_주민에게만_뜬다() {
            Assert.IsFalse(Npc.ShowsPromptText(true, true));
            Assert.IsTrue(Npc.ShowsPromptText(false, true));
            Assert.IsFalse(Npc.ShowsPromptText(false, false));
        }
    }
}
