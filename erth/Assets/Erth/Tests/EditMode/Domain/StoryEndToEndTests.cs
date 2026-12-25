using System.Collections.Generic;
using System.Linq;
using Erth.Data.DataSource;
using Erth.Data.Repository;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Tests.Data;
using NUnit.Framework;

namespace Erth.Tests {
    /// <summary>새 이야기 시작부터 엔딩까지: 장마다 완료 조건을 서비스 호출로 채워 가며 다음이 열리는지, 저장해도 같은지 확인한다.</summary>
    public sealed class StoryEndToEndTests {
        private static readonly GameConfig Config = TestConfig.Load();

        private sealed class FakeWorld : IStoryWorld {
            public bool IsNight { get; set; }
            public bool AnyPlayerInForest { get; set; }
            public readonly Dictionary<string, int> Built = new Dictionary<string, int>();
            public int CountBuilt(string id) => Built.TryGetValue(id, out int n) ? n : 0;
        }

        /// <summary>한 판의 이야기 상태를 모은 것 (Game 이 들고 있는 것과 같은 조각).</summary>
        private sealed class Run {
            public readonly StoryService Story = new StoryService(Config);
            public readonly WalletService Wallet = new WalletService();
            public readonly FakeWorld World = new FakeWorld();
            public RegionState Regions = RegionState.Start;
            public VolumeState Volumes = VolumeState.None;
            public NeighborState Neighbors = NeighborState.None;
            public readonly List<(string Volume, int Page)> Done = new List<(string, int)>();

            public bool BookOne => Story.Stage == StoryStage.Done;
            public VolumeWorld Now => new VolumeWorld(Regions, World.CountBuilt, NeighborService.FriendCount(Neighbors));

            public void Tick() {
                Story.Tick(World, 0.1f);
                var step = VolumeService.Tick(Config.Volumes, Volumes, BookOne, Now);
                Volumes = step.State;
                Done.AddRange(step.Completed);
            }

            public int PagesDone(string volume) => VolumeService.Of(Volumes, volume).Pages.Count(p => p);
            public bool IsOpen(string volume) => VolumeService.IsOpen(Config.Volumes, Volumes, volume, BookOne);

            public SaveState ToSave() {
                return SaveRepositoryTests.Sample() with {
                    Story = Story.Snapshot(), Regions = Regions, Volumes = Volumes, Neighbors = Neighbors
                };
            }
        }

        private static SaveState RoundTrip(SaveState state) {
            var repo = new SaveRepository(new MemorySaveDataSource());
            repo.Save(state);
            return ((Result<SaveState, SaveError>.Success)repo.Load()).Data;
        }


        // JSON 에서 "key": [ ... ] 한 칸을 대괄호 짝을 맞춰 지운다 (옛 파일에는 없던 칸을 흉내)
        private static string RemoveArrayField(string json, string key) {
            int at = json.IndexOf("\"" + key + "\"", System.StringComparison.Ordinal);
            if (at < 0) {
                return json;
            }
            int open = json.IndexOf('[', at);
            int depth = 0;
            int end = open;
            for (; end < json.Length; end++) {
                depth += json[end] == '[' ? 1 : json[end] == ']' ? -1 : 0;
                if (depth == 0) {
                    break;
                }
            }
            int head = at;
            while (head > 0 && json[head - 1] != ',') {
                head--;
            }
            return json.Remove(head - 1, end + 1 - (head - 1));
        }

