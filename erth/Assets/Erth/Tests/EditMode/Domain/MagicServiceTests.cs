using NUnit.Framework;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth.Tests.Domain {
    public class MagicServiceTests {
        private GameConfig cfg;
        private MagicService magic;
        private StoryService story;

        [SetUp]
        public void SetUp() {
            cfg = TestConfig.Load();
            magic = new MagicService(cfg);
            story = new StoryService(cfg);
        }

        private void SetStory(StoryStage stage, params bool[] pages) {
            var full = new bool[cfg.Story.Pages.Count];
            for (int i = 0; i < pages.Length && i < full.Length; i++) {
                full[i] = pages[i];
            }
            story.Restore(new StorySnapshot(stage, full, 0f, false, false, false, 0.5f));
        }

        [Test]
        public void NoMagicBeforeMeetingHaru() {
            SetStory(StoryStage.FindForest);
            Assert.AreEqual(0, magic.Learned(story).Count);
            Assert.AreEqual(0, magic.MaxMana(0, 0));
        }

        [Test]
        public void ElementsAreLearnedAsTheStoryGrows() {
            SetStory(StoryStage.Book);
            CollectionAssert.AreEqual(new[] { "fire", "wind" }, Ids());   // 첫 조합을 만남과 함께
            SetStory(StoryStage.Book, true, true, true);
            CollectionAssert.AreEqual(new[] { "fire", "wind", "frost", "thunder" }, Ids());
        }

        private string[] Ids() {
            var list = magic.Learned(story);
            var ids = new string[list.Count];
            for (int i = 0; i < ids.Length; i++) {
                ids[i] = list[i].Id;
            }
            return ids;
        }

        [Test]
        public void ManaGrowsWithElementsAndLibrary() {
            var m = cfg.Magic;
            Assert.AreEqual(m.ManaBase + m.ManaPerElement * 2, magic.MaxMana(2, 0));
            Assert.AreEqual(m.ManaBase + m.ManaPerElement * 2 + 4, magic.MaxMana(2, 2));
            Assert.AreEqual(2, magic.DamageBonus(2));
        }

        [Test]
        public void CastSpendsManaAndStartsCooldown() {
            // Arrange
            SetStory(StoryStage.Book);
            var caster = new Caster();
            caster.Mana.SetMax(6, true);
            // Act
            var first = magic.Cast(caster, magic.Learned(story));
            var second = magic.Cast(caster, magic.Learned(story));
            // Assert
            Assert.AreEqual("fire", ((Result<ElementSpec, MagicError>.Success)first).Data.Id);
            Assert.AreEqual(4f, caster.Mana.Current, 1e-4);
            Assert.AreEqual(MagicError.Cooldown, ((Result<ElementSpec, MagicError>.Failure)second).Error);
        }

        [Test]
        public void CastFailsWithoutManaOrMagic() {
            var caster = new Caster();
            SetStory(StoryStage.FindForest);
            Assert.AreEqual(MagicError.NotLearned, ((Result<ElementSpec, MagicError>.Failure)magic.Cast(caster, magic.Learned(story))).Error);
            SetStory(StoryStage.Book);
            caster.Mana.SetMax(6, false);
            Assert.AreEqual(MagicError.NotEnoughMana, ((Result<ElementSpec, MagicError>.Failure)magic.Cast(caster, magic.Learned(story))).Error);
        }

        [Test]
        public void ManaRegeneratesUpToMax() {
            var caster = new Caster();
            caster.Mana.SetMax(4, false);
            caster.Tick(10f, 0.8f);
            Assert.AreEqual(4f, caster.Mana.Current, 1e-4);
        }

        [Test]
        public void SelectNextCyclesLearnedElements() {
            SetStory(StoryStage.Book, true, true);
            var caster = new Caster();
            var learned = magic.Learned(story);
            caster.EnsureElement(learned);
            Assert.AreEqual("fire", caster.Element);
            caster.SelectNext(learned);
            Assert.AreEqual("wind", caster.Element);
            caster.SelectNext(learned);
            caster.SelectNext(learned);
            Assert.AreEqual("fire", caster.Element);
        }

        [Test]
        public void DifferentElementOnFreshMarkTriggersCombo() {
            // Arrange
            var mark = new ElementMark();
            // Act
            var none = magic.Strike(mark, "fire", 0f);
            var combo = magic.Strike(mark, "wind", 1f);
            // Assert
            Assert.IsNull(none);
            Assert.AreEqual("firestorm", combo.Id);
            Assert.IsFalse(mark.IsActive(1f), "조합이 터지면 표식은 사라진다");
        }

        [Test]
        public void SameElementOrExpiredMarkGivesNoCombo() {
            var mark = new ElementMark();
            magic.Strike(mark, "frost", 0f);
            Assert.IsNull(magic.Strike(mark, "frost", 0.5f));
            Assert.IsNull(magic.Strike(mark, "thunder", 0.5f + cfg.Magic.MarkSeconds + 0.1f));
            Assert.AreEqual("thunder", mark.Element);
        }

        [Test]
        public void EveryPairOfElementsHasACombo() {
            var els = cfg.Magic.Elements;
            for (int a = 0; a < els.Count; a++) {
                for (int b = a + 1; b < els.Count; b++) {
                    Assert.IsNotNull(cfg.Magic.FindCombo(els[a].Id, els[b].Id), $"{els[a].Id}+{els[b].Id}");
                    Assert.AreSame(cfg.Magic.FindCombo(els[a].Id, els[b].Id), cfg.Magic.FindCombo(els[b].Id, els[a].Id));
                }
            }
        }
    }
}
