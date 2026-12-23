using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;

namespace Erth.Tests {
    public class DifficultyTests {
        private static DifficultySpec Story => DifficultyService.Find(DifficultyService.Defaults, DifficultyId.Story);
        private static DifficultySpec Normal => DifficultyService.Find(DifficultyService.Defaults, DifficultyId.Normal);

        [Test]
        public void 옛_저장의_난이도_숫자_0은_보통이다() {
            Assert.AreEqual(DifficultyId.Normal, (DifficultyId)0);
        }

        [Test]
        public void 이야기는_침공을_못_막아도_건물이_파손되지_않는다() {
            Assert.AreEqual(0, DifficultyService.DamagedCount(Story, 2));
        }

        [Test]
        public void 보통은_기준만큼_파손된다() {
            Assert.AreEqual(2, DifficultyService.DamagedCount(Normal, 2));
        }

        [Test]
        public void 이야기의_골드_손실은_보통의_5분의_1이다() {
            Assert.AreEqual(0.02f, DifficultyService.GoldLoss(Story, 0.1f), 0.0001f);
            Assert.AreEqual(0.1f, DifficultyService.GoldLoss(Normal, 0.1f), 0.0001f);
        }

        [Test]
        public void 골드_100에서_쓰러지면_이야기는_2를_잃는다() {
            var wallet = new WalletService();
            wallet.Set("gold", 100);
            Assert.AreEqual(2, wallet.LoseFraction("gold", DifficultyService.GoldLoss(Story, 0.1f)));
        }

        private static int TotalDamage(DifficultySpec spec, int hits, int amount) {
            int total = 0;
            float carry = 0f;
            for (int i = 0; i < hits; i++) {
                var hit = DifficultyService.Damage(spec, amount, carry);
                total += hit.damage;
                carry = hit.carry;
            }
            return total;
        }

        [Test]
        public void 이야기는_다섯_번_맞으면_체력_3이_준다() {
            Assert.AreEqual(0, TotalDamage(Story, 1, 1));
            Assert.AreEqual(1, TotalDamage(Story, 2, 1));
            Assert.AreEqual(3, TotalDamage(Story, 5, 1));
            Assert.AreEqual(6, TotalDamage(Story, 10, 1));
        }

        [Test]
        public void 보통은_맞은_만큼_준다() {
            Assert.AreEqual(5, TotalDamage(Normal, 5, 1));
            Assert.AreEqual(2, TotalDamage(Normal, 1, 2));
            Assert.AreEqual(1, DifficultyService.Damage(Normal, 1, 0.8f).damage);
        }

        [Test]
        public void 피해_0은_쌓인_값을_바꾸지_않는다() {
            var hit = DifficultyService.Damage(Story, 0, 0.4f);
            Assert.AreEqual(0, hit.damage);
            Assert.AreEqual(0.4f, hit.carry, 0.0001f);
        }

        [Test]
        public void 이야기의_탄은_느리다() {
            Assert.AreEqual(80f, DifficultyService.BulletSpeed(Story, 100f), 0.0001f);
            Assert.AreEqual(100f, DifficultyService.BulletSpeed(Normal, 100f), 0.0001f);
        }

        [Test]
        public void 이야기의_몬스터_체력은_반올림하고_1_아래로_내려가지_않는다() {
            Assert.AreEqual(2, DifficultyService.MonsterHp(Story, 3, false));
            Assert.AreEqual(4, DifficultyService.MonsterHp(Story, 5, false));
            Assert.AreEqual(1, DifficultyService.MonsterHp(Story, 1, false));
            Assert.AreEqual(3, DifficultyService.MonsterHp(Normal, 3, false));
        }

        [Test]
        public void 수호자_체력은_줄이지_않는다() {
            Assert.AreEqual(60, DifficultyService.MonsterHp(Story, 60, true));
        }

        [Test]
        public void 표에_없는_난이도는_보통으로_본다() {
            Assert.AreEqual(DifficultyId.Normal, DifficultyService.Find(DifficultyService.Defaults, (DifficultyId)99).Id);
        }

        [Test]
        public void 표가_비어도_기본_표를_쓴다() {
            Assert.AreEqual(DifficultyId.Story, DifficultyService.Find(new DifficultySpec[0], DifficultyId.Story).Id);
            Assert.AreEqual(DifficultyId.Story, DifficultyService.Find(null, DifficultyId.Story).Id);
        }

        [Test]
        public void 고르기를_누르면_보통과_이야기를_번갈아_간다() {
            Assert.AreEqual(DifficultyId.Story, DifficultyService.Next(DifficultyService.Defaults, DifficultyId.Normal));
            Assert.AreEqual(DifficultyId.Normal, DifficultyService.Next(DifficultyService.Defaults, DifficultyId.Story));
        }
    }
}
