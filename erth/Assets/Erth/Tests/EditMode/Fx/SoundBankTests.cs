using NUnit.Framework;
using Erth.Fx;

namespace Erth.Tests.Fx {
    public class SoundBankTests {
        [Test]
        public void 대사_글자_소리는_말하는_사람마다_다르고_모두_소리_목록에_있다() {
            foreach (var who in new[] { "하루", "{me}", "할머니", "보리", "모모", "수호자", "" }) {
                CollectionAssert.Contains(SoundBank.Names, Erth.UI.DialogueBox.VoiceOf(who), who);
            }
            Assert.AreNotEqual(Erth.UI.DialogueBox.VoiceOf("할머니"), Erth.UI.DialogueBox.VoiceOf("하루"));
            Assert.AreEqual(Erth.UI.DialogueBox.VoiceOf("하루"), Erth.UI.DialogueBox.VoiceOf("{me}"));
        }

        [Test]
        public void Names_IncludeEffectsAndBothSongs() {
            CollectionAssert.Contains(SoundBank.Names, "coin");
            CollectionAssert.Contains(SoundBank.Names, "fireball");
            CollectionAssert.Contains(SoundBank.Names, SoundBank.FieldMusic);
            CollectionAssert.Contains(SoundBank.Names, SoundBank.BossMusic);
        }

        [Test]
        public void Synthesize_KnownName_MakesMonoClipAtBankRate() {
            // Act
            var clip = SoundBank.Synthesize("coin");
            // Assert
            Assert.IsNotNull(clip);
            Assert.AreEqual(1, clip.channels);
            Assert.AreEqual(SoundBank.Rate, clip.frequency);
            Assert.Greater(clip.samples, 0);
            Assert.AreEqual("coin", clip.name);
        }

        [Test]
        public void SynthesizeAndLoad_UnknownName_ReturnNull() {
            Assert.IsNull(SoundBank.Synthesize("__nope__"));
            Assert.IsNull(SoundBank.Load("__nope__"));
        }

        [Test]
        public void 하루를_소개하기_전_낯선_아이는_하루_목소리다() {
            Assert.AreEqual(Erth.UI.DialogueBox.VoiceOf("하루"), Erth.UI.DialogueBox.VoiceOf("낯선 아이"));
        }
    }
}
