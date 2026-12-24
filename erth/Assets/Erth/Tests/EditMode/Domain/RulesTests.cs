using NUnit.Framework;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Tests.Domain {
    public class CombatRulesTests {
        [Test]
        public void ContactClassifiesHitGrazeAndNone() {
            var r = TestConfig.Load().Rules;
            Assert.AreEqual(BulletContact.Hit, CombatService.Contact(3f, r, false, false, true));
            Assert.AreEqual(BulletContact.None, CombatService.Contact(3f, r, true, true, true));
            Assert.AreEqual(BulletContact.Graze, CombatService.Contact(10f, r, false, false, true));
            Assert.AreEqual(BulletContact.None, CombatService.Contact(10f, r, false, true, true));
            Assert.AreEqual(BulletContact.None, CombatService.Contact(10f, r, false, false, false));
            Assert.AreEqual(BulletContact.None, CombatService.Contact(30f, r, false, false, true));
        }

        [Test]
        public void GrazeGoldDoublesAtNight() {
            var r = TestConfig.Load().Rules;
            Assert.AreEqual(1, CombatService.GrazeGold(r, false));
            Assert.AreEqual(2, CombatService.GrazeGold(r, true));
        }

        [Test]
        public void DamageUsesSmithAndWeaponBonus() {
            var c = TestConfig.Load();
            Assert.AreEqual(1, CombatService.Damage(c, c.FindWeapon("sword"), 0));
            Assert.AreEqual(3, CombatService.Damage(c, c.FindWeapon("sword"), 2));
            Assert.AreEqual(4, CombatService.Damage(c, c.FindWeapon("hammer"), 1));
        }

        [Test]
        public void WeaponsUnlockFromBuildings() {
            var c = TestConfig.Load();
            CollectionAssert.AreEqual(new[] { "sword" }, CombatService.UnlockedWeapons(c, _ => 0));
            CollectionAssert.AreEqual(new[] { "sword", "hammer" }, CombatService.UnlockedWeapons(c, id => id == "smith" ? 1 : 0));
        }

        [Test]
        public void 창은_이야기를_끝내야_교체_목록에_나온다() {
            var c = TestConfig.Load();
            CollectionAssert.DoesNotContain(CombatService.UnlockedWeapons(c, _ => 0, false), "spear");
            CollectionAssert.Contains(CombatService.UnlockedWeapons(c, _ => 0, true), "spear");
        }

        [Test]
        public void 지팡이는_마법_서재가_있어야_교체_목록에_나온다() {
            var c = TestConfig.Load();
            CollectionAssert.DoesNotContain(CombatService.UnlockedWeapons(c, _ => 0, true), "staff");
            CollectionAssert.Contains(CombatService.UnlockedWeapons(c, id => id == "library" ? 1 : 0, false), "staff");
        }

        [Test]
        public void 창과_지팡이의_수치는_명세와_같다() {
            var c = TestConfig.Load();
            var spear = c.FindWeapon("spear");
            Assert.AreEqual(0.40f, spear.Cooldown, 1e-4);
            Assert.AreEqual(1, spear.DamageBonus);
            Assert.AreEqual(32f, spear.Range, 1e-4);
            Assert.IsFalse(spear.IsRanged);
            Assert.IsTrue(spear.IsLine);
            var staff = c.FindWeapon("staff");
            Assert.AreEqual(0.50f, staff.Cooldown, 1e-4);
            Assert.AreEqual(180f, staff.ProjectileSpeed, 1e-4);
            Assert.IsTrue(staff.IsRanged);
            Assert.AreEqual(0.5f, staff.ManaOnHit, 1e-4);
            Assert.AreEqual(1, staff.MagicDamageBonus);
            Assert.IsFalse(c.FindWeapon("sword").IsLine);
        }

        [Test]
        public void 창_피해는_기본에_보정_1과_대장간을_더한다() {
            var c = TestConfig.Load();
            Assert.AreEqual(2, CombatService.Damage(c, c.FindWeapon("spear"), 0));
            Assert.AreEqual(4, CombatService.Damage(c, c.FindWeapon("spear"), 2));
        }

        [Test]
        public void 기존_무기는_새_항목이_모두_기본값이다() {
            var c = TestConfig.Load();
            foreach (var id in new[] { "sword", "hammer", "bow" }) {
                var w = c.FindWeapon(id);
                Assert.IsFalse(w.IsLine, id);
                Assert.IsFalse(w.UnlockAfterStory, id);
                Assert.AreEqual(0f, w.ManaOnHit, id);
                Assert.AreEqual(0, w.MagicDamageBonus, id);
            }
        }

        [Test]
        public void 창_판정은_앞쪽_선_위만_맞힌다() {
            var spear = TestConfig.Load().FindWeapon("spear");
            Assert.IsTrue(CombatService.InLineReach(spear, 30f, 0f, 0f));
            Assert.IsTrue(CombatService.InLineReach(spear, 0f, 0f, 0f));
            Assert.IsTrue(CombatService.InLineReach(spear, spear.Range, 5f, 0f));    // 경계 포함
            Assert.IsFalse(CombatService.InLineReach(spear, spear.Range + 0.1f, 0f, 0f));
            Assert.IsFalse(CombatService.InLineReach(spear, -0.1f, 0f, 0f));          // 뒤
            Assert.IsFalse(CombatService.InLineReach(spear, 10f, 5.1f, 0f));          // 옆
            Assert.IsTrue(CombatService.InLineReach(spear, 10f, -5f, 0f));
        }

        [Test]
        public void 보스는_창_판정에_여유가_있다() {
            var spear = TestConfig.Load().FindWeapon("spear");
            Assert.IsFalse(CombatService.InLineReach(spear, 10f, 12f, 0f));
            Assert.IsTrue(CombatService.InLineReach(spear, 10f, 12f, 10f));
            Assert.IsTrue(CombatService.InLineReach(spear, spear.Range + 10f, 0f, 10f));
        }

        [Test]
        public void 선이_아닌_무기는_선_판정이_없다() {
            var sword = TestConfig.Load().FindWeapon("sword");
            Assert.IsFalse(CombatService.InLineReach(sword, 5f, 0f, 0f));
        }

        [Test]
        public void 지팡이는_맞힌_횟수만큼_마나가_돌아온다() {
            var c = TestConfig.Load();
            var staff = c.FindWeapon("staff");
            Assert.AreEqual(0f, CombatService.ManaOnHit(staff, 0), 1e-4);
            Assert.AreEqual(0.5f, CombatService.ManaOnHit(staff, 1), 1e-4);
            Assert.AreEqual(1.5f, CombatService.ManaOnHit(staff, 3), 1e-4);
            Assert.AreEqual(0f, CombatService.ManaOnHit(c.FindWeapon("bow"), 5), 1e-4);
            Assert.AreEqual(0f, CombatService.ManaOnHit(staff, -2), 1e-4);
        }

        [Test]
        public void 마나_회복은_최대치를_넘지_않는다() {
            var pool = new ManaPool();
            pool.SetMax(3, false);
            pool.Restore(2.8f);
            pool.Gain(0.5f);
            Assert.AreEqual(3f, pool.Current, 1e-4);
            pool.Gain(-1f);
            Assert.AreEqual(3f, pool.Current, 1e-4);
        }

        [Test]
        public void 지팡이를_들면_마법_피해가_1_늘어난다() {
            var c = TestConfig.Load();
            Assert.AreEqual(4, CombatService.SpellDamage(c.FindWeapon("staff"), 2, 1));
            Assert.AreEqual(3, CombatService.SpellDamage(c.FindWeapon("sword"), 2, 1));
            Assert.AreEqual(2, CombatService.SpellDamage(c.FindWeapon("staff"), 2, -1));
        }

        [Test]
        public void SpawnCapAndRedChance() {
            var r = TestConfig.Load().Rules;
            Assert.AreEqual(8, CombatService.SpawnCap(r, true, false));
            Assert.AreEqual(11, CombatService.SpawnCap(r, true, true));
            Assert.AreEqual(3, CombatService.SpawnCap(r, false, true));
            Assert.AreEqual(0.12f, CombatService.RedChance(r, 0), 1e-4);
            Assert.AreEqual(r.RedSlimeChanceMax, CombatService.RedChance(r, 99), 1e-4);
        }
    }

    public class DayNightClockTests {
        [Test]
        public void NightNoonAndDusk() {
            var c = TestConfig.Load();
            float night = c.Rules.NightDarkness;
            var at3 = DayNightService.Evaluate(3f, c.DayNight, night);
            var at12 = DayNightService.Evaluate(12f, c.DayNight, night);
            var at18 = DayNightService.Evaluate(18.5f, c.DayNight, night);
            Assert.AreEqual(night, at3.Darkness, 1e-4);
            Assert.AreEqual(0f, at12.Darkness, 1e-4);
            Assert.Greater(at18.Darkness, 0f);
            Assert.Less(at18.Darkness, night);
            Assert.Greater(at18.Warmth, 0.5f);
            Assert.IsTrue(DayNightService.IsNight(at3, night));
            Assert.IsFalse(DayNightService.IsNight(at12, night));
        }
    }

    public class DownedStateTests {
        [Test]
        public void PartnerNearbyRevives() {
            var s = new DownedState(TestConfig.Load().Rules);
            s.GoDown();
            var ev = DownedEvent.None;
            for (int i = 0; i < 20 && ev == DownedEvent.None; i++) {
                ev = s.Tick(0.1f, true);
            }
            Assert.AreEqual(DownedEvent.Revived, ev);
            Assert.IsFalse(s.IsDown);
        }

        [Test]
        public void AloneBleedsOutAfterConfiguredTime() {
            var rules = TestConfig.Load().Rules;
            var s = new DownedState(rules);
            s.GoDown();
            int ticks = 0;
            var ev = DownedEvent.None;
            while (ev == DownedEvent.None && ticks < 1000) {
                ev = s.Tick(0.1f, false);
                ticks++;
            }
            Assert.AreEqual(DownedEvent.BledOut, ev);
            Assert.AreEqual(rules.BleedSeconds, ticks * 0.1f, 0.11f);
        }

        [Test]
        public void ReviveProgressDecaysWhenPartnerLeaves() {
            var s = new DownedState(TestConfig.Load().Rules);
            s.GoDown();
            s.Tick(1f, true);
            s.Tick(0.5f, false);
            Assert.AreEqual(0.5f, s.ReviveProgress, 1e-4);
        }
    }

    public class LookTests {
        [Test]
        public void LookClampsToAvailableOptionsAndHasValueEquality() {
            var spec = TestConfig.Load().Look;
            var look = Look.FromArray(new[] { 99, -1, 3, 9, 1, 2, 2, 7, 1 }).Clamped(spec);
            Assert.AreEqual(spec.Skins.Count - 1, look.Skin);
            Assert.AreEqual(0, look.Hair);
            Assert.AreEqual(Look.CountOf(LookPart.Hat, spec) - 1, look.Hat);
            Assert.AreEqual(look, Look.FromArray(look.ToArray()));
        }

        [Test]
        public void WithChangesOnePartAndWraps() {
            var spec = TestConfig.Load().Look;
            var look = Look.Default.Step(LookPart.Hat, -1, spec);
            Assert.AreEqual(Look.CountOf(LookPart.Hat, spec) - 1, look.Hat);
            Assert.AreEqual(0, Look.Default.Hat, "원본은 바뀌지 않는다 (불변)");
        }
    }
}
