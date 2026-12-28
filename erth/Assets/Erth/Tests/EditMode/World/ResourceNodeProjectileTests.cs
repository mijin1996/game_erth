using Erth.World;
using NUnit.Framework;

namespace Erth.Tests.World {
    public class ResourceNodeProjectileTests {
        [Test]
        public void 탄은_근접보다_약해서_여러_번_맞아야_한_번_친_것으로_센다() {
            int progress = 0;
            int hits = 0;
            for (int i = 0; i < ResourceNode.ProjectileHitsPerHit; i++) {
                progress = ResourceNode.AddProjectileHit(progress, out bool isHit);
                hits += isHit ? 1 : 0;
            }
            Assert.AreEqual(1, hits);
            Assert.AreEqual(0, progress, "한 번 친 뒤 다시 센다");
            Assert.Greater(ResourceNode.ProjectileHitsPerHit, 1, "근접 한 번(1)보다 약해야 한다");
        }

        [Test]
        public void 첫_탄은_아직_치지_못한다() {
            int progress = ResourceNode.AddProjectileHit(0, out bool isHit);
            Assert.IsFalse(isHit);
            Assert.AreEqual(1, progress);
        }
    }
}
