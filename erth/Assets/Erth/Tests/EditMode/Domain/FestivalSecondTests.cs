using System.Linq;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    public sealed class FestivalSecondTests {
        private static readonly GameConfig Config = TestConfig.Load();
        private static readonly RegionSpec Festival = Config.Regions.Find("festival");

        [Test]
        public void 서리_망령은_8방향_탄을_쏘고_불꽃에_약하다() {
            var wraith = Config.Enemies.First(e => e.Id == "wraith");

            Assert.AreEqual(BulletPattern.Ring8, wraith.Pattern);
            Assert.AreEqual("fire", wraith.WeakTo);
            Assert.IsFalse(wraith.IsBoss);
            Assert.AreEqual("wraith", Festival.SpawnEnemy);
            Assert.Greater(Festival.SpawnCap, 0);
        }

        [Test]
        public void 눈먼_광대는_지역_보스이고_친구_장_뒤에_나온다() {
            var clown = Config.Enemies.First(e => e.Id == "clown");

            Assert.IsTrue(clown.IsFestivalBoss);
            Assert.IsTrue(clown.IsBoss);
            Assert.IsTrue(clown.IsRegionBoss);
            Assert.AreEqual(200, clown.Hp);
            Assert.AreEqual("clown", Festival.BossEnemy);
            Assert.AreEqual(2, Festival.BossPage);
            Assert.IsNotNull(Festival.BossSpawn);
            Assert.IsNotNull(Festival.BossArena);
        }

        [Test]
        public void 다른_보스는_광대가_아니다() {
            Assert.IsFalse(Config.Enemies.First(e => e.Id == "scale").IsFestivalBoss);
            Assert.IsFalse(Config.Enemies.First(e => e.Id == "turtle").IsFestivalBoss);
        }

        [Test]
        public void 축제_주민_넷이_있고_삐삐만_구해야_산다() {
            var npcs = Festival.Npcs.ToDictionary(n => n.Id);

            CollectionAssert.AreEquivalent(new[] { "pipi", "con", "dudu", "byeol" }, npcs.Keys);
            Assert.IsNotNull(npcs["pipi"].HomeAt, "삐삐는 구하면 섬에서 산다");
            Assert.IsNull(npcs["con"].HomeAt);
            Assert.IsNull(npcs["dudu"].HomeAt);
            Assert.IsNull(npcs["byeol"].HomeAt);
        }

        [Test]
        public void 주민_넷은_겨울_생일과_좋아하는_것이_있다() {
            var likes = new System.Collections.Generic.Dictionary<string, ItemId> {
                { "con", ItemId.Cherrysalmon }, { "pipi", ItemId.Jam }, { "dudu", ItemId.FrostRadish }, { "byeol", ItemId.Stirfry }
            };
            foreach (var kv in likes) {
                var spec = Config.Neighbors.First(n => n.Id == kv.Key);
                Assert.AreEqual(3, spec.Season, kv.Key + " 생일은 겨울");
                Assert.AreEqual(kv.Value, spec.Likes, kv.Key);
                Assert.GreaterOrEqual(spec.News.Count, 3, kv.Key);
                Assert.IsTrue(spec.Day >= 1 && spec.Day <= 28, kv.Key);
            }
        }

        [Test]
        public void 분신_자리는_주기마다_바뀌고_같은_자리에_두_번_서지_않는다() {
            int last = -1;
            for (int phase = 0; phase < 40; phase++) {
                int real = FestivalCombatService.RealIndex(phase, FestivalCombatService.Figures);

                Assert.That(real, Is.InRange(0, FestivalCombatService.Figures - 1));
                Assert.AreNotEqual(last, real, "주기 " + phase);
                last = real;
            }
        }

        [Test]
        public void 진짜는_모든_자리에_번갈아_선다() {
            var seen = Enumerable.Range(0, 16).Select(p => FestivalCombatService.RealIndex(p, FestivalCombatService.Figures)).Distinct().Count();

            Assert.AreEqual(FestivalCombatService.Figures, seen);
        }

        [Test]
        public void 자리는_진짜_하나와_분신_셋이_모두_다르다() {
            var spots = FestivalCombatService.FigureSpots(4f, 3f, FestivalCombatService.Figures);

            Assert.AreEqual(1 + FestivalCombatService.Decoys, spots.Count);
            Assert.AreEqual(spots.Count, spots.Distinct().Count());
            foreach (var (x, y) in spots) {
                Assert.LessOrEqual(System.Math.Abs(x), 4.001f);
                Assert.LessOrEqual(System.Math.Abs(y), 3.001f);
            }
        }

        [Test]
        public void 회전_탄막은_고리마다_각도가_돌고_화가_나면_탄이_늘어난다() {
            Assert.AreEqual(0f, FestivalCombatService.SpinOffset(0), 0.0001f);
            Assert.Greater(FestivalCombatService.SpinOffset(1), FestivalCombatService.SpinOffset(0));
            Assert.Greater(FestivalCombatService.SpinOffset(2), FestivalCombatService.SpinOffset(1));
            Assert.Greater(FestivalCombatService.RingCount(true), FestivalCombatService.RingCount(false));
        }

        // ---------- 무늬 ----------
        private static readonly System.Collections.Generic.IReadOnlyList<PatternSpec> Patterns = Config.Patterns;
        private static readonly RegionState Cleared = RegionState.Start.Clear("festival");

        private static PatternWear Wear(PatternState s, int index, int gold, RegionState regions = null) {
            return ((Result<PatternWear, PatternError>.Success)PatternService.Wear(Patterns, s, index, gold, regions ?? Cleared)).Data;
        }

        [Test]
        public void 데이터에_무늬가_넷_있고_값이_있다() {
            Assert.AreEqual(4, Patterns.Count);
            Assert.IsTrue(Patterns.All(p => p.Price > 0 && !string.IsNullOrEmpty(p.Name) && !string.IsNullOrEmpty(p.Id)));
            Assert.AreEqual(Patterns.Count, Patterns.Select(p => p.Id).Distinct().Count());
        }

        [Test]
        public void 광대를_정화하기_전에는_무늬가_잠겨_있다() {
            Assert.IsFalse(PatternService.IsOpen(RegionState.Start));
            Assert.IsTrue(PatternService.IsOpen(Cleared));
            var result = PatternService.Wear(Patterns, PatternState.None, 0, 999, RegionState.Start);

            Assert.AreEqual(PatternError.Locked, ((Result<PatternWear, PatternError>.Failure)result).Error);
        }

        [Test]
        public void 처음_고르면_값을_내고_입는다() {
            var wear = Wear(PatternState.None, 0, 100);

            Assert.AreEqual(Patterns[0].Price, wear.Paid);
            Assert.AreEqual(0, wear.State.Worn);
            Assert.IsTrue(wear.State.Has(0));
        }

        [Test]
        public void 산_무늬는_값_없이_바꾼다() {
            var state = Wear(PatternState.None, 0, 100).State;

            var again = Wear(Wear(state, 1, 100).State, 0, 0);

            Assert.AreEqual(0, again.Paid);
            Assert.AreEqual(0, again.State.Worn);
            Assert.IsTrue(again.State.Has(1), "둘째도 가지고 있다");
        }

        [Test]
        public void 골드가_모자라면_못_사고_그대로다() {
            var result = PatternService.Wear(Patterns, PatternState.None, 0, Patterns[0].Price - 1, Cleared);

            Assert.AreEqual(PatternError.NotEnoughGold, ((Result<PatternWear, PatternError>.Failure)result).Error);
        }

        [Test]
        public void 값이_딱_맞으면_살_수_있다() {
            Assert.AreEqual(0, Wear(PatternState.None, 0, Patterns[0].Price).State.Worn);
        }

        [Test]
        public void 없는_번호는_못_고르고_벗기는_공짜다() {
            var bad = PatternService.Wear(Patterns, PatternState.None, 99, 999, Cleared);
            Assert.AreEqual(PatternError.NoSuchPattern, ((Result<PatternWear, PatternError>.Failure)bad).Error);

            var off = Wear(Wear(PatternState.None, 0, 100).State, -1, 0);
            Assert.AreEqual(PatternState.NoneWorn, off.State.Worn);
            Assert.AreEqual(0, off.Paid);
        }

        [Test]
        public void 다음_번호는_없음에서_시작해_끝_뒤에_없음으로_돈다() {
            var s = PatternState.None;
            int count = Patterns.Count;
            var seen = new System.Collections.Generic.List<int>();
            for (int i = 0; i <= count; i++) {
                int next = PatternService.NextIndex(s, count);
                seen.Add(next);
                s = s with { Worn = next };
            }

            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, -1 }, seen);
        }
    }
}
