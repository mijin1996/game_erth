using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    public class GrowthTests {
        [TestCase(0, 1)]
        [TestCase(19, 1)]
        [TestCase(20, 2)]
        [TestCase(59, 2)]
        [TestCase(60, 3)]
        [TestCase(3799, 19)]
        [TestCase(3800, 20)]
        [TestCase(999999, 20)]
        [TestCase(-5, 1)]
        public void 누적_XP로_레벨을_계산한다(int xp, int level) {
            Assert.AreEqual(level, GrowthService.LevelOf(xp));
        }

        [Test]
        public void 레벨에_닿는_XP는_다음_레벨까지_20곱하기_레벨이다() {
            Assert.AreEqual(0, GrowthService.XpToReach(1));
            Assert.AreEqual(20, GrowthService.XpToReach(2));
            Assert.AreEqual(60, GrowthService.XpToReach(3));
            Assert.AreEqual(3800, GrowthService.XpToReach(20));
        }

        [TestCase(1, 0)]
        [TestCase(2, 1)]
        [TestCase(3, 2)]
        [TestCase(4, 3)]
        [TestCase(7, 3)]
        [TestCase(8, 4)]
        [TestCase(12, 5)]
        [TestCase(16, 6)]
        [TestCase(20, 7)]
        public void 레벨별_최대_체력_보너스(int level, int bonus) {
            Assert.AreEqual(bonus, GrowthService.HpBonus(level));
        }

        [Test]
        public void XP를_더하면_올라간_레벨_수를_알려_준다() {
            var gain = GrowthService.AddXp(GrowthState.None, 60);
            Assert.AreEqual(60, gain.State.Xp);
            Assert.AreEqual(3, gain.Level);
            Assert.AreEqual(2, gain.LevelsGained);
        }

        [Test]
        public void 레벨이_안_오르면_올라간_수가_0이다() {
            var gain = GrowthService.AddXp(GrowthState.None, 19);
            Assert.AreEqual(0, gain.LevelsGained);
        }

        [Test]
        public void 음수_XP는_무시한다() {
            var gain = GrowthService.AddXp(GrowthState.None.WithXp(30), -10);
            Assert.AreEqual(30, gain.State.Xp);
        }

        [Test]
        public void 최대_레벨_뒤에도_XP는_쌓이고_레벨은_그대로다() {
            var gain = GrowthService.AddXp(GrowthState.None.WithXp(3800), 100);
            Assert.AreEqual(3900, gain.State.Xp);
            Assert.AreEqual(20, gain.Level);
            Assert.AreEqual(0, gain.LevelsGained);
        }

        [TestCase(XpSource.AshSlime, 2)]
        [TestCase(XpSource.SeasonMonster, 4)]
        [TestCase(XpSource.Elite, 12)]
        [TestCase(XpSource.Boss, 100)]
        [TestCase(XpSource.Harvest, 1)]
        [TestCase(XpSource.Fishing, 1)]
        [TestCase(XpSource.Cook, 1)]
        [TestCase(XpSource.Build, 2)]
        public void 출처별_XP(XpSource source, int xp) {
            Assert.AreEqual(xp, GrowthService.XpFor(source));
        }

        [Test]
        public void 몬스터_종류로_XP_출처를_정한다() {
            Assert.AreEqual(XpSource.AshSlime, GrowthService.SourceOf("slime", false, false));
            Assert.AreEqual(XpSource.SeasonMonster, GrowthService.SourceOf("red", false, false));
            Assert.AreEqual(XpSource.Elite, GrowthService.SourceOf("slime", false, true));
            Assert.AreEqual(XpSource.Boss, GrowthService.SourceOf("boss", true, false));
        }

        [Test]
        public void 행동을_20번_하면_재능이_1_오른다() {
            var s = GrowthState.None;
            for (int i = 0; i < 19; i++) {
                s = GrowthService.Record(s, TalentId.Sword).State;
            }
            Assert.AreEqual(1, GrowthService.TalentLevel(s, TalentId.Sword));
            var step = GrowthService.Record(s, TalentId.Sword);
            Assert.IsTrue(step.LeveledUp);
            Assert.AreEqual(2, step.Level);
            Assert.AreEqual(1, GrowthService.TalentLevel(step.State, TalentId.Bow));
        }

        [Test]
        public void 재능은_20_곱하기_레벨번씩_더_필요하다() {
            var s = GrowthState.None.WithActions(TalentId.Farming, 59);
            Assert.AreEqual(2, GrowthService.TalentLevel(s, TalentId.Farming));
            Assert.AreEqual(3, GrowthService.TalentLevel(s.WithActions(TalentId.Farming, 60), TalentId.Farming));
        }

        [Test]
        public void 재능은_10레벨이_끝이다() {
            var s = GrowthState.None.WithActions(TalentId.Magic, 900);
            Assert.AreEqual(10, GrowthService.TalentLevel(s, TalentId.Magic));
            var step = GrowthService.Record(s, TalentId.Magic);
            Assert.IsFalse(step.LeveledUp);
            Assert.AreEqual(10, step.Level);
        }

        [Test]
        public void 집중한_재능은_한_번이_두_번으로_센다() {
            var s = GrowthService.SelectFocus(GrowthState.None, (int)TalentId.Sword) is Result<GrowthState, GrowthError>.Success ok
                ? ok.Data : null;
            Assert.IsNotNull(s);
            for (int i = 0; i < 10; i++) {
                s = GrowthService.Record(s, TalentId.Sword).State;
            }
            Assert.AreEqual(20, s.ActionsOf(TalentId.Sword));
            Assert.AreEqual(2, GrowthService.TalentLevel(s, TalentId.Sword));
            s = GrowthService.Record(s, TalentId.Bow).State;
            Assert.AreEqual(1, s.ActionsOf(TalentId.Bow));
        }

        [Test]
        public void 집중은_하나만_고르고_없음으로_되돌릴_수_있다() {
            var s = ((Result<GrowthState, GrowthError>.Success)GrowthService.SelectFocus(GrowthState.None, 2)).Data;
            Assert.AreEqual(2, s.Focus);
            s = ((Result<GrowthState, GrowthError>.Success)GrowthService.SelectFocus(s, GrowthState.NoFocus)).Data;
            Assert.AreEqual(GrowthState.NoFocus, s.Focus);
        }

        [TestCase(5)]
        [TestCase(-2)]
        [TestCase(99)]
        public void 모르는_재능을_고르면_실패하고_그대로다(int index) {
            var before = GrowthState.None.WithActions(TalentId.Sword, 3);
            var result = GrowthService.SelectFocus(before, index);
            Assert.IsInstanceOf<Result<GrowthState, GrowthError>.Failure>(result);
            Assert.AreEqual(GrowthError.UnknownTalent, ((Result<GrowthState, GrowthError>.Failure)result).Error);
        }

        [Test]
        public void 집중_순서는_없음_검술_궁술_마법_농사_제작_없음이다() {
            var s = GrowthState.None;
            var seen = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 7; i++) {
                seen.Add(s.Focus);
                s = s.WithFocus(GrowthService.NextFocus(s));
            }
            CollectionAssert.AreEqual(new[] { -1, 0, 1, 2, 3, 4, -1 }, seen);
        }

        [TestCase(1, 0)]
        [TestCase(4, 0)]
        [TestCase(5, 1)]
        [TestCase(9, 1)]
        [TestCase(10, 2)]
        public void 검술_궁술은_Lv5_Lv10에서_공격력이_1씩_는다(int level, int bonus) {
            Assert.AreEqual(bonus, GrowthService.AttackBonus(level));
        }

        [Test]
        public void 마법은_레벨당_마나_회복이_0점05_는다() {
            Assert.AreEqual(0f, GrowthService.ManaRegenBonus(0), 0.0001f);
            Assert.AreEqual(0.5f, GrowthService.ManaRegenBonus(10), 0.0001f);
        }

        [Test]
        public void 수확_굴림이_확률_안이면_두_배다() {
            Assert.AreEqual(2, GrowthService.HarvestCount(2, 0.099f));   // Lv2 = 10%
            Assert.AreEqual(1, GrowthService.HarvestCount(2, 0.10f));
            Assert.AreEqual(1, GrowthService.HarvestCount(0, 0f));
        }

        [Test]
        public void 제작은_레벨당_판매_골드가_3퍼센트_는다_올림() {
            Assert.AreEqual(10, GrowthService.CraftSaleGold(10, 0));
            Assert.AreEqual(11, GrowthService.CraftSaleGold(10, 1));   // 10.3 → 11
            Assert.AreEqual(13, GrowthService.CraftSaleGold(10, 10));  // 13.0
            Assert.AreEqual(0, GrowthService.CraftSaleGold(0, 10));
        }

        [Test]
        public void 일시정지_글자는_레벨_재능_집중을_보여_준다() {
            var s = GrowthState.None.WithXp(75).WithActions(TalentId.Sword, 20).WithFocus(0);
            Assert.AreEqual("레벨 3 · XP 15/60", GrowthService.LevelText(s));
            Assert.AreEqual("검술 2 · 궁술 1 · 마법 1 · 농사 1 · 제작 1", GrowthService.TalentText(s));
            Assert.AreEqual("재능 집중: 검술", GrowthService.FocusText(s));
            Assert.AreEqual("재능 집중: 없음", GrowthService.FocusText(GrowthState.None));
            Assert.AreEqual("레벨 20 (최대)", GrowthService.LevelText(GrowthState.None.WithXp(5000)));
        }

        [Test]
        public void 다음_레벨까지의_경험치는_지금_레벨_안에서_센다() {
            Assert.AreEqual((8, 20), GrowthService.XpProgress(GrowthState.None.WithXp(8)));
            Assert.AreEqual((15, 60), GrowthService.XpProgress(GrowthState.None.WithXp(75)));
            Assert.AreEqual((0, 0), GrowthService.XpProgress(GrowthState.None.WithXp(5000)));   // 최대 레벨은 막대를 가득
        }

        [Test]
        public void HUD_레벨_배지는_일시정지_창과_같은_레벨을_보인다() {
            foreach (int xp in new[] { 0, 12, 75, 5000 }) {
                var state = GrowthState.None.WithXp(xp);
                int level = GrowthService.LevelOf(xp);
                Assert.AreEqual($"Lv{level}", GrowthService.BadgeText(state));
                StringAssert.StartsWith($"레벨 {level}", GrowthService.LevelText(state));
            }
            Assert.AreEqual("Lv1", GrowthService.BadgeText(GrowthState.None));
        }

        [Test]
        public void 저장에서_읽은_값은_범위를_고친다() {
            var s = GrowthState.Restore(-5, new[] { 3, -1, 7 }, 9);
            Assert.AreEqual(0, s.Xp);
            Assert.AreEqual(3, s.ActionsOf(TalentId.Sword));
            Assert.AreEqual(0, s.ActionsOf(TalentId.Bow));
            Assert.AreEqual(7, s.ActionsOf(TalentId.Magic));
            Assert.AreEqual(0, s.ActionsOf(TalentId.Crafting));
            Assert.AreEqual(GrowthState.NoFocus, s.Focus);
        }

        [Test]
        public void 칸이_없으면_기본_상태다() {
            var s = GrowthState.Restore(0, null, GrowthState.NoFocus);
            Assert.AreEqual(0, s.Xp);
            Assert.AreEqual(0, s.ActionsOf(TalentId.Crafting));
            Assert.AreEqual(1, GrowthService.LevelOf(s.Xp));
        }
    }
}
