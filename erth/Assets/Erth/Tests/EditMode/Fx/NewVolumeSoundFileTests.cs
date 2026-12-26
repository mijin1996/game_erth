using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.Fx {
    /// <summary>2~4권 · 마지막 장 효과음 파일이 기존 소리와 같은 형식(22050Hz 모노 16비트)이고 짧고 클리핑이 없는지 본다.</summary>
    public class NewVolumeSoundFileTests {
        private static readonly string[] Names = {
            "talk_su", "talk_dori", "talk_scale", "talk_turtle", "talk_pipi", "talk_clown", "talk_king",
            "wave", "boat", "thunder_warn", "charge_warn", "firework", "clown_laugh", "cannon", "ember"
        };
        private const int ExpectedRate = 22050;
        private const float MaxSeconds = 1f;
        private const float PeakLimit = 0.708f;   // -3 dBFS

        private static string PathOf(string name) =>
            Path.Combine(Application.dataPath, "Erth/Resources/Audio", name + ".wav");

        [Test]
        public void 새_효과음_파일이_모두_있다() {
            foreach (var n in Names) {
                Assert.IsTrue(File.Exists(PathOf(n)), n);
            }
        }

        [Test]
        public void 새_효과음은_22050Hz_모노_16비트이고_1초_이하다() {
            foreach (var n in Names) {
                var b = File.ReadAllBytes(PathOf(n));
                Assert.AreEqual(1, System.BitConverter.ToInt16(b, 22), n + " 채널");
                Assert.AreEqual(ExpectedRate, System.BitConverter.ToInt32(b, 24), n + " 샘플레이트");
                Assert.AreEqual(16, System.BitConverter.ToInt16(b, 34), n + " 비트");
                float seconds = (b.Length - 44) / 2f / ExpectedRate;
                Assert.LessOrEqual(seconds, MaxSeconds, n + " 길이");
            }
        }

        [Test]
        public void 새_효과음은_피크_마이너스3dB_이하이고_처음과_끝이_조용하다() {
            foreach (var n in Names) {
                var b = File.ReadAllBytes(PathOf(n));
                int count = (b.Length - 44) / 2;
                float peak = 0f;
                for (int i = 0; i < count; i++) {
                    peak = Mathf.Max(peak, Mathf.Abs(System.BitConverter.ToInt16(b, 44 + i * 2) / 32768f));
                }
                Assert.LessOrEqual(peak, PeakLimit + 0.001f, n + " 피크");
                Assert.Less(Mathf.Abs(System.BitConverter.ToInt16(b, 44) / 32768f), 0.01f, n + " 시작 클릭");
                Assert.Less(Mathf.Abs(System.BitConverter.ToInt16(b, 44 + (count - 1) * 2) / 32768f), 0.01f, n + " 끝 클릭");
            }
        }
    }
}
