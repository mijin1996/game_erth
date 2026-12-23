using System;
using System.Collections.Generic;
using System.Linq;
using Erth.Data.Repository;
using UnityEngine;

namespace Erth.Fx {
    public enum MusicMood {
        Normal,
        Down,
        Over
    }

    /// <summary>
    /// 효과음·배경음 재생기. 재생기(Music · Voice)와 소리 파일은 씬 오브젝트의 인스펙터에서 고친다.
    /// 칸이 비어 있으면 SoundBank가 준다 (Resources/Audio 파일 우선, 없으면 합성).
    /// </summary>
    public sealed class Sfx : MonoBehaviour {
        [Serializable]
        public sealed class SoundSlot {
            public string name;
            public AudioClip clip;
        }

        [Tooltip("끄면 배경음악 없이 효과음만 낸다 (프롤로그처럼 SceneMusic 이 따로 있는 씬)")]
        public bool playsMusic = true;

        [Header("배경음악 (비우면 Resources/Audio 의 music_field · music_boss)")]
        public AudioClip fieldMusic;
        public AudioClip bossMusic;
        public AudioSource music;
        public AudioLowPassFilter lowPass;
        [Tooltip("평소 · 쓰러졌을 때 배경음악 크기 (설정 화면의 음악 볼륨이 곱해짐)")]
        public float normalVolume = 0.35f;
        public float downVolume = 0.2f;

        [Header("효과음 재생기 (동시에 나는 소리 수만큼)")]
        public AudioSource[] voices;

        [Header("효과음 파일 (이름은 코드가 부르는 소리 이름 — 비우면 Resources/Audio 파일)")]
        public SoundSlot[] sounds;

        private const int VoiceCount = 10;
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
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

        private static AudioSource menuVoice;

        /// <summary>버튼 누름 소리. 타이틀 · 캐릭터 씬처럼 Game 이 없는 화면에서도 난다.</summary>
        public static void Click() {
            if (Game.I != null) {
                Game.I.Sfx.Play("pick");
                return;
            }
            if (menuVoice == null) {
                var go = new GameObject("MenuSound");
                DontDestroyOnLoad(go);   // "시작!" 처럼 씬이 바로 바뀌어도 끝까지 들리게
                menuVoice = go.AddComponent<AudioSource>();
                menuVoice.playOnAwake = false;
                menuVoice.clip = SoundBank.Load("pick");
            }
            menuVoice.volume = new PlayerPrefsSettingsRepository().Load().Sfx;
            menuVoice.Play();
        }

        /// <summary>재생기 오브젝트(Music · Voice 1~10)를 자식으로 놓는다. 편집기(씬에 빠진 조각 채우기)와 씬에 없을 때 쓴다.</summary>
        public void PlaceParts() {
            if (music == null) {
                var musicGo = new GameObject("Music");
                musicGo.transform.SetParent(transform, false);
                music = musicGo.AddComponent<AudioSource>();
                music.loop = true;
                music.playOnAwake = false;
                music.volume = normalVolume;
                lowPass = musicGo.AddComponent<AudioLowPassFilter>();
                lowPass.cutoffFrequency = 22000f;
            }
            if (voices == null || voices.Length == 0) {
                voices = new AudioSource[VoiceCount];
                for (int i = 0; i < VoiceCount; i++) {
                    var go = new GameObject("Voice " + (i + 1));
                    go.transform.SetParent(transform, false);
                    voices[i] = go.AddComponent<AudioSource>();
                    voices[i].playOnAwake = false;
                }
            }
        }

        /// <summary>쓰지 않는 여벌 재생기(Voice)를 지운다. 쓰는 재생기가 연결돼 있을 때만.</summary>
        public bool RemoveSpareVoices() {
            if (voices == null || voices.Length == 0 || voices.Any(v => v == null)) {
                return false;
            }
            bool changed = false;
            for (int i = transform.childCount - 1; i >= 0; i--) {
                var child = transform.GetChild(i);
                var source = child.GetComponent<AudioSource>();
                if (!child.name.StartsWith("Voice ") || voices.Contains(source)) {
                    continue;
                }
                DestroyImmediate(child.gameObject);
                changed = true;
            }
            return changed;
        }

        private AudioClip Pick(string name) {
            var slot = sounds == null ? null : sounds.FirstOrDefault(s => s.name == name && s.clip != null);
            return slot != null ? slot.clip : SoundBank.Load(name);
        }

        private void Awake() {
            PlaceParts();
            if (lowPass == null) {
                lowPass = music.gameObject.AddComponent<AudioLowPassFilter>();
            }
            foreach (var name in SoundBank.Names) {
                clips[name] = Pick(name);
            }
            fieldLoop = fieldMusic != null ? fieldMusic : clips[SoundBank.FieldMusic];
            bossLoop = bossMusic != null ? bossMusic : clips[SoundBank.BossMusic];
            music.loop = true;
            if (playsMusic) {
                SceneMusic.StopAll();
                music.clip = fieldLoop;
                music.Play();
            }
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

        public void Play(string id, float pitch = 1f) {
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
                    v.pitch = pitch;
                    v.PlayOneShot(clip);
                    return;
                }
            }
            voices[0].pitch = pitch;
            voices[0].PlayOneShot(clip);
        }

        private void Update() {
            var g = Game.I;
            if (g == null) {
                return;
            }
            var me = g.Players[0];
            if (me != null) {
                Mood(me.IsDown ? MusicMood.Down : MusicMood.Normal);
            }
            float target = mood == MusicMood.Down ? 600f : 22000f;
            lowPass.cutoffFrequency = Mathf.Lerp(lowPass.cutoffFrequency, target, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            music.volume = Mathf.Lerp(music.volume, (mood == MusicMood.Down ? downVolume : normalVolume) * musicVolume, 0.1f);
            if (mood == MusicMood.Down && me != null && (beatTimer -= Time.unscaledDeltaTime) <= 0f) {
                beatTimer = Mathf.Max(0.45f, 0.4f + me.Downed.BleedLeft * 0.06f);
                Play("beat");
            }
        }
    }
}
