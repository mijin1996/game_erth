using System.IO;
using Erth.Data.Dto;
using Erth.Domain.Service;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests {
    public sealed class CaveDarknessTests {
        private const float NightDark = 0.55f;

        [Test]
        public void 낮의_동굴은_약한_어둠을_깐다() {
            var day = new LightState(0f, 0f);

            var inside = DayNightService.InCave(day, 0.28f, NightDark);

            Assert.AreEqual(0.28f, inside.Darkness, 0.0001f);
            Assert.Less(inside.Darkness, NightDark, "밤보다 약하다");
        }

        [Test]
        public void 밤의_동굴은_밤_어둠_그대로이고_더_어두워지지_않는다() {
            var night = new LightState(NightDark, 0f);

            Assert.AreEqual(NightDark, DayNightService.InCave(night, 0.28f, NightDark).Darkness, 0.0001f);
        }

        [Test]
        public void 값이_밤보다_세도_밤의_여든_퍼센트를_넘지_않는다() {
            var inside = DayNightService.InCave(new LightState(0f, 0f), 0.9f, NightDark);

            Assert.AreEqual(NightDark * DayNightService.CaveMaxShare, inside.Darkness, 0.0001f);
        }

        [Test]
        public void 값이_0이면_동굴도_바깥과_같다() {
            Assert.AreEqual(0f, DayNightService.InCave(new LightState(0f, 0f), 0f, NightDark).Darkness, 0.0001f);
            Assert.AreEqual(0f, DayNightService.InCave(new LightState(0f, 0f), -1f, NightDark).Darkness, 0.0001f);
        }

        [Test]
        public void 데이터의_동굴_어둠은_0보다_크고_밤보다_약하다() {
            var dto = JsonUtility.FromJson<GameDataDto>(File.ReadAllText(Application.dataPath + "/Erth/Resources/erth-data.json"));

            Assert.Greater(dto.cave.darkness, 0f);
            Assert.Less(dto.cave.darkness, dto.rules.nightDarkness);
        }
    }
}
