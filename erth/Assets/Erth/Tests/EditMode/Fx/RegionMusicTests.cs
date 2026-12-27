using System.IO;
using Erth.Domain.Service;
using Erth.Fx;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.Fx {
    /// <summary>지역 · 동굴 배경음: 지역→곡 매핑, 곡 파일 규격(길이 · 형식 · 음량 · 루프 이음새), 동굴 효과음 파일.</summary>
    public class RegionMusicTests {
        private const int Rate = 22050;
        private const float MinLoopSeconds = 24f;
        private const float MaxLoopSeconds = 40f;
        private const float PeakLimit = 0.72f;
        private const float LoudnessToleranceDb = 3f;
        private const float SeamLimit = 0.02f;

        private static readonly string[] RegionSongs = { "music_sea", "music_market", "music_festival", "music_ash", "music_cave" };
        private static readonly string[] CaveSounds = { "cave_door", "cave_spike", "cave_chest", "cave_spring", "cave_boss" };

        private static string PathOf(string name) => Path.Combine(Application.dataPath, "Erth/Resources/Audio", name + ".wav");

        private static float[] Read(string name) {
            var b = File.ReadAllBytes(PathOf(name));
            var x = new float[(b.Length - 44) / 2];
            for (int i = 0; i < x.Length; i++) {
                x[i] = System.BitConverter.ToInt16(b, 44 + i * 2) / 32768f;
            }
            return x;
        }

        private static float RmsDb(float[] x) {
            double sum = 0;
            foreach (var v in x) {
                sum += v * v;
            }
            return 10f * Mathf.Log10((float)(sum / x.Length) + 1e-12f);
        }

        [TestCase("island", MusicTrack.Field)]
        [TestCase("sea", MusicTrack.Sea)]
        [TestCase("market", MusicTrack.Market)]
        [TestCase("festival", MusicTrack.Festival)]
        [TestCase("ash", MusicTrack.Ash)]
        [TestCase("cave_narrow", MusicTrack.Cave)]
        [TestCase("cave_twinwisp", MusicTrack.Cave)]
        [TestCase("", MusicTrack.Field)]
        [TestCase(null, MusicTrack.Field)]
        [TestCase("모르는곳", MusicTrack.Field)]
        public void 지역에_맞는_곡_종류를_고른다(string regionId, MusicTrack expected) {
            Assert.AreEqual(expected, RegionMusic.TrackOf(regionId));
        }

        [TestCase(MusicTrack.Sea, "music_sea")]
        [TestCase(MusicTrack.Market, "music_market")]
        [TestCase(MusicTrack.Festival, "music_festival")]
        [TestCase(MusicTrack.Ash, "music_ash")]
        [TestCase(MusicTrack.Cave, "music_cave")]
        [TestCase(MusicTrack.Field, "music_field")]
        [TestCase(MusicTrack.Boss, "music_boss")]
        [TestCase(MusicTrack.Night, "music_night")]
        public void 곡_종류마다_파일_이름이_있다(MusicTrack track, string expected) {
            Assert.AreEqual(expected, RegionMusic.FileOf(track));
        }

        [Test]
        public void 지역_곡은_보스_곡_다음이고_밤_곡보다_먼저다() {
            Assert.AreEqual(MusicTrack.Sea, Sfx.TrackFor(false, false, DayPhase.Night, "sea"));
            Assert.AreEqual(MusicTrack.Market, Sfx.TrackFor(false, false, DayPhase.Morning, "market"));
            Assert.AreEqual(MusicTrack.Boss, Sfx.TrackFor(true, false, DayPhase.Morning, "festival"));
            Assert.AreEqual(MusicTrack.Night, Sfx.TrackFor(false, false, DayPhase.Night, "island"));
            Assert.AreEqual(MusicTrack.Field, Sfx.TrackFor(false, false, DayPhase.Morning));
        }

        [Test]
        public void 동굴에서는_보스_방이어도_동굴_곡이다() {
            Assert.AreEqual(MusicTrack.Cave, Sfx.TrackFor(true, false, DayPhase.Morning, "cave_bigslime"));
            Assert.AreEqual(MusicTrack.Cave, Sfx.TrackFor(false, false, DayPhase.Dusk, "cave_rest"));
        }

        [Test]
        public void 지역_곡_파일이_모두_있다() {
            foreach (var n in RegionSongs) {
                Assert.IsTrue(File.Exists(PathOf(n)), n);
            }
        }

        [Test]
        public void 지역_곡은_22050Hz_모노_16비트이고_24에서_40초다() {
            foreach (var n in RegionSongs) {
                var b = File.ReadAllBytes(PathOf(n));
                Assert.AreEqual(1, System.BitConverter.ToInt16(b, 22), n + " 채널");
                Assert.AreEqual(Rate, System.BitConverter.ToInt32(b, 24), n + " 샘플레이트");
                Assert.AreEqual(16, System.BitConverter.ToInt16(b, 34), n + " 비트");
                float seconds = (b.Length - 44) / 2f / Rate;
                Assert.GreaterOrEqual(seconds, MinLoopSeconds, n);
                Assert.LessOrEqual(seconds, MaxLoopSeconds, n);
            }
        }

        [Test]
        public void 지역_곡은_피크가_낮고_기존_들판_곡과_음량이_비슷하다() {
            float field = RmsDb(Read("music_field"));
            foreach (var n in RegionSongs) {
                var x = Read(n);
                float peak = 0f;
                foreach (var v in x) {
                    peak = Mathf.Max(peak, Mathf.Abs(v));
                }
                Assert.LessOrEqual(peak, PeakLimit, n + " 피크");
                Assert.AreEqual(field, RmsDb(x), LoudnessToleranceDb, n + " 평균 음량(dB)");
            }
        }

        [Test]
        public void 지역_곡은_루프_끝과_처음_사이에_딸깍_소리가_없다() {
            foreach (var n in RegionSongs) {
                var x = Read(n);
                Assert.Less(Mathf.Abs(x[0]), SeamLimit, n + " 시작");
                Assert.Less(Mathf.Abs(x[x.Length - 1]), SeamLimit, n + " 끝");
                Assert.Less(Mathf.Abs(x[0] - x[x.Length - 1]), SeamLimit, n + " 이음새 단차");
            }
        }

        [Test]
        public void 동굴_효과음은_파일이_있고_1초대_이하이며_피크가_낮고_재생기가_안다() {
            foreach (var n in CaveSounds) {
                Assert.IsTrue(File.Exists(PathOf(n)), n);
                var x = Read(n);
                Assert.LessOrEqual(x.Length / (float)Rate, 1.6f, n + " 길이");
                float peak = 0f;
                foreach (var v in x) {
                    peak = Mathf.Max(peak, Mathf.Abs(v));
                }
                Assert.LessOrEqual(peak, 0.709f, n + " 피크");
                Assert.Less(Mathf.Abs(x[0]), 0.01f, n + " 시작");
                Assert.Less(Mathf.Abs(x[x.Length - 1]), 0.01f, n + " 끝");
                CollectionAssert.Contains(SoundBank.FileOnlyNames, n);
                Assert.IsNotNull(SoundBank.Load(n), n);
            }
        }

        [Test]
        public void 동굴_효과음_이름_상수가_파일_이름과_같다() {
            Assert.AreEqual("cave_door", SoundBank.CaveDoor);
            Assert.AreEqual("cave_spike", SoundBank.CaveSpike);
            Assert.AreEqual("cave_chest", SoundBank.CaveChest);
            Assert.AreEqual("cave_spring", SoundBank.CaveSpring);
            Assert.AreEqual("cave_boss", SoundBank.CaveBoss);
        }
    }
}
