using Erth.Art;
using Erth.Data.DataSource;
using Erth.Data.Repository;
using Erth.Domain.Common;
using Erth.Domain.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 타이틀 씬: 혼자 · 둘이 · 이어 하기 · 끝내기. 화면(버튼 · 배경 · 그림)은 씬에 놓여 있어 하이어라키에서 옮기고 고친다.
    /// 이 컴포넌트는 버튼을 기능에 잇고, 주인공 · 하루 그림을 움직이기만 한다.
    /// </summary>
    public sealed class TitleScreen : MonoBehaviour {
        [Header("모양")]
        public UiTheme theme;
        public Font font;

        [Header("버튼 (씬에 놓인 것)")]
        public Button soloButton;
        public Button coopButton;
        public Button continueButton;
        public Button quitButton;

        [Header("움직이는 그림 (비워도 됨)")]
        public Image heroImage;
        public Image haruImage;

        [Tooltip("그림이 통통 튀는 높이 (UI 단위)")]
        [Range(0f, 8f)]
        public float bobHeight = 2f;

        private HeroFrames hero, haru;
        private Vector2 heroBase, haruBase;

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
            Bind(soloButton, () => SceneFlow.ToCharacter(GameMode.Solo));
            Bind(coopButton, () => SceneFlow.ToCharacter(GameMode.LocalCoop));
            Bind(continueButton, () => {
                GameSession.RequestContinue();
                SceneFlow.ToPlay();
            });
            Bind(quitButton, Application.Quit);
            bool hasSave = GameBootstrap.CreateSaveRepository().Exists;
            if (continueButton != null) {
                continueButton.interactable = hasSave;
            }
            UiKit.Select(hasSave ? continueButton : soloButton);
            LoadHeroes();
        }

        private static void Bind(Button b, UnityEngine.Events.UnityAction action) {
            if (b != null) {
                b.onClick.AddListener(action);
            }
        }

        // 주인공(지난번 외형) · 하루 그림은 코드로 그려 실행 때 넣는다
        private void LoadHeroes() {
            if (new GameConfigRepository(new ResourcesConfigDataSource()).Load() is not Result<GameConfig, ConfigFailure>.Success ok) {
                return;
            }
            hero = HeroArt.Build(GameSession.PlayerLook, ok.Data.Look);
            haru = HeroArt.Build(Look.Haru, ok.Data.Look);
            if (heroImage != null) {
                heroBase = heroImage.rectTransform.anchoredPosition;
                heroImage.color = Color.white;
            }
            if (haruImage != null) {
                haruBase = haruImage.rectTransform.anchoredPosition;
                haruImage.color = Color.white;
                haruImage.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            }
        }

        private void Update() {
            Animate(heroImage, hero, heroBase, 0f);
            Animate(haruImage, haru, haruBase, 0.5f);
        }

        private void Animate(Image img, HeroFrames frames, Vector2 basePos, float phase) {
            if (img == null || frames == null || frames.Idle == null || frames.Idle.Length == 0) {
                return;
            }
            float t = Time.unscaledTime + phase;
            img.sprite = frames.Idle[Mathf.FloorToInt(t * 2f) % frames.Idle.Length];
            img.rectTransform.anchoredPosition = basePos + Vector2.up * Mathf.Abs(Mathf.Sin(t * 3f)) * bobHeight;
        }
    }
}
