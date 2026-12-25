using System.Linq;
using System.Text.RegularExpressions;
using Erth.Data.DataSource;
using Erth.Data.Repository;
using Erth.Domain.Common;
using Erth.Domain.Model;
using NUnit.Framework;

namespace Erth.Tests.Data {
    /// <summary>저장 v2 호환: 새로 늘린 칸을 저장 · 불러오고, 그 칸이 없는 옛 파일도 읽힌다.</summary>
    public class SaveCompatTests {
        // 뒤에 더해진 칸의 JSON 키 (옛 파일에는 없던 것)
        private static readonly string[] NewKeys = {
            "difficulty", "eventDay", "eventKind", "eventClaimed", "branch", "branchSteps", "branchCounts",
            "newsDay", "news", "newsHeard", "friends", "zones", "keepsakes", "regionsUnlocked", "regionsCleared", "volumes", "xp", "talentActions", "talentFocus", "lanterns", "patternOwned", "patternWorn"
        };

        private static SaveState Load(MemorySaveDataSource source) {
            return ((Result<SaveState, SaveError>.Success)new SaveRepository(source).Load()).Data;
        }

        [Test]
        public void 하루_사건과_난이도와_갈래를_저장하고_불러온다() {
            var source = new MemorySaveDataSource();
            var branch = BranchState.None.Select(BranchId.Battle).With(BranchId.Battle, new BranchProgress(2, 3));
            new SaveRepository(source).Save(SaveRepositoryTests.Sample() with {
                Event = new DailyEventState(4, DailyEventKind.Rain, true), Branch = branch, Difficulty = DifficultyId.Story
            });

            var back = Load(source);

            Assert.AreEqual(new DailyEventState(4, DailyEventKind.Rain, true), back.Event);
            Assert.AreEqual(DifficultyId.Story, back.Difficulty);
            Assert.AreEqual(BranchId.Battle, back.Branch.Selected);
            Assert.AreEqual(new BranchProgress(2, 3), back.Branch.Of(BranchId.Battle));
        }

        [Test]
        public void 열린_지역을_저장하고_불러오면_현재_지역은_집이다() {
            var source = new MemorySaveDataSource();
            var regions = RegionState.Start.Unlock("sea").Unlock("market").MoveTo("sea");
            new SaveRepository(source).Save(SaveRepositoryTests.Sample() with { Regions = regions });

            var back = Load(source);

            CollectionAssert.AreEqual(new[] { "sea", "market" }, back.Regions.Unlocked);
            Assert.IsFalse(back.Regions.HasCleared("sue"));
            Assert.AreEqual(RegionState.HomeId, back.Regions.CurrentId);
        }

        [Test]
        public void 바다에서_끝낸_일을_저장하고_불러온다() {
            var source = new MemorySaveDataSource();
            var regions = RegionState.Start.Unlock("sea").Clear("sea").Clear("sue");
            new SaveRepository(source).Save(SaveRepositoryTests.Sample() with { Regions = regions });

            var back = Load(source);

            Assert.IsTrue(back.Regions.HasCleared("sea"));
            Assert.IsTrue(back.Regions.HasCleared("sue"));
            Assert.IsFalse(back.Regions.HasCleared("market"));
        }

        [Test]
        public void 권_진행을_저장하고_불러온다() {
            var source = new MemorySaveDataSource();
            var volumes = VolumeState.None.With(new VolumeProgress("sea", new[] { true, true, false, false }, 1, true));
            new SaveRepository(source).Save(SaveRepositoryTests.Sample() with { Volumes = volumes });

            var back = Load(source);

            var sea = back.Volumes.List.Single(v => v.Id == "sea");
            CollectionAssert.AreEqual(new[] { true, true, false, false }, sea.Pages);
            Assert.AreEqual(1, sea.Catch);
            Assert.IsTrue(sea.IsOpened);
        }

        [Test]
        public void 시장_진행_판_수와_요리_종류를_저장하고_불러온다() {
            var source = new MemorySaveDataSource();
            var volumes = VolumeState.None.With(new VolumeProgress("market", new[] { true, false, false, false }, 0, true, 4, 0b101));
            new SaveRepository(source).Save(SaveRepositoryTests.Sample() with { Volumes = volumes });

            var market = Load(source).Volumes.List.Single(v => v.Id == "market");

            Assert.AreEqual(4, market.Sold);
            Assert.AreEqual(0b101, market.Dishes);
        }

