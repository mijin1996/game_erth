using Erth.World;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.World {
    public class ResourceNodeTests {
        [TestCase(0f)]
        [TestCase(0.37f)]
        [TestCase(12.9f)]
        public void 맞지_않은_나무와_바위는_어느_때든_제자리다(float time) {
            Assert.AreEqual(Vector3.zero, ResourceNode.BodyOffset(0f, time));
        }

        [Test]
        public void 맞는_동안에만_도트_한_칸씩_떨린다() {
            var offset = ResourceNode.BodyOffset(0.2f, 1f);

            Assert.AreEqual(Map.Px, Mathf.Abs(offset.x), 0.0001f);
            Assert.AreEqual(0f, offset.y);
        }
    }
}
