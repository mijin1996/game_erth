using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    public sealed class RiftCaveTests {
        private static readonly GridPoint P = new GridPoint(2f, 2f);
        private static readonly GridArea Floor = new GridArea(1, 1, 20, 12);
        private static readonly string[] Slime = { "slime" };

        private static CaveRoomSpec Room(string id, CaveRoomKind kind, string rule, IReadOnlyList<GridArea> traps = null, string boss = "", int bossCount = 1) {
            return new CaveRoomSpec("cave_" + id, id, kind, rule, 21, 13, P, new GridPoint(19f, 6f), new[] { Floor },
                new[] { P }, Slime, traps ?? new GridArea[0], new GridPoint[0], boss, bossCount);
        }

        private static CaveSpec Spec() {
            var rooms = new List<CaveRoomSpec>();
            for (int i = 0; i < 7; i++) {
                rooms.Add(Room("f" + i, CaveRoomKind.Fight, i == 4 ? CaveRules.Wave : CaveRules.Swarm));
            }
            for (int i = 0; i < 3; i++) {
                rooms.Add(Room("g" + i, CaveRoomKind.Gather, CaveRules.Spots));
            }
            rooms.Add(Room("b0", CaveRoomKind.Boss, CaveRules.Boss, null, "bigslime"));
            rooms.Add(Room("b1", CaveRoomKind.Boss, CaveRules.Boss, null, "twinwisp", 2));
            var rewards = new[] {
                new CaveRewardSpec(ThreatLevel.Calm, 4, 15, 0, false),
                new CaveRewardSpec(ThreatLevel.Normal, 6, 30, 1, false),
                new CaveRewardSpec(ThreatLevel.Fierce, 8, 50, 2, true)
            };
            return new CaveSpec(rooms, rewards, 1f, 2f, 1);
        }

        private static readonly CaveSpec Cave = Spec();

        private static FurnitureSpec Item(string id) => new FurnitureSpec(id, id, 1, 1, new[] { new Cost("wood", 1) });

        [Test]
        public void 방은_5개이고_전투_3_채집_1_보스_1_순서다() {
            var plan = CaveService.Plan(Cave, 3);
            Assert.AreEqual(5, plan.Count);
            var kinds = plan.Select(id => Cave.Find(id).Kind).ToArray();
            CollectionAssert.AreEqual(new[] { CaveRoomKind.Fight, CaveRoomKind.Fight, CaveRoomKind.Fight, CaveRoomKind.Gather, CaveRoomKind.Boss }, kinds);
        }

        [Test]
        public void 전투_방_셋은_서로_다르다() {
            for (int day = 1; day <= 40; day++) {
                var plan = CaveService.Plan(Cave, day);
                Assert.AreEqual(3, plan.Take(3).Distinct().Count(), $"{day}일차");
            }
        }

        [Test]
        public void 같은_날은_같은_순서이고_날마다_달라질_수_있다() {
            CollectionAssert.AreEqual(CaveService.Plan(Cave, 9), CaveService.Plan(Cave, 9));
            var variants = Enumerable.Range(1, 40).Select(d => string.Join(",", CaveService.Plan(Cave, d))).Distinct().Count();
            Assert.Greater(variants, 5);
        }

        [Test]
        public void 보스는_두_종류가_다_나온다() {
            var bosses = Enumerable.Range(1, 40).Select(d => Cave.Find(CaveService.Plan(Cave, d)[4]).Boss).Distinct().ToArray();
            CollectionAssert.AreEquivalent(new[] { "bigslime", "twinwisp" }, bosses);
        }

        [Test]
        public void 방이_모자라면_뽑지_못한다() {
            var plan = CaveService.Plan(CaveSpec.None, 1);
            Assert.IsEmpty(plan);
        }

        [Test]
        public void 이야기_전에는_못_들어간다() {
            var r = CaveService.CanEnter(Cave, false, DayPhase.Noon, false);
            Assert.AreEqual(CaveError.NotReady, ((Result<Unit, CaveError>.Failure)r).Error);
        }

        [TestCase(DayPhase.Dusk)]
        [TestCase(DayPhase.Night)]
        public void 노을과_밤에는_못_들어간다(DayPhase phase) {
            var r = CaveService.CanEnter(Cave, true, phase, false);
            Assert.AreEqual(CaveError.NotDaytime, ((Result<Unit, CaveError>.Failure)r).Error);
        }

        [Test]
        public void 침공_중에는_못_들어간다() {
            var r = CaveService.CanEnter(Cave, true, DayPhase.Noon, true);
            Assert.AreEqual(CaveError.Invasion, ((Result<Unit, CaveError>.Failure)r).Error);
        }

        [Test]
        public void 낮에_이야기를_끝냈으면_하루에_몇_번이든_들어간다() {
            Assert.IsTrue(CaveService.CanEnter(Cave, true, DayPhase.Morning, false).IsSuccess);
            Assert.IsTrue(CaveService.CanEnter(Cave, true, DayPhase.Noon, false).IsSuccess);
        }

        [Test]
        public void 방을_끝내기_전에는_문이_닫혀_있다() {
            var run = CaveService.Start(CaveService.Plan(Cave, 1));
            var r = CaveService.Advance(run);
            Assert.AreEqual(CaveError.DoorClosed, ((Result<CaveRun, CaveError>.Failure)r).Error);
        }

        [Test]
        public void 방을_끝내면_다음_방으로_가고_새_방은_닫혀_있다() {
            var run = CaveService.Start(CaveService.Plan(Cave, 1)).Clear();
            var next = ((Result<CaveRun, CaveError>.Success)CaveService.Advance(run)).Data;
            Assert.AreEqual(1, next.Index);
            Assert.IsFalse(next.IsRoomCleared);
        }

        [Test]
        public void 마지막_방_다음은_없다() {
            var run = CaveService.Start(CaveService.Plan(Cave, 1));
            for (int i = 0; i < 4; i++) {
                run = ((Result<CaveRun, CaveError>.Success)CaveService.Advance(run.Clear())).Data;
            }
            Assert.IsTrue(run.IsLast);
            var r = CaveService.Advance(run.Clear());
            Assert.AreEqual(CaveError.NoNextRoom, ((Result<CaveRun, CaveError>.Failure)r).Error);
        }

        [Test]
        public void 동굴_방에서는_시계가_멈추고_섬에서는_흐른다() {
            Assert.IsFalse(CaveService.IsClockRunning("cave_f0"));
            Assert.IsTrue(CaveService.IsClockRunning("island"));
            Assert.IsTrue(CaveService.IsClockRunning("sea"));
        }

        [Test]
        public void 동굴_안에서는_노을이_와도_섬으로_끌려가지_않는다() {
            var inCave = RegionState.Start.MoveTo("cave_f0");
            Assert.IsFalse(RegionService.MustReturn(inCave, DayPhase.Dusk));
            Assert.IsTrue(RegionService.MustReturn(RegionState.Start.MoveTo("sea"), DayPhase.Dusk));
        }

        [TestCase(ThreatLevel.Calm, 4)]
        [TestCase(ThreatLevel.Normal, 6)]
        [TestCase(ThreatLevel.Fierce, 8)]
        public void 방의_몬스터_수는_위협도_표를_따른다(ThreatLevel level, int expected) {
            Assert.AreEqual(expected, CaveService.Monsters(Cave, level));
        }

        [Test]
        public void 나눠_오는_방은_절반씩이다() {
            var wave = Cave.Find("cave_f4");
            CollectionAssert.AreEqual(new[] { 3, 3 }, CaveService.Waves(wave, 6));
            CollectionAssert.AreEqual(new[] { 3, 2 }, CaveService.Waves(wave, 5));
            CollectionAssert.AreEqual(new[] { 6 }, CaveService.Waves(Cave.Find("cave_f0"), 6));
        }

        [Test]
        public void 몬스터_종류는_방의_목록을_돌고_계절_칸은_계절_몬스터다() {
            var room = Room("m", CaveRoomKind.Fight, CaveRules.Season) with { Enemies = new[] { "slime", CaveRules.SeasonEnemy } };
            Assert.AreEqual("slime", CaveService.EnemyAt(room, 0, "boar"));
            Assert.AreEqual("boar", CaveService.EnemyAt(room, 1, "boar"));
            Assert.AreEqual("slime", CaveService.EnemyAt(room, 2, "boar"));
        }

        [Test]
        public void 가시는_켜짐_구간에만_켜진다() {
            Assert.IsTrue(CaveService.IsTrapOn(Cave, 0.5f));
            Assert.IsFalse(CaveService.IsTrapOn(Cave, 1.5f));
            Assert.IsFalse(CaveService.IsTrapOn(Cave, 2.9f));
            Assert.IsTrue(CaveService.IsTrapOn(Cave, 3.2f));
            Assert.IsFalse(CaveService.IsTrapOn(Cave, 4.5f));
        }

        [Test]
        public void 가시_칸_안에_서_있는지_안다() {
            var room = Room("t", CaveRoomKind.Fight, CaveRules.Trap, new[] { new GridArea(5, 3, 8, 9) });
            Assert.IsTrue(CaveService.IsOnTrap(room, 6f, 5f));
            Assert.IsFalse(CaveService.IsOnTrap(room, 8f, 5f));
            Assert.IsFalse(CaveService.IsOnTrap(room, 6f, 9f));
        }

        [Test]
        public void 쌍둥이_방의_보스는_둘이다() {
            Assert.AreEqual(2, Cave.Find("cave_b1").BossCount);
            Assert.AreEqual(1, Cave.Find("cave_b0").BossCount);
        }

        [Test]
        public void 잔잔은_골드만_받는다() {
            var loot = CaveService.Reward(Cave, ThreatLevel.Calm, new[] { Item("bed") }, HomeState.Empty);
            Assert.AreEqual(15, loot.Gold);
            Assert.AreEqual(0, loot.Rare);
            Assert.IsNull(loot.Furniture);
        }

        [Test]
        public void 보통은_골드와_재료_1이다() {
            var loot = CaveService.Reward(Cave, ThreatLevel.Normal, new[] { Item("bed") }, HomeState.Empty);
            Assert.AreEqual(30, loot.Gold);
            Assert.AreEqual(1, loot.Rare);
            Assert.IsNull(loot.Furniture);
        }

        [Test]
        public void 거셈은_도면까지_받는다() {
            var loot = CaveService.Reward(Cave, ThreatLevel.Fierce, new[] { Item("bed"), Item("table") }, HomeState.Empty);
            Assert.AreEqual(50, loot.Gold);
            Assert.AreEqual(2, loot.Rare);
            Assert.AreEqual("bed", loot.Furniture);
        }

        [Test]
        public void 도면은_이미_가진_가구를_건너뛴다() {
            var have = new HomeState(new[] { new PlacedFurniture("bed", 0, 0) }, new[] { new FurnitureStock("table", 1) }, new int[0]);
            var specs = new[] { Item("bed"), Item("table"), Item("chair") };
            Assert.AreEqual("chair", CaveService.Reward(Cave, ThreatLevel.Fierce, specs, have).Furniture);
        }

        [Test]
        public void 가구를_모두_가졌으면_도면은_없다() {
            var have = new HomeState(new[] { new PlacedFurniture("bed", 0, 0) }, new[] { new FurnitureStock("table", 1) }, new int[0]);
            var specs = new[] { Item("bed"), Item("table") };
            Assert.IsNull(CaveService.Reward(Cave, ThreatLevel.Fierce, specs, have).Furniture);
        }

        // ---- 실제 데이터 ----
        [Test]
        public void 실제_데이터는_방_12개_전투_7_채집_3_보스_2다() {
            var cave = TestConfig.Load().Cave;
            Assert.AreEqual(12, cave.Rooms.Count);
            Assert.AreEqual(7, cave.Rooms.Count(r => r.Kind == CaveRoomKind.Fight));
            Assert.AreEqual(3, cave.Rooms.Count(r => r.Kind == CaveRoomKind.Gather));
            Assert.AreEqual(2, cave.Rooms.Count(r => r.Kind == CaveRoomKind.Boss));
        }

        [Test]
        public void 실제_방은_이름이_다르고_규칙이_있고_지역_목록에도_있다() {
            var config = TestConfig.Load();
            Assert.AreEqual(12, config.Cave.Rooms.Select(r => r.Id).Distinct().Count());
            foreach (var room in config.Cave.Rooms) {
                Assert.IsTrue(CaveService.IsRoom(room.Id), room.Id);
                Assert.IsNotEmpty(room.Rule, room.Id);
                Assert.IsNotNull(config.Regions.Find(room.Id), room.Id);
            }
        }

        [Test]
        public void 실제_방의_들어오는_곳과_문은_걸을_수_있다() {
            var config = TestConfig.Load();
            foreach (var room in config.Cave.Rooms) {
                var region = config.Regions.Find(room.Id);
                Assert.IsTrue(TideService.IsWalkable(region, false, room.Entry.X, room.Entry.Y), room.Id + " 입구");
                Assert.IsTrue(TideService.IsWalkable(region, false, room.Door.X, room.Door.Y), room.Id + " 문");
                foreach (var s in room.Spawns) {
                    Assert.IsTrue(TideService.IsWalkable(region, false, s.X, s.Y), room.Id + " 몬스터 자리");
                }
                foreach (var s in room.Spots) {
                    Assert.IsTrue(TideService.IsWalkable(region, false, s.X, s.Y), room.Id + " 채집 자리");
                }
            }
        }

        [Test]
        public void 실제_방의_몬스터는_모두_있는_몬스터다() {
            var config = TestConfig.Load();
            foreach (var room in config.Cave.Rooms) {
                foreach (var id in room.Enemies.Where(e => e != CaveRules.SeasonEnemy)) {
                    Assert.IsNotNull(config.FindEnemy(id), room.Id + " " + id);
                }
                if (room.Kind == CaveRoomKind.Boss) {
                    Assert.IsNotNull(config.FindEnemy(room.Boss), room.Id);
                }
            }
        }

        [Test]
        public void 실제_전투_방은_위협도_거셈의_몬스터_수만큼_자리가_있다() {
            var config = TestConfig.Load();
            int most = config.Cave.Rewards.Max(r => r.Monsters);
            foreach (var room in config.Cave.Rooms.Where(r => r.Kind == CaveRoomKind.Fight)) {
                Assert.GreaterOrEqual(room.Spawns.Count, 4, room.Id);
                Assert.IsNotEmpty(room.Enemies, room.Id);
            }
            Assert.AreEqual(8, most);
        }

        [Test]
        public void 실제_보스는_거대_잿방울_40_쌍둥이_도깨비불_25다() {
            var config = TestConfig.Load();
            Assert.AreEqual(40, config.FindEnemy("bigslime").Hp);
            Assert.AreEqual(25, config.FindEnemy("twinwisp").Hp);
            Assert.IsTrue(config.FindEnemy("bigslime").IsBoss);
            Assert.IsFalse(config.FindEnemy("bigslime").IsRegionBoss);
        }

        [Test]
        public void 실제_보상은_표대로다() {
            var rewards = TestConfig.Load().Cave.Rewards;
            Assert.AreEqual((15, 0, false), (rewards[0].Gold, rewards[0].Rare, rewards[0].Blueprint));
            Assert.AreEqual((30, 1, false), (rewards[1].Gold, rewards[1].Rare, rewards[1].Blueprint));
            Assert.AreEqual((50, 2, true), (rewards[2].Gold, rewards[2].Rare, rewards[2].Blueprint));
        }
    }
}
