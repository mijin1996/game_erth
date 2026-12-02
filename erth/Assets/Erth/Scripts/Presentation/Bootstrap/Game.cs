using System.Collections.Generic;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Repository;
using Erth.Domain.Service;
using Erth.Enemies;
using Erth.Fx;
using Erth.Input;
using Erth.Magic;
using Erth.Player;
using Erth.Story;
using Erth.UI;
using Erth.Village;
using Erth.World;
using UnityEngine;

namespace Erth {
    public enum GameMode {
        Solo,
        LocalCoop
    }

    /// <summary>
    /// 퍼사드(Facade): 도메인 서비스와 화면 시스템을 한곳에서 잇는다. GameBootstrap(조립 지점)이 만든다.
    /// 화면 코드는 Game을 통해 Service를 부르고, Service는 Repository 인터페이스만 안다.
    /// </summary>
    public sealed class Game : MonoBehaviour {
        public static Game I { get; private set; }

        // ---------- 설정·저장소 (주입됨) ----------
        public GameConfig Data { get; private set; }
        private ISaveRepository saves;
        private ISettingsRepository settingsRepo;
        private IAchievementRepository achievements;
        public GameSettings Settings { get; private set; } = GameSettings.Default;

        // ---------- 도메인 서비스 ----------
        public Map Map { get; private set; }
        public WalletService Wallet { get; private set; }
        public VillageService Village { get; private set; }
        public StoryService Story { get; private set; }
        public MagicService Magic { get; private set; }
        public readonly PlayerController[] Players = new PlayerController[2];

        public GameMode Mode { get; private set; }
        public string PlayerName { get; set; } = "나";
        public Look PlayerLook { get; set; } = Look.Default;
        public float PlayTime { get; private set; }
        public bool Running { get; private set; }
        public bool Over { get; private set; }
        public bool Won { get; private set; }
        public Font Font { get; private set; }
        public int Kills { get; set; }
        public int Grazes { get; set; }
        public int Combos { get; private set; }
        public IReadOnlyCollection<string> FoundCombos => foundCombos;
        public IReadOnlyList<ElementSpec> LearnedMagic { get; private set; } = new ElementSpec[0];
        public int MagicBonus => Magic.DamageBonus(Village.LevelOf(LibraryId));
        public TouchSource Touch { get; } = new TouchSource();
        public bool SaveExists => saves.Exists;

        // ---------- 화면 시스템 ----------
        public FxSystem Fx { get; private set; }
        public Sfx Sfx { get; private set; }
        public CameraRig Cam { get; private set; }
        public DayNight DayNight { get; private set; }
        public WorldView WorldView { get; private set; }
        public VillageView VillageView { get; private set; }
        public BuildMode Build { get; private set; }
        public EnemySpawner Spawner { get; private set; }
        public StoryDirector Director { get; private set; }
        public DialogueBox Dialogue { get; private set; }
        public Hud Hud { get; private set; }
        public Overlays Overlays { get; private set; }
        public TouchControls TouchControls { get; private set; }
        public ControlsGuide Guide { get; private set; }

        private readonly GameObject[] playerSlots = new GameObject[2];
        private readonly Vector2?[] spawnPoints = new Vector2?[2];
        private readonly List<object> pauseRequests = new List<object>();
        private readonly HashSet<string> foundCombos = new HashSet<string>();
        private readonly HashSet<string> knownElements = new HashSet<string>();
        private float saveTimer;
        private string LibraryId { get; set; } = "";

        public bool Paused => pauseRequests.Count > 0;

