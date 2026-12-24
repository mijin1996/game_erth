using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    public sealed class SeaCombatTests {
        private static readonly GameConfig Config = TestConfig.Load();

        // ---------- 번개 도깨비불 ----------
        [Test]
        public void 번개는_선_위의_것만_맞히고_선_밖으로_나가면_피한다() {
            // 원점에서 오른쪽(1,0)으로 길이 10, 반폭 0.5
            Assert.IsTrue(SeaCombatService.IsInBolt(0f, 0f, 1f, 0f, 10f, 0.5f, 5f, 0.3f));
            Assert.IsFalse(SeaCombatService.IsInBolt(0f, 0f, 1f, 0f, 10f, 0.5f, 5f, 0.8f));
            Assert.IsFalse(SeaCombatService.IsInBolt(0f, 0f, 1f, 0f, 10f, 0.5f, -2f, 0f), "뒤쪽은 맞지 않는다");
            Assert.IsFalse(SeaCombatService.IsInBolt(0f, 0f, 1f, 0f, 10f, 0.5f, 12f, 0f), "길이 밖은 맞지 않는다");
        }

        [Test]
        public void 도깨비불은_체력_4이고_서리에_1_5배_올림_피해를_받는다() {
            var wisp = Config.FindEnemy("wisp");

            Assert.AreEqual(4, wisp.Hp);
            Assert.AreEqual(BulletPattern.Lightning, wisp.Pattern);
            Assert.AreEqual(0.5f, wisp.ChargeSeconds, 0.001f);
            Assert.AreEqual(1, wisp.ContactDamage);
            Assert.AreEqual(3, CombatService.WeakDamage(wisp, "frost", 2));
            Assert.AreEqual(2, CombatService.WeakDamage(wisp, "fire", 2));
            Assert.AreEqual(2, CombatService.WeakDamage(Config.FindEnemy("slime"), "frost", 2));
        }

        // ---------- 파도 거북 ----------
        [Test]
        public void 파도는_점프해_있으면_넘고_땅에_있으면_맞는다() {
            Assert.IsTrue(SeaCombatService.WaveHits(10f, 0.6f, 10.2f, 0f, 0.3f));
            Assert.IsFalse(SeaCombatService.WaveHits(10f, 0.6f, 10.2f, 0.5f, 0.3f), "점프 중");
            Assert.IsFalse(SeaCombatService.WaveHits(10f, 0.6f, 12f, 0f, 0.3f), "파도 밖");
        }

        [Test]
        public void 거북의_공격은_파도와_물방울이_번갈아_온다() {
            Assert.AreEqual(TurtleAttack.Wave, SeaCombatService.AttackOf(0));
            Assert.AreEqual(TurtleAttack.Bubbles, SeaCombatService.AttackOf(1));
            Assert.AreEqual(TurtleAttack.Wave, SeaCombatService.AttackOf(2));
        }

        [Test]
        public void 파도_거북은_체력_120인_보스다() {
            var turtle = Config.FindEnemy("turtle");

            Assert.AreEqual(120, turtle.Hp);
            Assert.IsTrue(turtle.IsBoss);
            Assert.IsTrue(turtle.IsSeaBoss);
            Assert.IsFalse(Config.FindEnemy("boss").IsSeaBoss);
        }

        // ---------- 쌍단검 ----------
        [Test]
        public void 쌍단검은_간격_0_16초_사거리_11이고_바다를_끝내야_쓴다() {
            var dagger = Config.FindWeapon("dagger");

            Assert.AreEqual(0.16f, dagger.Cooldown, 0.001f);
            Assert.AreEqual(11f, dagger.Range, 0.001f);
            var before = CombatService.UnlockedWeapons(Config, id => 99, true);
            var after = CombatService.UnlockedWeapons(Config, id => 99, true, new[] { "sea" });
            Assert.IsFalse(before.Contains("dagger"));
            Assert.IsTrue(after.Contains("dagger"));
        }

        [Test]
        public void 구르기_직후_1초_동안만_공격력_1이_더해진다() {
            var dagger = Config.FindWeapon("dagger");

            Assert.AreEqual(1, CombatService.RollBonus(dagger, 0.5f));
            Assert.AreEqual(1, CombatService.RollBonus(dagger, 1f));
            Assert.AreEqual(0, CombatService.RollBonus(dagger, 1.01f));
            Assert.AreEqual(0, CombatService.RollBonus(dagger, -1f), "구른 적이 없다");
            Assert.AreEqual(0, CombatService.RollBonus(Config.FindWeapon("sword"), 0.5f));
        }

        // ---------- 바다 출현 · 낚시터 ----------
        [Test]
        public void 바다에는_도깨비불이_뭍_위에서_나온다() {
            var sea = Config.Regions.Find("sea");

            Assert.AreEqual("wisp", sea.SpawnEnemy);
            Assert.Greater(sea.SpawnCap, 0);
            foreach (var roll in new[] { 0f, 0.3f, 0.6f, 0.99f }) {
                var p = RegionService.SpawnPoint(sea, roll, 1f - roll);
                Assert.IsTrue(TideService.IsWalkable(sea, true, p.X, p.Y), roll.ToString());
            }
        }

        [Test]
        public void 물가에_서면_물_쪽_방향이_나오고_안쪽이면_없다() {
            var sea = Config.Regions.Find("sea");
            var land = sea.Land[0];

            var edge = TideService.WaterDirection(sea, true, land.X0 + 0.5f, (land.Y0 + land.Y1) / 2f);
            var inland = TideService.WaterDirection(sea, true, (land.X0 + land.X1) / 2f, (land.Y0 + land.Y1) / 2f);

            Assert.IsNotNull(edge);
            Assert.AreEqual(-1f, edge.X);
            Assert.IsNull(inland);
        }

        [Test]
        public void 썰물_갯벌에서는_가까운_물_쪽_방향이_다시_바뀐다() {
            var sea = Config.Regions.Find("sea");
            var flat = sea.Flats[0];
            float y = (flat.Y0 + flat.Y1) / 2f;
            float x = (flat.X0 + flat.X1) / 2f;

            Assert.IsNull(TideService.WaterDirection(sea, false, x, y), "썰물 갯벌 한가운데는 물이 멀다");
        }

        // ---------- 수 ----------
        [Test]
        public void 수를_구하면_표식이_남고_두_번_남지_않는다() {
            var once = RegionState.Start.Clear("sue");
            var twice = once.Clear("sue");

            Assert.IsTrue(once.HasCleared("sue"));
            Assert.IsFalse(RegionState.Start.HasCleared("sue"));
            Assert.AreEqual(1, twice.Cleared.Count);
        }

        [Test]
        public void 수는_좋아하는_것이_연어인_주민이고_바다_NPC_자리가_있다() {
            var sue = Config.Neighbors.First(n => n.Id == "sue");

            Assert.AreEqual(ItemId.Salmon, sue.Likes);
            Assert.IsNotNull(Config.Regions.Find("sea").Npc);
            Assert.IsNotNull(Config.Story.FindDialogue("sueMeet"));
        }

        [Test]
        public void 바다_보스_자리는_뭍_안의_경기장이다() {
            var sea = Config.Regions.Find("sea");

            Assert.IsNotNull(sea.BossSpawn);
            Assert.IsNotNull(sea.BossArena);
            Assert.IsTrue(TideService.IsWalkable(sea, true, sea.BossArena.X0 + 0.5f, sea.BossArena.Y0 + 0.5f));
        }
    }
}
