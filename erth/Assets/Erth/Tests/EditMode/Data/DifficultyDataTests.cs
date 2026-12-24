using System.IO;
using Erth.Data.Dto;
using Erth.Data.Mapper;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests {
    public class DifficultyDataTests {
        private static GameDataDto Shipped() {
            return JsonUtility.FromJson<GameDataDto>(File.ReadAllText(Application.dataPath + "/Erth/Resources/erth-data.json"));
        }

        [Test]
        public void 데이터_파일에_이야기와_보통이_있다() {
            var dto = Shipped();
            Assert.AreEqual(3, dto.difficulties.Length);
            var story = DifficultyService.Find(dto.ToModel().Difficulties, DifficultyId.Story);
            Assert.AreEqual("이야기", story.Name);
            Assert.IsFalse(story.DamagesBuildings);
            Assert.AreEqual(0.2f, story.GoldLossScale, 0.0001f);
            Assert.AreEqual(0.6f, story.DamageTakenScale, 0.0001f);
            Assert.AreEqual(0.8f, story.BulletSpeedScale, 0.0001f);
            Assert.AreEqual(0.8f, story.MonsterHpScale, 0.0001f);
        }

        [Test]
        public void 난이도_표가_없는_옛_데이터는_기본_표를_쓴다() {
            var dto = Shipped();
            dto.difficulties = null;
            Assert.AreEqual(3, dto.ToModel().Difficulties.Count);
        }

        [Test]
        public void 배율_칸이_없는_데이터는_1배다() {
            var dto = Shipped();
            dto.difficulties[1].damageTakenScale = 0f;
            var story = DifficultyService.Find(dto.ToModel().Difficulties, DifficultyId.Story);
            Assert.AreEqual(1f, story.DamageTakenScale, 0.0001f);
        }

        [Test]
        public void 난이도를_저장하고_불러온다() {
            var dto = new SaveState("미진", Look.Default, 0, 0, 0, new PlacedBuildingState[0],
                new StorySnapshot(StoryStage.Book, new bool[4], 0f, false, false, false, 0f), false, 0f, 6, 6, 0, 0,
                new string[0], Difficulty: DifficultyId.Story).ToDto();
            Assert.AreEqual(DifficultyId.Story, dto.ToModel().Difficulty);
        }

        [Test]
        public void 난이도_칸이_없거나_모르는_값이면_보통이다() {
            var old = JsonUtility.FromJson<SaveDto>("{\"version\":2}");
            Assert.AreEqual(DifficultyId.Normal, old.ToModel().Difficulty);
            old.difficulty = 99;
            Assert.AreEqual(DifficultyId.Normal, old.ToModel().Difficulty);
        }

        [Test]
        public void 데이터_파일에_도전이_있다() {
            var dto = JsonUtility.FromJson<GameDataDto>(File.ReadAllText(Application.dataPath + "/Erth/Resources/erth-data.json"));
            var spec = DifficultyService.Find(dto.ToModel().Difficulties, DifficultyId.Challenge);
            Assert.AreEqual("도전", spec.Name);
            Assert.AreEqual(1.5f, spec.DamageTakenScale, 0.0001f);
            Assert.AreEqual(1.2f, spec.BulletSpeedScale, 0.0001f);
            Assert.AreEqual(1.5f, spec.MonsterHpScale, 0.0001f);
            Assert.AreEqual(1.5f, spec.GoldLossScale, 0.0001f);
            Assert.AreEqual(1.25f, spec.XpScale, 0.0001f);
        }

        [Test]
        public void XP_배율_칸이_없는_데이터는_1배다() {
            var dto = JsonUtility.FromJson<GameDataDto>(File.ReadAllText(Application.dataPath + "/Erth/Resources/erth-data.json"));
            dto.difficulties[0].xpScale = 0f;
            Assert.AreEqual(1f, DifficultyService.Find(dto.ToModel().Difficulties, DifficultyId.Normal).XpScale, 0.0001f);
        }
    }
}