        [Test]
        public void 판_수와_요리_칸이_없는_2권_저장은_0으로_읽는다() {
            var source = new MemorySaveDataSource();
            var volumes = VolumeState.None.With(new VolumeProgress("sea", new[] { true, false, false, false }, 1, true));
            new SaveRepository(source).Save(SaveRepositoryTests.Sample() with { Volumes = volumes });
            source.Write(Regex.Replace(source.Read(), ",\\s*\"(sold|dishes)\":\\s*\\d+", ""));

            var sea = Load(source).Volumes.List.Single(v => v.Id == "sea");

            Assert.AreEqual(0, sea.Sold);
            Assert.AreEqual(0, sea.Dishes);
            Assert.AreEqual(1, sea.Catch);
        }

        [Test]
        public void 켠_등불을_저장하고_불러온다() {
            var source = new MemorySaveDataSource();
            var light = LanternState.None.With(new Lantern("festival", new GridPoint(10.5f, 8f))).With(new Lantern("festival", new GridPoint(20f, 12f)));
            new SaveRepository(source).Save(SaveRepositoryTests.Sample() with { Light = light });

            var back = Load(source).Light;

            Assert.AreEqual(2, back.CountIn("festival"));
            Assert.AreEqual(new Lantern("festival", new GridPoint(10.5f, 8f)), back.Lanterns[0]);
        }

        [Test]
        public void 등불_칸이_없는_옛_저장은_등불이_없다() {
            var source = new MemorySaveDataSource();
            new SaveRepository(source).Save(SaveRepositoryTests.Sample());
            source.Write(Regex.Replace(source.Read(), ",\\s*\"lanterns\":\\s*\\[[^\\]]*\\]", ""));

            Assert.AreEqual(0, Load(source).Light.Lanterns.Count);
        }

        [Test]
        public void 산_무늬와_입은_무늬를_저장하고_불러온다() {
            var source = new MemorySaveDataSource();
            new SaveRepository(source).Save(SaveRepositoryTests.Sample() with { Pattern = new PatternState(0b101, 2) });

            var back = Load(source).Pattern;

            Assert.IsTrue(back.Has(0));
            Assert.IsFalse(back.Has(1));
            Assert.IsTrue(back.Has(2));
            Assert.AreEqual(2, back.Worn);
        }

        [Test]
        public void 무늬_칸이_없는_옛_저장은_무늬를_입지_않는다() {
            var source = new MemorySaveDataSource();
            new SaveRepository(source).Save(SaveRepositoryTests.Sample());
            source.Write(Regex.Replace(source.Read(), ",\\s*\"pattern(Owned|Worn)\":\\s*-?\\d+", ""));

            var back = Load(source).Pattern;

            Assert.AreEqual(PatternState.NoneWorn, back.Worn);
            Assert.IsFalse(back.Has(0));
        }

        [Test]
        public void 새_칸이_없는_옛_저장은_기본값으로_읽는다() {
            var source = new MemorySaveDataSource();
            new SaveRepository(source).Save(SaveRepositoryTests.Sample());
            string old = source.Read();
            foreach (var key in NewKeys) {
                old = Regex.Replace(old, ",\\s*\"" + key + "\":\\s*(\\[[^\\]]*\\]|\"[^\"]*\"|[^,}\\s]+)", "");
                Assert.IsFalse(old.Contains("\"" + key + "\""), key + " 칸이 남아 있다");
            }
            source.Write(old);

            var back = Load(source);

            Assert.AreEqual("미진", back.PlayerName);
            Assert.AreEqual(DifficultyId.Normal, back.Difficulty);
            Assert.IsNull(back.Event);
            Assert.IsNull(back.Branch);
            Assert.AreEqual(0, back.Keepsakes);
            Assert.IsEmpty(back.Zones.Zones);
            Assert.IsEmpty(back.Regions.Unlocked);
            Assert.IsEmpty(back.Volumes.List);
            Assert.AreEqual(RegionState.HomeId, back.Regions.CurrentId);
            Assert.IsNull(back.Neighbors.News);
            Assert.IsEmpty(back.Neighbors.Friends);
            Assert.IsNull(back.Growth);
        }

        [Test]
        public void 범위_밖_난이도와_사건_번호는_기본값으로_읽는다() {
            var source = new MemorySaveDataSource();
            new SaveRepository(source).Save(SaveRepositoryTests.Sample() with { Event = new DailyEventState(2, DailyEventKind.Merchant, false) });
            string text = Regex.Replace(source.Read(), "\"difficulty\":\\s*0", "\"difficulty\": 99");
            text = Regex.Replace(text, "\"eventKind\":\\s*1", "\"eventKind\": 99");
            Assert.IsTrue(text.Contains("\"difficulty\": 99") && text.Contains("\"eventKind\": 99"), "바꿀 칸을 찾지 못했다");
            source.Write(text);

            var back = Load(source);

            Assert.AreEqual(DifficultyId.Normal, back.Difficulty);
            Assert.AreEqual(DailyEventKind.None, back.Event.Kind);
        }
    }
}
