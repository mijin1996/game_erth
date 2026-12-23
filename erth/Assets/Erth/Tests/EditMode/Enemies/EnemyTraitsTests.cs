using System.Reflection;
using Erth.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.Enemies {
    /// <summary>황금 잿방울 · 엘리트 · 연습 침공 몬스터의 특성 (구역 · 사건 작업이 서로 지우지 않게 지킨다).</summary>
    public class EnemyTraitsTests {
        private GameObject go;
        private Enemy enemy;

        [SetUp]
        public void SetUp() {
            go = new GameObject("test-enemy");
            enemy = go.AddComponent<Enemy>();
            typeof(Enemy).GetProperty("Hp").SetValue(enemy, 10);
        }

        [TearDown]
        public void TearDown() {
            Object.DestroyImmediate(go);
        }

        private static T Field<T>(Enemy e, string name) {
            return (T)typeof(Enemy).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(e);
        }

        [Test]
        public void 황금_잿방울은_체력이_배수만큼_늘고_표시된다() {
            enemy.MakeGolden(3);

            Assert.IsTrue(enemy.IsGolden);
            Assert.AreEqual(30, enemy.Hp);
        }

        [Test]
        public void 황금_잿방울_배수는_1_아래로_내려가지_않는다() {
            enemy.MakeGolden(0);

            Assert.AreEqual(10, enemy.Hp);
        }

        [Test]
        public void 엘리트는_체력이_늘고_커지며_탄이_늘어난다() {
            enemy.MakeElite(2f);

            Assert.IsTrue(enemy.IsElite);
            Assert.AreEqual(20, enemy.Hp);
            Assert.AreEqual(1.5f, go.transform.localScale.x);
            Assert.AreEqual(0.5f, Field<float>(enemy, "shootScale"));
        }

        [Test]
        public void 연습_침공_몬스터는_마을로_오고_탄이_드물다() {
            enemy.MakePractice(2.5f);

            Assert.IsTrue(Field<bool>(enemy, "isInvader"));
            Assert.AreEqual(2.5f, Field<float>(enemy, "shootScale"));
        }

        [Test]
        public void 연습_침공_탄_배율은_1_아래로_내려가지_않는다() {
            enemy.MakePractice(0.2f);

            Assert.AreEqual(1f, Field<float>(enemy, "shootScale"));
        }

        [Test]
        public void 평범한_몬스터는_황금도_엘리트도_아니다() {
            Assert.IsFalse(enemy.IsGolden);
            Assert.IsFalse(enemy.IsElite);
        }
    }
}