        // ---------- 1권 숲 ----------
        private static void PlayForest(Run r) {
            Assert.AreEqual(StoryStage.Intro, r.Story.Stage);
            r.Story.FinishIntro();
            Assert.IsTrue(r.Story.TalkToGrandma(r.Wallet));
            Assert.IsFalse(r.Story.TalkToGrandma(r.Wallet), "꽃씨는 한 번만");
            Assert.AreEqual(StoryStage.PlantFlower, r.Story.Stage);
            Assert.AreEqual(3, r.Wallet.Get("wood"), "꽃밭 하나(나무 1)와 집(나무 6)을 지을 재료는 직접 모은다");

            r.World.Built["flower"] = 1;
            r.Tick();
            Assert.AreEqual(StoryStage.FindForest, r.Story.Stage);
            r.Story.MeetHaru();
            Assert.AreEqual(StoryStage.Book, r.Story.Stage);

            // 1장 꽃밭 3개
            r.World.Built["flower"] = 3;
            r.Tick();
            Assert.IsTrue(r.Story.IsPageDone(0));
            // 2장 보리: 찾고 → 집 → 이사
            r.World.Built["house"] = 1;
            r.Tick();
            Assert.IsFalse(r.Story.IsPageDone(1), "보리를 찾기 전에는 집만으로 끝나지 않는다");
            r.Story.FindBori();
            r.Tick();
            Assert.IsTrue(r.Story.BoriHome);
            Assert.IsTrue(r.Story.IsPageDone(1));
            // 3장 밤의 숲 4초
            r.World.IsNight = true;
            r.World.AnyPlayerInForest = true;
            for (int i = 0; i < 60 && !r.Story.IsPageDone(2); i++) {
                r.Tick();
            }
            Assert.IsTrue(r.Story.IsPageDone(2));
            // 4장 수호자
            r.Story.PurifyGuardian();
            r.Tick();
            Assert.AreEqual(StoryStage.Done, r.Story.Stage);
            Assert.AreEqual(0f, r.Story.Gray);
        }

        // ---------- 각 권 ----------
        private static void PlaySea(Run r) {
            Assert.IsTrue(r.IsOpen("sea"));
            Assert.AreEqual(0, r.PagesDone("sea"));
            r.Tick();
            Assert.AreEqual(0, r.PagesDone("sea"), "나루터를 고치기 전에는 첫 장이 안 끝난다");
            // 1장 나루터: 나무 20
            r.Wallet.Add("wood", 20);
            Assert.IsTrue(r.Wallet.Spend(new[] { new Cost("wood", Config.Regions.Find("sea").RepairWood) }) is Result<Unit, WalletError>.Success);
            r.Regions = RegionService.Unlock(Config.Regions, r.Regions, "sea");
            r.Tick();
            Assert.AreEqual(1, r.PagesDone("sea"));
            // 2장 수 구하기
            r.Regions = r.Regions.Clear("sue");
            r.Tick();
            Assert.AreEqual(2, r.PagesDone("sea"));
            // 3장 밤 물고기 2마리 (장이 닿기 전에 낚은 것은 세지 않는다)
            for (int i = 0; i < 2; i++) {
                r.Volumes = VolumeService.RecordNightCatch(Config.Volumes, r.Volumes);
                r.Tick();
            }
            Assert.AreEqual(3, r.PagesDone("sea"));
            Assert.IsFalse(r.Regions.HasCleared("sea"));
            // 4장 거북
            r.Regions = r.Regions.Clear("sea");
            r.Tick();
            Assert.AreEqual(4, r.PagesDone("sea"));
        }

        private static void PlayMarket(Run r) {
            Assert.IsTrue(r.IsOpen("market"));
            r.Regions = RegionService.Unlock(Config.Regions, r.Regions, "market");
            // 1장 판매 5
            for (int i = 0; i < 5; i++) {
                r.Volumes = VolumeService.RecordSale(Config.Volumes, r.Volumes, r.BookOne);
                r.Tick();
            }
            Assert.AreEqual(1, r.PagesDone("market"));
            // 2장 도리
            r.Regions = r.Regions.Clear("dori");
            r.Tick();
            Assert.AreEqual(2, r.PagesDone("market"));
            // 3장 요리 4종
            foreach (var dish in new[] { ItemId.Jam, ItemId.Soup, ItemId.Bread, ItemId.Stirfry }) {
                r.Volumes = VolumeService.RecordDish(Config.Volumes, r.Volumes, dish);
                r.Volumes = VolumeService.RecordDish(Config.Volumes, r.Volumes, dish);
                r.Tick();
            }
            Assert.AreEqual(3, r.PagesDone("market"));
            // 4장 저울 도깨비
            r.Regions = r.Regions.Clear("market");
            r.Tick();
            Assert.AreEqual(4, r.PagesDone("market"));
            Assert.IsTrue(MarketService.IsShopOpen(r.Regions));
        }

