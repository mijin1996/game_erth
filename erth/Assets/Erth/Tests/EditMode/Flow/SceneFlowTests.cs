using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Erth.Domain.Model;
using Erth.UI;

namespace Erth.Tests.Flow {
    /// <summary>씬 사이 선택 전달(GameSession)과 캐릭터 만들기 단계 묶음(CreatorSteps).</summary>
    public class SceneFlowTests {
        [TearDown]
        public void Reset() {
            GameSession.Clear();
            GameSession.ChooseMode(GameMode.Solo);
            GameSession.RequestNew(GameSession.DefaultName, Look.Default);
            GameSession.Clear();
        }

        [Test]
        public void 이름을_비우면_나로_시작한다() {
            // When
            GameSession.RequestNew("   ", Look.Haru);
            // Then
            Assert.IsTrue(GameSession.HasRequest);
            Assert.IsFalse(GameSession.WantsContinue);
            Assert.AreEqual("나", GameSession.PlayerName);
            Assert.AreEqual(Look.Haru, GameSession.PlayerLook);
        }

        [Test]
        public void 이어하기는_혼자_모드로_요청된다() {
            // Given
            GameSession.ChooseMode(GameMode.LocalCoop);
            // When
            GameSession.RequestContinue();
            // Then
            Assert.IsTrue(GameSession.WantsContinue);
            Assert.AreEqual(GameMode.Solo, GameSession.Mode);
        }

        [Test]
        public void 한_번_읽고_비우면_요청이_남지_않는다() {
            // Given
            GameSession.RequestNew("하나", Look.Default);
            // When
            GameSession.Clear();
            // Then
            Assert.IsFalse(GameSession.HasRequest);
        }

        [Test]
        public void 캐릭터_만들기는_6단계이고_모든_부위가_한_번씩_나온다() {
            // Given
            var parts = CreatorSteps.All.SelectMany(s => s.Parts.Select(p => p.part)).ToList();
            // Then
            Assert.AreEqual(6, CreatorSteps.All.Count);
            Assert.AreEqual(Look.PartCount, parts.Count);
            Assert.AreEqual(Look.PartCount, parts.Distinct().Count());
            Assert.IsTrue(CreatorSteps.All.Last().IsName);
        }

        [Test]
        public void 색_부위는_색_목록을_이름_부위는_이름을_준다() {
            // Given
            var spec = TestConfig.Load().Look;
            // Then
            Assert.IsTrue(CreatorSteps.IsColor(LookPart.Skin));
            Assert.AreEqual(spec.Skins.Count, CreatorSteps.Colors(LookPart.Skin, spec).Count);
            Assert.IsNull(CreatorSteps.Colors(LookPart.Hair, spec));
            Assert.AreEqual(spec.HairStyles[0], CreatorSteps.NameOf(LookPart.Hair, 0, spec));
            Assert.AreEqual("99", CreatorSteps.NameOf(LookPart.Hat, 98, spec));
        }
    }
}
