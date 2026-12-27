using System;
using System.Collections.Generic;
using UnityEngine;

namespace Erth.Fx {
    /// <summary>
    /// 모든 효과음·배경음의 단일 창구. 순서: Resources/Audio/{name}.wav → 코드 합성(웹 미리보기와 같은 소리 설계).
    /// WAV를 바꾸면 그 파일이 쓰이고, 파일이 없을 때만 코드가 합성한다.
    /// </summary>
    public static class SoundBank {
        public const string Folder = "Audio";
        public const int Rate = 22050;
        public const string FieldMusic = "music_field";
        public const string BossMusic = "music_boss";
        public const string NightMusic = "music_night";
        public const string MenuMusic = "music_menu";   // 타이틀 · 캐릭터 만들기 (잔잔한 기타풍)
        public const string InvasionWarn = "invasionWarn";
        public const string InvasionWon = "invasionWon";
        public const string InvasionLost = "invasionLost";
        public const string Shutter = "shutter";
        public const string Plant = "plant";
        public const string Water = "water";
        public const string Harvest = "harvest";
        public const string FishCast = "fishCast";
        public const string FishCatch = "fishCatch";
        public const string FishMiss = "fishMiss";
        public const string Cook = "cook";
        public const string Eat = "eat";
        public const string Sleep = "sleep";
        public const string Morning = "morning";
        public const string Damage = "damage";
        public const string Repair = "repair";
        public const string Upgrade = "upgrade";
        public const string Place = "place";
        public const string Reward = "reward";
        public const string TalkHaru = "talk_haru";
        public const string TalkGrandma = "talk_grandma";
        public const string TalkBori = "talk_bori";
        public const string TalkFire = "talk_fire";
        public const string TalkBoss = "talk_boss";
        public const string TalkNarration = "talk_narr";
        // 2~4권 · 마지막 장: 레시피 없이 파일(Resources/Audio)만 있는 소리
        public const string TalkSu = "talk_su";
        public const string TalkDori = "talk_dori";
        public const string TalkScale = "talk_scale";
        public const string TalkTurtle = "talk_turtle";
        public const string TalkPipi = "talk_pipi";
        public const string TalkClown = "talk_clown";
        public const string TalkKing = "talk_king";
        public const string TideWave = "wave";
        public const string Boat = "boat";
        public const string ThunderWarn = "thunder_warn";
        public const string ChargeWarn = "charge_warn";
        public const string Firework = "firework";
        public const string ClownLaugh = "clown_laugh";
        public const string Cannon = "cannon";
        public const string EmberGlow = "ember";
        // 틈새 동굴 전용 효과음 · 지역 배경음 (Tools/synth_region_audio.py 로 합성)
        public const string CaveDoor = "cave_door";
        public const string CaveSpike = "cave_spike";
        public const string CaveChest = "cave_chest";
        public const string CaveSpring = "cave_spring";
        public const string CaveBoss = "cave_boss";
        public const string SeaMusic = "music_sea";
        public const string MarketMusic = "music_market";
        public const string FestivalMusic = "music_festival";
        public const string AshMusic = "music_ash";
        public const string CaveMusic = "music_cave";

        /// <summary>레시피 없이 파일만 있는 소리 (파일이 없으면 무음).</summary>
        public static readonly string[] FileOnlyNames = {
            TalkSu, TalkDori, TalkScale, TalkTurtle, TalkPipi, TalkClown, TalkKing,
            TideWave, Boat, ThunderWarn, ChargeWarn, Firework, ClownLaugh, Cannon, EmberGlow,
            CaveDoor, CaveSpike, CaveChest, CaveSpring, CaveBoss,
            SeaMusic, MarketMusic, FestivalMusic, AshMusic, CaveMusic
        };

        // 파일이 다른 소리보다 튀는 것은 재생할 때 -3dB 로 줄인다
        private const float LoudSoundGain = 0.708f;
        private static readonly Dictionary<string, float> Gains = new Dictionary<string, float> {
            { ChargeWarn, LoudSoundGain }, { Firework, LoudSoundGain }, { Cannon, LoudSoundGain }
        };

