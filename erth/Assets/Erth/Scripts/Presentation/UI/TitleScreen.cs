using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Fx;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 타이틀 씬: 게스트(저장이 있으면 이어 함) · 로그인(준비 중) · 음량 · 끝내기 아이콘. 화면(버튼 · 배경 · 그림)은 씬에 놓여 있어 하이어라키에서 옮기고 고친다.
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
        public Button loginButton;
        public GameObject loginNotice;
        public Button loginCloseButton;
        [Header("음량 (오른쪽 아래 아이콘)")]
        public Button volumeButton;
        public GameObject volumePanel;
        public Button musicDown, musicUp, sfxDown, sfxUp, volumeCloseButton, restartButton;
        public Text musicText, sfxText;

        private const string MusicRowName = "음악 Row";
        private const float VolumeDim = 0.92f;         // 설정 창과 같은 어두운 배경
        private const int VolumeHeadingSize = 26;      // 설정 창 제목과 같은 크기
        private const float VolumeHeadingTop = 30f;
        private const float RestartBelow = 50f;        // 마지막 줄에서 '처음부터 다시'까지

        private bool hasSave, restartAsked;
        private Image[] musicPips, sfxPips;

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
            EnsureMenu();
            EnsureSimpleMenu();
            EnsureCloseX();
            if (!EnsureVolumeLayout()) {
                AdoptVolumePips();
            }
            EnsureCoopButton();
            UiKit.FillAllMissingFonts();   // 글꼴 없이 씬에 저장된 글자도 보이게 (음량 · 안내 창 포함)
            Bind(volumeButton, () => ShowVolume(true));
            Bind(volumeCloseButton, () => ShowVolume(false));
            Bind(musicDown, () => ChangeVolume(-0.1f, 0f));
            Bind(musicUp, () => ChangeVolume(0.1f, 0f));
            Bind(sfxDown, () => ChangeVolume(0f, -0.1f));
            Bind(sfxUp, () => ChangeVolume(0f, 0.1f));
            Bind(restartButton, AskRestart);
            Bind(loginButton, () => ShowLoginNotice(true));
            Bind(loginCloseButton, () => ShowLoginNotice(false));
            // 저장이 있으면 이어 하고, 없으면 새로 시작한다. 처음부터 다시는 음량 창 아래에 있다
            Bind(soloButton, () => {
                if (hasSave) {
                    GameSession.RequestContinue();
                    SceneFlow.ToPlay();
                } else {
                    SceneFlow.ToCharacter(GameMode.Solo);
                }
            });
            if (Game.LocalCoopEnabled) {
                Bind(coopButton, () => SceneFlow.ToCharacter(GameMode.LocalCoop));
            } else if (coopButton != null) {
                coopButton.gameObject.SetActive(false);
            }
            Bind(quitButton, Application.Quit);
            hasSave = GameBootstrap.CreateSaveRepository().Exists;
            if (continueButton != null) {
                continueButton.gameObject.SetActive(false);
            }
            UiKit.Select(soloButton);
            LoadHero();
            sparkBase = new Vector2[sparks == null ? 0 : sparks.Length];
            for (int i = 0; i < sparkBase.Length; i++) {
                sparkBase[i] = sparks[i].anchoredPosition;
            }
        }

        /// <summary>
        /// 같은 크기 버튼(이어하기 · 게스트 · 로그인하기)을 세로로, 끝내기는 오른쪽 아래 아이콘으로.
        /// 로그인 버튼이 없는(예전에 놓은) 화면만 한 번 옮긴다 — 그 뒤 하이어라키에서 고친 값은 그대로 둔다.
        /// </summary>
        public bool EnsureMenu() {
            if (loginButton != null || soloButton == null || continueButton == null || quitButton == null) {
                return false;
            }
            if (theme != null) {
                UiKit.Theme = theme;
            }
            if (font != null) {
                UiKit.SetFont(font);
            }
            var menu = (RectTransform)soloButton.transform.parent;
            var root = menu.parent;
            var center = new Vector2(0.5f, 0.5f);
            var size = new Vector2(200f, 30f);
            menu.sizeDelta = new Vector2(250f, 112f);
            if (menu.TryGetComponent<Image>(out var back)) {
                back.enabled = false;
            }
            loginButton = UiKit.MakeButton(menu, "Login Button", center, new Vector2(0f, -34f), size, "로그인하기", null);
            Place(continueButton, center, new Vector2(0f, 34f), size, "이어하기");
            Place(soloButton, center, Vector2.zero, size, "게스트");
            UiKit.Highlight(continueButton, true);
            UiKit.Highlight(soloButton, false);
            UiKit.Highlight(loginButton, false);

            quitButton.transform.SetParent(root, false);
            Place(quitButton, new Vector2(1f, 0f), new Vector2(-8f, 8f), new Vector2(28f, 28f), "");
            UiKit.Ghost(quitButton);
            PowerIcon(quitButton.transform);

            var shade = UiKit.Fill(root, "Login Notice", new Color(0f, 0f, 0f, 0.55f));
            shade.raycastTarget = true;
            loginNotice = shade.gameObject;
            var box = UiKit.Box(shade.transform, "Box", center, Vector2.zero, new Vector2(220f, 86f), UiKit.Panel).transform;
            UiKit.Label(box, "Message", center, new Vector2(0f, 18f), new Vector2(200f, 18f), 14, TextAnchor.MiddleCenter, UiKit.Gold, "로그인은 준비 중이에요");
            loginCloseButton = UiKit.MakeButton(box, "Close Button", center, new Vector2(0f, -20f), new Vector2(90f, 26f), "확인", null);
            loginNotice.SetActive(false);
            return true;
        }

        private static void Place(Button b, Vector2 anchor, Vector2 pos, Vector2 size, string text) {
            var r = (RectTransform)b.transform;
            r.anchorMin = anchor;
            r.anchorMax = anchor;
            r.pivot = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            var label = b.GetComponentInChildren<Text>(true);
            if (label != null) {
                label.text = text;
                var lr = label.rectTransform;
                lr.anchorMin = Vector2.zero;
                lr.anchorMax = Vector2.one;
                lr.offsetMin = Vector2.zero;
                lr.offsetMax = Vector2.zero;
            }
        }

        private static void PowerIcon(Transform button) {
            SetIcon(UiKit.Area(button, "Icon", new Vector2(0f, 1f), Vector2.zero, new Vector2(28f, 28f)), WorldArt.Power());
        }

        /// <summary>점 조각으로 만들었던 아이콘을 같은 자리의 그림 한 장으로. 그림이 있으면 손대지 않는다.</summary>
        public bool EnsureIcons() {
            return Merge(quitButton, WorldArt.Power()) | Merge(volumeButton, WorldArt.Speaker());
        }

        private static bool Merge(Button button, Sprite sprite) {
            var icon = button == null ? null : button.transform.Find("Icon") as RectTransform;
            if (icon == null || icon.GetComponent<Image>() != null) {
                return false;
            }
            for (int i = icon.childCount - 1; i >= 0; i--) {
                DestroyImmediate(icon.GetChild(i).gameObject);
            }
            SetIcon(icon, sprite);
            return true;
        }

        private static void SetIcon(RectTransform icon, Sprite sprite) {
            var img = icon.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
        }

        /// <summary>
        /// 가운데는 게스트 · 로그인하기만, 오른쪽 아래에 음량 · 끝내기 아이콘.
        /// 음량 버튼이 없는 화면만 한 번 옮긴다 — 그 뒤 하이어라키에서 고친 값은 그대로 둔다.
        /// </summary>
        public bool EnsureSimpleMenu() {
            if (volumeButton != null || loginButton == null) {
                return false;
            }
            if (theme != null) {
                UiKit.Theme = theme;
            }
            if (font != null) {
                UiKit.SetFont(font);
            }
            var menu = soloButton.transform.parent;
            var root = menu.parent;
            var center = new Vector2(0.5f, 0.5f);
            var size = new Vector2(200f, 30f);
            continueButton.gameObject.SetActive(false);
            Place(soloButton, center, new Vector2(0f, 17f), size, "게스트");
            Place(loginButton, center, new Vector2(0f, -17f), size, "로그인하기");
            UiKit.Highlight(soloButton, true);

            volumeButton = UiKit.MakeButton(root, "Volume Button", new Vector2(1f, 0f), new Vector2(-42f, 8f), new Vector2(28f, 28f), "", null);
            UiKit.Ghost(volumeButton);
            var icon = UiKit.Area(volumeButton.transform, "Icon", new Vector2(0f, 1f), Vector2.zero, new Vector2(28f, 28f));
            SetIcon(icon, WorldArt.Speaker());

            var shade = UiKit.Fill(root, "Volume Panel", new Color(0f, 0f, 0f, 0.55f));
            shade.raycastTarget = true;
            volumePanel = shade.gameObject;
            var box = UiKit.Box(shade.transform, "Box", center, Vector2.zero, new Vector2(240f, 170f), UiKit.Panel).transform;
            UiKit.Label(box, "Title", center, new Vector2(0f, 66f), new Vector2(200f, 18f), 14, TextAnchor.MiddleCenter, UiKit.Gold, "음량");
            musicText = Row(box, "Music", 36f, "음악 80%", out musicDown, out musicUp);
            sfxText = Row(box, "Sfx", 4f, "효과음 80%", out sfxDown, out sfxUp);
            volumeCloseButton = UiKit.MakeButton(box, "Close Button", center, new Vector2(0f, -30f), new Vector2(90f, 26f), "닫기", null);
            restartButton = UiKit.MakeButton(box, "Restart Button", center, new Vector2(0f, -64f), new Vector2(200f, 24f), "처음부터 다시", null);
            UiKit.Ghost(restartButton);
            volumePanel.SetActive(false);
            return true;
        }

        /// <summary>안내 · 음량 창의 닫는 버튼을 오른쪽 위 X 로. 이미 X 면 그대로 둔다.</summary>
        public bool EnsureCloseX() {
            bool changed = false;
            foreach (var b in new[] { loginCloseButton, volumeCloseButton }) {
                changed |= UiKit.DockClose(b, 4f, 22f);
            }
            foreach (var b in new[] { musicDown, musicUp, sfxDown, sfxUp }) {
                changed |= UiKit.Square(b, 28f);
            }
            return changed;
        }

        /// <summary>
        /// 음량 창을 플레이 설정 창과 같은 모양으로: 어두운 전체 배경 · 위쪽 제목 · 줄 카드(이름 · ◀ ▶ · 눈금 10칸 · 퍼센트).
        /// 줄 카드가 아직 없는 화면만 한 번 옮긴다 — 그 뒤 하이어라키에서 고친 값은 그대로 둔다.
        /// </summary>
        public bool EnsureVolumeLayout() {
            if (volumePanel == null || musicDown == null || sfxDown == null || musicText == null || sfxText == null) {
                return false;
            }
            var box = (RectTransform)volumePanel.transform.Find("Box");
            if (box == null || box.Find(MusicRowName) != null) {
                return false;
            }
            if (theme != null) {
                UiKit.Theme = theme;
            }
            if (font != null) {
                UiKit.SetFont(font);
            }
            volumePanel.GetComponent<Image>().color = new Color(0.06f, 0.06f, 0.1f, VolumeDim);
            box.GetComponent<Image>().enabled = false;
            box.anchorMin = Vector2.zero;
            box.anchorMax = Vector2.one;
            box.offsetMin = Vector2.zero;
            box.offsetMax = Vector2.zero;
            var heading = (RectTransform)box.Find("Title");
            if (heading != null) {
                heading.anchorMin = heading.anchorMax = new Vector2(0.5f, 1f);
                heading.anchoredPosition = new Vector2(0f, -VolumeHeadingTop);
                heading.sizeDelta = new Vector2(600f, VolumeHeadingSize + 10f);
                heading.GetComponent<Text>().fontSize = VolumeHeadingSize;
            }
            var ys = SettingsLayout.Rows();
            foreach (var arrow in new[] { (musicDown, "◀"), (musicUp, "▶"), (sfxDown, "◀"), (sfxUp, "▶") }) {
                UiKit.SetButtonText(arrow.Item1, arrow.Item2);
            }
            musicPips = VolumeRow.Build(box, "음악", ys[0], musicDown, musicUp, musicText);
            sfxPips = VolumeRow.Build(box, "효과음", ys[1], sfxDown, sfxUp, sfxText);
            ((RectTransform)restartButton.transform).anchoredPosition = new Vector2(0f, ys[1] - RestartBelow);
            return true;
        }

        /// <summary>
        /// 게스트 · 둘이서 · 로그인하기 순으로 세로로 쌓는다. 둘이서 버튼이 꺼져 있던 화면만 한 번 켜서 옮긴다 —
        /// 그 뒤 하이어라키에서 고친 값은 그대로 둔다.
        /// </summary>
        public bool EnsureCoopButton() {
            if (!Game.LocalCoopEnabled || coopButton == null || loginButton == null || soloButton == null || coopButton.gameObject.activeSelf) {
                return false;
            }
            if (theme != null) {
                UiKit.Theme = theme;
            }
            if (font != null) {
                UiKit.SetFont(font);
            }
            var center = new Vector2(0.5f, 0.5f);
            var size = new Vector2(200f, 30f);
            coopButton.gameObject.SetActive(true);
            Place(coopButton, center, new Vector2(0f, SoloY - CoopRowStep), size, "둘이서");
            Place(loginButton, center, new Vector2(0f, SoloY - 2f * CoopRowStep), size, "로그인하기");
            UiKit.Highlight(coopButton, false);
            return true;
        }

        private const float SoloY = 17f;           // 게스트 줄 높이
        private const float CoopRowStep = 34f;     // 메뉴 버튼 줄 간격

        // 씬에 이미 놓인 줄 카드에서 눈금 칸을 이름으로 찾는다
        private void AdoptVolumePips() {
            var box = volumePanel == null ? null : volumePanel.transform.Find("Box");
            var music = box == null ? null : box.Find(MusicRowName);
            var sfx = box == null ? null : box.Find("효과음 Row");
            if (music != null && sfx != null) {
                musicPips = VolumeRow.PipsOf(music);
                sfxPips = VolumeRow.PipsOf(sfx);
            }
        }

        private static Text Row(Transform box, string name, float y, string text, out Button down, out Button up) {
            var center = new Vector2(0.5f, 0.5f);
            down = UiKit.MakeButton(box, name + " Down", center, new Vector2(-80f, y), new Vector2(28f, 28f), "\u2212", null);
            up = UiKit.MakeButton(box, name + " Up", center, new Vector2(80f, y), new Vector2(28f, 28f), "+", null);
            return UiKit.Label(box, name + " Text", center, new Vector2(0f, y), new Vector2(120f, 18f), 13, TextAnchor.MiddleCenter, UiKit.Paper, text);
        }

        private void ShowVolume(bool show) {
            volumePanel.SetActive(show);
            restartAsked = false;
            restartButton.gameObject.SetActive(hasSave);
            UiKit.SetButtonText(restartButton, "처음부터 다시");
            ChangeVolume(0f, 0f);
            UiKit.Select(show ? volumeCloseButton : volumeButton);
        }

        // 바꾼 값은 바로 저장해 게임 안 설정과 같이 쓴다
        private void ChangeVolume(float music, float sfx) {
            var repo = SceneServices.CreateSettings();
            var s = repo.Load();
            if (music != 0f || sfx != 0f) {
                s = s.With(music: Mathf.Clamp01(s.Music + music), sfx: Mathf.Clamp01(s.Sfx + sfx));
                repo.Save(s);
                SceneMusic.SetVolume(s.Music);
            }
            musicText.text = $"{Mathf.RoundToInt(s.Music * 100f)}%";
            sfxText.text = $"{Mathf.RoundToInt(s.Sfx * 100f)}%";
            if (musicPips != null) {
                VolumeRow.Fill(musicPips, s.Music);
                VolumeRow.Fill(sfxPips, s.Sfx);
            }
        }

        // 저장을 덮어쓰게 되므로 두 번 눌러야 한다
        private void AskRestart() {
            if (!restartAsked) {
                restartAsked = true;
                UiKit.SetButtonText(restartButton, "한 번 더 누르면 새로 시작");
                return;
            }
            SceneFlow.ToCharacter(GameMode.Solo);
        }

        private void ShowLoginNotice(bool show) {
            loginNotice.SetActive(show);
            UiKit.Select(show ? loginCloseButton : loginButton);
        }

        private static void Bind(Button b, UnityEngine.Events.UnityAction action) {
            if (b != null) {
                b.onClick.AddListener(Sfx.Click);
                b.onClick.AddListener(action);
            }
        }

        // 지난번 외형의 주인공을 부품 그림으로 겹쳐 만든다 (씬의 그림은 편집 화면용)
        private void LoadHero() {
            if (SceneServices.LoadConfig() is not Result<GameConfig, ConfigFailure>.Success ok) {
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
            if (heroImage == null || (loginNotice != null && loginNotice.activeSelf) || (volumePanel != null && volumePanel.activeSelf) || OverButton(screenPoint)) {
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
