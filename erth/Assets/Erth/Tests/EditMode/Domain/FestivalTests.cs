using NUnit.Framework;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Tests {
    public sealed class FestivalTests {
        private static Keepsake Ok(Result<Keepsake, FestivalError> r) => ((Result<Keepsake, FestivalError>.Success)r).Data;
        private static FestivalError Error(Result<Keepsake, FestivalError> r) => ((Result<Keepsake, FestivalError>.Failure)r).Error;

        [Test]
        public void 행사는_7일차_아침부터_노을까지다() {
            Assert.IsTrue(SeasonEventService.IsFestivalTime(7, DayPhase.Morning));
            Assert.IsTrue(SeasonEventService.IsFestivalTime(7, DayPhase.Dusk));
            Assert.IsFalse(SeasonEventService.IsFestivalTime(7, DayPhase.Night));
            Assert.IsFalse(SeasonEventService.IsFestivalTime(6, DayPhase.Noon));
        }

        [Test]
        public void 봄_행사에서_화환과_볼터치를_받는다() {
            var k = Ok(SeasonEventService.Receive(7, DayPhase.Noon, 0));

            Assert.AreEqual("꽃맞이 화환", k.Name);
            Assert.AreEqual(new WardrobeGift(LookPart.Accessory, 3), k.Gift);
            Assert.IsFalse(k.CompletesYear);
            Assert.IsTrue(SeasonEventService.Has(SeasonEventService.With(0, k.Season), 0));
        }

        [Test]
        public void 한_계절에_한_번만_받고_행사_때가_아니면_못_받는다() {
            Assert.AreEqual(FestivalError.AlreadyOwned, Error(SeasonEventService.Receive(35, DayPhase.Noon, 1)));
            Assert.AreEqual(FestivalError.NotFestivalTime, Error(SeasonEventService.Receive(7, DayPhase.Night, 0)));
            Assert.AreEqual(FestivalError.NotFestivalTime, Error(SeasonEventService.Receive(1, DayPhase.Noon, 0)));
        }

        [Test]
        public void 네_번째_기념품은_한_해를_채운다() {
            Assert.IsTrue(Ok(SeasonEventService.Receive(28, DayPhase.Noon, 0b0111)).CompletesYear);
            Assert.AreEqual(new WardrobeGift(LookPart.Hat, 4), SeasonEventService.YearGift);
        }

        [Test]
        public void 안내_보상의_옷은_집_연습침공_거두기다() {
            Assert.AreEqual(new WardrobeGift(LookPart.Hat, 3), GuideService.GiftOf(GuideStep.House));
            Assert.AreEqual(new WardrobeGift(LookPart.Accessory, 1), GuideService.GiftOf(GuideStep.Raid));
            Assert.AreEqual(new WardrobeGift(LookPart.Hat, 2), GuideService.GiftOf(GuideStep.Harvest));
            Assert.IsNull(GuideService.GiftOf(GuideStep.Flower));
        }
    }
}