        private static readonly Dictionary<string, Func<AudioClip>> Recipes = BuildRecipes();

        /// <summary>합성 레시피가 있는 소리 이름 (굽기 · 씬 칸 채우기가 쓴다).</summary>
        public static IReadOnlyCollection<string> Names => Recipes.Keys;

        /// <summary>재생기가 아는 모든 소리: 레시피 + 파일만 있는 소리.</summary>
        public static IEnumerable<string> PlayableNames => System.Linq.Enumerable.Concat(Recipes.Keys, FileOnlyNames);

        /// <summary>소리별 재생 크기 배율 (기본 1).</summary>
        public static float GainOf(string name) => Gains.TryGetValue(name, out var g) ? g : 1f;

        /// <summary>파일이 있으면 파일, 없으면 합성. 레시피 없는 파일 전용 이름은 파일만. 모르는 이름은 null.</summary>
        public static AudioClip Load(string name) {
            if (!Recipes.ContainsKey(name)) {
                return System.Array.IndexOf(FileOnlyNames, name) >= 0 ? Resources.Load<AudioClip>(Folder + "/" + name) : null;
            }
            var file = Resources.Load<AudioClip>(Folder + "/" + name);
            return file != null ? file : Synthesize(name);
        }

        /// <summary>파일을 무시하고 코드로 합성한다 (WAV 굽기용). 모르는 이름은 null.</summary>
        public static AudioClip Synthesize(string name) {
            return Recipes.TryGetValue(name, out var make) ? make() : null;
        }

        // ---------- 합성 ----------
        private sealed class Synth {
            public readonly float[] Buf;

            public Synth(float seconds) {
                Buf = new float[Mathf.CeilToInt(seconds * Rate)];
            }

            public void Tone(char wave, float f0, float f1, float dur, float vol, float delay = 0f) {
                int start = Mathf.FloorToInt(delay * Rate);
                int n = Mathf.FloorToInt(dur * Rate);
                double phase = 0;
                for (int i = 0; i < n && start + i < Buf.Length; i++) {
                    float k = i / (float)n;
                    float f = f0 * Mathf.Pow(f1 / f0, k);
                    phase += f / Rate;
                    float x = (float)(phase - System.Math.Floor(phase));
                    float s = wave == 's' ? Mathf.Sin(x * Mathf.PI * 2f)
                        : wave == 'q' ? (x < 0.5f ? 1f : -1f)
                        : wave == 'w' ? x * 2f - 1f
                        : 1f - 4f * Mathf.Abs(x - 0.5f);
                    float env = Mathf.Exp(-5f * k) * Mathf.Min(1f, i / 60f);
                    Buf[start + i] += s * vol * env;
                }
            }

            public void Noise(float dur, float vol, float cut0, float cut1, bool high, float delay = 0f) {
                int start = Mathf.FloorToInt(delay * Rate);
                int n = Mathf.FloorToInt(dur * Rate);
                float lp = 0f;
                var rnd = new System.Random(start + n);
                for (int i = 0; i < n && start + i < Buf.Length; i++) {
                    float k = i / (float)n;
                    float cut = Mathf.Lerp(cut0, cut1, k);
                    float a = 1f - Mathf.Exp(-2f * Mathf.PI * cut / Rate);
                    float w = (float)(rnd.NextDouble() * 2.0 - 1.0);
                    lp += a * (w - lp);
                    float s = high ? w - lp : lp;
                    Buf[start + i] += s * vol * Mathf.Exp(-5f * k);
                }
            }

            public AudioClip ToClip(string name) {
                var clip = AudioClip.Create(name, Buf.Length, 1, Rate, false);
                clip.SetData(Buf, 0);
                return clip;
            }
        }

