using System.Collections.Generic;
using Erth.Art;
using Erth.Data.DataSource;
using Erth.Data.Repository;
using Erth.Domain.Common;
using Erth.Domain.Model;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 캐릭터 만들기 씬: 6단계(피부 → 머리 → 눈 → 옷 → 꾸미기 → 이름)를 한 단계씩.
    /// 왼쪽 큰 미리보기, 오른쪽 그 단계의 선택지(색 동그라미 · 이름 칩). 화면 틀은 씬에 놓여 있고, 선택지만 실행 때 만든다.
    /// </summary>
    public sealed class CharacterCreator : MonoBehaviour {
        [Header("모양")]
        public UiTheme theme;
        public Font font;

        [Header("씬에 놓인 화면 조각")]
        public Image preview;
        public Text stepTitle;
        public Text stepHint;
        public RectTransform optionsArea;
        public RectTransform dotsArea;
        public GameObject nameGroup;
        public InputField nameField;
        public Button prevButton;
        public Button nextButton;
        public Button randomButton;
        public Button quickStartButton;

        [Header("선택지 크기")]
        [Range(16f, 48f)] public float swatchSize = 28f;
        [Range(18f, 36f)] public float chipHeight = 24f;
        [Range(2f, 16f)] public float gap = 6f;

        [Header("미리보기")]
        [Tooltip("서기 · 걷기 · 점프를 번갈아 보여 주는 간격 (초)")]
        [Range(1f, 6f)] public float poseSeconds = 2.5f;

        private LookSpec spec;
        private Look look = Look.Default;
        private int step;
        private HeroFrames frames;
        private float clock;
        private readonly List<Image> dots = new List<Image>();

        private void Awake() {
            Time.timeScale = 1f;
            if (theme != null) {
                UiKit.Theme = theme;
            }
            if (font != null) {
                UiKit.SetFont(font);
            }
            UiKit.EnsureEventSystem();
            if (new GameConfigRepository(new ResourcesConfigDataSource()).Load() is Result<GameConfig, ConfigFailure>.Success ok) {
                spec = ok.Data.Look;
            }
            look = spec != null ? GameSession.PlayerLook.Clamped(spec) : Look.Default;
            if (nameField != null && GameSession.PlayerName != GameSession.DefaultName) {
                nameField.text = GameSession.PlayerName;
            }
            Bind(prevButton, Prev);
            Bind(nextButton, Next);
            Bind(randomButton, Randomize);
            Bind(quickStartButton, Finish);
            BuildDots();
            ShowStep(0);
        }

        // ---------- 단계 ----------
        private void ShowStep(int index) {
            step = Mathf.Clamp(index, 0, CreatorSteps.All.Count - 1);
            var s = CreatorSteps.All[step];
            if (stepTitle != null) {
                stepTitle.text = $"{step + 1}. {s.Title}";
            }
            if (stepHint != null) {
                stepHint.text = s.Hint;
            }
            if (nameGroup != null) {
                nameGroup.SetActive(s.IsName);
            }
            SetLabel(prevButton, step == 0 ? "타이틀로" : "◀ 이전");
            SetLabel(nextButton, step == CreatorSteps.All.Count - 1 ? "시작!" : "다음 ▶");
            for (int i = 0; i < dots.Count; i++) {
                dots[i].color = i == step ? UiKit.Theme.button : i < step ? UiKit.Theme.good : UiKit.Theme.ghostButton;
            }
            BuildOptions();
            RefreshPreview();
            if (s.IsName && nameField != null) {
                nameField.Select();
            } else {
                UiKit.Select(nextButton);
            }
        }

        private void Prev() {
            if (step == 0) {
                SceneFlow.ToTitle();
                return;
            }
            ShowStep(step - 1);
        }

        private void Next() {
            if (step == CreatorSteps.All.Count - 1) {
                Finish();
                return;
            }
            ShowStep(step + 1);
        }

        private void Finish() {
            GameSession.RequestNew(nameField != null ? nameField.text : "", look);
            SceneFlow.ToPlay();
        }

        private void Randomize() {
            if (spec == null) {
                return;
            }
            foreach (var s in CreatorSteps.All) {
                foreach (var (part, _) in s.Parts) {
                    look = look.With(part, Random.Range(0, Mathf.Max(1, Look.CountOf(part, spec))));
                }
            }
            BuildOptions();
            RefreshPreview();
        }

        private void Pick(LookPart part, int value) {
            look = look.With(part, value);
            BuildOptions();
            RefreshPreview();
        }

        // ---------- 선택지 (실행 때 만듦) ----------
        private void BuildDots() {
            if (dotsArea == null) {
                return;
            }
            Clear(dotsArea);
            dots.Clear();
            int n = CreatorSteps.All.Count;
            const float size = 12f, space = 18f;
            for (int i = 0; i < n; i++) {
                var x = (i - (n - 1) / 2f) * space;
                dots.Add(UiKit.Circle(dotsArea, "Dot" + (i + 1), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), size, UiKit.Theme.ghostButton));
            }
        }

        private void BuildOptions() {
            if (optionsArea == null) {
                return;
            }
            Clear(optionsArea);
            if (spec == null) {
                UiKit.Label(optionsArea, "Error", new Vector2(0f, 1f), Vector2.zero, optionsArea.rect.size, 12, TextAnchor.UpperLeft, UiKit.Bad, "데이터 파일을 읽지 못했어요");
                return;
            }
            float width = optionsArea.rect.width;
            float y = 0f;
            foreach (var (part, label) in CreatorSteps.All[step].Parts) {
                UiKit.Label(optionsArea, "Label " + part, new Vector2(0f, 1f), new Vector2(0f, -y), new Vector2(width, 16f), 12, TextAnchor.UpperLeft, UiKit.Gold, label);
                y += 18f;
                y = CreatorSteps.IsColor(part) ? Swatches(part, y, width) : Chips(part, y, width);
                y += gap * 2f;
            }
        }

        private float Swatches(LookPart part, float y, float width) {
            var colors = CreatorSteps.Colors(part, spec);
            float x = 0f;
            for (int i = 0; i < colors.Count; i++) {
                if (x + swatchSize > width) {
                    x = 0f;
                    y += swatchSize + gap;
                }
                int value = i;
                bool on = look.Get(part) == i;
                var img = UiKit.Circle(optionsArea, "Color " + (i + 1), new Vector2(0f, 1f), new Vector2(x, -y), swatchSize, Pal.Hex(colors[i]));
                var b = img.gameObject.AddComponent<Button>();
                b.onClick.AddListener(() => Pick(part, value));
                if (on) {
                    var ring = img.gameObject.AddComponent<Outline>();
                    ring.effectColor = UiKit.Theme.button;
                    ring.effectDistance = new Vector2(3f, -3f);
                    img.rectTransform.localScale = Vector3.one * 1.12f;
                }
                x += swatchSize + gap;
            }
            return y + swatchSize;
        }

        private float Chips(LookPart part, float y, float width) {
            int count = Look.CountOf(part, spec);
            float x = 0f;
            for (int i = 0; i < count; i++) {
                string name = CreatorSteps.NameOf(part, i, spec);
                float w = Mathf.Max(44f, name.Length * 13f + 18f);
                if (x + w > width) {
                    x = 0f;
                    y += chipHeight + gap;
                }
                int value = i;
                var b = UiKit.MakeButton(optionsArea, "Chip " + i, new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, chipHeight), name, () => Pick(part, value));
                b.GetComponentInChildren<Text>().fontSize = 12;
                UiKit.Highlight(b, look.Get(part) == i);
                x += w + gap;
            }
            return y + chipHeight;
        }

        // ---------- 미리보기 ----------
        private void RefreshPreview() {
            if (spec == null || preview == null) {
                return;
            }
            frames = HeroArt.Build(look, spec);
            clock = 0f;
            preview.color = Color.white;
        }

        private void Update() {
            var kb = Keyboard.current;
            if (kb != null) {
                bool typing = nameField != null && nameField.isFocused;
                if (kb.escapeKey.wasPressedThisFrame && !typing) {
                    Prev();
                } else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) {
                    Next();
                }
            }
            AnimatePreview();
        }

        // 서기 → 걷기 → 점프를 번갈아, 몇 초마다 방향도 바꿔 옷 뒷모습 대신 양옆을 보여 준다
        private void AnimatePreview() {
            if (frames == null || preview == null) {
                return;
            }
            clock += Time.unscaledDeltaTime;
            int pose = Mathf.FloorToInt(clock / poseSeconds) % 3;
            var set = pose == 0 ? frames.Idle : pose == 1 ? frames.Walk : frames.Jump;
            if (set == null || set.Length == 0) {
                set = frames.Idle;
            }
            preview.sprite = set[Mathf.FloorToInt(clock * 8f) % set.Length];
            bool left = Mathf.FloorToInt(clock / (poseSeconds * 2f)) % 2 == 1;
            preview.rectTransform.localScale = new Vector3(left ? -1f : 1f, 1f, 1f);
        }

        // 씬에서 비워 둔 버튼은 건너뛴다 (비운 칸은 Unity 의 가짜 null 이라 ?. 를 쓰지 않음)
        private static void Bind(Button b, UnityEngine.Events.UnityAction action) {
            if (b != null) {
                b.onClick.AddListener(action);
            }
        }

        private static void SetLabel(Button b, string text) {
            if (b != null) {
                UiKit.SetButtonText(b, text);
            }
        }

        private static void Clear(RectTransform area) {
            for (int i = area.childCount - 1; i >= 0; i--) {
                Destroy(area.GetChild(i).gameObject);
            }
        }
    }
}
