using Erth.World;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.World {
    public class DecorTintTests {
        [Test]
        public void 장식_나무는_자원_나무와_색으로_구별된다() {
            foreach (var kind in new[] { DecorKind.TreeSmall, DecorKind.Tree, DecorKind.TreeBig }) {
                Assert.AreNotEqual(Color.white, DecorLayout.TintOf(kind), kind.ToString());
            }
        }

        [Test]
        public void 소품은_색을_바꾸지_않는다() {
            foreach (var kind in new[] { DecorKind.Mushroom, DecorKind.Pebbles, DecorKind.Stump, DecorKind.Grass }) {
                Assert.AreEqual(Color.white, DecorLayout.TintOf(kind), kind.ToString());
            }
        }
    }
}