        private static Dictionary<string, Func<AudioClip>> BuildRecipes() {
            var recipes = new Dictionary<string, Func<AudioClip>>();
            void Add(string name, float seconds, Action<Synth> build) {
                recipes[name] = () => {
                    var s = new Synth(seconds);
                    build(s);
                    return s.ToClip(name);
                };
            }

            Add("step", 0.06f, s => s.Noise(0.04f, 0.7f, 1100f, 400f, false));
            Add("swing", 0.16f, s => { s.Noise(0.13f, 0.5f, 3200f, 700f, false); s.Tone('t', 520f, 260f, 0.08f, 0.1f); });
            Add("smash", 0.45f, s => { s.Noise(0.35f, 0.4f, 900f, 80f, false); s.Tone('s', 120f, 35f, 0.3f, 0.35f); });
            Add("bow", 0.12f, s => { s.Tone('t', 900f, 1400f, 0.07f, 0.25f); s.Noise(0.08f, 0.2f, 4000f, 2000f, true); });
            Add("hit", 0.12f, s => { s.Tone('q', 220f, 70f, 0.09f, 0.25f); s.Noise(0.06f, 0.35f, 2000f, 800f, false); });
            Add("chop", 0.1f, s => { s.Tone('q', 330f, 160f, 0.06f, 0.2f); s.Noise(0.05f, 0.3f, 1200f, 600f, false); });
            Add("break", 0.3f, s => { s.Noise(0.25f, 0.6f, 2000f, 200f, false); s.Tone('q', 180f, 60f, 0.15f, 0.2f); });
            Add("kill", 0.35f, s => { s.Noise(0.3f, 0.6f, 2500f, 150f, false); s.Tone('q', 600f, 90f, 0.25f, 0.2f); });
            Add("alert", 0.18f, s => { s.Tone('q', 880f, 880f, 0.06f, 0.2f); s.Tone('q', 1320f, 1320f, 0.08f, 0.2f, 0.07f); });
            Add("spawn", 0.4f, s => {
                // 높은 음 세 개가 빠르게 반짝이며 사라진다
                s.Tone('s', 1320f, 1346f, 0.12f, 0.16f);
                s.Tone('s', 1760f, 1795f, 0.12f, 0.16f, 0.05f);
                s.Tone('s', 2350f, 2397f, 0.12f, 0.16f, 0.1f);
            });
            Add("charge", 0.5f, s => { s.Tone('s', 220f, 950f, 0.48f, 0.18f); s.Tone('t', 330f, 1400f, 0.48f, 0.08f); });
            Add("shoot", 0.1f, s => s.Tone('q', 700f, 260f, 0.08f, 0.15f));
            Add("boom", 0.5f, s => { s.Noise(0.45f, 0.4f, 1600f, 60f, false); s.Tone('s', 140f, 30f, 0.4f, 0.35f); });
            Add("poof", 0.1f, s => s.Noise(0.08f, 0.1f, 3000f, 1500f, true));
            Add("graze", 0.18f, s => { s.Tone('t', 1760f, 2350f, 0.07f, 0.2f); s.Tone('s', 2637f, 2637f, 0.1f, 0.1f, 0.05f); });
            Add("coin", 0.2f, s => { s.Tone('q', 988f, 988f, 0.05f, 0.12f); s.Tone('q', 1319f, 1319f, 0.12f, 0.12f, 0.05f); });
            Add("pick", 0.1f, s => s.Tone('t', 520f, 780f, 0.07f, 0.2f));
            Add("build", 0.45f, s => {
                float[] notes = { 523f, 659f, 784f, 1047f };
                for (int i = 0; i < notes.Length; i++) {
                    s.Tone('q', notes[i], notes[i], 0.09f, 0.14f, i * 0.07f);
                }
                s.Noise(0.3f, 0.25f, 800f, 200f, false);
            });
            Add("equip", 0.3f, s => { s.Tone('w', 300f, 1200f, 0.15f, 0.1f); s.Tone('t', 1319f, 1319f, 0.08f, 0.12f, 0.12f); s.Tone('t', 1760f, 1760f, 0.08f, 0.12f, 0.18f); });
            Add("jump", 0.14f, s => s.Tone('q', 280f, 620f, 0.12f, 0.14f));
            Add("land", 0.09f, s => s.Noise(0.07f, 0.3f, 700f, 200f, false));
            Add("roll", 0.18f, s => s.Noise(0.16f, 0.3f, 1500f, 400f, false));
            Add("hurt", 0.22f, s => s.Tone('w', 420f, 90f, 0.2f, 0.25f));
            Add("down", 0.55f, s => {
                float[] notes = { 392f, 330f, 262f, 196f };
                for (int i = 0; i < notes.Length; i++) {
                    s.Tone('t', notes[i], notes[i], 0.12f, 0.2f, i * 0.1f);
                }
            });
            Add("revive", 0.45f, s => {
                float[] notes = { 392f, 523f, 659f, 784f, 1047f };
                for (int i = 0; i < notes.Length; i++) {
                    s.Tone('t', notes[i], notes[i], 0.1f, 0.16f, i * 0.06f);
                }
            });
            Add("respawn", 0.45f, s => {
                float[] notes = { 262f, 330f, 392f, 523f };
                for (int i = 0; i < notes.Length; i++) {
                    s.Tone('t', notes[i], notes[i], 0.12f, 0.16f, i * 0.08f);
                }
                s.Noise(0.4f, 0.15f, 2000f, 6000f, true);
            });
            Add("roar", 0.85f, s => { s.Tone('w', 90f, 55f, 0.8f, 0.4f); s.Noise(0.8f, 0.3f, 500f, 100f, false); });
            Add("win", 0.9f, s => {
                float[] notes = { 523f, 659f, 784f, 1047f, 784f, 1047f };
                for (int i = 0; i < notes.Length; i++) {
                    s.Tone('q', notes[i], notes[i], 0.14f, 0.14f, i * 0.12f);
                }
            });
            Add("tower", 0.08f, s => s.Tone('t', 1200f, 700f, 0.06f, 0.12f));
            Add("beat", 0.32f, s => { s.Tone('s', 70f, 45f, 0.12f, 0.8f); s.Tone('s', 62f, 40f, 0.12f, 0.6f, 0.16f); });
            Add("gameover", 2.9f, s => {
                float[] notes = { 392f, 370f, 349f, 330f, 262f };
                for (int i = 0; i < notes.Length; i++) {
                    s.Tone('t', notes[i], notes[i] * 0.98f, i == 4 ? 0.9f : 0.28f, 0.22f, i * 0.3f);
                }
                s.Tone('s', 98f, 49f, 1.6f, 0.35f, 1.2f);
            });
            // 침공: 낮은 뿔피리 두 번 / 올라가는 팡파르 / 내려앉는 가락
            Add(InvasionWarn, 1.1f, s => {
                for (int i = 0; i < 2; i++) {
                    s.Tone('w', 196f, 185f, 0.45f, 0.35f, i * 0.5f);
                    s.Tone('q', 98f, 92f, 0.45f, 0.12f, i * 0.5f);
                }
            });
            Add(InvasionWon, 1.3f, s => {
                float[] notes = { 392f, 523f, 659f, 784f };
                for (int i = 0; i < notes.Length; i++) {
                    s.Tone('q', notes[i], notes[i], i == 3 ? 0.8f : 0.16f, 0.16f, i * 0.14f);
                }
                s.Tone('t', 262f, 262f, 0.8f, 0.2f, 0.42f);
            });
            Add(InvasionLost, 1.5f, s => {
                float[] notes = { 392f, 311f, 262f, 196f };
                for (int i = 0; i < notes.Length; i++) {
                    s.Tone('t', notes[i], notes[i] * 0.97f, i == 3 ? 0.8f : 0.24f, 0.32f, i * 0.22f);
                }
            });
            // 생활: 밭 · 낚시 · 부엌 · 하루 · 건물
            Add(Shutter, 0.16f, s => { s.Noise(0.03f, 0.55f, 6000f, 3000f, true); s.Noise(0.05f, 0.45f, 3000f, 900f, false, 0.08f); });
            Add(Plant, 0.18f, s => { s.Noise(0.08f, 0.5f, 900f, 250f, false); s.Tone('s', 180f, 110f, 0.1f, 0.3f, 0.05f); });
            Add(Water, 0.35f, s => {
                s.Noise(0.3f, 0.3f, 2500f, 4500f, true);
                for (int i = 0; i < 3; i++) {
                    s.Tone('s', 900f + i * 140f, 500f, 0.07f, 0.16f, i * 0.08f);
                }
            });
            Add(Harvest, 0.28f, s => {
                s.Noise(0.06f, 0.35f, 3000f, 1200f, false);
                s.Tone('t', 523f, 523f, 0.08f, 0.24f, 0.05f);
                s.Tone('t', 784f, 784f, 0.14f, 0.24f, 0.12f);
            });
            Add(FishCast, 0.4f, s => { s.Noise(0.2f, 0.3f, 1200f, 4000f, true); s.Tone('s', 420f, 160f, 0.1f, 0.3f, 0.24f); });
            Add(FishCatch, 0.45f, s => {
                s.Noise(0.2f, 0.45f, 2500f, 500f, false);
                s.Tone('q', 659f, 659f, 0.08f, 0.13f, 0.1f);
                s.Tone('q', 988f, 988f, 0.2f, 0.13f, 0.2f);
            });
            Add(FishMiss, 0.3f, s => { s.Tone('t', 392f, 370f, 0.12f, 0.22f); s.Tone('t', 262f, 240f, 0.16f, 0.22f, 0.12f); });
            Add(Cook, 0.6f, s => {
                s.Noise(0.35f, 0.25f, 3000f, 5000f, true);
                s.Tone('s', 1047f, 1047f, 0.12f, 0.25f, 0.3f);
                s.Tone('s', 1319f, 1319f, 0.18f, 0.25f, 0.4f);
            });
            Add(Eat, 0.3f, s => {
                for (int i = 0; i < 3; i++) {
                    s.Noise(0.05f, 0.55f, 1400f, 500f, false, i * 0.1f);
                }
            });
            Add(Sleep, 0.9f, s => {
                float[] notes = { 523f, 392f, 330f };
                for (int i = 0; i < notes.Length; i++) {
                    s.Tone('s', notes[i], notes[i], 0.4f, 0.24f, i * 0.22f);
                }
            });
            Add(Morning, 1f, s => {
                float[] notes = { 659f, 784f, 1047f };
                for (int i = 0; i < notes.Length; i++) {
                    s.Tone('t', notes[i], notes[i], 0.2f, 0.22f, 0.35f + i * 0.13f);   // 정산 창이 뜬 뒤에
                }
            });
            // 파손은 침공 실패음과 겹치지 않게 늦게 난다
            Add(Damage, 1.1f, s => { s.Noise(0.4f, 0.45f, 1200f, 90f, false, 0.6f); s.Tone('q', 120f, 50f, 0.3f, 0.16f, 0.6f); });
            Add(Repair, 0.45f, s => {
                for (int i = 0; i < 3; i++) {
                    s.Noise(0.03f, 0.35f, 2500f, 1200f, false, i * 0.12f);
                    s.Tone('q', 440f + i * 110f, 440f + i * 110f, 0.06f, 0.15f, i * 0.12f);
                }
            });
            Add(Upgrade, 0.8f, s => {
                float[] notes = { 784f, 988f, 1175f, 1568f };
                for (int i = 0; i < notes.Length; i++) {
                    s.Tone('s', notes[i], notes[i], 0.16f, 0.24f, 0.3f + i * 0.08f);   // 건설 소리 뒤에 얹힌다
                }
            });
            Add(Place, 0.16f, s => { s.Tone('s', 200f, 90f, 0.12f, 0.35f); s.Noise(0.05f, 0.3f, 900f, 400f, false); });
            Add(Reward, 0.4f, s => {
                float[] notes = { 784f, 988f, 1319f };
                for (int i = 0; i < notes.Length; i++) {
                    s.Tone('t', notes[i], notes[i], 0.14f, 0.25f, i * 0.08f);
                }
            });
            // 마법
            Add("fireball", 0.25f, s => { s.Noise(0.22f, 0.4f, 1800f, 300f, false); s.Tone('w', 220f, 90f, 0.2f, 0.1f); });
            Add("windcut", 0.22f, s => { s.Noise(0.2f, 0.4f, 2500f, 6500f, true); s.Tone('t', 900f, 1800f, 0.12f, 0.08f); });
            Add("frost", 0.2f, s => { s.Tone('t', 1800f, 2700f, 0.1f, 0.14f); s.Tone('s', 2637f, 3520f, 0.14f, 0.08f, 0.04f); s.Noise(0.12f, 0.18f, 6000f, 8000f, true); });
            Add("spark", 0.08f, s => { s.Tone('q', 1400f, 600f, 0.05f, 0.08f); s.Noise(0.05f, 0.14f, 5000f, 3000f, true); });
            Add("thunder", 0.6f, s => { s.Noise(0.55f, 0.45f, 3200f, 90f, false); s.Tone('q', 110f, 40f, 0.3f, 0.17f); s.Tone('w', 1800f, 200f, 0.08f, 0.068f); });
            Add("fireboom", 0.32f, s => { s.Noise(0.3f, 0.42f, 1500f, 80f, false); s.Tone('s', 170f, 40f, 0.25f, 0.35f); });
            Add("combo", 0.55f, s => {
                float[] notes = { 523f, 784f, 1047f, 1568f };
                for (int i = 0; i < notes.Length; i++) {
                    s.Tone('w', notes[i], notes[i] * 1.01f, 0.16f, 0.09f, i * 0.03f);
                }
                s.Noise(0.5f, 0.7f, 2400f, 70f, false);
                s.Tone('s', 130f, 35f, 0.5f, 0.6f);
            });
            Add("learn", 1.2f, s => {
                float[] notes = { 523f, 659f, 784f, 1047f, 1319f, 1568f };
                for (int i = 0; i < notes.Length; i++) {
                    s.Tone('t', notes[i], notes[i], 0.2f, 0.14f, i * 0.08f);
                }
                s.Tone('s', 262f, 262f, 1f, 0.16f, 0.1f);
                s.Noise(0.6f, 0.16f, 3000f, 8000f, true);
            });
            Add("nomana", 0.1f, s => s.Tone('q', 220f, 150f, 0.09f, 0.1f));
            Add("pause", 0.15f, s => { s.Tone('q', 660f, 660f, 0.05f, 0.1f); s.Tone('q', 990f, 990f, 0.07f, 0.1f, 0.06f); });
            Add("talk", 0.04f, s => s.Tone('q', 600f, 520f, 0.03f, 0.05f));
            // 대사 글자 소리: 말하는 사람마다 높이 · 음색이 다르다
            Add(TalkHaru, 0.05f, s => s.Tone('q', 520f, 500f, 0.045f, 0.2f));
            Add(TalkGrandma, 0.08f, s => s.Tone('t', 300f, 290f, 0.07f, 0.25f));
            Add(TalkBori, 0.04f, s => s.Tone('q', 760f, 720f, 0.03f, 0.23f));
            Add(TalkFire, 0.06f, s => s.Noise(0.05f, 0.8f, 6000f, 3000f, true));
            Add(TalkBoss, 0.1f, s => s.Tone('w', 110f, 100f, 0.09f, 0.22f));
            Add(TalkNarration, 0.07f, s => s.Tone('s', 240f, 230f, 0.06f, 0.22f));
            Add("page", 1f, s => {
                float[] notes = { 523f, 659f, 784f, 1047f, 1319f };
                for (int i = 0; i < notes.Length; i++) {
                    s.Tone('t', notes[i], notes[i], 0.18f, 0.16f, i * 0.09f);
                }
                s.Tone('s', 262f, 262f, 0.8f, 0.18f, 0.1f);
            });
            recipes[FieldMusic] = () => RenderSong(Songs.Field, FieldMusic);
            recipes[BossMusic] = () => RenderSong(Songs.Boss, BossMusic);
            return recipes;
        }