        private static void PlayFestival(Run r) {
            Assert.IsTrue(r.IsOpen("festival"));
            r.Regions = RegionService.Unlock(Config.Regions, r.Regions, "festival");
            r.World.Built["lamp"] = 5;
            r.Tick();
            Assert.AreEqual(1, r.PagesDone("festival"));
            r.Regions = r.Regions.Clear("pipi");
            r.Tick();
            Assert.AreEqual(2, r.PagesDone("festival"));
            // 친구 3명: 하루에 말 걸기 +1, 좋아하는 선물 +8 — 하루로는 9라서 이틀이 걸린다
            int day = 1;
            foreach (var id in new[] { "grandma", "bori", "momo" }) {
                var spec = Config.Neighbors.First(n => n.Id == id);
                for (int d = 0; d < 2; d++, day++) {
                    r.Neighbors = NeighborService.Talk(r.Neighbors, spec, day).State;
                    if (NeighborService.Give(r.Neighbors, spec, spec.Likes, day) is Result<GiftOutcome, NeighborError>.Success gift) {
                        r.Neighbors = gift.Data.State;
                    }
                }
                r.Tick();
            }
            Assert.AreEqual(3, NeighborService.FriendCount(r.Neighbors));
            Assert.AreEqual(3, r.PagesDone("festival"));
            r.Regions = r.Regions.Clear("festival");
            r.Tick();
            Assert.AreEqual(4, r.PagesDone("festival"));
        }

        private static readonly Dictionary<string, System.Action<Run>> Plays = new Dictionary<string, System.Action<Run>> {
            { "sea", PlaySea }, { "market", PlayMarket }, { "festival", PlayFestival }
        };

        // ---------- 마지막 장 ----------
        private static void PlayFinale(Run r) {
            var spec = Config.Finale;
            Assert.IsTrue(FinalService.IsOpen(Config.Volumes, r.Volumes, r.BookOne));
            r.Regions = RegionService.Unlock(Config.Regions, r.Regions, FinalService.RegionId);
            var go = RegionService.Travel(Config.Regions, r.Regions, FinalService.RegionId, DayPhase.Morning, false);
            Assert.IsInstanceOf<Result<RegionState, TravelError>.Success>(go, "재의 왕국으로 배를 탈 수 있다");
            r.Regions = ((Result<RegionState, TravelError>.Success)go).Data;
            Assert.IsFalse(RegionService.MustReturn(r.Regions, DayPhase.Night));

            // 웨이브: 불씨 둘레에 몬스터가 없으면 불씨는 깎이지 않고, 웨이브는 다 쓰러뜨려야 넘어간다
            var ember = EmberService.Start(spec);
            Assert.AreEqual(ember, EmberService.Tick(spec, ember, 0, 100f));
            for (int w = 0; w < spec.Waves.Count; w++) {
                Assert.IsFalse(FinalService.IsWaveDone(spec.Waves[w].Count - 1, spec.Waves[w].Count, 0));
                Assert.IsTrue(FinalService.IsWaveDone(spec.Waves[w].Count, spec.Waves[w].Count, 0));
            }
            Assert.IsTrue(FinalService.IsLastWave(spec, spec.Waves.Count - 1));
            // 한 웨이브를 못 막으면 불씨가 꺼진다 (다시 시작할 수 있다)
            Assert.IsTrue(EmberService.IsOut(EmberService.Tick(spec, ember, 3, spec.DrainSeconds * spec.EmberHp + 1f)));

            // 왕: 불씨 앞에 3초 서면 꺼지고, 꺼진 동안 걸어오지 않으며, 다시 켜진다
            var shield = ShieldState.Start;
            var walk = KingWalkState.Start;
            float t = 0f;
            for (; ShieldService.IsOn(shield) && t < 30f; t += 0.1f) {
                shield = ShieldService.Tick(spec, shield, true, 0.1f);
            }
            Assert.IsFalse(ShieldService.IsOn(shield), "서 있으면 방어막이 꺼진다");
            Assert.LessOrEqual(t, spec.StandSeconds + 0.5f);
            Assert.IsFalse(KingWalkService.Tick(spec, walk, ShieldService.IsOn(shield), 1f).Reached);
            for (t = 0f; !ShieldService.IsOn(shield) && t < 30f; t += 0.1f) {
                shield = ShieldService.Tick(spec, shield, false, 0.1f);
            }
            Assert.IsTrue(ShieldService.IsOn(shield), "시간이 지나면 방어막이 다시 켜진다");

            // 왕을 정화하면 끝 표식
            r.Regions = r.Regions.Clear(FinalService.RegionId);
            Assert.IsTrue(FinalService.IsCleared(r.Regions));
        }

