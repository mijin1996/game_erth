using System.Linq;
using Erth.Domain.Model;
using NUnit.Framework;

namespace Erth.Tests {
    /// <summary>지역 장식(가판 · 천막)과 땅 종류 데이터.</summary>
    public sealed class RegionPropsTests {
        private static readonly GameConfig Config = TestConfig.Load();

        [Test]
        public void 시장은_시장_타일_땅이고_가판이_놓인다() {
            var market = Config.Regions.Find("market");

            Assert.AreEqual("market", market.Ground);
            Assert.GreaterOrEqual(market.Props.Count, 1);
            Assert.IsTrue(market.Props.All(p => p.Id == "stall_market"));
        }

        [Test]
        public void 축제는_눈_땅이고_천막이_놓인다() {
            var festival = Config.Regions.Find("festival");

            Assert.AreEqual("snow", festival.Ground);
            Assert.GreaterOrEqual(festival.Props.Count, 1);
            Assert.IsTrue(festival.Props.All(p => p.Id == "tent_festival"));
        }

        [Test]
        public void 장식이_없는_지역은_빈_목록이다() {
            Assert.IsEmpty(Config.Regions.Find("sea").Props);
            Assert.IsEmpty(Config.Regions.Home.Props);
        }

        [Test]
        public void 장식은_뭍_안에_있고_주민_자리와_겹치지_않는다() {
            foreach (var region in new[] { Config.Regions.Find("market"), Config.Regions.Find("festival") }) {
                foreach (var prop in region.Props) {
                    Assert.IsTrue(region.Land.Any(a => prop.At.X >= a.X0 && prop.At.X <= a.X1 && prop.At.Y >= a.Y0 && prop.At.Y <= a.Y1), region.Id + " " + prop.Id);
                    foreach (var person in region.Npcs) {
                        float d = (float)System.Math.Sqrt((prop.At.X - person.At.X) * (prop.At.X - person.At.X) + (prop.At.Y - person.At.Y) * (prop.At.Y - person.At.Y));
                        Assert.GreaterOrEqual(d, 3f, region.Id + " " + person.Id);
                    }
                }
            }
        }
    }
}
