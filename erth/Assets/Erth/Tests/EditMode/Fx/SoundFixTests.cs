using System;
using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Repository;
using Erth.Domain.Service;
using Erth.EditorTools;
using Erth.Fx;
using Erth.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.Fx {
    public class SoundFixTests {
        private const string ProloguePath = "Assets/Scenes/Prologue.unity";

        private sealed class FakeSettings : ISettingsRepository {
            public GameSettings Value = GameSettings.Default;
            public GameSettings Load() => Value;
            public void Save(GameSettings s) => Value = s;
        }

        [Test]
        public void 소리_칸_채우기는_mp3_곡도_찾는다() {
            Assert.IsNotNull(FlowScenesFill.LoadSound(SoundBank.NightMusic));
            Assert.IsNotNull(FlowScenesFill.LoadSound(SoundBank.MenuMusic));
            Assert.IsNull(FlowScenesFill.LoadSound("__nope__"));
        }

        [Test]
        public void 프롤로그_씬에는_밤_곡이_연결돼_있다() {
            var used = AssetDatabase.GetDependencies(ProloguePath);
            Assert.IsTrue(used.Any(p => p.EndsWith("/" + SoundBank.NightMusic + ".mp3")));
        }

        [Test]
        public void 저장된_음량을_재생기에_적용한다() {
            var go = new GameObject("sfx");
            try {
                var sfx = go.AddComponent<Sfx>();
                sfx.PlaceParts();

                sfx.ApplySavedVolumes(new FakeSettings { Value = GameSettings.Default.With(music: 0f, sfx: 0.4f) });

                Assert.IsTrue(sfx.voices.All(v => Mathf.Approximately(v.volume, 0.4f)));
                Assert.AreEqual(0f, sfx.music.volume);
            } finally {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 씬에_놓인_메뉴_버튼을_누르면_누름_소리가_난다() {
            var go = new GameObject("menus");
            try {
                var menus = go.AddComponent<Overlays>();
                menus.canvas = UiKit.MakeCanvas(go.transform, "OverlayCanvas", 100);
                menus.CreateLayout(menus.canvas.transform);
                menus.EnsureDexButton();
                var buttons = go.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons) {
                    b.onClick.RemoveAllListeners();   // 씬에 저장된 버튼에는 코드로 붙인 소리가 남지 않는다
                }
                int clicks = 0;
                menus.playClick = () => clicks++;
                menus.Build();

                foreach (var b in go.GetComponentsInChildren<Button>(true)) {
                    int before = clicks;
                    try {
                        b.onClick.Invoke();
                    } catch (Exception) {
                        // 버튼이 하는 일은 Game 이 있어야 한다. 여기서는 소리만 본다
                    }
                    Assert.AreEqual(before + 1, clicks, b.name);
                }
            } finally {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 코드로_만든_메뉴_버튼은_누름_소리가_한_번만_난다() {
            var go = new GameObject("menus");
            try {
                var menus = go.AddComponent<Overlays>();
                menus.canvas = UiKit.MakeCanvas(go.transform, "OverlayCanvas", 100);
                menus.CreateLayout(menus.canvas.transform);
                menus.EnsureDexButton();
                menus.EnsurePhotoButton();
                menus.EnsureDifficultyButton();
                menus.EnsureBranchButton();
                int clicks = 0;
                menus.playClick = () => clicks++;
                menus.Build();

                foreach (var b in go.GetComponentsInChildren<Button>(true)) {
                    int before = clicks;
                    try {
                        b.onClick.Invoke();
                    } catch (Exception) {
                        // 버튼이 하는 일은 Game 이 있어야 한다. 여기서는 소리만 본다
                    }
                    Assert.AreEqual(before + 1, clicks, b.name);
                }
            } finally {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [TestCase(SoundBank.TalkHaru)]
        [TestCase(SoundBank.TalkGrandma)]
        [TestCase(SoundBank.TalkBori)]
        [TestCase(SoundBank.TalkFire)]
        [TestCase(SoundBank.TalkBoss)]
        [TestCase(SoundBank.TalkNarration)]
        public void 글자_소리는_배경음_위로_들리는_크기다(string name) {
            AssertLoudness(name, -30f, -22f);
        }

        [Test]
        public void 발소리는_들리는_크기다() {
            AssertLoudness("step", -31f, -24f);
        }

        [TestCase("boom")]
        [TestCase("fireboom")]
        [TestCase("smash")]
        [TestCase("thunder")]
        public void 폭발_망치_벼락은_지나치게_크지_않다(string name) {
            AssertLoudness(name, -20f, -13f);
        }

        [TestCase(SoundBank.InvasionWarn)]
        [TestCase(SoundBank.InvasionWon)]
        [TestCase(SoundBank.InvasionLost)]
        public void 침공_알림음은_전용_합성음이다(string name) {
            Assert.AreEqual(name, Sfx.NameOf(name), "다른 소리를 빌려 쓰지 않는다");
            CollectionAssert.Contains(SoundBank.Names, name);
            AssertLoudness(name, -22f, -12f);
        }

        [TestCase(SoundBank.Shutter)]
        [TestCase(SoundBank.Plant)]
        [TestCase(SoundBank.Water)]
        [TestCase(SoundBank.Harvest)]
        [TestCase(SoundBank.FishCast)]
        [TestCase(SoundBank.FishCatch)]
        [TestCase(SoundBank.FishMiss)]
        [TestCase(SoundBank.Cook)]
        [TestCase(SoundBank.Eat)]
        [TestCase(SoundBank.Sleep)]
        [TestCase(SoundBank.Morning)]
        [TestCase(SoundBank.Damage)]
        [TestCase(SoundBank.Repair)]
        [TestCase(SoundBank.Upgrade)]
        [TestCase(SoundBank.Place)]
        [TestCase(SoundBank.Reward)]
        public void 생활_소리는_전용_합성음이고_크기가_다른_효과음과_맞는다(string name) {
            Assert.AreEqual(name, Sfx.NameOf(name), "다른 소리를 빌려 쓰지 않는다");
            CollectionAssert.Contains(SoundBank.Names, name);
            AssertLoudness(name, -28f, -14f);
        }

        [TestCase(true, false, DayPhase.Morning, MusicTrack.Boss)]
        [TestCase(false, true, DayPhase.Night, MusicTrack.Boss)]
        [TestCase(false, false, DayPhase.Night, MusicTrack.Night)]
        [TestCase(false, false, DayPhase.Dusk, MusicTrack.Field)]
        [TestCase(false, false, DayPhase.Morning, MusicTrack.Field)]
        public void 상황에_맞는_곡을_고른다(bool boss, bool invasion, DayPhase phase, MusicTrack expected) {
            Assert.AreEqual(expected, Sfx.TrackFor(boss, invasion, phase));
        }

        [Test]
        public void 곡은_줄였다가_바꾸고_다시_키운다() {
            WithSfx(sfx => {
                float full = sfx.music.volume;

                sfx.SetTrack(MusicTrack.Night);
                sfx.TickMusic(Sfx.FadeSeconds / 2f, full);
                Assert.AreSame(sfx.fieldMusic, sfx.music.clip);
                Assert.AreEqual(full / 2f, sfx.music.volume, 0.001f);

                sfx.TickMusic(Sfx.FadeSeconds, full);
                Assert.AreSame(sfx.nightMusic, sfx.music.clip);
                Assert.AreEqual(0f, sfx.music.volume, 0.001f);

                sfx.TickMusic(Sfx.FadeSeconds, full);
                Assert.AreEqual(full * sfx.nightGain, sfx.music.volume, 0.001f);
            });
        }

        [Test]
        public void 바꾸기_전에_돌아오면_같은_곡을_다시_키운다() {
            WithSfx(sfx => {
                float full = sfx.music.volume;

                sfx.SetTrack(MusicTrack.Night);
                sfx.TickMusic(Sfx.FadeSeconds / 2f, full);
                sfx.SetTrack(MusicTrack.Field);
                sfx.TickMusic(Sfx.FadeSeconds, full);

                Assert.AreSame(sfx.fieldMusic, sfx.music.clip);
                Assert.AreEqual(full, sfx.music.volume, 0.001f);
            });
        }

        [Test]
        public void 플레이_씬에는_밤_곡_칸이_채워져_있다() {
            var go = AssetDatabase.GetDependencies("Assets/Scenes/Play.unity");
            Assert.IsTrue(go.Any(p => p.EndsWith("/" + SoundBank.NightMusic + ".mp3")));
        }

        [Test]
        public void 밤_곡_크기는_필드_곡과_비슷하다() {
            var go = new GameObject("sfx");
            try {
                float gain = go.AddComponent<Sfx>().nightGain;
                float night = Rms(FlowScenesFill.LoadSound(SoundBank.NightMusic)) + 20f * Mathf.Log10(gain);
                float field = Rms(FlowScenesFill.LoadSound(SoundBank.FieldMusic));
                Assert.AreEqual(field, night, 3f, "밤 " + night + " / 필드 " + field);
            } finally {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void WithSfx(Action<Sfx> check) {
            var go = new GameObject("sfx");
            var field = AudioClip.Create("field", 100, 1, SoundBank.Rate, false);
            var night = AudioClip.Create("night", 100, 1, SoundBank.Rate, false);
            try {
                var sfx = go.AddComponent<Sfx>();
                sfx.PlaceParts();
                sfx.fieldMusic = field;
                sfx.nightMusic = night;
                sfx.music.clip = field;
                sfx.ApplySavedVolumes(new FakeSettings());
                check(sfx);
            } finally {
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(field);
                UnityEngine.Object.DestroyImmediate(night);
            }
        }

        // 곡 전체의 RMS (dBFS)
        private static float Rms(AudioClip clip) {
            var data = Samples(clip);
            double sum = 0;
            foreach (var v in data) {
                sum += v * v;
            }
            return 10f * Mathf.Log10((float)(sum / data.Length) + 1e-9f);
        }

        private static float[] Samples(AudioClip clip) {
            clip.LoadAudioData();
            var data = new float[clip.samples * clip.channels];
            Assert.IsTrue(clip.GetData(data, 0), clip.name);
            return data;
        }

        // 파일(실제 재생)과 합성 설계(다시 구웠을 때) 둘 다 본다
        private static void AssertLoudness(string name, float min, float max) {
            Assert.That(Loudness(SoundBank.Load(name)), Is.InRange(min, max), name + " 파일");
            Assert.That(Loudness(SoundBank.Synthesize(name)), Is.InRange(min, max), name + " 합성");
        }

        // 가장 큰 50ms 구간의 RMS (dBFS)
        private static float Loudness(AudioClip clip) {
            var data = Samples(clip);
            int window = Mathf.Min(data.Length, clip.frequency / 20 * clip.channels);
            double best = 0;
            for (int start = 0; start + window <= data.Length; start += window / 2) {
                double sum = 0;
                for (int i = start; i < start + window; i++) {
                    sum += data[i] * data[i];
                }
                best = Math.Max(best, sum / window);
            }
            return 10f * Mathf.Log10((float)best + 1e-9f);
        }
    }
}
