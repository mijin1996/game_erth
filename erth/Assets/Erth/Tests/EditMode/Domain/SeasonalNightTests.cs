using System.Linq;
using NUnit.Framework;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Tests.Domain {
    public class SeasonalNightTests {
        private static readonly string[] Monsters = { "spore", "wisp", "boar", "wraith" };

        [TestCase(0, "spore")]
        [TestCase(1, "wisp")]
        [TestCase(2, "boar")]
        [TestCase(3, "wraith")]
        public void 계절마다_나오는_몬스터가_정해져_있다(int season, string expected) {
            Assert.AreEqual(expected, SeasonMonsterService.MonsterId(season));
        }

        [Test]
        public void 계절_번호는_한_바퀴를_돌아도_이어진다() {
            Assert.AreEqual("spore", SeasonMonsterService.MonsterId(4));
            Assert.AreEqual("wraith", SeasonMonsterService.MonsterId(-1));
        }

        [Test]
        public void 포자_방울은_데이터에_있고_불꽃에_약하다() {
            var spore = TestConfig.Load().FindEnemy("spore");

            Assert.IsNotNull(spore);
            Assert.AreEqual(4, spore.Hp);
            Assert.AreEqual("fire", spore.WeakTo);
            Assert.AreEqual(3, CombatService.WeakDamage(spore, "fire", 2));
        }

        [Test]
        public void 계절_몬스터는_모두_데이터에_있다() {
            var c = TestConfig.Load();
            foreach (var id in Monsters) {
                Assert.IsNotNull(c.FindEnemy(id), id);
            }
        }

        [Test]
        public void 침공_웨이브는_잿방울_절반_계절_몬스터_절반이다() {
            var ids = Enumerable.Range(0, 8).Select(i => SeasonMonsterService.InvasionEnemyId(2, i)).ToList();

            Assert.AreEqual(4, ids.Count(id => id == "slime"));
            Assert.AreEqual(4, ids.Count(id => id == "boar"));
        }

        [TestCase(0, "달빛 이슬")]
        [TestCase(1, "번개 결정")]
        [TestCase(2, "별 광석")]
        [TestCase(3, "서리 심장")]
        public void 야간_재료_이름은_계절마다_한_종이다(int season, string expected) {
            Assert.AreEqual(expected, SeasonMonsterService.MaterialName(season));
        }

        [TestCase(ThreatLevel.Calm, 1)]
        [TestCase(ThreatLevel.Normal, 2)]
        [TestCase(ThreatLevel.Fierce, 3)]
        public void 침공_성공은_위협도만큼_야간_재료를_준다(ThreatLevel level, int expected) {
            Assert.AreEqual(expected, SeasonMonsterService.InvasionMaterials(level));
        }

        [Test]
        public void 채집_지점은_하룻밤_세_곳이고_영역_안에서_서로_떨어져_있다() {
            var spots = SeasonMonsterService.NightSpots(5, 20f, 3f, 35f, 29f);

            Assert.AreEqual(SeasonMonsterService.SpotsPerNight, spots.Count);
            foreach (var s in spots) {
                Assert.That(s.X, Is.InRange(20f, 35f));
                Assert.That(s.Y, Is.InRange(3f, 29f));
            }
            for (int i = 0; i < spots.Count; i++) {
                for (int j = i + 1; j < spots.Count; j++) {
                    float dx = spots[i].X - spots[j].X, dy = spots[i].Y - spots[j].Y;
                    Assert.GreaterOrEqual(dx * dx + dy * dy, SeasonMonsterService.SpotGap * SeasonMonsterService.SpotGap);
                }
            }
        }

        [Test]
        public void 같은_날은_같은_자리_다른_날은_다른_자리다() {
            var a = SeasonMonsterService.NightSpots(5, 20f, 3f, 35f, 29f);
            var b = SeasonMonsterService.NightSpots(5, 20f, 3f, 35f, 29f);
            var c = SeasonMonsterService.NightSpots(6, 20f, 3f, 35f, 29f);

            CollectionAssert.AreEqual(a, b);
            CollectionAssert.AreNotEqual(a, c);
        }

        [Test]
        public void 영역이_좁아도_세_곳을_모두_내놓는다() {
            Assert.AreEqual(3, SeasonMonsterService.NightSpots(1, 10f, 10f, 11f, 11f).Count);
        }
    }

    public class ForgeTests {
        private static WalletService Rich() {
            var w = new WalletService();
            w.Add("gold", 1000);
            w.Add("stone", 1000);
            return w;
        }

        private static ForgeState WithRare(int count) => ForgeState.None.WithMaterial(0, count);

        [TestCase(1, 10, 2, 0)]
        [TestCase(5, 50, 10, 0)]
        [TestCase(6, 60, 12, 1)]
        [TestCase(7, 70, 14, 2)]
        [TestCase(10, 100, 20, 5)]
        public void 강화_비용은_올라갈_레벨에_비례하고_6부터_야간_재료가_든다(int level, int gold, int stone, int rare) {
            var cost = ForgeService.CostFor(level);

            Assert.AreEqual(gold, cost.Gold);
            Assert.AreEqual(stone, cost.Stone);
            Assert.AreEqual(rare, cost.Rare);
        }

        [TestCase(0, 0)]
        [TestCase(2, 0)]
        [TestCase(3, 1)]
        [TestCase(5, 1)]
        [TestCase(6, 2)]
        [TestCase(9, 3)]
        [TestCase(10, 3)]
        public void 공격력은_3_6_9단계에서_하나씩_오른다(int level, int bonus) {
            Assert.AreEqual(bonus, ForgeService.AttackBonus(level));
        }

        [Test]
        public void 주문하면_값을_내고_주문이_남는다() {
            var wallet = Rich();

            var result = ForgeService.Order(ForgeState.None, 0, wallet);

            var state = ((Erth.Domain.Common.Result<ForgeState, ForgeError>.Success)result).Data;
            Assert.AreEqual(0, state.Pending);
            Assert.AreEqual(990, wallet.Get("gold"));
            Assert.AreEqual(998, wallet.Get("stone"));
            Assert.AreEqual(0, state.LevelOf(0));   // 완성은 다음 날 아침
        }

        [Test]
        public void 야간_재료는_가진_것_아무거나_많은_쪽부터_쓴다() {
            var wallet = Rich();
            var state = ForgeState.None.WithMaterial(0, 1).WithMaterial(3, 3).WithLevel(0, 6);   // +7 주문: 재료 2

            var next = ((Erth.Domain.Common.Result<ForgeState, ForgeError>.Success)ForgeService.Order(state, 0, wallet)).Data;

            Assert.AreEqual(1, next.MaterialCount(0));
            Assert.AreEqual(1, next.MaterialCount(3));
        }

        [Test]
        public void 모자라면_아무것도_줄지_않는다() {
            var wallet = Rich();
            var state = ForgeState.None.WithLevel(0, 6);   // 재료 0개

            var result = ForgeService.Order(state, 0, wallet);

            Assert.AreEqual(ForgeError.NotEnoughRare, ((Erth.Domain.Common.Result<ForgeState, ForgeError>.Failure)result).Error);
            Assert.AreEqual(1000, wallet.Get("gold"));
            Assert.AreEqual(1000, wallet.Get("stone"));
        }

        [Test]
        public void 골드와_돌이_모자라도_거절된다() {
            var wallet = new WalletService();
            wallet.Add("gold", 9);
            wallet.Add("stone", 99);
            Assert.AreEqual(ForgeError.NotEnoughGold, ((Erth.Domain.Common.Result<ForgeState, ForgeError>.Failure)ForgeService.Order(ForgeState.None, 0, wallet)).Error);

            wallet = new WalletService();
            wallet.Add("gold", 99);
            wallet.Add("stone", 1);
            Assert.AreEqual(ForgeError.NotEnoughStone, ((Erth.Domain.Common.Result<ForgeState, ForgeError>.Failure)ForgeService.Order(ForgeState.None, 0, wallet)).Error);
        }

        [Test]
        public void 주문은_한_번에_한_건이다() {
            var state = ((Erth.Domain.Common.Result<ForgeState, ForgeError>.Success)ForgeService.Order(ForgeState.None, 1, Rich())).Data;

            var again = ForgeService.Order(state, 2, Rich());

            Assert.AreEqual(ForgeError.AlreadyOrdered, ((Erth.Domain.Common.Result<ForgeState, ForgeError>.Failure)again).Error);
        }

        [Test]
        public void 열_번째까지만_올라간다() {
            var state = ForgeState.None.WithLevel(0, ForgeService.MaxLevel);

            var result = ForgeService.Order(state, 0, Rich());

            Assert.AreEqual(ForgeError.MaxLevel, ((Erth.Domain.Common.Result<ForgeState, ForgeError>.Failure)result).Error);
        }

        [Test]
        public void 없는_무기_번호는_거절한다() {
            var result = ForgeService.Order(ForgeState.None, ForgeState.WeaponSlots, Rich());

            Assert.AreEqual(ForgeError.UnknownWeapon, ((Erth.Domain.Common.Result<ForgeState, ForgeError>.Failure)result).Error);
        }

        [Test]
        public void 다음_날_아침이_되면_주문한_무기가_한_단계_오르고_주문이_빈다() {
            var ordered = ((Erth.Domain.Common.Result<ForgeState, ForgeError>.Success)ForgeService.Order(ForgeState.None.WithLevel(2, 2), 2, Rich())).Data;

            var done = ForgeService.Complete(ordered);

            Assert.AreEqual(3, done.State.LevelOf(2));
            Assert.AreEqual(2, done.Weapon);
            Assert.IsFalse(done.State.HasOrder);
        }

        [Test]
        public void 주문이_없으면_아침에_바뀌는_것이_없다() {
            var done = ForgeService.Complete(ForgeState.None);

            Assert.AreEqual(ForgeState.NoOrder, done.Weapon);
            Assert.AreEqual(ForgeState.None, done.State);
        }

        [Test]
        public void 재료는_음수가_되지_않고_저장값을_복원한다() {
            var state = ForgeState.Restore(new[] { 2, -5, 0, 1 }, new[] { 1, 99, 0, 0, 0, 0 }, 9);

            Assert.AreEqual(0, state.MaterialCount(1));
            Assert.AreEqual(ForgeService.MaxLevel, state.LevelOf(1));
            Assert.IsFalse(state.HasOrder);   // 없는 무기 번호의 주문은 버린다
            Assert.AreEqual(3, state.TotalMaterials);
        }

        [Test]
        public void 강화_보정은_공격력_계산에_더해진다() {
            var c = TestConfig.Load();
            var sword = c.FindWeapon("sword");

            Assert.AreEqual(CombatService.Damage(c, sword, 1) + 2, CombatService.Damage(c, sword, 1, enhanceLevel: 6));
        }
    }
}
