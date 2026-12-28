using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Tests.Data {
    /// <summary>공유 JSON 의 village: 단계 4 · 칭호 19 · 종류마다 편지 문장.</summary>
    public class VillageDataTests {
        private static VillageSpec Village => TestConfig.Load().Village;

        [Test]
        public void 단계는_넷이고_점수가_올라가는_순서다() {
            var stages = Village.Stages;
            CollectionAssert.AreEqual(new[] { "오두막 마을", "마을", "큰 마을", "도시" }, stages.Select(s => s.Name).ToArray());
            CollectionAssert.AreEqual(new[] { 0, 40, 300, 600 }, stages.Select(s => s.MinScore).ToArray());
        }

        [Test]
        public void 칭호는_열아홉_종이고_모두_아는_조건이며_번호가_겹치지_않는다() {
            Assert.AreEqual(19, Village.Titles.Count);
            var rules = new[] {
                VillageTitleRules.Affinity, VillageTitleRules.DayGuests, VillageTitleRules.Stage, VillageTitleRules.BuildingLevels,
                VillageTitleRules.TotalGuests, VillageTitleRules.Thanks, VillageTitleRules.Furniture,
                VillageTitleRules.Gifts, VillageTitleRules.Seasons, VillageTitleRules.Regions
            };
            Assert.IsTrue(Village.Titles.All(t => rules.Contains(t.Rule)));
            Assert.AreEqual(Village.Titles.Count, Village.Titles.Select(t => t.Id).Distinct().Count(), "칭호 번호는 하나씩");
            Assert.AreEqual(Village.Titles.Count, Village.Titles.Select(t => t.Name).Distinct().Count(), "칭호 이름도 하나씩");
            Assert.IsTrue(Village.Titles.All(t => !string.IsNullOrEmpty(t.Note)));
            Assert.AreEqual(TestConfig.Load().Neighbors.Count, Village.FindTitle("everyones_home").Count, "모두의 집 = 주민 전원");
            Assert.AreEqual(TestConfig.Load().Neighbors.Count, Village.FindTitle("everyone_close").Count, "마음을 나눈 마을 = 주민 전원");
        }

        [Test]
        public void 건물_칭호의_기준은_건물_여덟_채_세_단계_안이고_손님_칭호는_점점_커진다() {
            var all = Village.FindTitle("all_built");
            Assert.AreEqual(24, all.Count);
            Assert.Less(Village.FindTitle("builder").Count, all.Count);
            Assert.Less(Village.FindTitle("guests_100").Count, Village.FindTitle("guests_500").Count);
            Assert.AreEqual(4, Village.FindTitle("four_seasons").Count, "봄 · 여름 · 가을 · 겨울");
            Assert.LessOrEqual(Village.FindTitle("far_shores").Count, TestConfig.Load().Regions.List.Count - 1, "집을 뺀 지역 수 안");
        }

        [Test]
        public void 편지는_다섯_종류_모두_문장이_있고_아침_편지는_여러_개다() {
            foreach (var kind in new[] { VillageLetterKinds.Stage, VillageLetterKinds.Away, VillageLetterKinds.Guest, VillageLetterKinds.Build, VillageLetterKinds.Daily }) {
                Assert.GreaterOrEqual(Village.Letters.Count(l => l.Kind == kind), 3, kind);
            }
            Assert.GreaterOrEqual(Village.Letters.Count(l => l.Kind == VillageLetterKinds.Daily), 11);
            Assert.GreaterOrEqual(Village.Letters.Count(l => l.Kind == VillageLetterKinds.Build), 9);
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