        /// <summary>조립 지점에서 의존성을 넣어 준다 (DI: 구체 클래스가 아니라 인터페이스).</summary>
        public void Init(GameConfig config, ISaveRepository saveRepository, ISettingsRepository settingsRepository,
            IAchievementRepository achievementGateway, Font font) {
            I = this;
            Data = config;
            saves = saveRepository;
            settingsRepo = settingsRepository;
            achievements = achievementGateway;
            Font = font;
            Map = new Map(config.World);
            Magic = new MagicService(config);
            foreach (var b in config.Buildings) {
                if (b.Effect == BuildingEffect.Magic) {
                    LibraryId = b.Id;
                }
            }
            Fx = Add<FxSystem>(SceneNames.Fx);
            Sfx = Add<Sfx>(SceneNames.Sound);
            // Main Camera 에 붙은 CameraRig(인스펙터 값)를 쓴다 — 없으면 붙인다
            Cam = Camera.main.GetComponent<CameraRig>();
            if (Cam == null) {
                Cam = Camera.main.gameObject.AddComponent<CameraRig>();
            }
            DayNight = Add<DayNight>(SceneNames.DayNight);
            WorldView = Add<WorldView>(SceneNames.World);
            VillageView = Add<VillageView>(SceneNames.Village);
            Build = Add<BuildMode>(SceneNames.Build);
            Spawner = Add<EnemySpawner>(SceneNames.Enemies);
            Director = Add<StoryDirector>(SceneNames.Story);
            Dialogue = Add<DialogueBox>(SceneNames.Dialogue);
            Hud = Add<Hud>(SceneNames.Hud);
            TouchControls = Add<TouchControls>(SceneNames.Touch);
            Overlays = Add<Overlays>(SceneNames.Menus);
            Guide = Add<ControlsGuide>(SceneNames.Guide);
            ApplySettings(settingsRepo.Load(), false);
        }

