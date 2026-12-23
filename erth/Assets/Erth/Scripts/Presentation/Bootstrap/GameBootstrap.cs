using Erth.Art;
using Erth.Data.DataSource;
using Erth.Data.Repository;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Repository;
using Erth.UI;
using UnityEngine;

namespace Erth {
    public enum TargetDevice {
        [InspectorName("자동")] Auto,
        [InspectorName("PC")] PC,
        [InspectorName("휴대폰")] Phone,
        [InspectorName("태블릿")] Tablet
    }

    /// <summary>
    /// 조립 지점(Composition Root). 빈 씬에 이 컴포넌트 하나만 붙이면 게임 전체가 만들어진다.
    /// 구체 클래스(DataSource·Repository)는 여기서만 만들고, 나머지는 인터페이스로만 받는다.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour {
        [Header("모양")]
        [Tooltip("한글 픽셀 글꼴 — 기본 갈무리11(Galmuri11, SIL OFL 1.1: 게임에 넣어 판매 가능, 글꼴만 따로 판매 불가). 비우면 OS 글꼴")]
        public Font koreanFont;

        [Tooltip("UI 색 · 둥근 도트 모양 · 버튼 그림 (Assets/Erth/Settings/UiTheme.asset)")]
        public UiTheme uiTheme;

        [Tooltip("Resources 폴더 안 JSON 이름 (확장자 제외)")]
        public string dataName = ResourcesConfigDataSource.DefaultName;

        [Header("기기 (PC · 휴대폰 · 태블릿)")]
        [Tooltip("자동 = 실행 기기를 보고 정함. 에디터에서 휴대폰 · 태블릿을 고르면 터치 조작과 UI 크기를 미리 볼 수 있어요 " +
            "(Game 창 위 해상도도 같이 바꿔 보세요: 16:9 · 2400x1080 · 4:3)")]
        public TargetDevice device = TargetDevice.Auto;

        [Tooltip("UI 크기 배율 · 1 = 기본. 터치 기기는 여기에 손가락용 크기가 더 곱해져요")]
        [Range(0.6f, 1.6f)]
        public float uiScale = 1f;

        [Tooltip("휴대폰 · 태블릿에서 UI를 얼마나 더 키울지 (손가락으로 누르기 쉽게)")]
        [Range(1f, 1.6f)]
        public float touchUiBoost = 1.15f;

        [Header("씬에 놓인 게임 오브젝트 (비우면 ▶ 때 새로 만듦)")]
        [Tooltip("게임 시스템들이 붙을 오브젝트 — 자식 Fx · Sfx · DayNight · World … 에 ▶ 때 각 시스템이 붙어요")]
        public Transform gameRoot;

        [Tooltip("1P 주인공 자리 — 옮긴 위치에서 새 게임이 시작돼요")]
        public Erth.Player.PlayerSlot player1;

        [Tooltip("2P 하루 자리 — 같은 기기 2인일 때 시작 위치")]
        public Erth.Player.PlayerSlot player2;

        private const float TabletAspect = 1.6f;
        private static readonly Vector2 BaseUiResolution = new Vector2(640f, 360f);

        private static readonly string[] OsFonts = { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "NanumGothic", "Arial" };

        private string error;
        private Game game;

        private void Awake() {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (Application.isMobilePlatform) {
                Screen.orientation = ScreenOrientation.AutoRotation;
                Screen.autorotateToPortrait = false;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
            }
            SetupCamera();
            if (uiTheme != null) {
                UiKit.Theme = uiTheme;
            }
            var font = koreanFont != null ? koreanFont : Font.CreateDynamicFontFromOSFont(OsFonts, 32);
            UiKit.SetFont(font);
            UiKit.EnsureEventSystem();
            ApplyDevice(ResolveDevice());

            IGameConfigRepository configRepo = new GameConfigRepository(new ResourcesConfigDataSource(dataName));
            ISaveRepository saveRepo = CreateSaveRepository();
            ISettingsRepository settingsRepo = new PlayerPrefsSettingsRepository();
            IAchievementRepository achievements = new LocalAchievementRepository();

            switch (configRepo.Load()) {
                case Result<GameConfig, ConfigFailure>.Success ok:
                    // 씬에 놓아 둔 Game 오브젝트 · 플레이어 자리를 그대로 쓴다 (없으면 새로)
                    var root = gameRoot != null ? gameRoot.gameObject : new GameObject(SceneNames.GameRoot);
                    var game = root.GetComponent<Game>();
                    if (game == null) {
                        game = root.AddComponent<Game>();
                    }
                    game.UsePlayerSlots(player1, player2);
                    game.Init(ok.Data, saveRepo, settingsRepo, achievements, font);
                    this.game = game;
                    break;
                case Result<GameConfig, ConfigFailure>.Failure fail:
                    error = fail.Error.ToString();
                    Debug.LogError("[erth] 데이터 오류: " + error);
                    break;
            }
        }

