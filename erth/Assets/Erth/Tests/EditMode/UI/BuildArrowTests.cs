using Erth.Village;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.UI {
    public class BuildArrowTests {
        [Test]
        public void 화살표는_건물_바깥_네_방향에_있고_누르면_그_방향이다() {
            var building = new Bounds(new Vector3(10f, 10f, 0f), new Vector3(2f, 2f, 0f));

            for (int side = 0; side < 4; side++) {
                var center = BuildMode.ArrowCenter(building, side);

                Assert.IsFalse(building.Contains(center));
                Assert.AreEqual(side, BuildMode.ArrowAt(center, building));
            }
            Assert.AreEqual(-1, BuildMode.ArrowAt(new Vector2(10f, 10f), building));
        }
    }
}
