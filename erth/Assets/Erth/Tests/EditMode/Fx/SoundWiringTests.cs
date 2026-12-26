using System.Linq;
using Erth.Fx;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;

namespace Erth.Tests.Fx {
    /// <summary>2~4권 · 마지막 장 소리를 코드에 연결한 약속: 파일 전용 소리 로드 · 화자별 말소리 · 큰 소리 감쇠.</summary>
    public class SoundWiringTests {
        [TestCase("수", "talk_su")]
        [TestCase("도리", "talk_dori")]
        [TestCase("저울 도깨비", "talk_scale")]
        [TestCase("파도 거북", "talk_turtle")]
        [TestCase("삐삐", "talk_pipi")]
        [TestCase("눈먼 광대", "talk_clown")]
        [TestCase("잿빛 왕", "talk_king")]
        public void 새_화자는_자기_말소리를_쓴다(string who, string expected) {
            Assert.AreEqual(expected, DialogueBox.VoiceOf(who));
            CollectionAssert.Contains(SoundBank.PlayableNames.ToList(), expected);
        }

        [Test]
        public void 기존_화자의_말소리는_그대로다() {
            Assert.AreEqual("talk_haru", DialogueBox.VoiceOf("하루"));
            Assert.AreEqual("talk_grandma", DialogueBox.VoiceOf("할머니"));
            Assert.AreEqual("talk_bori", DialogueBox.VoiceOf("보리"));
            Assert.AreEqual("talk_fire", DialogueBox.VoiceOf("모모"));
            Assert.AreEqual("talk_boss", DialogueBox.VoiceOf("수호자"));
            Assert.AreEqual("talk_narr", DialogueBox.VoiceOf("모르는 사람"));
        }

        [Test]
        public void 레시피_없는_소리도_파일이_있으면_불러온다() {
            foreach (var name in SoundBank.FileOnlyNames) {
                var clip = SoundBank.Load(name);
                Assert.IsNotNull(clip, name);
                Assert.AreEqual(1, clip.channels, name);
                Assert.AreEqual(SoundBank.Rate, clip.frequency, name);
            }
        }

        [Test]
        public void 파일_전용_이름은_레시피_목록에_섞이지_않는다() {
            foreach (var name in SoundBank.FileOnlyNames) {
                CollectionAssert.DoesNotContain(SoundBank.Names.ToList(), name);
                Assert.IsNull(SoundBank.Synthesize(name), name);   // 굽기 단계는 합성할 수 없다
            }
        }

        [Test]
        public void 기존_소리의_파일_우선_합성_폴백은_그대로다() {
            Assert.IsNotNull(SoundBank.Load("coin"));
            Assert.IsNotNull(SoundBank.Load(SoundBank.Reward));   // 파일이 없어도 합성
            Assert.IsNull(SoundBank.Load("__nope__"));
            foreach (var name in SoundBank.Names) {
                CollectionAssert.Contains(SoundBank.PlayableNames.ToList(), name);
            }
        }

        [Test]
        public void 큰_소리는_세_개만_마이너스3dB로_줄어든다() {
            Assert.AreEqual(0.708f, SoundBank.GainOf(SoundBank.ChargeWarn), 0.001f);
            Assert.AreEqual(0.708f, SoundBank.GainOf(SoundBank.Firework), 0.001f);
            Assert.AreEqual(0.708f, SoundBank.GainOf(SoundBank.Cannon), 0.001f);
            Assert.AreEqual(1f, SoundBank.GainOf("coin"));
            Assert.AreEqual(1f, SoundBank.GainOf(SoundBank.ThunderWarn));
        }

        [Test]
        public void 재생기는_파일_전용_소리를_알고_모르는_이름은_모른다() {
            var go = new GameObject("sfx");
            try {
                var sfx = go.AddComponent<Sfx>();
                sfx.playsMusic = false;
                typeof(Sfx).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(sfx, null);   // 편집 모드에서는 Awake 가 자동으로 안 돈다
                foreach (var name in SoundBank.FileOnlyNames) {
                    Assert.IsTrue(sfx.Knows(name), name);
                }
                Assert.IsTrue(sfx.Knows("explode"));   // 별칭 → boom
                Assert.IsFalse(sfx.Knows("__nope__"));
            } finally {
                Object.DestroyImmediate(go);
            }
        }
    }
}
