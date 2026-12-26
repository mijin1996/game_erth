using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    public class ChallengeTests {
        private static DifficultySpec Challenge => DifficultyService.Find(DifficultyService.Defaults, DifficultyId.Challenge);

        [Test]
        public void 기본_표에_도전이_있다() {
            Assert.AreEqual(DifficultyId.Challenge, Challenge.Id);
            Assert.AreEqual("도전", Challenge.Name);
            Assert.IsTrue(Challenge.DamagesBuildings);
            Assert.AreEqual(1.5f, Challenge.DamageTakenScale, 0.0001f);
            Assert.AreEqual(1.2f, Challenge.BulletSpeedScale, 0.0001f);
            Assert.AreEqual(1.5f, Challenge.MonsterHpScale, 0.0001f);
            Assert.AreEqual(1.5f, Challenge.GoldLossScale, 0.0001f);
            Assert.AreEqual(1.25f, Challenge.XpScale, 0.0001f);
        }

        [Test]
        public void 보통과_이야기는_XP_배율이_1배다() {
            Assert.AreEqual(1f, DifficultyService.Find(DifficultyService.Defaults, DifficultyId.Normal).XpScale);
            Assert.AreEqual(1f, DifficultyService.Find(DifficultyService.Defaults, DifficultyId.Story).XpScale);
        }

        [Test]
        public void 난이도_바꾸기는_보통_이야기_도전_보통_순서다() {
            var t = DifficultyService.Defaults;
            Assert.AreEqual(DifficultyId.Story, DifficultyService.Next(t, DifficultyId.Normal));
            Assert.AreEqual(DifficultyId.Challenge, DifficultyService.Next(t, DifficultyId.Story));
            Assert.AreEqual(DifficultyId.Normal, DifficultyService.Next(t, DifficultyId.Challenge));
        }

        [Test]
        public void 표에_도전이_없으면_이야기_다음은_보통이다() {
            var t = new[] { DifficultyService.Defaults[0], DifficultyService.Defaults[1] };
            Assert.AreEqual(DifficultyId.Normal, DifficultyService.Next(t, DifficultyId.Story));
        }

        [Test]
        public void 도전은_피해_1을_맞을_때마다_누적해_네_번에_6이_준다() {
            int total = 0;
            float carry = 0f;
            for (int i = 0; i < 4; i++) {
                var hit = DifficultyService.Damage(Challenge, 1, carry);
                total += hit.damage;
                carry = hit.carry;
            }
            Assert.AreEqual(6, total);
        }

        [Test]
        public void 도전은_몬스터_체력이_1점5배_반올림이고_수호자는_그대로다() {
            Assert.AreEqual(5, DifficultyService.MonsterHp(Challenge, 3, false));   // 4.5 → 5
            Assert.AreEqual(8, DifficultyService.MonsterHp(Challenge, 5, false));   // 7.5 → 8
            Assert.AreEqual(60, DifficultyService.MonsterHp(Challenge, 60, true));
        }

        [Test]
        public void 도전의_탄은_20퍼센트_빠르고_쓰러지면_골드를_1점5배_잃는다() {
            Assert.AreEqual(12f, DifficultyService.BulletSpeed(Challenge, 10f), 0.0001f);
            Assert.AreEqual(0.15f, DifficultyService.GoldLoss(Challenge, 0.1f), 0.0001f);
        }

        [Test]
        public void XP는_난이도_배율을_곱해_반올림하고_최소_1이다() {
            Assert.AreEqual(3, DifficultyService.Xp(Challenge, 2));
            Assert.AreEqual(1, DifficultyService.Xp(Challenge, 1));
            Assert.AreEqual(125, DifficultyService.Xp(Challenge, 100));
            Assert.AreEqual(2, DifficultyService.Xp(DifficultyService.Defaults[0], 2));
            Assert.AreEqual(0, DifficultyService.Xp(Challenge, 0));
        }

        // ---------- 초반 보호 ----------
        [Test]
        public void 이야기_1페이지를_끝내기_전까지_초반_보호가_켜진다() {
            Assert.IsTrue(EarlyProtectionService.IsActive(false));
            Assert.IsFalse(EarlyProtectionService.IsActive(true));
        }

        [Test]
        public void 초반에는_동시에_2마리까지다() {
            Assert.AreEqual(2, EarlyProtectionService.Cap(8, true));
            Assert.AreEqual(1, EarlyProtectionService.Cap(1, true));
            Assert.AreEqual(8, EarlyProtectionService.Cap(8, false));
        }

        [Test]
        public void 초반에는_잿방울만_나온다() {
            Assert.AreEqual("slime", EarlyProtectionService.EnemyId("red", true));
            Assert.AreEqual("red", EarlyProtectionService.EnemyId("red", false));
        }

        [Test]
        public void 초반에는_탄이_느리다() {
            Assert.AreEqual(1f, EarlyProtectionService.BulletScale(false), 0.0001f);
        }

        [Test]
        public void 초반에는_몬스터_체력이_0점7배_반올림_최소_1이다() {
            Assert.AreEqual(2, EarlyProtectionService.MonsterHp(3, true));
            Assert.AreEqual(1, EarlyProtectionService.MonsterHp(1, true));
            Assert.AreEqual(1, EarlyProtectionService.MonsterHp(2, true));
            Assert.AreEqual(3, EarlyProtectionService.MonsterHp(3, false));
        }

        [Test]
        public void 초반에는_몬스터가_느리고_새로_나오는_간격이_길다() {
            Assert.AreEqual(0.7f, EarlyProtectionService.SpeedScale(true), 0.0001f);
            Assert.AreEqual(1f, EarlyProtectionService.SpeedScale(false), 0.0001f);
            Assert.AreEqual(4.8f, EarlyProtectionService.SpawnInterval(3.2f, true), 0.0001f);
            Assert.AreEqual(3.2f, EarlyProtectionService.SpawnInterval(3.2f, false), 0.0001f);
        }

        [Test]
        public void 초반에는_탄이_30퍼센트_느리고_받는_피해가_절반이다() {
            Assert.AreEqual(0.7f, EarlyProtectionService.BulletScale(true), 0.0001f);
            Assert.AreEqual(0.5f, EarlyProtectionService.DamageScale(true), 0.0001f);
            Assert.AreEqual(1f, EarlyProtectionService.DamageScale(false), 0.0001f);
        }

        [Test]
        public void 초반_보통은_12번_맞아야_체력_6이_닳는다() {
            var normal = DifficultyService.Defaults[0];
            float carry = 0f;
            int total = 0;
            int hits = 0;
            while (total < 6) {
                var hit = DifficultyService.Damage(normal, 1, carry, EarlyProtectionService.DamageScale(true));
                total += hit.damage;
                carry = hit.carry;
                hits++;
            }
            Assert.AreEqual(12, hits);
        }

        [Test]
        public void 부활_체력은_75퍼센트_올림이고_무적은_3초다() {
            Assert.AreEqual(5, ReviveService.Hp(6));
            Assert.AreEqual(8, ReviveService.Hp(10));
            Assert.AreEqual(1, ReviveService.Hp(1));
            Assert.AreEqual(3f, ReviveService.InvulnSeconds, 0.0001f);
        }

        // ---------- 모닥불 회복 ----------
        [Test]
        public void 모닥불_옆에_2초_서면_회복한다() {
            var step = CampfireService.Tick(0f, true, true, 1.9f);
            Assert.IsFalse(step.heal);
            step = CampfireService.Tick(step.seconds, true, true, 0.1f);
            Assert.IsTrue(step.heal);
            Assert.AreEqual(0f, step.seconds, 0.0001f);
        }

        [Test]
        public void 멀어지거나_안_다쳤으면_처음부터_센다() {
            Assert.AreEqual(0f, CampfireService.Tick(1.5f, false, true, 0.1f).seconds);
            Assert.AreEqual(0f, CampfireService.Tick(1.5f, true, false, 0.1f).seconds);
            Assert.IsFalse(CampfireService.Tick(1.5f, true, false, 5f).heal);
        }
    }
}