        // 씬에 미리 놓인 같은 이름의 자식이 있으면 그 오브젝트에 붙인다 (편집 화면에서 보이고 옮길 수 있게)
        private T Add<T>(string name) where T : Component {
            var existing = transform.Find(name);
            GameObject go;
            if (existing != null) {
                go = existing.gameObject;
            } else {
                go = new GameObject(name);
                go.transform.SetParent(transform, false);
            }
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        /// <summary>씬에 놓인 플레이어 자리. 위치가 새 게임 시작 위치가 된다 (조립 지점이 넣어 줌).</summary>
        public void UsePlayerSlots(Erth.Player.PlayerSlot first, Erth.Player.PlayerSlot second) {
            var slots = new[] { first, second };
            for (int i = 0; i < 2; i++) {
                playerSlots[i] = slots[i] != null ? slots[i].gameObject : null;
                spawnPoints[i] = slots[i] != null ? (Vector2?)slots[i].transform.position : null;
            }
        }

        // ---------- 설정 ----------
        public void ApplySettings(GameSettings s, bool save = true) {
            Settings = s;
            Sfx.SetVolumes(s.Music, s.Sfx);
            if (!Application.isMobilePlatform && Screen.fullScreen != s.Fullscreen) {
                Screen.fullScreen = s.Fullscreen;
            }
            if (save) {
                settingsRepo.Save(s);
            }
        }

        // ---------- 시작 · 저장 ----------
        public void StartNew(GameMode mode) {
            Mode = mode;
            ResetState();
            Story.Restore(new StorySnapshot(StoryStage.Intro, null, 0f, false, false, false, Data.Rules.GrayStart));
            Players[1].SetHidden(mode == GameMode.Solo);
            BeginPlay();
            Director.PlayIntro();
            Save();
        }

        public bool Continue() {
            if (saves.Load() is not Result<SaveState, SaveError>.Success ok) {
                return false;
            }
            var s = ok.Data;
            Mode = GameMode.Solo;
            PlayerName = s.PlayerName;
            PlayerLook = s.Look.Clamped(Data.Look);
            ResetState();
            Wallet.Set("wood", s.Wood);
            Wallet.Set("stone", s.Stone);
            Wallet.Set("gold", s.Gold);
            Village.Restore(s.Buildings);
            Story.Restore(s.Story);
            PlayTime = s.PlayTime;
            Kills = s.Kills;
            Combos = s.Combos;
            foreach (var id in s.FoundCombos) {
                foundCombos.Add(id);
            }
            Players[0].SetMaxHp(Mathf.Max(Data.Player.MaxHp, s.MaxHp0));
            Players[1].SetMaxHp(Mathf.Max(Data.Player.MaxHp, s.MaxHp1));
            Players[1].SetHidden(!s.HaruJoined);
            RefreshMagic(false);
            VillageView.RebuildAll();
            WorldView.RefreshGate();
            Spawner.EnsureBoss();
            BeginPlay();
            return true;
        }

        public void Save() {
            if (Story == null) {
                return;
            }
            var state = new SaveState(PlayerName, PlayerLook, Wallet.Get("wood"), Wallet.Get("stone"), Wallet.Get("gold"),
                Village.Snapshot(), Story.Snapshot(), !Players[1].Hidden, PlayTime, Players[0].MaxHp, Players[1].MaxHp,
                Kills, Combos, new List<string>(foundCombos));
            if (saves.Save(state) is Result<Unit, SaveError>.Failure) {
                Hud.Toast("저장하지 못했어요 — 저장 공간을 확인해 주세요");
            }
        }

        private void ResetState() {
            ClearPause();
            Over = false;
            Won = false;
            PlayTime = 0f;
            Kills = 0;
            Grazes = 0;
            Combos = 0;
            foundCombos.Clear();
            knownElements.Clear();
            Wallet = new WalletService();
            Village = new VillageService(Data);
            Story = new StoryService(Data);
            Village.Built += OnBuilt;
            Story.StageChanged += OnStageChanged;
            Spawner.Clear();
            SpellProjectile.ClearAll();
            ComboField.ClearAll();
            WorldView.Build();
            VillageView.Bind(Village);
            Director.Bind(Story);
            for (int i = 0; i < 2; i++) {
                if (Players[i] == null) {
                    var go = playerSlots[i] != null ? playerSlots[i] : new GameObject(i == 0 ? SceneNames.Player1 : SceneNames.Player2);
                    Players[i] = go.GetComponent<PlayerController>();
                    if (Players[i] == null) {
                        Players[i] = go.AddComponent<PlayerController>();
                    }
                }
            }
            var start = Map.Fire + new Vector2(0f, -20f * Map.Px);
            Players[0].Setup(0, PlayerLook, PlayerName, spawnPoints[0] ?? start + new Vector2(-14f * Map.Px, 0f));
            Players[1].Setup(1, Look.Haru, "하루", spawnPoints[1] ?? start + new Vector2(14f * Map.Px, 0f));
            Players[0].SetHidden(false);
            bool coop = Mode == GameMode.LocalCoop;
            Players[0].UseHuman(KeyScheme.Player1, 0, true, !coop, TouchControls.Enabled ? Touch : null);
            if (coop) {
                Players[1].UseHuman(KeyScheme.Player2, 1, false, false, null);
            } else {
                Players[1].UseAi(Players[0]);
            }
            RefreshMagic(false);
        }

        private void BeginPlay() {
            Running = true;
            Overlays.HideAll();
            Hud.Show(true);
            TouchControls.Show(true);
            Cam.SnapTo(Players[0].transform.position);
        }

        private void OnBuilt(PlacedBuilding b, bool upgraded) {
            var spec = Data.FindBuilding(b.Id);
            if (spec.Effect == BuildingEffect.MaxHp) {
                foreach (var p in Players) {
                    p.SetMaxHp(p.MaxHp + Mathf.RoundToInt(spec.Value), true);
                }
            }
            if (spec.Effect == BuildingEffect.Magic) {
                RefreshMagic(false);
            }
            if (Village.GateOpen) {
                Achieve(AchievementIds.GateOpen);
                WorldView.RefreshGate();
                Spawner.EnsureBoss();
            }
            Save();
        }

        // ---------- 업적 ----------
        public void Achieve(string id) {
            achievements.Unlock(id);
        }

        private void OnStageChanged(StoryStage stage) {
            if (stage == StoryStage.FindForest) {
                Achieve(AchievementIds.FirstFlower);
            } else if (stage == StoryStage.Book) {
                Achieve(AchievementIds.MeetHaru);
            }
        }

        // ---------- 마법 ----------
        /// <summary>배운 속성·최대 마나를 다시 계산. announce면 새로 배운 마법을 연출한다.</summary>
        private void RefreshMagic(bool announce) {
            LearnedMagic = Magic.Learned(Story);
            int max = Magic.MaxMana(LearnedMagic.Count, Village.LevelOf(LibraryId));
            foreach (var e in LearnedMagic) {
                if (knownElements.Add(e.Id) && announce) {
                    foreach (var p in Players) {
                        p.Caster.Mana.SetMax(max, true);
                    }
                    Players[0].Caster.Select(e.Id);
                    Director.AnnounceMagic(e);
                    Achieve(AchievementIds.FirstMagic);
                }
            }
            foreach (var p in Players) {
                p.Caster.Mana.SetMax(max, !announce);
                p.Caster.EnsureElement(LearnedMagic);
            }
        }

        public void OnComboTriggered(ComboSpec combo) {
            Combos++;
            Achieve(AchievementIds.FirstCombo);
            if (foundCombos.Add(combo.Id)) {
                if (foundCombos.Count >= Data.Magic.Combos.Count) {
                    Achieve(AchievementIds.AllCombos);
                }
                Hud.Toast($"새 조합 발견! 「{combo.Name}」 — 일시정지 → 마법 도감에서 볼 수 있어요");
            }
        }

        // ---------- 일시정지 (대화·메뉴·게임오버가 각자 요청) ----------
        public void RequestPause(object who) {
            if (!pauseRequests.Contains(who)) {
                pauseRequests.Add(who);
            }
            Time.timeScale = 0f;
        }

        public void ReleasePause(object who) {
            pauseRequests.Remove(who);
            if (pauseRequests.Count == 0) {
                Time.timeScale = 1f;
            }
        }

        private void ClearPause() {
            pauseRequests.Clear();
            Time.timeScale = 1f;
        }

        // ---------- 루프 ----------
        private void Update() {
            if (!Running || Paused || Over) {
                return;
            }
            PlayTime += Time.deltaTime;
            Story.Tick(Director, Time.deltaTime);
            if (Magic.Learned(Story).Count != LearnedMagic.Count) {
                RefreshMagic(true);
            }
            Sfx.SetTrack(BossFight());
            if (Players[0].IsDown && Players[1].IsDown) {
                GameOver();
            }
            if ((saveTimer += Time.deltaTime) > 30f) {
                saveTimer = 0f;
                Save();
            }
        }

        /// <summary>모바일에서 홈 버튼 등으로 앱이 뒤로 가면 바로 저장한다.</summary>
        private void OnApplicationPause(bool paused) {
            if (paused && Running && !Over) {
                Save();
            }
        }

        private void OnApplicationQuit() {
            if (Running && !Over) {
                Save();
            }
        }

        /// <summary>수호자가 살아 있고 누군가 바위문 너머(BossX)에 있으면 보스 음악.</summary>
        private bool BossFight() {
            if (!Enemy.All.Exists(e => e != null && e.IsBoss)) {
                return false;
            }
            foreach (var p in ActivePlayers()) {
                if (p.Position.x >= Data.World.BossX) {
                    return true;
                }
            }
            return false;
        }

        public PlayerController Partner(PlayerController p) {
            return Players[p.Index == 0 ? 1 : 0];
        }

        public IEnumerable<PlayerController> ActivePlayers() {
            foreach (var p in Players) {
                if (p != null && !p.Hidden && !p.IsDown) {
                    yield return p;
                }
            }
        }

        public PlayerController NearestActive(Vector2 pos) {
            PlayerController best = null;
            float bd = float.MaxValue;
            foreach (var p in ActivePlayers()) {
                float d = Vector2.Distance(p.Position, pos);
                if (d < bd) {
                    bd = d;
                    best = p;
                }
            }
            return best;
        }

        private void GameOver() {
            Over = true;
            Sfx.Mood(MusicMood.Over);
            Overlays.ShowGameOver();
            RequestPause(this);
        }

        public void RetryFromVillage() {
            Wallet.Set("gold", Mathf.FloorToInt(Wallet.Get("gold") * Data.Rules.WipeGoldKeep));
            foreach (var p in Players) {
                p.RespawnAtVillage(false);
            }
            Spawner.ClearNearVillage();
            Over = false;
            ReleasePause(this);
            Sfx.Mood(MusicMood.Normal);
        }

        /// <summary>저장하고 타이틀 씬으로.</summary>
        public void ReturnToTitle() {
            if (Running && !Over) {
                Save();
            }
            Running = false;
            Over = false;
            ClearPause();
            Build.Close();
            Spawner.Clear();
            SpellProjectile.ClearAll();
            ComboField.ClearAll();
            Hud.Show(false);
            TouchControls.Show(false);
            Sfx.SetTrack(false);
            Sfx.Mood(MusicMood.Normal);
            SceneFlow.ToTitle();
        }

        // 씬이 바뀌면 이 Game 은 사라지므로, 다음 플레이 씬의 Game 이 I 를 새로 잡게 비운다
        private void OnDestroy() {
            if (I == this) {
                I = null;
                Time.timeScale = 1f;
            }
        }

        public void ChapterClear() {
            Won = true;
            Achieve(AchievementIds.BookOne);
            Save();
            Overlays.ShowChapterClear();
        }
    }
}
