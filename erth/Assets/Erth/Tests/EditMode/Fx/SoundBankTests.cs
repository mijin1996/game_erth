using NUnit.Framework;
using Erth.Fx;

namespace Erth.Tests.Fx {
    public class SoundBankTests {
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
    }
}
