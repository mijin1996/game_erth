using System;
using System.Text;
using NUnit.Framework;
using Erth.Art;
using Erth.EditorTools;

namespace Erth.Tests.Setup {
    public class AssetBakeTests {
        [TearDown]
        public void Restore() {
            SpriteStore.PreferFiles = true;
            SpriteStore.Clear();
        }

        [Test]
        public void WavEncoder_WritesPcm16Header() {
            // Arrange
            var samples = new[] { 0f, 1f, -1f, 2f };
            // Act
            byte[] wav = WavEncoder.Encode(samples, 1, 22050);
            // Assert
            Assert.AreEqual(44 + samples.Length * 2, wav.Length);
            Assert.AreEqual("RIFF", Encoding.ASCII.GetString(wav, 0, 4));
            Assert.AreEqual("WAVE", Encoding.ASCII.GetString(wav, 8, 4));
            Assert.AreEqual(22050, BitConverter.ToInt32(wav, 24));
            Assert.AreEqual(16, BitConverter.ToInt16(wav, 34));
            Assert.AreEqual(samples.Length * 2, BitConverter.ToInt32(wav, 40));
            Assert.AreEqual(short.MaxValue, BitConverter.ToInt16(wav, 46));
            Assert.AreEqual(-short.MaxValue, BitConverter.ToInt16(wav, 48));
            Assert.AreEqual(short.MaxValue, BitConverter.ToInt16(wav, 50), "1을 넘는 값은 잘라낸다");
        }

        [Test]
        public void ArtCatalog_CoversWorldBuildingsEnemiesSpellsAndWeapons() {
            // Act
            var art = ArtCatalog.GenerateAll(TestConfig.Load());
            // Assert
            foreach (var key in new[] { "ground", "ground_open", "tree", "rock", "ruin", "cave", "fire_2", "rift_3",
                         "slime_red_1_angry", "boss_1", "bori_1_chef", "b_house_3", "b_fence_1", "pickup_gold",
                         "shadow", "weapon_bow" }) {
                Assert.IsTrue(art.ContainsKey(key), key + " 이(가) 굽기 목록에 없어요");
            }
            Assert.IsTrue(art.Keys is System.Collections.Generic.ICollection<string> keys && keys.Count >= 60);
        }
    }
}