        // ---------- 배경음 (웹과 같은 악보를 한 바퀴 렌더링해 반복) ----------
        private static float Midi(int m) {
            return 440f * Mathf.Pow(2f, (m - 69) / 12f);
        }

        private static AudioClip RenderSong(Songs.Song song, string name) {
            float st = 60f / song.Bpm / 4f;
            float loop = st * 64f;
            var s = new Synth(loop + 1f);
            for (int i = 0; i < 64; i++) {
                int bar = i / 16, b = i % 16;
                float t = i * st;
                int root = song.Roots[bar];
                bool bassHit = song.Boss ? b % 2 == 0 : b % 4 == 0;
                if (bassHit) {
                    s.Tone('t', Midi(root + (b % 8 == 4 ? 12 : 0)), Midi(root), st * 1.8f, 0.5f, t);
                }
                int chord = song.Chords[bar][b % 3] + 12;
                s.Tone('q', Midi(chord), Midi(chord), st * 0.7f, 0.035f, t);
                int mel = song.Melody[i];
                if (mel > 0) {
                    s.Tone('q', Midi(mel), Midi(mel), st * 1.6f, 0.07f, t);
                }
                if (b % 2 == 1) {
                    s.Noise(0.03f, 0.05f, 7000f, 6000f, true, t);
                }
                if (song.Boss && b % 4 == 0) {
                    s.Tone('s', 150f, 40f, 0.12f, 0.5f, t);
                }
                if (song.Boss && (b == 4 || b == 12)) {
                    s.Noise(0.12f, 0.25f, 1800f, 900f, false, t);
                }
            }
            int loopSamples = Mathf.FloorToInt(loop * Rate);
            var outBuf = new float[loopSamples];
            for (int i = 0; i < s.Buf.Length; i++) {
                outBuf[i % loopSamples] += s.Buf[i];
            }
            var clip = AudioClip.Create(name, loopSamples, 1, Rate, false);
            clip.SetData(outBuf, 0);
            return clip;
        }
    }