        // 모든 시스템의 Awake 가 끝난 뒤 시작: 타이틀 · 캐릭터 씬에서 고른 대로 새 이야기 / 이어 하기
        private void Start() {
            if (game == null) {
                return;
            }
            if (GameSession.HasRequest) {
                bool continued = GameSession.WantsContinue && game.Continue();
                if (!continued) {
                    game.PlayerName = GameSession.PlayerName;
                    game.PlayerLook = GameSession.PlayerLook;
                    game.StartNew(GameSession.Mode, GameSession.PrologueSeen, GameSession.Difficulty);
                }
                GameSession.Clear();
                return;
            }
            // 플레이 씬을 바로 연 경우: 에디터에선 바로 새 이야기(혼자), 실행 파일에선 타이틀로
            if (Application.isEditor) {
                game.StartNew(GameMode.Solo);
            } else {
                SceneFlow.ToTitle();
            }
        }

        /// <summary>저장소 만들기 — 구체 클래스는 조립 지점에서만 (타이틀 씬도 이걸 쓴다).</summary>
        public static ISaveRepository CreateSaveRepository() {
            return new SaveRepository(new FileSaveDataSource());
        }

        // ---------- 기기 ----------
        /// <summary>자동이면 실행 기기로 정한다: 모바일 + 화면비 1.6 미만(4:3 · 3:2) = 태블릿.</summary>
        public TargetDevice ResolveDevice() {
            if (device != TargetDevice.Auto) {
                return device;
            }
            if (!Application.isMobilePlatform) {
                return TargetDevice.PC;
            }
            float w = Mathf.Max(Screen.width, Screen.height);
            float h = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height));
            return w / h < TabletAspect ? TargetDevice.Tablet : TargetDevice.Phone;
        }

        private void ApplyDevice(TargetDevice d) {
            bool touch = d == TargetDevice.Phone || d == TargetDevice.Tablet;
            TouchControls.ForceInEditor = Application.isEditor && touch;
            float scale = uiScale * (touch ? touchUiBoost : 1f);
            UiKit.ReferenceResolution = BaseUiResolution / Mathf.Max(0.1f, scale);
            // 4:3 태블릿은 가로에, 긴 휴대폰은 세로에 맞춰야 UI가 화면 밖으로 나가지 않는다
            UiKit.MatchWidthOrHeight = d == TargetDevice.Tablet ? 0f : d == TargetDevice.Phone ? 1f : 0.5f;
        }

        // 씬에 놓인 카메라는 인스펙터 값(위치 · Size · 배경색)을 그대로 쓴다. 없을 때만 기본값으로 만든다.
        private static void SetupCamera() {
            var cam = Camera.main;
            if (cam == null) {
                cam = CreateCamera();
            }
            cam.orthographic = true;
            if (cam.GetComponent<CameraRig>() == null) {
                cam.gameObject.AddComponent<CameraRig>();
            }
        }

        /// <summary>씬에 카메라가 없을 때 만든다 (에디터 셋업도 같은 것을 쓴다).</summary>
        public static Camera CreateCamera() {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.AddComponent<AudioListener>();
            var cam = go.AddComponent<Camera>();
            ConfigureCamera(cam);
            go.AddComponent<CameraRig>();
            return cam;
        }

        public static void ConfigureCamera(Camera cam) {
            cam.orthographic = true;
            cam.orthographicSize = 5.625f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Pal.Hex("#1a1c2c");
        }

        private void OnGUI() {
            if (error == null) {
                return;
            }
            GUI.Label(new Rect(20, 20, Screen.width - 40, Screen.height - 40), "데이터 파일을 읽지 못했어요:\n" + error +
                "\n\nAssets/Erth/Resources/erth-data.json 을 확인하세요.");
        }
    }
}
