using Erth.Data.Dto;
using Erth.Data.Mapper;
using Erth.Domain.Model;
using Erth.Domain.Service;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests {
    public class GrowthDataTests {
        private static SaveState Base() {
            return new SaveState("미진", Look.Default, 0, 0, 0, new PlacedBuildingState[0],
                new StorySnapshot(StoryStage.Book, new bool[4], 0f, false, false, false, 0f), false, 0f, 6, 6, 0, 0,
                new string[0]);
        }

        [Test]
        public void 경험치와_재능을_저장하고_불러온다() {
            var growth = GrowthState.None.WithXp(75).WithActions(TalentId.Bow, 12).WithActions(TalentId.Crafting, 40).WithFocus(3);
            var back = (Base() with { Growth = growth }).ToDto().ToModel().Growth;
            Assert.AreEqual(75, back.Xp);
            Assert.AreEqual(12, back.ActionsOf(TalentId.Bow));
            Assert.AreEqual(40, back.ActionsOf(TalentId.Crafting));
            Assert.AreEqual(3, back.Focus);
        }

        [Test]
        public void 성장_칸이_없는_옛_저장은_없음으로_읽는다() {
            var old = JsonUtility.FromJson<SaveDto>("{\"version\":2}");
            Assert.IsNull(old.ToModel().Growth);
        }

        [Test]
        public void 범위_밖_값은_고쳐서_읽는다() {
            var dto = Base().ToDto();
            dto.xp = -4;
            dto.talentActions = new[] { 5, -9, 1, 2, 3, 99 };
            dto.talentFocus = 42;
            var back = dto.ToModel().Growth;
            Assert.AreEqual(0, back.Xp);
            Assert.AreEqual(0, back.ActionsOf(TalentId.Bow));
            Assert.AreEqual(3, back.ActionsOf(TalentId.Crafting));
            Assert.AreEqual(GrowthState.NoFocus, back.Focus);
        }
    }
}