        // ---------- 종단 ----------
        [Test]
        public void 새_이야기는_숲_세_권_마지막_장_엔딩까지_막힘없이_이어진다() {
            var r = new Run();
            Assert.IsFalse(r.IsOpen("sea"), "숲을 끝내기 전에는 아무 권도 안 열린다");
            Assert.IsFalse(FinalService.IsOpen(Config.Volumes, r.Volumes, r.BookOne));
            PlayForest(r);
            foreach (var v in Config.Volumes) {
                Assert.IsTrue(r.IsOpen(v.Id), v.Id + " 은 숲을 끝내면 바로 열린다");
            }
            foreach (var id in new[] { "sea", "market", "festival" }) {
                Assert.IsFalse(FinalService.IsOpen(Config.Volumes, r.Volumes, r.BookOne), id + " 전에는 마지막 장이 안 열린다");
                Plays[id](r);
                Assert.IsTrue(VolumeService.IsComplete(Config.Volumes.First(v => v.Id == id), r.Volumes));
            }
            PlayFinale(r);
            Assert.AreEqual(Config.Volumes.Sum(v => v.Pages.Count), r.Done.Count, "모든 장이 정확히 한 번씩 끝났다 (두 번 보상 없음)");
            Assert.AreEqual(r.Done.Count, r.Done.Distinct().Count());
        }

        [Test]
        public void 세_권은_어떤_순서로_해도_끝나고_마지막_장은_모두_끝난_뒤에만_열린다() {
            var ids = new[] { "sea", "market", "festival" };
            var orders = new[] { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } };
            foreach (var order in orders) {
                var r = new Run();
                PlayForest(r);
                for (int i = 0; i < order.Length; i++) {
                    Plays[ids[order[i]]](r);
                    Assert.AreEqual(i == order.Length - 1, FinalService.IsOpen(Config.Volumes, r.Volumes, r.BookOne), string.Join(",", order));
                }
                PlayFinale(r);
            }
        }

        [Test]
        public void 세_권을_동시에_진행해도_서로의_진행이_섞이지_않는다() {
            var r = new Run();
            PlayForest(r);
            r.Regions = r.Regions.Unlock("sea").Unlock("market").Unlock("festival");
            r.World.Built["lamp"] = 5;
            r.Regions = r.Regions.Clear("sue").Clear("dori").Clear("pipi");
            r.Tick();
            Assert.AreEqual(2, r.PagesDone("sea"));
            Assert.AreEqual(0, r.PagesDone("market"), "판매 5를 못 채웠다");
            Assert.AreEqual(2, r.PagesDone("festival"), "친구 3명을 못 채웠다");
            // 밤 물고기는 바다 장만 센다
            r.Volumes = VolumeService.RecordNightCatch(Config.Volumes, r.Volumes);
            Assert.AreEqual(0, VolumeService.Of(r.Volumes, "market").Catch);
            Assert.AreEqual(0, VolumeService.Of(r.Volumes, "festival").Catch);
            Assert.AreEqual(1, VolumeService.Of(r.Volumes, "sea").Catch);
        }

        // ---------- 장 데이터의 짜임 (조건을 채울 방법이 있는가) ----------
        [Test]
        public void 구출_장의_주민은_지역에_있고_만나는_대사가_있다() {
            foreach (var v in Config.Volumes) {
                foreach (var page in v.Pages.Where(p => p.Type == PageType.RescueNpc)) {
                    var npc = Config.Regions.List.SelectMany(rg => rg.Npcs ?? new RegionNpc[0]).FirstOrDefault(n => n.Id == page.Target);
                    bool isSue = page.Target == "sue" && Config.Regions.Find("sea").Npc != null;
                    Assert.IsTrue(npc != null || isSue, $"{v.Id}: {page.Target} 가 있는 지역이 없다");
                    Assert.IsNotNull(Config.Story.FindDialogue(page.Target + "Meet"), page.Target + "Meet 대사");
                    Assert.IsTrue(Config.Neighbors.Any(n => n.Id == page.Target), page.Target + " 주민 데이터");
                }
            }
        }

