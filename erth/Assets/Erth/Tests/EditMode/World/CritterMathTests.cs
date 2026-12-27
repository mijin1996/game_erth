using Erth.World;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.World {
    /// <summary>시작 지점 나비: 집(기준점) 둘레를 벗어나지 않고, 시간에 따라 움직이며, 나비마다 다르게 난다.</summary>
    public class CritterMathTests {
        private static readonly Vector2 Home = new Vector2(10f, 12f);

        [Test]
        public void 나비는_언제나_기준점_반경_안에_있다() {
            for (int seed = 0; seed < 8; seed++) {
                for (float t = 0f; t < 120f; t += 0.37f) {
                    var p = CritterMath.Wander(Home, 2f, t, seed);

                    Assert.LessOrEqual(Vector2.Distance(p, Home), 2f * 1.0001f);
                }
            }
        }

        [Test]
        public void 시간이_지나면_자리가_바뀐다() {
            var a = CritterMath.Wander(Home, 2f, 0f, 3);
            var b = CritterMath.Wander(Home, 2f, 1.5f, 3);

            Assert.Greater(Vector2.Distance(a, b), 0.05f);
        }

        [Test]
        public void 씨앗이_다르면_다른_길로_난다() {
            var a = CritterMath.Wander(Home, 2f, 5f, 1);
            var b = CritterMath.Wander(Home, 2f, 5f, 2);

            Assert.Greater(Vector2.Distance(a, b), 0.05f);
        }

        [Test]
        public void 반경이_0이면_제자리다() {
            Assert.AreEqual(Home, CritterMath.Wander(Home, 0f, 7f, 4));
        }

        [Test]
        public void 날갯짓_그림은_0과_1을_번갈아_낸다() {
            var seen = new System.Collections.Generic.HashSet<int>();
            for (float t = 0f; t < 2f; t += 0.05f) {
                seen.Add(CritterMath.FlapFrame(t, 0));
            }

            CollectionAssert.AreEquivalent(new[] { 0, 1 }, seen);
        }
    }
}
