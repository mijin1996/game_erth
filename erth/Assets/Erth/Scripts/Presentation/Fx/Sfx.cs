using System.Collections.Generic;
using UnityEngine;

namespace Erth.Fx {
    public enum MusicMood {
        Normal,
        Down,
        Over
    }

    /// <summary>
    /// 효과음·배경음 재생기. 소리 자체는 SoundBank가 준다 (WAV 파일 우선, 없으면 합성).
    /// </summary>
    public sealed class Sfx : MonoBehaviour {
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        private readonly List<AudioSource> voices = new List<AudioSource>();
        private AudioSource music;
        private AudioLowPassFilter lowPass;
        private AudioClip fieldLoop, bossLoop;
        private MusicMood mood = MusicMood.Normal;
        private float beatTimer;

        public bool Muted { get; private set; }
        private float musicVolume = 1f;
        private float sfxVolume = 1f;

        // 이펙트 이름 → 소리 이름 (같은 소리를 여러 이펙트가 씀)
        private static readonly Dictionary<string, string> Alias = new Dictionary<string, string> {
            { "slash", "swing" }, { "explode", "boom" }, { "chopTree", "chop" }, { "chopRock", "chop" },
            { "breakTree", "break" }, { "breakRock", "break" }, { "arrow", "bow" }, { "muzzle", "shoot" },
            { "boss", "roar" }, { "bossdie", "win" }, { "gate", "boom" }
        };

        private void Awake() {
            for (int i = 0; i < 10; i++) {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                voices.Add(src);
            }
            var musicGo = new GameObject("Music");
            musicGo.transform.SetParent(transform, false);
            music = musicGo.AddComponent<AudioSource>();
            music.loop = true;
            music.volume = 0.35f;
            lowPass = musicGo.AddComponent<AudioLowPassFilter>();
            lowPass.cutoffFrequency = 22000f;
            foreach (var name in SoundBank.Names) {
                clips[name] = SoundBank.Load(name);
            }
            fieldLoop = clips[SoundBank.FieldMusic];
            bossLoop = clips[SoundBank.BossMusic];
            music.clip = fieldLoop;
            music.Play();
        }

        /// <summary>설정 화면의 음악·효과음 볼륨 (0~1).</summary>
        public void SetVolumes(float musicLevel, float sfxLevel) {
            musicVolume = Mathf.Clamp01(musicLevel);
            sfxVolume = Mathf.Clamp01(sfxLevel);
            foreach (var v in voices) {
                v.volume = sfxVolume;
            }
        }

        public void SetMuted(bool muted) {
            Muted = muted;
            AudioListener.volume = muted ? 0f : 1f;
        }

        public void SetTrack(bool boss) {
            var want = boss ? bossLoop : fieldLoop;
            if (music.clip != want && mood != MusicMood.Over) {
                music.clip = want;
                music.Play();
            }
        }

        public void Mood(MusicMood m) {
            if (mood == m) {
                return;
            }
            mood = m;
            if (m == MusicMood.Over) {
                music.Stop();
                Play("gameover");
            } else if (!music.isPlaying) {
                music.Play();
            }
        }

        public void Play(string id) {
            if (string.IsNullOrEmpty(id)) {
                return;
            }
            string name = Alias.TryGetValue(id, out var a) ? a : id;
            if (!clips.TryGetValue(name, out var clip)) {
                return;
            }
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(name, out var t) && now - t < 0.045f) {
                return;
            }
            lastPlayed[name] = now;
            foreach (var v in voices) {
                if (!v.isPlaying) {
                    v.PlayOneShot(clip);
                    return;
                }
            }
            voices[0].PlayOneShot(clip);
        }

        private void Update() {
            var g = Game.I;
            if (g == null) {
                return;
            }
            var me = g.Players[0];
            if (!g.Over && me != null) {
                Mood(me.IsDown ? MusicMood.Down : MusicMood.Normal);
            }
            float target = mood == MusicMood.Down ? 600f : 22000f;
            lowPass.cutoffFrequency = Mathf.Lerp(lowPass.cutoffFrequency, target, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            music.volume = Mathf.Lerp(music.volume, (mood == MusicMood.Down ? 0.2f : 0.35f) * musicVolume, 0.1f);
            if (mood == MusicMood.Down && me != null && (beatTimer -= Time.unscaledDeltaTime) <= 0f) {
                beatTimer = Mathf.Max(0.45f, 0.4f + me.Downed.BleedLeft * 0.06f);
                Play("beat");
            }
        }
    }
}
