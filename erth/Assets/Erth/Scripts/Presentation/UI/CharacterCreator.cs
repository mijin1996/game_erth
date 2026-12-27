using System.Collections.Generic;
using System.Linq;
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
    /// 캐릭터 만들기 씬: 이름 하나만 정한다. 모습은 기본 모습 고정이고 꾸미기는 상점의 옷장에서 산다.
    /// 왼쪽 큰 미리보기(기본 모습), 이름 입력. 화면 조각은 씬에 놓여 있고 여기서는 연결 · 갱신만 한다. (예전 단계 · 선택지 조각이 씬에 남아 있어도 숨긴다)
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
        [Tooltip("마을 이름 칸. 비워 두면 이름 칸 아래에 만든다 (비우고 시작하면 '{닉네임}의 마을')")]
        public InputField villageField;
        public Button prevButton;
        public Button nextButton;
        public Button randomButton;
        public Button quickStartButton;
        [Tooltip("난이도 고르기. 비워 두면 실행할 때 아래 가운데에 만든다")]
        public Button difficultyButton;
        [Tooltip("미리보기 방향 넘기기: 앞 → 왼쪽 → 뒤 → 오른쪽")]
        public Button viewPrevButton;
        public Button viewNextButton;
        public Text viewLabel;

        private const float IdleFps = 1.2f;
        private const float WalkFps = 8f;
        private const float StickDeadZone = 0.3f;
        /// <summary>화살표로 넘기는 방향 순서 (0 앞 · 1 왼쪽 · 2 뒤 · 3 오른쪽).</summary>
        public static readonly string[] ViewNames = { "앞", "좌", "뒤", "우" };

        private LookSpec spec;
        private Look look = Look.Default;
        private int step;
        private int view;
        private IReadOnlyList<DifficultySpec> difficulties = DifficultyService.Defaults;
        private DifficultyId difficulty = DifficultyId.Normal;
        private HeroFrames frames;
        private readonly List<Image> dots = new List<Image>();
        private LookOption[] options = new LookOption[0];

        private void Awake() {
            Time.timeScale = 1f;
            if (theme != null) {
                UiKit.Theme = theme;
            }
            if (font != null) {
                UiKit.SetFont(font);
            }
            UiKit.EnsureEventSystem();
            if (SceneServices.LoadConfig() is Result<GameConfig, ConfigFailure>.Success ok) {
                spec = ok.Data.Look;
                difficulties = ok.Data.Difficulties;
            }
            look = Look.Default;   // 시작 모습은 기본 모습 고정
            if (nameField != null && GameSession.PlayerName != GameSession.DefaultName) {
                nameField.text = GameSession.PlayerName;
            }
            EnsureVillageField();
            Bind(prevButton, Prev);
            Bind(nextButton, Next);
            Bind(randomButton, Randomize);
            Bind(quickStartButton, Finish);
            Bind(viewPrevButton, () => TurnView(-1));
            Bind(viewNextButton, () => TurnView(1));
            EnsureDifficultyButton();
            Bind(difficultyButton, NextDifficulty);
            RefreshDifficulty();
            TurnView(0);
            HideOldSteps();
            ShowStep(CreatorSteps.All.Count - 1);
        }

        // ---------- 마을 이름 ----------
        private const float VillageFieldGap = 10f;

        /// <summary>마을 이름 칸 — 씬에 없으면 이름 칸을 본떠 바로 아래에 더한다 (씬에 놓인 칸은 그대로 쓴다).</summary>
        private void EnsureVillageField() {
            if (villageField != null || nameField == null) {
                return;
            }
            var copy = Instantiate(nameField.gameObject, nameField.transform.parent);
            copy.name = "Village Input";
            var rect = (RectTransform)copy.transform;
            var source = (RectTransform)nameField.transform;
            rect.anchoredPosition = source.anchoredPosition + new Vector2(0f, -(source.rect.height + VillageFieldGap));
            villageField = copy.GetComponent<InputField>();
            villageField.text = "";
            if (villageField.placeholder is Text hint) {
                hint.text = "마을 이름 (8자까지, 비우면 ○○의 마을)";
            }
        }

        // ---------- 난이도 ----------
        public static string DifficultyLabel(DifficultySpec d) {
            if (d.XpScale > 1f) {
                return $"난이도: {d.Name} (어려움 · 경험치 +{Mathf.RoundToInt((d.XpScale - 1f) * 100f)}%)";
            }
            return d.DamagesBuildings ? $"난이도: {d.Name}" : $"난이도: {d.Name} (쉬움 · 파손 없음)";
        }

        private void EnsureDifficultyButton() {
            if (difficultyButton == null && nextButton != null) {
                difficultyButton = UiKit.MakeButton(nextButton.transform.parent, "Difficulty", new Vector2(0.5f, 0f),
                    new Vector2(0f, 14f), new Vector2(260f, 26f), "난이도: 보통", null);
            }
        }

        private void NextDifficulty() {
            difficulty = DifficultyService.Next(difficulties, difficulty);
            RefreshDifficulty();
        }

        private void RefreshDifficulty() {
            SetLabel(difficultyButton, DifficultyLabel(DifficultyService.Find(difficulties, difficulty)));
        }

        // 옛 6단계 조각(점 · 선택지 · 무작위 · 바로 시작)을 숨긴다. 씬에서 지워도 된다
        private void HideOldSteps() {
            foreach (var go in new Component[] { optionsArea, dotsArea, randomButton, quickStartButton }) {
                if (go != null) {
                    go.gameObject.SetActive(false);
                }
            }
        }

        // ---------- 단계 ----------
        private void ShowStep(int index) {
            step = Mathf.Clamp(index, 0, CreatorSteps.All.Count - 1);
            var s = CreatorSteps.All[step];
            if (stepTitle != null) {
                stepTitle.text = "이름을 정해요";
            }
            if (stepHint != null) {
                stepHint.text = s.Hint;
            }
            if (nameGroup != null) {
                nameGroup.SetActive(s.IsName);
            }
            // 버튼 글자(◀ ▶ 등)는 씬에서 고친 그대로 둔다
            for (int i = 0; i < dots.Count; i++) {
                dots[i].color = i == step ? UiKit.Theme.button : i < step ? UiKit.Theme.good : UiKit.Theme.ghostButton;
            }
            ShowGroup();
            RefreshOptions();
            RefreshPreview();
            if (s.IsName && nameField != null) {
                nameField.Select();
            } else {
                // 버튼이 선택돼 있으면 Enter 로 눌리므로 패드가 있을 때만 선택한다
                EventSystem.current?.SetSelectedGameObject(Gamepad.current != null ? nextButton.gameObject : null);
            }
        }

        private void Prev() {
            SceneFlow.ToTitle();
        }

        private void Next() {
            Finish();
        }

        private void Finish() {
            GameSession.RequestNew(nameField != null ? nameField.text : "", look, difficulty, villageField != null ? villageField.text : "");
            SceneFlow.ToPrologue();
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
            RefreshOptions();
            RefreshPreview();
        }

        private void Pick(LookPart part, int value) {
            look = look.With(part, value);
            RefreshOptions();
            RefreshPreview();
        }

        // ---------- 선택지 (씬에 놓인 것) ----------
        private void WireOptions() {
            if (optionsArea != null) {
                options = optionsArea.GetComponentsInChildren<LookOption>(true);
            }
            foreach (var o in options) {
                var option = o;
                var b = option.GetComponent<Button>();
                b.onClick.AddListener(() => {
                    Sfx.Click();
                    Pick(option.part, option.value);
                });
            }
            if (dotsArea != null) {
                foreach (Transform child in dotsArea) {
                    dots.Add(child.GetComponent<Image>());
                }
            }
        }

        // 지금 단계의 묶음만 켠다
        private void ShowGroup() {
            if (optionsArea == null) {
                return;
            }
            var parts = CreatorSteps.All[step].Parts;
            foreach (Transform group in optionsArea) {
                var first = group.GetComponentInChildren<LookOption>(true);
                group.gameObject.SetActive(first != null && parts.Any(p => p.part == first.part));
            }
        }

        // 색 · 이름은 데이터를 따르고, 자리와 크기는 씬을 따른다
        private void RefreshOptions() {
            if (spec == null) {
                if (stepHint != null) {
                    stepHint.text = "데이터 파일을 읽지 못했어요";
                }
                return;
            }
            foreach (var o in options) {
                bool exists = o.value < Look.CountOf(o.part, spec);
                o.gameObject.SetActive(exists);
                if (!exists) {
                    continue;
                }
                bool on = look.Get(o.part) == o.value;
                if (CreatorSteps.IsColor(o.part)) {
                    MarkSwatch(o, on);
                } else {
                    var b = o.GetComponent<Button>();
                    UiKit.SetButtonText(b, CreatorSteps.NameOf(o.part, o.value, spec));
                    UiKit.Highlight(b, on);
                }
            }
        }

        private void MarkSwatch(LookOption o, bool on) {
            var img = o.GetComponent<Image>();
            img.color = Pal.Hex(CreatorSteps.Colors(o.part, spec)[o.value]);
            var old = o.GetComponent<Outline>();
            if (old != null) {
                old.enabled = false;
            }
            img.rectTransform.localScale = Vector3.one * (on ? 1.12f : 1f);
        }

        // ---------- 미리보기 ----------
        // 화살표를 누를 때마다 방향이 바뀐다 (끝에서 처음으로 이어짐)
        private void TurnView(int delta) {
            view = ((view + delta) % ViewNames.Length + ViewNames.Length) % ViewNames.Length;
            if (viewLabel != null) {
                viewLabel.text = ViewNames[view];
            }
        }

        /// <summary>좌우를 누르는 동안만 그쪽 옆모습으로 걷고, 아니면 고른 방향(0 앞 · 1 왼쪽 · 2 뒤 · 3 오른쪽)으로 서 있는다.</summary>
        public static (Sprite sprite, bool left) Preview(HeroFrames frames, float move, float time, int view = 0) {
            if (move == 0f) {
                var idle = view == 0 ? frames.Front.Idle : view == 2 ? frames.Back.Idle : frames.Idle;
                return (idle[Mathf.FloorToInt(time * IdleFps) % idle.Length], view == 1);
            }
            return (frames.Walk[Mathf.FloorToInt(time * WalkFps) % frames.Walk.Length], move < 0f);
        }

        private void RefreshPreview() {
            if (spec == null || preview == null) {
                return;
            }
            frames = HeroArt.Build(look, spec);
            preview.color = Color.white;
        }

        private void Update() {
            var kb = Keyboard.current;
            if (kb != null) {
                bool typing = (nameField != null && nameField.isFocused) || (villageField != null && villageField.isFocused);
                // 다음은 화면의 버튼으로만 (Esc 는 이전)
                if (kb.escapeKey.wasPressedThisFrame && !typing) {
                    Prev();
                }
            }
            AnimatePreview();
        }

        private void AnimatePreview() {
            if (frames == null || preview == null) {
                return;
            }
            var (sprite, left) = Preview(frames, ReadMove(), Time.unscaledTime, view);
            preview.sprite = sprite;
            preview.rectTransform.localScale = new Vector3(left ? -1f : 1f, 1f, 1f);
        }

        // -1 왼쪽, 1 오른쪽. 이름을 치는 중의 글자 키는 이동이 아니다
        private float ReadMove() {
            if ((nameField != null && nameField.isFocused) || (villageField != null && villageField.isFocused)) {
                return 0f;
            }
            float move = 0f;
            var kb = Keyboard.current;
            if (kb != null) {
                move += kb.dKey.isPressed ? 1f : 0f;
                move -= kb.aKey.isPressed ? 1f : 0f;
            }
            var pad = Gamepad.current;
            if (move == 0f && pad != null && Mathf.Abs(pad.leftStick.x.ReadValue()) > StickDeadZone) {
                move = Mathf.Sign(pad.leftStick.x.ReadValue());
            }
            return move;
        }

        // 씬에서 비워 둔 버튼은 건너뛴다 (비운 칸은 Unity 의 가짜 null 이라 ?. 를 쓰지 않음)
        private static void Bind(Button b, UnityEngine.Events.UnityAction action) {
            if (b != null) {
                b.onClick.AddListener(Sfx.Click);
                b.onClick.AddListener(action);
            }
        }

        private static void SetLabel(Button b, string text) {
            if (b != null) {
                UiKit.SetButtonText(b, text);
            }
        }
    }
}