        [Test]
        public void 정화_장의_보스는_그_지역에서_앞_장을_끝낸_뒤_나오고_끝낸_대사가_있다() {
            foreach (var v in Config.Volumes) {
                int index = v.Pages.ToList().FindIndex(p => p.Type == PageType.PurifyBoss);
                Assert.GreaterOrEqual(index, 0, v.Id);
                var region = Config.Regions.Find(v.Pages[index].Target);
                Assert.IsNotNull(region, v.Id + " 보스 지역");
                Assert.AreEqual(index - 1, region.BossPage, $"{region.Id}: 보스는 바로 앞 장을 끝낸 뒤 나와야 한다");
                var enemy = Config.FindEnemy(region.BossEnemy);
                Assert.IsNotNull(enemy, region.BossEnemy);
                Assert.IsTrue(enemy.IsBoss && enemy.IsRegionBoss, region.BossEnemy);
                Assert.IsNotNull(Config.Story.FindDialogue(region.BossEnemy + "Done"), region.BossEnemy + "Done 대사");
                Assert.IsNotNull(region.BossArena, region.Id + " 경기장");
                Assert.IsNotNull(region.BossSpawn, region.Id + " 보스 자리");
            }
        }

        [Test]
        public void 권마다_열림_대사가_있고_고쳐야_하는_나루터는_나무로_고칠_수_있다() {
            foreach (var v in Config.Volumes) {
                Assert.IsNotNull(Config.Story.FindDialogue("volume" + char.ToUpperInvariant(v.Id[0]) + v.Id.Substring(1)), v.Id);
                var region = Config.Regions.Find(v.Id);
                Assert.IsNotNull(region, v.Id + " 의 지역");
                Assert.Greater(region.Dock.X, 0f);
                Assert.IsNotNull(RegionService.DockFor(Config.Regions, Config.Regions.Home, region), v.Id + " 섬쪽 나루터");
            }
            Assert.IsNotNull(Config.Story.FindDialogue("finalOpen"));
            Assert.IsNotNull(Config.Story.FindDialogue("kingDone"));
            Assert.IsNotNull(Config.Story.FindDialogue("end"));
        }

        [Test]
        public void 요리_장은_계절_안에_네_가지_요리를_만들_재료가_있다() {
            int kinds = Config.Volumes.SelectMany(v => v.Pages).Where(p => p.Type == PageType.CookKinds).Max(p => p.Count);
            var dishes = new[] { ItemId.Jam, ItemId.Soup, ItemId.Bread, ItemId.Stirfry, ItemId.Pie };
            // 재료 작물은 봄(딸기 감자) 여름(옥수수) 가을(버섯 호박)에 자란다 → 한 해 안에 4종 이상 가능
            var seasons = dishes.Select(d => (int)LifeService.IngredientOf(d) / 2).Distinct().Count();
            Assert.GreaterOrEqual(dishes.Length, kinds);
            Assert.GreaterOrEqual(seasons, 2);
        }

