using System;
using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Repository;
using Erth.Domain.Service;
using UnityEngine;

namespace Erth.Fx {
    public enum MusicTrack {
        Field,
        Night,
        Boss,
        Sea,
        Market,
        Festival,
        Ash,
        Cave
    }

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

        [Header("배경음악 (비우면 Resources/Audio 의 music_field · music_boss · music_night)")]
        public AudioClip fieldMusic;
        public AudioClip bossMusic;
        public AudioClip nightMusic;
        [Tooltip("밤 곡만 따로 맞추는 크기 (다른 곡보다 크거나 작게 녹음돼 있어서)")]
        public float nightGain = 0.67f;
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
        private AudioClip pendingTrack;   // 줄인 뒤에 틀 곡
        private float level;              // 페이드 · 곡별 크기를 곱하기 전 배경음 크기
        private float fade = 1f;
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

        public const string InvasionWarning = SoundBank.InvasionWarn;

        private static AudioSource menuVoice;

        /// <summary>이펙트 · 사건 이름이 실제로 부르는 소리 이름.</summary>
        public static string NameOf(string id) => Alias.TryGetValue(id, out var name) ? name : id;

        /// <summary>저장해 둔 음량을 재생기에 적용한다.</summary>
        public void ApplySavedVolumes(ISettingsRepository settings) {
            var saved = settings.Load();
            SetVolumes(saved.Music, saved.Sfx);
            level = normalVolume * musicVolume;
            music.volume = level;
        }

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
            menuVoice.volume = SceneServices.CreateSettings().Load().Sfx;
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
            foreach (var name in SoundBank.PlayableNames) {
                var clip = Pick(name);
                if (clip != null) {   // 파일 전용 소리는 파일이 없으면 빠진다 (무음)
                    clips[name] = clip;
                }
            }
            fieldMusic = fieldMusic != null ? fieldMusic : clips[SoundBank.FieldMusic];
            bossMusic = bossMusic != null ? bossMusic : clips[SoundBank.BossMusic];
            nightMusic = nightMusic != null ? nightMusic : Resources.Load<AudioClip>(SoundBank.Folder + "/" + SoundBank.NightMusic);
            music.loop = true;
            ApplySavedVolumes(SceneServices.CreateSettings());   // Game 이 없는 프롤로그도 설정을 따른다
            if (playsMusic) {
                SceneMusic.StopAll();
                music.clip = fieldMusic;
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

        public const float FadeSeconds = 0.6f;

        /// <summary>보스전 · 침공이 밤보다 먼저다.</summary>
        /// <summary>동굴은 보스 방이어도 잔잔한 동굴 곡(초반 보호). 그다음 보스전 · 침공, 지역 곡, 밤 · 낮 순서.</summary>
        public static MusicTrack TrackFor(bool boss, bool invasion, DayPhase phase, string regionId = null) {
            var region = RegionMusic.TrackOf(regionId);
            if (region == MusicTrack.Cave) {
                return region;
            }
            if (boss || invasion) {
                return MusicTrack.Boss;
            }
            if (region != MusicTrack.Field) {
                return region;
            }
            return phase == DayPhase.Night ? MusicTrack.Night : MusicTrack.Field;
        }

        public void SetTrack(MusicTrack track) {
            if (mood == MusicMood.Over) {
                return;
            }
            var want = track == MusicTrack.Boss ? bossMusic
                : track == MusicTrack.Night && nightMusic != null ? nightMusic
                : clips.TryGetValue(RegionMusic.FileOf(track), out var regional) ? regional
                : fieldMusic;
            pendingTrack = want == music.clip ? null : want;
        }

        /// <summary>곡을 줄였다가 바꿔 다시 키운다. target 은 지금 상황의 배경음 크기.</summary>
        public void TickMusic(float dt, float target) {
            fade = Mathf.MoveTowards(fade, pendingTrack != null ? 0f : 1f, dt / FadeSeconds);
            if (pendingTrack != null && fade <= 0f) {
                music.clip = pendingTrack;
                pendingTrack = null;
                music.Play();
            }
            level = Mathf.Lerp(level, target, 0.1f);
            bool isNight = nightMusic != null && music.clip == nightMusic;
            music.volume = level * fade * (isNight ? nightGain : 1f);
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

        /// <summary>이 이름의 소리가 재생기에 올라 있나.</summary>
        public bool Knows(string id) => !string.IsNullOrEmpty(id) && clips.ContainsKey(NameOf(id));

        public void Play(string id, float pitch = 1f) {
            if (string.IsNullOrEmpty(id)) {
                return;
            }
            string name = NameOf(id);
            if (!clips.TryGetValue(name, out var clip)) {
                return;
            }
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(name, out var t) && now - t < 0.045f) {
                return;
            }
            lastPlayed[name] = now;
            float gain = SoundBank.GainOf(name);
            foreach (var v in voices) {
                if (!v.isPlaying) {
                    v.pitch = pitch;
                    v.PlayOneShot(clip, gain);
                    return;
                }
            }
            voices[0].pitch = pitch;
            voices[0].PlayOneShot(clip, gain);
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
            TickMusic(Time.unscaledDeltaTime, (mood == MusicMood.Down ? downVolume : normalVolume) * musicVolume);
            if (mood == MusicMood.Down && me != null && (beatTimer -= Time.unscaledDeltaTime) <= 0f) {
                beatTimer = Mathf.Max(0.45f, 0.4f + me.Downed.BleedLeft * 0.06f);
                Play("beat");
            }
        }
    }
}
