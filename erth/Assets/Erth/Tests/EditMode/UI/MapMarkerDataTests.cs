using Erth.EditorTools;
using Erth.World;
using NUnit.Framework;

namespace Erth.Tests.UI {
    public class MapMarkerDataTests {
        [Test]
        public void 데이터에서_다시_불러와도_씬에_놓는_표식은_옮기지_않는다() {
            foreach (var kind in new[] { MapMarkerKind.Tree, MapMarkerKind.Rock, MapMarkerKind.Grandma, MapMarkerKind.Bori, MapMarkerKind.BossSpawn }) {
                Assert.IsFalse(MapPreviewTools.StoredInData(kind), kind.ToString());
            }
            Assert.IsTrue(MapPreviewTools.StoredInData(MapMarkerKind.Fire));
            Assert.IsTrue(MapPreviewTools.StoredInData(MapMarkerKind.Boss));
        }
    }
}
