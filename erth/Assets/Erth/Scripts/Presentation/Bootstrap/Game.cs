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
    public sealed partial class Game : MonoBehaviour {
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

        /// <summary>같은 기기 둘이서 플레이 (명세 local-coop): 하루를 AI 대신 두 번째 사람이 맡는다.</summary>
        public static readonly bool LocalCoopEnabled = true;

        public GameMode Mode { get; private set; }
        public string PlayerName { get; set; } = "나";
        public Look PlayerLook { get; set; } = Look.Default;
        /// <summary>옷장에서 산(가진) 외모. 새 게임은 기본만, 불러오면 저장된 것.</summary>
        public OwnedLooks Owned { get; private set; } = OwnedLooks.Default;
        public WardrobeScreen Wardrobe { get; private set; }
        public float PlayTime { get; private set; }
        public bool Running { get; private set; }
        public bool Won { get; private set; }
        public Font Font { get; private set; }
        public int Kills { get; set; }
        public int Grazes { get; set; }
        public int Combos { get; private set; }
        public IReadOnlyCollection<string> FoundCombos => foundCombos;
        public IReadOnlyList<ElementSpec> LearnedMagic { get; private set; } = new ElementSpec[0];
        public int MagicBonus => Magic.DamageBonus(Village.PowerOf(LibraryId));
        public TouchSource Touch { get; } = new TouchSource();
        public bool SaveExists => saves.Exists;

        // ---------- 화면 시스템 ----------
        public FxSystem Fx { get; private set; }
        public Sfx Sfx { get; private set; }
        public CameraRig Cam { get; private set; }
        public DayNight DayNight { get; private set; }
        public DepthLook DepthLook { get; private set; }
        public WorldView WorldView { get; private set; }
        public RegionView RegionView { get; private set; }
        public VillageView VillageView { get; private set; }
        public BuildMode Build { get; private set; }
        public EnemySpawner Spawner { get; private set; }
        public StoryDirector Director { get; private set; }
        public DialogueBox Dialogue { get; private set; }
        public Hud Hud { get; private set; }
        public Overlays Overlays { get; private set; }
        public TouchControls TouchControls { get; private set; }
        public ControlsGuide Guide { get; private set; }
        public FirstMinutesHud FirstMinutes { get; private set; }

        private readonly GameObject[] playerSlots = new GameObject[2];
        private readonly Vector2?[] spawnPoints = new Vector2?[2];
        private readonly PauseRequests pauseRequests = new PauseRequests();
        private float timeStuckSeconds;
        private readonly HashSet<string> foundCombos = new HashSet<string>();
        private readonly HashSet<string> knownElements = new HashSet<string>();
        private float saveTimer;
        private int lastGold;
        private DayTally today = DayTally.Empty;
        private string LibraryId { get; set; } = "";

        public bool Paused => pauseRequests.Any;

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
            DepthLook = Add<DepthLook>(SceneNames.DepthLook);   // 씬에 있으면 그 값 그대로, 없을 때만 만든다
            DepthLook.SetEnabled(Settings.DepthEffects);
            WorldView = Add<WorldView>(SceneNames.World);
            RegionView = Add<RegionView>(SceneNames.Regions);
            VillageView = Add<VillageView>(SceneNames.Village);
            Build = Add<BuildMode>(SceneNames.Build);
            Spawner = Add<EnemySpawner>(SceneNames.Enemies);
            Director = Add<StoryDirector>(SceneNames.Story);
            Dialogue = Add<DialogueBox>(SceneNames.Dialogue);
            Dialogue.Host = new GameDialogueHost(this);
            Hud = Add<Hud>(SceneNames.Hud);
            TouchControls = Add<TouchControls>(SceneNames.Touch);
            Overlays = Add<Overlays>(SceneNames.Menus);
            Wardrobe = Add<WardrobeScreen>(SceneNames.Wardrobe);
            LifeScreen = Add<LifeScreen>(SceneNames.Life);
            Wardrobe.gameObject.SetActive(true);
            LifeScreen.gameObject.SetActive(true);
            Living = Add<LivingWorld>(SceneNames.Living);
            Living.gameObject.SetActive(true);
            Living.EnsurePieces();
            HideLivingPieces();
            Plaza = Add<PlazaWorld>(SceneNames.Plaza);
            Plaza.gameObject.SetActive(true);
            Plaza.EnsurePieces(Map.Fire);
            Recognition = Add<VillageScreens>(SceneNames.Recognition);
            Recognition.gameObject.SetActive(true);
            ForgeWindow = Add<ForgeScreen>(SceneNames.Forge);
            ForgeWindow.gameObject.SetActive(true);
            Guide = Add<ControlsGuide>(SceneNames.Guide);
            FirstMinutes = Add<FirstMinutesHud>(SceneNames.FirstMinutes);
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
            if (DepthLook != null) {
                DepthLook.SetEnabled(s.DepthEffects);
            }
            if (!Application.isMobilePlatform && Screen.fullScreen != s.Fullscreen) {
                Screen.fullScreen = s.Fullscreen;
            }
            if (save) {
                settingsRepo.Save(s);
            }
        }

        // ---------- 시작 · 저장 ----------
        /// <param name="introDone">프롤로그 씬에서 인트로를 이미 봤으면 true — 할머니에게 말 걸기부터 시작한다.</param>
        public void StartNew(GameMode mode, bool introDone = false, DifficultyId difficulty = DifficultyId.Normal) {
            mode = LocalCoopEnabled ? mode : GameMode.Solo;
            Mode = mode;
            Owned = OwnedLooks.Default.WithLook(PlayerLook);
            Difficulty = difficulty;
            ResetState();
            var stage = introDone ? StoryStage.TalkToGrandma : StoryStage.Intro;
            Story.Restore(new StorySnapshot(stage, null, 0f, false, false, false, Data.Rules.GrayStart));
            GuideProgress = new GuideState(GuideStep.Grandma, 1);
            StartVillage();
            showBigGoal = true;
            SetCompanion(mode == GameMode.Solo ? CompanionState.None : CompanionState.None.Join());
            BeginPlay();
            if (introDone) {
                FirstMinutes.BeginMoveHint();
            } else {
                Director.PlayIntro();
            }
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
            Owned = (s.Owned ?? OwnedLooks.Default).WithLook(PlayerLook);
            ResetState();
            Difficulty = s.Difficulty;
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
            DayNight.Restore(s.Clock);
            // 위협도는 저장값이 아니라 끝낸 페이지에서 계산한다 (옛 저장의 값은 무시)
            Threat = CurrentThreat;
            RestoreRequests(s.Requests);
            Life = s.Life ?? LifeService.Empty;
            GuideProgress = GuideService.Restore(s.Guide, s.GuideDay, s.HaruJoined);
            dayWood = s.DayWood;
            dayStone = s.DayStone;
            RestoreLiving(s);
            RestoreDailyEvent(s.Event);
            RestoreBranch(s.Branch);
            RestoreFestival(s.Keepsakes);
            RestoreNeighbors(s.Neighbors);
            RestoreZones(s.Zones);
            RestoreGrowth(s.Growth);
            RestoreRegions(s.Regions);
            RestoreVolumes(s.Volumes);
            RestoreLight(s.Light);
            RestorePattern(s.Pattern);
            RestoreHome(s.Home);
            RestoreForge(s.Forge);
            caveLog = s.CaveLog ?? CaveRecord.None;
            RestoreVillage(s.Village);
            // 저장된 잔액을 넣은 것은 "오늘 번 골드"가 아니다
            today = s.Today;
            lastGold = s.Gold;
            lastWood = s.Wood;
            lastStone = s.Stone;
            Players[0].SetMaxHp(Mathf.Max(Data.Player.MaxHp, s.MaxHp0));
            Players[1].SetMaxHp(Mathf.Max(Data.Player.MaxHp, s.MaxHp1));
            foreach (var p in Players) {
                p.SetMaxHp(p.MaxHp + HpBonus + LevelHp);
            }
            SetCompanion(new CompanionState(s.HaruJoined, s.HaruResting));
            RefreshMagic(false);
            VillageView.RebuildAll();
            WorldView.RefreshGate();
            Spawner.EnsureBoss();
            RollDailyEvent();
            BeginPlay();
            Director.PlayIntro();   // 인트로 도중에 끈 저장이 Intro 에서 멈추지 않게 (그 밖의 단계에서는 아무 일도 없다)
            return true;
        }

        /// <summary>옷장에서 산 것으로 기록한다 (골드는 부른 쪽이 낸다).</summary>
        public void BuyLook(LookPart part, int index) {
            Owned = Owned.With(part, index);
            Save();
        }

        /// <summary>입은 모습을 바꾼다 (주인공 그림 · 저장 · 대화 초상화가 따라간다).</summary>
        public void ChangeLook(Look look) {
            PlayerLook = look.Clamped(Data.Look);
            Players[0].SetLook(PlayerLook);
            Save();
        }

        public void Save() {
            if (Story == null) {
                return;
            }
            // 침공 중에 끄면 그 밤의 처음부터 다시 한다
            var clock = DayNight.Clock;
            if (Invasion.IsActive) {
                var c = Data.DayNight.Clock;
                clock = new ClockState(clock.Day, c.MorningSeconds + c.NoonSeconds + c.DuskSeconds);
            }
            var state = new SaveState(PlayerName, PlayerLook, Wallet.Get("wood"), Wallet.Get("stone"), Wallet.Get("gold"),
                Village.Snapshot(), Story.Snapshot(), Companion.Joined, PlayTime, Players[0].MaxHp - HpBonus - LevelHp, Players[1].MaxHp - HpBonus - LevelHp,
                Kills, Combos, new List<string>(foundCombos), clock, today, Threat, Companion.Resting, Owned, Requests, Life,
                (int)GuideProgress.Step, GuideProgress.Day, dayWood, dayStone,
                Found, deliveredDay, daySold, daySoldGold, DailyEvent, Branch, Keepsakes, Difficulty: Difficulty, Neighbors: neighbors, Zones: zones, Growth: Growth, Regions: regions, Volumes: volumes, Light: light, Pattern: pattern, Forge: forge, Home: home, CaveLog: caveLog, Village: villageLog);
            if (saves.Save(state) is Result<Unit, SaveError>.Failure) {
                Hud.Toast("저장하지 못했어요 — 저장 공간을 확인해 주세요", ToastKind.Warn);
            }
        }

        private void ResetState() {
            ClearPause();
            Won = false;
            PlayTime = 0f;
            Kills = 0;
            Grazes = 0;
            Combos = 0;
            Requests = DailyRequestState.None;
            Life = LifeService.Empty;
            GuideProgress = new GuideState(GuideStep.Off, 1);
            soldToday = false;
            showBigGoal = false;
            ResetLiving();
            RestoreDailyEvent(null);
            RestoreBranch(null);
            RestoreFestival(0);
            RestoreNeighbors(null);
            RestoreZones(null);
            RestoreGrowth(null);
            campfireSeconds = 0f;
            RestoreRegions(null);
            RestoreVolumes(null);
            RestoreLight(null);
            RestorePattern(null);
            RestoreHome(null);
            RestoreForge(null);
            caveLog = CaveRecord.None;
            ResetVillage();
            ResetPractice();
            HideLivingPieces();
            dayWood = 0;
            dayStone = 0;
            lastWood = 0;
            lastStone = 0;
            foundCombos.Clear();
            knownElements.Clear();
            Wallet = new WalletService();
            Wallet.Changed += TrackGold;
            lastGold = 0;
            today = DayTally.Empty;
            DayNight.Restore(ClockState.Start);
            ResetNight(ThreatLevel.Calm);
            Village = new VillageService(Data);
            Story = new StoryService(Data);
            Village.Built += OnBuilt;
            Village.Damaged += OnDamaged;
            Village.Repaired += OnRepaired;
            Village.Moved += OnMoved;
            Story.StageChanged += OnStageChanged;
            Spawner.Clear();
            SpellProjectile.ClearAll();
            ComboField.ClearAll();
            WorldView.Build();
            RegionView.Build();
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
            Players[0].UseHuman(KeyScheme.Player1, 0, true, TouchControls.Enabled ? Touch : null);
            if (coop) {
                Players[1].UseHuman(KeyScheme.Player2, 1, false, null);
            } else {
                Players[1].UseAi(Players[0]);
            }
            RefreshMagic(false);
        }

        private void BeginPlay() {
            Running = true;
            UiKit.FillAllMissingFonts();   // 글꼴 없이 씬에 저장된 글자는 안 그려진다 — 시작 때 한 번 모두 채움
            Overlays.HideAll();
            Hud.Show(true);
            BranchPicker.Ensure(Hud);
            TouchControls.Show(true);
            Cam.SnapTo(Players[0].transform.position);
        }

        // ---------- 하루 ----------
        private void TrackGold() {
            int gold = Wallet.Get("gold");
            today = today.AddGold(gold - lastGold);
            lastGold = gold;
            // 오늘 얻은 나무 · 돌 (쓴 것은 빼지 않는다)
            int wood = Wallet.Get("wood"), stone = Wallet.Get("stone");
            dayWood += Mathf.Max(0, wood - lastWood);
            dayStone += Mathf.Max(0, stone - lastStone);
            lastWood = wood;
            lastStone = stone;
        }

        public void CountKill() {
            Kills++;
            today = today.AddKill();
            CountRequest(RequestKind.Purify);
        }

        /// <summary>하루가 끝남: 회복하고 정산을 보여 준 뒤 저장.</summary>
        public void OnNewDay(int endedDay) {
            if (Invasion.IsActive) {
                FailInvasion();
            }
            Invasion.Abort();
            ClearInvaders();
            // 아래 단계가 탈이 나도 정산 창과 저장에는 닿게 한다 (그러지 못하면 화면이 멈춘 채 남는다)
            try {
                LifeNewDay(endedDay);
                foreach (var p in Players) {
                    p.RestoreFull();
                }
                RollRequests();
                RollDailyEvent();
                AdvanceGuide();   // 진열한 것이 팔렸거나 날이 바뀌어 끝난 목표
                if (string.IsNullOrEmpty(nightResult)) {   // 침공 결과음이 있는 날은 겹치지 않게
                    Sfx.Play(Erth.Fx.SoundBank.Morning);
                }
                string forged = ForgeNewDay();
                if (forged.Length > 0) {
                    nightResult = string.IsNullOrEmpty(nightResult) ? forged : nightResult + " / " + forged;
                }
                VillageNewDay(endedDay);   // 정산 줄 · 어제로 넘기기 · 아침 편지
            } finally {
                Overlays.ShowDaySummary(endedDay, today, dayWood, dayStone, soldNote, grownNote, Director.QuestText().objective, nightResult);
                nightResult = "";
                today = DayTally.Empty;
                dayWood = 0;
                dayStone = 0;
                soldToday = false;
                daySold.Clear();
                daySoldGold = 0;
                Save();
            }
        }

        private void OnBuilt(PlacedBuilding b, bool upgraded) {
            today = today.AddBuilt();
            RecordVillageBuild(b);
            GainXp(XpSource.Build);
            RecordTalent(TalentId.Crafting);
            if (upgraded) {
                Sfx.Play(Erth.Fx.SoundBank.Upgrade);
            }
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
            int max = Magic.MaxMana(LearnedMagic.Count, Village.PowerOf(LibraryId));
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
            CountRequest(RequestKind.Combo);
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
            pauseRequests.Add(who);
            Time.timeScale = 0f;
        }

        public void ReleasePause(object who) {
            pauseRequests.Remove(who);
            if (!pauseRequests.Any) {
                Time.timeScale = 1f;
            }
        }

        private void ClearPause() {
            pauseRequests.Clear();
            Time.timeScale = 1f;
        }

        // 풀리지 못한 멈춤이 남아 게임이 안 움직이는 일을 막는 안전장치 (멈춘 채여도 Update 는 돈다)
        private void GuardPause() {
            var stale = pauseRequests.PruneStale();
            if (stale.Count > 0) {
                Debug.LogWarning("[erth] 꺼진 창이 쥔 일시정지를 풀었어요: " + string.Join(", ", stale));
                if (!Paused) {
                    Time.timeScale = 1f;
                }
            }
            timeStuckSeconds = Time.timeScale <= 0f ? timeStuckSeconds + Time.unscaledDeltaTime : 0f;
            if (PauseRequests.IsTimeStuck(Paused, Time.timeScale, timeStuckSeconds)) {
                Debug.LogWarning("[erth] 멈춤 요청이 없는데 시간이 멈춰 있어 다시 흐르게 했어요");
                Time.timeScale = 1f;
                timeStuckSeconds = 0f;
            }
        }

        // ---------- 루프 ----------
        private readonly StepGuard stepGuard = new StepGuard();
        private float frameDelta;
        private (string name, System.Action run)[] frontSteps, backSteps;

        // 프레임마다 새로 만들지 않게 한 번만 엮는다 (찌꺼기 방지)
        private void BuildSteps() {
            frontSteps = new (string, System.Action)[] {
                ("이야기", () => Story.Tick(Director, frameDelta)),
                ("안내", () => {
                    if (!Dialogue.IsOpen) {
                        ShowBigGoal();
                        AdvanceGuide();
                        UpdateBranch();
                        UpdatePractice(frameDelta);
                    }
                }),
                ("마법", () => {
                    if (Magic.Learned(Story).Count != LearnedMagic.Count) {
                        RefreshMagic(true);
                    }
                }),
                ("음악", () => Sfx.SetTrack(Erth.Fx.Sfx.TrackFor(BossFight(), Invasion.IsActive || IsPracticing, Phase, regions.CurrentId))),
            };
            backSteps = new (string, System.Action)[] {
                ("밤", () => UpdateNight(frameDelta)),
                ("생활", () => UpdateLiving(frameDelta)),
                ("하루 행사", () => UpdateDailyEvent(frameDelta)),
                ("이웃", UpdateNeighbors),
                ("마을 성장", () => UpdateVillage(frameDelta)),
                ("축제", UpdateFestival),
                ("구역", () => UpdateZones(frameDelta)),
                ("지역", UpdateRegions),
                ("볼륨", UpdateVolumes),
                ("무늬 표식", UpdatePatternBadge),
                ("대장간", () => UpdateForge()),
                ("모닥불", () => UpdateCampfire(frameDelta)),
            };
        }

        private void Update() {
            GuardPause();
            if (!Running || Paused) {
                return;
            }
            if (frontSteps == null) {
                BuildSteps();
            }
            // 한 줄이 예외를 던져도 나머지 갱신 · 대화 · UI 가 계속 돈다 (오류는 이름별로 한 번만 로그)
            frameDelta = Time.deltaTime;
            PlayTime += frameDelta;
            foreach (var (name, run) in frontSteps) {
                stepGuard.Run(name, run);
            }
            if (Players[0].IsDown && Players[1].IsDown) {
                stepGuard.Run("전멸", WipeOut);
                return;
            }
            foreach (var (name, run) in backSteps) {
                stepGuard.Run(name, run);
            }
            if ((saveTimer += frameDelta) > 30f) {
                saveTimer = 0f;
                stepGuard.Run("저장", Save);
            }
        }

        /// <summary>모바일에서 홈 버튼 등으로 앱이 뒤로 가면 바로 저장한다.</summary>
        private void OnApplicationPause(bool paused) {
            if (paused && Running) {
                Save();
            }
        }

        private void OnApplicationQuit() {
            if (Running) {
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

        /// <summary>하루를 만났는지 · 쉬는 중인지.</summary>
        public CompanionState Companion { get; private set; } = CompanionState.None;

        // 쉬던 하루가 돌아오면 주인공 옆에 선다 (체력 · 쓰러짐은 그대로라 껐다 켜서 회복할 수 없다)
        public void SetCompanion(CompanionState next) {
            var haru = Players[1];
            if (haru.Hidden && next.IsActive) {
                haru.PlaceAt(Players[0].Position + new Vector2(14f * Map.Px, 0f));
            }
            Companion = next;
            haru.SetHidden(!next.IsActive);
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

        /// <summary>저장하고 타이틀 씬으로.</summary>
        public void ReturnToTitle() {
            if (Running) {
                Save();
            }
            Running = false;
            ClearPause();
            Build.Close();
            Spawner.Clear();
            SpellProjectile.ClearAll();
            ComboField.ClearAll();
            Hud.Show(false);
            TouchControls.Show(false);
            Sfx.SetTrack(Erth.Fx.MusicTrack.Field);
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
