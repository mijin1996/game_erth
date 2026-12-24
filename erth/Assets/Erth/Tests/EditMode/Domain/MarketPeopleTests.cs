using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    /// <summary>3권 두 번째 조각: 몬스터 · 보스 · 주민 · 도리 상점 · 재봉 · 하루 정산 시세.</summary>
    public sealed class MarketPeopleTests {
        private static readonly GameConfig Config = TestConfig.Load();
        private static readonly RegionSpec Market = Config.Regions.Find("market");

        // ---------- 몬스터 · 보스 ----------
        [Test]
        public void 시장에는_갑옷_멧돼지가_나오고_번개에_약하다() {
            var boar = Config.FindEnemy("boar");

            Assert.AreEqual("boar", Market.SpawnEnemy);
            Assert.Greater(Market.SpawnCap, 0);
            Assert.AreEqual(BulletPattern.Charge, boar.Pattern);
            Assert.IsFalse(boar.IsBoss);
            Assert.Greater(boar.ChargeSeconds, 0.5f, "돌진 전에 알아챌 시간");
            Assert.AreEqual(2, CombatService.WeakDamage(boar, "thunder", 1), "올림");
            Assert.AreEqual(1, CombatService.WeakDamage(boar, "fire", 1));
        }

        [Test]
        public void 저울_도깨비는_시장_보스다() {
            var boss = Config.FindEnemy("scale");

            Assert.AreEqual(BulletPattern.ScaleCycle, boss.Pattern);
            Assert.IsTrue(boss.IsBoss);
            Assert.IsTrue(boss.IsMarketBoss);
            Assert.IsFalse(boss.IsSeaBoss);
            Assert.AreEqual(160, boss.Hp);
            Assert.AreEqual("scale", Market.BossEnemy);
            Assert.AreEqual("turtle", Config.Regions.Find("sea").BossEnemy);
        }

        [Test]
        public void 보스는_요리_장을_끝낸_뒤_나온다_바다와_같은_자리_규칙() {
            Assert.AreEqual(2, Market.BossPage);
            Assert.AreEqual(2, Config.Regions.Find("sea").BossPage);
            Assert.IsNotNull(Market.BossSpawn);
            Assert.IsNotNull(Market.BossArena);
            Assert.IsTrue(TideService.IsWalkable(Market, false, Market.BossArena.X0 + 0.5f, Market.BossArena.Y0 + 0.5f));
        }

        [Test]
        public void 보스는_동전_낙하와_돌진을_번갈아_한다() {
            Assert.AreEqual(MarketAttack.Coins, MarketCombatService.AttackOf(0));
            Assert.AreEqual(MarketAttack.Dash, MarketCombatService.AttackOf(1));
            Assert.AreEqual(MarketAttack.Coins, MarketCombatService.AttackOf(2));
        }

        [Test]
        public void 동전이_떨어지는_원_안이면_맞는다() {
            Assert.IsTrue(MarketCombatService.IsInDrop(5f, 5f, 1.5f, 5.5f, 5.5f));
            Assert.IsTrue(MarketCombatService.IsInDrop(5f, 5f, 1.5f, 6.5f, 5f), "경계");
            Assert.IsFalse(MarketCombatService.IsInDrop(5f, 5f, 1.5f, 7f, 5f));
        }

        [Test]
        public void 동전_자리는_플레이어_둘레에_개수만큼_나온다() {
            var spots = MarketCombatService.DropSpots(10f, 10f, 3, 2f);

            Assert.AreEqual(3, spots.Count);
            Assert.AreEqual((10f, 10f), spots[0], "첫 동전은 플레이어 바로 위");
            foreach (var s in spots.Skip(1)) {
                Assert.AreEqual(2f, System.MathF.Sqrt((s.X - 10f) * (s.X - 10f) + (s.Y - 10f) * (s.Y - 10f)), 0.001f);
            }
        }

        // ---------- 주민 ----------
        [Test]
        public void 시장_주민_셋이_표에_있고_좋아하는_것이_다르다() {
            var dori = Config.Neighbors.First(n => n.Id == "dori");
            var mori = Config.Neighbors.First(n => n.Id == "mori");
            var ruru = Config.Neighbors.First(n => n.Id == "ruru");

            Assert.AreEqual(ItemId.Pumpkin, dori.Likes);
            Assert.AreEqual(ItemId.Potato, mori.Likes);
            Assert.AreEqual(ItemId.Tomato, ruru.Likes);
            foreach (var n in new[] { dori, mori, ruru }) {
                Assert.AreEqual(2, n.Season, "가을 생일: " + n.Id);
                Assert.IsNotEmpty(n.News);
                Assert.IsNotNull(n.Clothes);
            }
        }

        [Test]
        public void 시장_주민_자리가_데이터에_있다() {
            var ids = Market.Npcs.Select(n => n.Id).ToArray();

            CollectionAssert.AreEquivalent(new[] { "dori", "mori", "ruru" }, ids);
            Assert.IsNotNull(Market.Npcs.First(n => n.Id == "dori").HomeAt, "도리는 구하면 섬에서 산다");
            Assert.IsNull(Market.Npcs.First(n => n.Id == "mori").HomeAt);
            Assert.IsNotNull(Config.Story.FindDialogue("doriMeet"));
            Assert.IsNotNull(Config.Story.FindDialogue("scaleDone"));
            foreach (var n in Market.Npcs) {
                Assert.IsTrue(TideService.IsWalkable(Market, false, n.At.X, n.At.Y), n.Id);
            }
        }

        // ---------- 하루 정산 시세 ----------
        [Test]
        public void 하루_정산은_넘겨_준_값표를_쓴다() {
            var s = LifeService.Restore(null, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 5 }, null, -1);
            s = LifeService.Display(LifeService.Display(s, ItemId.Jam), ItemId.Jam);

            var plain = LifeService.NextDay(s, 0, false).gold;
            var scaled = LifeService.NextDay(s, 0, false, (item, price) => price * 3 / 2).gold;

            Assert.AreEqual(40, plain);
            Assert.AreEqual(60, scaled);
        }

        [Test]
        public void 정산에_시세를_곱한_값은_손님_판매와_같은_식이다() {
            var spec = Config.Scale;
            int day = Enumerable.Range(1, 6).First(d => ScaleService.HighKind(d, spec) == ScaleKind.Dish);
            var s = LifeService.Display(LifeService.Restore(null, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 1 }, null, -1), ItemId.Jam);

            int gold = LifeService.NextDay(s, 0, false, (item, price) => ScaleService.Price(price, item, day, spec)).gold;

            Assert.AreEqual(ScaleService.Price(20, ItemId.Jam, day, spec), gold);
            Assert.AreEqual(30, gold);
        }

        // ---------- 도리 상점 · 재봉 ----------
        [Test]
        public void 도리의_상점과_재봉은_시장_보스를_정화해야_열린다() {
            Assert.IsFalse(MarketService.IsShopOpen(RegionState.Start));
            Assert.IsFalse(MarketService.IsShopOpen(RegionState.Start.Clear("dori")));
            Assert.IsTrue(MarketService.IsShopOpen(RegionState.Start.Clear("market")));
        }

        [Test]
        public void 도리는_오늘_시세로_하나씩_사들인다() {
            var spec = Config.Scale;
            int day = Enumerable.Range(1, 6).First(d => ScaleService.HighKind(d, spec) == ScaleKind.Dish);
            var s = LifeService.Restore(null, new[] { 0, 0, 0, 0, 0, 0, 0, 0, 2 }, null, -1);

            var sold = MarketService.SellToDori(s, ItemId.Jam, 0, day, spec);

            Assert.AreEqual(30, sold.Gold);
            Assert.AreEqual(1, LifeService.CountOf(sold.State, ItemId.Jam));
        }

        [Test]
        public void 없는_것은_팔_수_없다() {
            var sold = MarketService.SellToDori(LifeService.Empty, ItemId.Jam, 0, 1, Config.Scale);

            Assert.AreEqual(0, sold.Gold);
            Assert.AreEqual(0, LifeService.CountOf(sold.State, ItemId.Jam));
        }

        [Test]
        public void 상점_레벨_값도_시세에_더해진다() {
            var spec = Config.Scale;
            int day = Enumerable.Range(1, 6).First(d => ScaleService.PercentOf(ItemId.Strawberry, d, spec) == 100);
            var s = LifeService.Restore(null, new[] { 1 }, null, -1);

            var sold = MarketService.SellToDori(s, ItemId.Strawberry, 3, day, spec);

            Assert.AreEqual(LifeService.SellPrice(ItemId.Strawberry, 3), sold.Gold);
        }

        [Test]
        public void 재봉은_색만_반값에_상점_레벨_없이_판다() {
            var owned = OwnedLooks.Default;

            var top = WardrobeService.CheckTailor(LookPart.TopColor, 1, owned, 100, 6);
            var hair = WardrobeService.CheckTailor(LookPart.HairColor, 1, owned, 100, 6);

            Assert.AreEqual(5, ((Erth.Domain.Common.Result<int, WardrobeError>.Success)top).Data);
            Assert.AreEqual(8, ((Erth.Domain.Common.Result<int, WardrobeError>.Success)hair).Data);
        }

        [Test]
        public void 재봉에서_색이_아닌_것은_못_사고_골드가_모자라면_못_산다() {
            var hat = WardrobeService.CheckTailor(LookPart.Hat, 1, OwnedLooks.Default, 999, 6);
            var poor = WardrobeService.CheckTailor(LookPart.TopColor, 1, OwnedLooks.Default, 4, 6);
            var owned = WardrobeService.CheckTailor(LookPart.TopColor, 0, OwnedLooks.Default, 99, 6);

            Assert.AreEqual(WardrobeError.NoSuchItem, ((Erth.Domain.Common.Result<int, WardrobeError>.Failure)hat).Error);
            Assert.AreEqual(WardrobeError.NotEnoughGold, ((Erth.Domain.Common.Result<int, WardrobeError>.Failure)poor).Error);
            Assert.AreEqual(WardrobeError.AlreadyOwned, ((Erth.Domain.Common.Result<int, WardrobeError>.Failure)owned).Error);
        }
    }
}
