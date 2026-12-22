using Erth.Domain.Model;
using Erth.Art;
using Erth.UI;
using NUnit.Framework;

namespace Erth.Tests.UI {
    public class CreatorPreviewTests {
        private static HeroFrames Frames() {
            return HeroArt.Build(Look.Default, TestConfig.Load().Look);
        }

        [Test]
        public void 누르지_않으면_앞을_보고_제자리에_서_있다() {
            var f = Frames();

            for (float t = 0f; t < 12f; t += 0.3f) {
                var (sprite, left) = CharacterCreator.Preview(f, 0f, t);

                CollectionAssert.Contains(f.Front.Idle, sprite);
                Assert.IsFalse(left);
            }
        }

        [Test]
        public void 방향_화살표는_앞_왼쪽_뒤_오른쪽_순서다() {
            CollectionAssert.AreEqual(new[] { "앞", "좌", "뒤", "우" }, CharacterCreator.ViewNames);
        }

        [Test]
        public void 뒷모습은_뒤를_보여_주고_좌우는_옆모습을_뒤집어_쓴다() {
            var f = Frames();

            var (front, frontLeft) = CharacterCreator.Preview(f, 0f, 0f, 0);
            var (leftSide, leftFlip) = CharacterCreator.Preview(f, 0f, 0f, 1);
            var (back, backLeft) = CharacterCreator.Preview(f, 0f, 0f, 2);
            var (rightSide, rightFlip) = CharacterCreator.Preview(f, 0f, 0f, 3);

            CollectionAssert.Contains(f.Front.Idle, front);
            Assert.IsFalse(frontLeft);
            CollectionAssert.Contains(f.Idle, leftSide);
            Assert.IsTrue(leftFlip);
            CollectionAssert.Contains(f.Back.Idle, back);
            Assert.IsFalse(backLeft);
            CollectionAssert.Contains(f.Idle, rightSide);
            Assert.IsFalse(rightFlip);
        }

        [TestCase(-1f, true)]
        [TestCase(1f, false)]
        public void 좌우를_누르는_동안만_그쪽을_보고_걷는다(float move, bool expectLeft) {
            var f = Frames();

            var (sprite, left) = CharacterCreator.Preview(f, move, 0.3f);

            CollectionAssert.Contains(f.Walk, sprite);
            Assert.AreEqual(expectLeft, left);
        }
    }
}