    public static class Songs {
        public sealed class Song {
            public float Bpm;
            public bool Boss;
            public int[] Roots;
            public int[][] Chords;
            public int[] Melody;
        }

        public static readonly Song Field = new Song {
            Bpm = 112f,
            Roots = new[] { 48, 43, 45, 41 },
            Chords = new[] { new[] { 60, 64, 67 }, new[] { 55, 59, 62 }, new[] { 57, 60, 64 }, new[] { 53, 57, 60 } },
            Melody = new[] {
                72, 0, 76, 0, 79, 0, 76, 0, 77, 76, 74, 0, 72, 0, 0, 0,
                71, 0, 74, 0, 79, 0, 74, 0, 76, 74, 72, 0, 71, 0, 0, 0,
                69, 0, 72, 0, 76, 0, 72, 0, 74, 72, 71, 0, 69, 0, 72, 0,
                65, 0, 69, 0, 72, 0, 77, 0, 76, 0, 74, 0, 72, 0, 0, 0
            }
        };

        public static readonly Song Boss = new Song {
            Bpm = 150f,
            Boss = true,
            Roots = new[] { 45, 41, 43, 40 },
            Chords = new[] { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 55, 59, 62 }, new[] { 52, 56, 59 } },
            Melody = new[] {
                69, 0, 72, 69, 76, 0, 74, 72, 69, 0, 72, 0, 74, 0, 76, 0,
                77, 0, 76, 74, 72, 0, 69, 0, 72, 0, 74, 0, 72, 0, 69, 0,
                67, 0, 71, 74, 79, 0, 77, 76, 74, 0, 72, 0, 71, 0, 74, 0,
                76, 0, 75, 0, 76, 0, 79, 0, 76, 75, 76, 0, 71, 0, 68, 0
            }
        };
    }
}
