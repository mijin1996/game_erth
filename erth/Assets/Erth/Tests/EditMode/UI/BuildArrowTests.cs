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

        [Test]
        public void 네_방향_화살표는_건물_가운데에서_같은_거리다() {
            var building = new Bounds(new Vector3(10f, 10f, 0f), new Vector3(2f, 2f, 0f));

            var distances = new float[4];
            for (int side = 0; side < 4; side++) {
                distances[side] = Vector2.Distance(BuildMode.ArrowCenter(building, side), building.center);
            }

            Assert.AreEqual(distances[0], distances[1], 0.001f);
            Assert.AreEqual(distances[0], distances[2], 0.001f);
            Assert.AreEqual(distances[0], distances[3], 0.001f);
        }

        [Test]
        public void 그림_위쪽의_빈_여백은_건물_자리에_넣지_않는다() {
            // 건물 그림은 폭 2, 높이 2.5 (위 0.5는 빈 여백)
            var picture = new Bounds(new Vector3(10f, 11.25f, 0f), new Vector3(2f, 2.5f, 0f));

            var footprint = BuildMode.Footprint(picture);

            Assert.AreEqual(2f, footprint.size.x, 0.001f);
            Assert.AreEqual(2f, footprint.size.y, 0.001f);
            Assert.AreEqual(picture.min.y, footprint.min.y, 0.001f);
            Assert.AreEqual(11f, footprint.center.y, 0.001f);
        }
    }
}
