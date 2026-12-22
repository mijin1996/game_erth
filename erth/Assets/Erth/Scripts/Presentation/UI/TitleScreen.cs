using System.Collections.Generic;
using Erth.Art;
using Erth.Data.DataSource;
using Erth.Data.Repository;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Fx;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 타이틀 씬: 혼자 · 둘이 · 이어 하기 · 끝내기. 화면(버튼 · 배경 · 그림)은 씬에 놓여 있어 하이어라키에서 옮기고 고친다.
    /// 이 컴포넌트는 버튼을 기능에 잇고, 주인공 · 모닥불 · 할머니 그림을 움직이기만 한다 (주인공은 누른 곳으로 걸어간다).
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
        public Image fireImage;
        public Sprite[] fireFrames;
        public RectTransform[] sparks;
        public Image grandmaImage;
        public Sprite[] grandmaFrames;

        [Header("주인공 걷기 (누른 곳으로, 화면 단위)")]
        public Rect walkArea = new Rect(-290f, -155f, 580f, 65f);   // 땅: 메뉴 버튼 아래
        public float walkSpeed = 70f;                               // 초당

        private const float WalkFps = 6f;
        private const float IdleFps = 1.2f;    // 할머니와 주인공이 같은 박자로 숨 쉰다
        private const float FireFps = 8f;

        private Sprite[] hero, heroWalk;
        private Vector2? target;
        private Vector2[] sparkBase = new Vector2[0];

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
            LoadHero();
            sparkBase = new Vector2[sparks == null ? 0 : sparks.Length];
            for (int i = 0; i < sparkBase.Length; i++) {
                sparkBase[i] = sparks[i].anchoredPosition;
            }
        }

        private static void Bind(Button b, UnityEngine.Events.UnityAction action) {
            if (b != null) {
                b.onClick.AddListener(Sfx.Click);
                b.onClick.AddListener(action);
            }
        }

        // 지난번 외형의 주인공을 부품 그림으로 겹쳐 만든다 (씬의 그림은 편집 화면용)
        private void LoadHero() {
            if (new GameConfigRepository(new ResourcesConfigDataSource()).Load() is not Result<GameConfig, ConfigFailure>.Success ok) {
                return;
            }
            var frames = HeroArt.Build(GameSession.PlayerLook, ok.Data.Look);
            SetHero(frames.Idle, frames.Walk);
        }

        /// <summary>walk 가 없으면 제자리에 서 있는다.</summary>
        public void SetHero(Sprite[] idle, Sprite[] walk = null) {
            hero = idle;
            heroWalk = walk;
        }

        /// <summary>주인공은 걷는 중이면 걷기 그림, 할머니 · 모닥불은 제자리에서 장만 바뀐다 (불씨는 올라간다).</summary>
        public void Animate(float time) {
            bool walking = IsWalking && heroWalk != null && heroWalk.Length > 0;
            Cycle(heroImage, walking ? heroWalk : hero, time * (walking ? WalkFps : IdleFps));
            Cycle(grandmaImage, grandmaFrames, time * IdleFps);
            Cycle(fireImage, fireFrames, time * FireFps);
            RiseSparks(time);
        }

        private void Update() {
            var pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame) {
                Tap(pointer.position.ReadValue());
            }
            Move(Time.unscaledDeltaTime);
            Animate(Time.unscaledTime);
        }

        // 버튼 위를 누른 것은 버튼 몫이다
        private void Tap(Vector2 screenPoint) {
            if (heroImage == null || OverButton(screenPoint)) {
                return;
            }
            var rect = heroImage.rectTransform;
            var parent = (RectTransform)rect.parent;
            var canvas = heroImage.canvas;
            var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, cam, out var local)) {
                // 부모 안의 좌표 → anchoredPosition (기준점만큼 뺀다)
                WalkTo(local - Vector2.Scale(rect.anchorMin - parent.pivot, parent.rect.size));
            }
        }

        private static bool OverButton(Vector2 screenPoint) {
            if (EventSystem.current == null) {
                return false;
            }
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screenPoint }, hits);
            return hits.Exists(h => h.gameObject.GetComponentInParent<Selectable>() != null);
        }

        public bool IsWalking => target != null;

        /// <summary>point(주인공의 anchoredPosition 좌표)로 걸어간다. 범위 밖이면 가장 가까운 곳.</summary>
        public void WalkTo(Vector2 point) {
            target = new Vector2(Mathf.Clamp(point.x, walkArea.xMin, walkArea.xMax), Mathf.Clamp(point.y, walkArea.yMin, walkArea.yMax));
        }

        /// <summary>dt 초만큼 걷는다. 옆모습 그림은 오른쪽을 보므로 왼쪽으로 갈 때 뒤집는다.</summary>
        public void Move(float dt) {
            if (target == null || heroImage == null) {
                return;
            }
            var rect = heroImage.rectTransform;
            float dx = target.Value.x - rect.anchoredPosition.x;
            if (Mathf.Abs(dx) > 0.5f) {
                var scale = rect.localScale;
                scale.x = Mathf.Abs(scale.x) * Mathf.Sign(dx);
                rect.localScale = scale;
            }
            rect.anchoredPosition = Vector2.MoveTowards(rect.anchoredPosition, target.Value, walkSpeed * dt);
            if (rect.anchoredPosition == target.Value) {
                target = null;
            }
        }

        public static void Cycle(Image img, Sprite[] frames, float step) {
            if (img != null && frames != null && frames.Length > 0) {
                img.sprite = frames[Mathf.FloorToInt(step) % frames.Length];
            }
        }

        // 불씨는 흔들리며 올라가다 흐려지고 다시 불에서 나온다
        private void RiseSparks(float t) {
            for (int i = 0; i < sparkBase.Length; i++) {
                float k = Mathf.Repeat(t * 0.6f + i / (float)sparkBase.Length, 1f);
                sparks[i].anchoredPosition = sparkBase[i] + new Vector2(Mathf.Sin((t + i) * 3f) * 3f, k * 30f);
                if (sparks[i].TryGetComponent<Image>(out var dot)) {
                    var c = dot.color;
                    c.a = 1f - k;
                    dot.color = c;
                }
            }
        }
    }
}
