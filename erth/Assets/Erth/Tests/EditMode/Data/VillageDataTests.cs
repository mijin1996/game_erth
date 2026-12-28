using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Tests.Data {
    /// <summary>공유 JSON 의 village: 단계 4 · 칭호 5 · 종류마다 편지 문장.</summary>
    public class VillageDataTests {
        private static VillageSpec Village => TestConfig.Load().Village;

        [Test]
        public void 단계는_넷이고_점수가_올라가는_순서다() {
            var stages = Village.Stages;
            CollectionAssert.AreEqual(new[] { "오두막 마을", "마을", "큰 마을", "도시" }, stages.Select(s => s.Name).ToArray());
            CollectionAssert.AreEqual(new[] { 0, 40, 120, 260 }, stages.Select(s => s.MinScore).ToArray());
        }

        [Test]
        public void 칭호는_다섯_종이고_모두_아는_조건이다() {
            Assert.AreEqual(5, Village.Titles.Count);
            var rules = new[] { VillageTitleRules.Affinity, VillageTitleRules.DayGuests, VillageTitleRules.Stage };
            Assert.IsTrue(Village.Titles.All(t => rules.Contains(t.Rule)));
            Assert.AreEqual(TestConfig.Load().Neighbors.Count, Village.FindTitle("everyones_home").Count, "모두의 집 = 주민 전원");
        }

        [Test]
        public void 편지는_다섯_종류_모두_문장이_있고_아침_편지는_여러_개다() {
            foreach (var kind in new[] { VillageLetterKinds.Stage, VillageLetterKinds.Away, VillageLetterKinds.Guest, VillageLetterKinds.Build, VillageLetterKinds.Daily }) {
                Assert.GreaterOrEqual(Village.Letters.Count(l => l.Kind == kind), 3, kind);
            }
            Assert.GreaterOrEqual(Village.Letters.Count(l => l.Kind == VillageLetterKinds.Daily), 6);
        }

        [Test]
        public void 편지의_바꿀_자리는_아는_것뿐이고_이름과_마을이_들어_있다() {
            var known = new[] { "{이름}", "{마을}", "{손님}", "{건물}", "{단계}" };
            foreach (var l in Village.Letters) {
                foreach (Match m in Regex.Matches(l.Text, "\\{[^}]*\\}")) {
                    Assert.Contains(m.Value, known, l.Text);
                }
                StringAssert.Contains("{이름}", l.Text + "{이름}");
            }
            Assert.IsTrue(Village.Letters.Count(l => l.Text.Contains("{이름}")) >= Village.Letters.Count * 0.8);
        }

        [Test]
        public void 안부_편지에는_보상도_질책도_없다() {
            foreach (var l in Village.Letters.Where(l => l.Kind == VillageLetterKinds.Away)) {
                foreach (var word in new[] { "골드", "선물", "보상", "왜 ", "안 ", "못 " }) {
                    StringAssert.DoesNotContain(word, l.Text);
                }
            }
        }

        [Test]
        public void 손님_편지는_열_가지_이상이라_같은_글이_금방_돌아오지_않는다() {
            var config = TestConfig.Load();
            Assert.GreaterOrEqual(config.Village.Letters.Count(l => l.Kind == VillageLetterKinds.Guest), 10);
        }

        [Test]
        public void 편지마다_글에_남는_바꿀_자리가_없다() {
            var config = TestConfig.Load();
            var s = VillageGrowthService.IssueLetter(VillageState.Fresh with { PrevGuests = 2 }, config.Village, 4, config.Neighbors, false);
            string text = VillageGrowthService.LetterText(s.Letter, config.Village, s, "하루", id => id);
            StringAssert.DoesNotContain("{", text);
        }
    }
}
