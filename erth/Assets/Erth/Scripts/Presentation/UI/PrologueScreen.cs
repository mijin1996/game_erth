using Erth.Art;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Fx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 프롤로그 씬: 모닥불 앞에서 할머니가 들려주는 회상(데이터의 intro 대화)만 보여 주고 플레이 씬으로 간다.
    /// 화면(배경 · 그림 · 대화창 조각)은 씬 오브젝트이고, 이 컴포넌트는 대화를 열고 그림을 움직이기만 한다.
    /// </summary>
    public sealed class PrologueScreen : MonoBehaviour {
        private const string IntroDialogueId = "intro";
        private const float IdleFps = 1.2f;    // 할머니와 주인공이 같은 박자로 숨 쉰다
        private const float FireFps = 8f;

        [Header("모양")]
        public UiTheme theme;
        public Font font;

        [Header("씬에 놓인 것")]
        public DialogueBox dialogue;
        public Image heroImage;
        public Image fireImage;
        public Sprite[] fireFrames;
        public Image grandmaImage;
        public Sprite[] grandmaFrames;

        [Header("소리 (씬에 놓인 Sound (Sfx) 오브젝트)")]
        public Sfx sfx;

        private const string SkipLabel = "건너뛰기";
        private const int SkipCanvasOrder = 60;
        private static readonly Vector2 SkipSize = new Vector2(96f, 30f);
        private static readonly Vector2 SkipMargin = new Vector2(-12f, -12f);

        private GameConfig config;
        private Sprite[] hero;
        private bool isLeaving;

        private void Awake() {
            Application.targetFrameRate = 60;
            Time.timeScale = 1f;
            if (theme != null) {
                UiKit.Theme = theme;
            }
            if (font != null) {
                UiKit.SetFont(font);
            }
            UiKit.EnsureEventSystem();
            if (SceneServices.LoadConfig() is Result<GameConfig, ConfigFailure>.Success ok) {
                config = ok.Data;
                hero = HeroArt.Build(GameSession.PlayerLook, config.Look).Idle;
            }
        }

        private void Start() {
            var lines = config?.Story.FindDialogue(IntroDialogueId)?.Lines;
            if (dialogue == null || lines == null || lines.Count == 0) {
                Leave();
                return;
            }
            dialogue.Host = new PrologueHost(config.Look, sfx);
            dialogue.Show(lines, Leave);
            MakeSkipButton();
        }

        // 건너뛰기는 늘 보인다 (대화창의 Skip 은 같은 일이라 감춘다). 오른쪽 위, 안전 영역 안
        private void MakeSkipButton() {
            dialogue.skipButton.gameObject.SetActive(false);
            var canvas = UiKit.MakeCanvas(transform, "SkipCanvas", SkipCanvasOrder);
            UiKit.FitDevice(canvas);
            var button = UiKit.MakeButton(canvas.transform, "Skip Prologue", Vector2.one, SkipMargin, SkipSize, SkipLabel, Leave);
            UiKit.Ghost(button);
        }

        private void Update() {
            float t = Time.unscaledTime;
            TitleScreen.Cycle(heroImage, hero, t * IdleFps);
            TitleScreen.Cycle(grandmaImage, grandmaFrames, t * IdleFps);
            TitleScreen.Cycle(fireImage, fireFrames, t * FireFps);
            if (WantsSkip()) {
                Leave();
            }
        }

        // Esc · 패드 Start — 대화를 끝까지 본 것과 같이 플레이로 간다
        private static bool WantsSkip() {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            return (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
        }

        // 끝까지 봤든 건너뛰었든 한 번만 간다 (이야기는 TalkToGrandma 부터)
        private void Leave() {
            if (isLeaving) {
                return;
            }
            isLeaving = true;
            GameSession.FinishPrologue();
            SceneFlow.ToPlay();
        }

        /// <summary>프롤로그에는 게임이 없다: 이름 · 그림 · 소리(씬의 Sfx)만 주고 멈춤은 없다.</summary>
        private sealed class PrologueHost : IDialogueHost {
            private readonly LookSpec look;
            private readonly Sfx sfx;

            public PrologueHost(LookSpec look, Sfx sfx) {
                this.look = look;
                this.sfx = sfx;
            }

            public string PlayerName => GameSession.PlayerName;
            public Sprite FaceOf(string speaker) => Portraits.For(speaker, GameSession.PlayerLook, look);
            // 씬에 Sfx 가 있으면 그것으로, 없으면 누름 소리만 낸다 (Game 이 없어도 나는 소리)
            public void PlaySfx(string name, float pitch = 1f) {
                if (sfx != null) {
                    sfx.Play(name, pitch);
                } else if (name == "pick") {
                    Sfx.Click();
                }
            }
            public void Open(object owner) { }
            public void Close(object owner) { }
        }
    }
}
