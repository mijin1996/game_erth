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

        [Test]
        public void PhaseNames() {
            var dn = TestConfig.Load().DayNight;
            Assert.AreEqual("새벽", DayNightService.PhaseName(6f, dn));
            Assert.AreEqual("낮", DayNightService.PhaseName(13f, dn));
            Assert.AreEqual("노을", DayNightService.PhaseName(18f, dn));
            Assert.AreEqual("밤", DayNightService.PhaseName(23f, dn));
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
