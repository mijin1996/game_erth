using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests.Domain {
    /// <summary>호감 단계: 호감 점수를 사람이 읽는 네 단계(0~3)로 나눈다.</summary>
    public class FriendStageTests {
        [TestCase(0, 0)]
        [TestCase(9, 0)]
        [TestCase(10, 1)]
        [TestCase(39, 1)]
        [TestCase(40, 2)]
        [TestCase(79, 2)]
        [TestCase(80, 3)]
        [TestCase(100, 3)]
        public void 호감_점수는_경계에서_단계가_바뀐다(int affinity, int stage) {
            Assert.AreEqual(stage, NeighborService.StageOf(affinity));
        }

        [Test]
        public void 음수와_넘친_점수도_범위_안의_단계다() {
            Assert.AreEqual(0, NeighborService.StageOf(-5));
            Assert.AreEqual(NeighborService.StageCount - 1, NeighborService.StageOf(9999));
        }

        [Test]
        public void 친구_단계는_친구_기준_호감에서_시작한다() {
            Assert.AreEqual(1, NeighborService.StageOf(NeighborService.FriendAffinity));
            Assert.AreEqual(0, NeighborService.StageOf(NeighborService.FriendAffinity - 1));
        }

        [Test]
        public void 단계마다_이름이_있다() {
            Assert.AreEqual("처음 만난 사이", NeighborService.StageName(0));
            Assert.AreEqual("친구", NeighborService.StageName(1));
            Assert.AreEqual("가까운 친구", NeighborService.StageName(2));
            Assert.AreEqual("둘도 없는 사이", NeighborService.StageName(3));
            Assert.AreEqual("둘도 없는 사이", NeighborService.StageName(99));
        }
    }
}
