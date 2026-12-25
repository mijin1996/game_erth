using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.Flow {
    public class PauseRequestsTests {
        [Test]
        public void 요청이_하나라도_있으면_멈춘_상태다() {
            // Arrange
            var pause = new PauseRequests();
            // Act
            pause.Add("메뉴");
            // Assert
            Assert.IsTrue(pause.Any);
        }

        [Test]
        public void 같은_주인이_두_번_요청해도_한_번만_풀면_풀린다() {
            // Arrange
            var pause = new PauseRequests();
            pause.Add("메뉴");
            pause.Add("메뉴");
            // Act
            pause.Remove("메뉴");
            // Assert
            Assert.IsFalse(pause.Any);
        }

        [Test]
        public void 요청한_적_없는_주인이_풀어도_다른_요청은_그대로다() {
            // Arrange
            var pause = new PauseRequests();
            pause.Add("메뉴");
            // Act
            pause.Remove("대화");
            // Assert
            Assert.IsTrue(pause.Any);
        }

        [Test]
        public void 꺼진_창이_쥔_요청은_치운다() {
            // Arrange
            var window = new GameObject("정산");
            var pause = new PauseRequests();
            pause.Add(window);
            window.SetActive(false);
            try {
                // Act
                var removed = pause.PruneStale();
                // Assert
                Assert.AreEqual(1, removed.Count);
                Assert.IsFalse(pause.Any);
            } finally {
                Object.DestroyImmediate(window);
            }
        }

        [Test]
        public void 켜진_창이_쥔_요청은_그대로_둔다() {
            // Arrange
            var window = new GameObject("정산");
            var pause = new PauseRequests();
            pause.Add(window);
            try {
                // Act
                var removed = pause.PruneStale();
                // Assert
                Assert.AreEqual(0, removed.Count);
                Assert.IsTrue(pause.Any);
            } finally {
                Object.DestroyImmediate(window);
            }
        }

        [Test]
        public void 사라진_오브젝트가_쥔_요청은_치운다() {
            // Arrange
            var window = new GameObject("대화");
            var pause = new PauseRequests();
            var owner = window.AddComponent<BoxCollider2D>();
            pause.Add(owner);
            Object.DestroyImmediate(window);
            // Act
            pause.PruneStale();
            // Assert
            Assert.IsFalse(pause.Any);
        }

        [Test]
        public void 글자나_객체_같은_평범한_주인은_치우지_않는다() {
            // Arrange
            var pause = new PauseRequests();
            pause.Add("메뉴");
            // Act
            pause.PruneStale();
            // Assert
            Assert.IsTrue(pause.Any);
        }

        [Test]
        public void 멈추지_않았는데_시간이_오래_0이면_걸린_것이다() {
            Assert.IsTrue(PauseRequests.IsTimeStuck(false, 0f, PauseRequests.StuckSeconds));
        }

        [Test]
        public void 잠깐의_타격_멈춤은_걸린_것이_아니다() {
            Assert.IsFalse(PauseRequests.IsTimeStuck(false, 0f, 0.2f));
        }

        [Test]
        public void 창이_열려_멈춘_상태나_시간이_흐르는_상태는_걸린_것이_아니다() {
            Assert.IsFalse(PauseRequests.IsTimeStuck(true, 0f, 99f));
            Assert.IsFalse(PauseRequests.IsTimeStuck(false, 1f, 99f));
        }
    }
}