        // ---------- 저장 · 불러오기 ----------
        [Test]
        public void 이야기_어느_지점에서_저장해도_불러오면_같은_상태다() {
            var r = new Run();
            PlayForest(r);
            PlaySea(r);
            r.Regions = r.Regions.Unlock("market").Clear("dori");
            r.Volumes = VolumeService.MarkOpened(Config.Volumes, r.Volumes, "market");
            r.Tick();
            r.Volumes = VolumeService.RecordSale(Config.Volumes, r.Volumes, r.BookOne);

            var back = RoundTrip(r.ToSave());

            Assert.AreEqual(StoryStage.Done, back.Story.Stage);
            Assert.IsTrue(back.Story.BoriHome);
            Assert.IsTrue(back.Story.Guardian);
            Assert.AreEqual(r.Volumes.List.Count, back.Volumes.List.Count);
            foreach (var v in r.Volumes.List) {
                var b = VolumeService.Of(back.Volumes, v.Id);
                CollectionAssert.AreEqual(v.Pages, b.Pages, v.Id);
                Assert.AreEqual(v.Catch, b.Catch);
                Assert.AreEqual(v.Sold, b.Sold, v.Id + " 판 수");
                Assert.AreEqual(v.Dishes, b.Dishes);
                Assert.AreEqual(v.IsOpened, b.IsOpened);
            }
            Assert.IsTrue(back.Regions.Contains("sea") && back.Regions.Contains("market"));
            Assert.IsTrue(back.Regions.HasCleared("sue") && back.Regions.HasCleared("sea") && back.Regions.HasCleared("dori"));

            // 불러온 상태로 이어서 해도 막히지 않는다
            var story = new StoryService(Config);
            story.Restore(back.Story);
            Assert.AreEqual(StoryStage.Done, story.Stage);
            var step = VolumeService.Tick(Config.Volumes, back.Volumes, story.Stage == StoryStage.Done, new VolumeWorld(back.Regions));
            Assert.AreEqual(0, step.Completed.Count, "불러온다고 이미 끝낸 장이 다시 끝나지 않는다");
        }

        [Test]
        public void 마지막_장까지_끝낸_저장은_엔딩_뒤에도_끝난_상태로_불러와진다() {
            var r = new Run();
            PlayForest(r);
            foreach (var id in new[] { "sea", "market", "festival" }) {
                Plays[id](r);
            }
            PlayFinale(r);
            r.Regions = r.Regions.MoveTo(RegionState.HomeId);

            var back = RoundTrip(r.ToSave());

            Assert.IsTrue(FinalService.IsCleared(back.Regions));
            Assert.IsTrue(FinalService.IsOpen(Config.Volumes, back.Volumes, back.Story.Stage == StoryStage.Done));
            Assert.IsTrue(back.Regions.Contains(FinalService.RegionId));
            foreach (var v in Config.Volumes) {
                Assert.IsTrue(VolumeService.IsComplete(v, back.Volumes), v.Id);
            }
        }

        [Test]
        public void 권_칸이_없는_옛_저장은_숲만_끝난_상태로_읽히고_세_권이_열린다() {
            var r = new Run();
            PlayForest(r);
            var source = new MemorySaveDataSource();
            new SaveRepository(source).Save(r.ToSave());
            var json = source.Read();
            // 옛 파일에는 없던 칸을 지운다
            foreach (var key in new[] { "volumes", "regionsUnlocked", "regionsCleared", "friends", "lanterns", "zones" }) {
                json = RemoveArrayField(json, key);
            }
            var old = new MemorySaveDataSource();
            old.Write(json);

            var loaded = new SaveRepository(old).Load();
            Assert.IsInstanceOf<Result<SaveState, SaveError>.Success>(loaded, loaded is Result<SaveState, SaveError>.Failure f ? f.Error.ToString() : "");
            var back = ((Result<SaveState, SaveError>.Success)loaded).Data;

            Assert.AreEqual(StoryStage.Done, back.Story.Stage);
            Assert.AreEqual(0, VolumeService.CompletedPages(Config.Volumes, back.Volumes));
            foreach (var v in Config.Volumes) {
                Assert.IsTrue(VolumeService.IsOpen(Config.Volumes, back.Volumes, v.Id, true), v.Id);
            }
            Assert.IsFalse(FinalService.IsOpen(Config.Volumes, back.Volumes, true));
            Assert.AreEqual(RegionState.HomeId, back.Regions.CurrentId);
        }

        [Test]
        public void 숲_도중_저장해도_이어서_끝낼_수_있다() {
            var r = new Run();
            r.Story.FinishIntro();
            r.Story.TalkToGrandma(r.Wallet);
            r.World.Built["flower"] = 1;
            r.Tick();
            r.Story.MeetHaru();
            r.World.Built["flower"] = 3;
            r.Tick();

            var back = RoundTrip(r.ToSave());
            var story = new StoryService(Config);
            story.Restore(back.Story);

            Assert.AreEqual(StoryStage.Book, story.Stage);
            Assert.AreEqual(1, story.CompletedCount);
            Assert.AreEqual(1, story.NextPageIndex);
        }
    }
}
