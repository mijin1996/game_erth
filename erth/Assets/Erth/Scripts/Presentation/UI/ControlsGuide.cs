using System;
using System.Collections.Generic;
using Erth.Art;
using Erth.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    public enum GuideAction {
        None,
        Move,
        Attack,
        Jump,
        Roll,
        Magic,
        Element,
        Weapon,
        Build
    }

    /// <summary>조작법 카드 한 칸: 키 그림 + 짧은 이름 + 한 줄 설명.</summary>
    [Serializable]
    public sealed class GuideTile {
        [Tooltip("짧은 이름 (예: 공격)")]
        public string label;

        [Tooltip("키보드 · 마우스 키 — 띄어쓰기로 키 하나씩, / 는 '또는' (예: F / 왼클릭)")]
        public string keys;

        [Tooltip("휴대폰 · 태블릿에서 보일 버튼 이름 (예: 공격 버튼)")]
        public string touch;

        [Tooltip("한 줄 설명 (비워도 됨)")]
        public string tip;

        [Tooltip("해 보면 ✓ 로 넘어가는 동작")]
        public GuideAction action;

        [Tooltip("켜면 '직접 해 보기' 단계 (해 보면 ✓ 하고 다음으로), 끄면 마지막 '이것도 있어요' 화면에 모아 보여 줌")]
        public bool inHintBar;

        public GuideTile(string label, string keys, string touch, string tip, GuideAction action, bool inHintBar) {
            this.label = label;
            this.keys = keys;
            this.touch = touch;
            this.tip = tip;
            this.action = action;
            this.inHintBar = inHintBar;
        }
    }

    /// <summary>
    /// 처음 하는 사람에게 조작법을 대화 대신 반투명 화면 위 큰 키 그림으로 하나씩 보여 준다.
    /// 게임은 멈추지 않아 바로 따라 해 볼 수 있고, 해 보면 ✓ 와 함께 다음 키로 넘어간다 (Tab 건너뛰기).
    /// 마지막에 나머지 키(마법 · 속성 · 무기 · 건설)를 한 화면에 모아 보여 주고, 게임 중 H 로 그 화면을 다시 본다.
    /// 씬의 게임 (Game)/조작법 안내 에 붙어 있어 단계 · 글자 크기 · 어둡기를 인스펙터에서 고친다.
    /// </summary>
    public sealed class ControlsGuide : MonoBehaviour {
        [Header("처음 플레이")]
        [Tooltip("처음 시작할 때(인트로 뒤) 조작 익히기 보이기")]
        public bool showOnFirstPlay = true;

        [Tooltip("에디터에서 확인용: 이미 본 적 있어도 새 이야기를 시작할 때마다 보이기")]
        public bool showEveryTimeInEditor;

        [Tooltip("언제든 '모든 조작' 화면을 다시 여는 키")]
        public Key reopenKey = Key.H;

        [Tooltip("단계 건너뛰기 키")]
        public Key skipKey = Key.Tab;

        [Header("글자 · 키 크기 (단계 화면의 글자 크기와 뒤 화면 어둡기는 하이어라키 `Guide` 조각에서 고쳐요)")]
        [Range(16, 72)] public int keyFontSize = 40;
        [Tooltip("'이것도 있어요' 화면의 이름 글자 크기 (단계 화면의 이름은 씬의 글자 크기를 따라요)")]
        [Range(14, 56)] public int labelFontSize = 28;

        [Tooltip("해 본 뒤 ✓ 를 보여 주고 다음으로 넘어가기까지 (초)")]
        [Range(0.2f, 2f)]
        public float checkSeconds = 0.6f;

        [Tooltip("휴대폰 · 태블릿: 화면을 누르면 다음으로 (이 시간이 지난 뒤부터, 초)")]
        [Range(0.3f, 3f)]
        public float touchAdvanceAfter = 1f;

        [Header("화면 조각 (하이어라키에서 고치기 — 키 칸은 실행 때 단계마다 그려져요)")]
        public Canvas canvas;
        public GameObject screen, stepRoot, summaryRoot;
        public Text counterText, labelText, tipText, howText, summaryTitleText, summaryHowText;
        public RectTransform keysArea, summaryArea;

        [Header("단계 (위에서부터 차례로)")]
        public List<GuideTile> tiles = DefaultTiles();

        private const float KeyHeight = 1.25f; // 키 칸 높이 = 글자 크기 × 이 값
        private const float SummaryRowGap = 10f;

        private readonly List<GuideTile> steps = new List<GuideTile>();
        private readonly List<GuideTile> extras = new List<GuideTile>();
        private int index;
        private bool summary;
        private bool firstTime;
        private float shownAt;
        private float doneAt = -1f;
        private readonly List<Image> caps = new List<Image>();

        private bool isOpen;
        private bool fromMenu;   // 메뉴(일시정지 중)에서 연 화면은 멈춘 동안에도 보인다
        private Action menuClosed;

        public bool IsOpen => isOpen;

        public static List<GuideTile> DefaultTiles() {
            return new List<GuideTile> {
                new GuideTile("이동", "W A S D", "왼쪽 스틱", "계속 걸으면 달리기", GuideAction.Move, true),
                new GuideTile("공격 · 말 걸기", "F / 왼클릭", "공격 버튼", "나무 · 바위도 캐요", GuideAction.Attack, true),
                new GuideTile("점프", "Space", "점프 버튼", "탄을 뛰어넘어요", GuideAction.Jump, true),
                new GuideTile("구르기", "C", "구르기 버튼", "구르는 동안 무적", GuideAction.Roll, true),
                new GuideTile("마법", "V / 오른클릭", "마법 버튼", "이야기를 진행하면 배워요", GuideAction.Magic, false),
                new GuideTile("속성 바꾸기", "E", "속성 버튼", "다른 속성끼리 조합!", GuideAction.Element, false),
                new GuideTile("무기 바꾸기", "Q", "무기 버튼", "검 · 망치 · 활", GuideAction.Weapon, false),
                new GuideTile("건설", "Z", "건설 버튼", "마을 땅 안에서", GuideAction.Build, false),
            };
        }

        /// <summary>모든 조작 화면에만 이어 붙는 칸 (따라 하기 단계는 아님). 씬에 구워진 칸 목록은 건드리지 않는다.</summary>
        public static List<GuideTile> MoreTiles() {
            return new List<GuideTile> {
                new GuideTile("기록", "B", "기록 버튼", "이야기 · 도감 · 재능", GuideAction.None, false),
                new GuideTile("메뉴", "Esc", "메뉴 버튼", "쉬기 · 설정 · 조작 안내", GuideAction.None, false),
                new GuideTile("마우스", "왼클릭 오른클릭", "", "왼쪽 공격 · 오른쪽 마법", GuideAction.None, false),
                new GuideTile("게임패드", "자동 인식", "", "연결하면 버튼 그림이 바뀌어요", GuideAction.None, false),
                new GuideTile("2P", "방향키 Enter", "", "둘이서 함께 — 방향키 · Enter 공격", GuideAction.None, false),
            };
        }

        // ---------- 열고 닫기 ----------
        /// <summary>처음 한 번만 (설정의 HelpSeen). 인트로 대화가 끝나면 이야기 쪽에서 부른다.</summary>
        public void ShowFirstTime() {
            var g = Game.I;
            bool forced = Application.isEditor && showEveryTimeInEditor;
            if (g == null || (g.Settings.HelpSeen && !forced) || !showOnFirstPlay) {
                return;
            }
            firstTime = true;
            steps.Clear();
            extras.Clear();
            foreach (var t in tiles) {
                (t.inHintBar && t.action != GuideAction.None ? steps : extras).Add(t);
            }
            index = 0;
            summary = steps.Count == 0;
            Rebuild();
        }

        /// <summary>모든 조작을 한 화면에 (H).</summary>
        public void ShowAll() {
            steps.Clear();
            extras.Clear();
            extras.AddRange(tiles);
            foreach (var more in MoreTiles()) {
                if (!tiles.Exists(t => t.label == more.label)) {
                    extras.Add(more);
                }
            }
            summary = true;
            Rebuild();
        }

        /// <summary>설정 창의 '조작 안내': 모든 조작 화면을 멈춘 메뉴 위에서 보이고, 닫으면 돌아갈 곳을 부른다.</summary>
        public void ShowAllFromMenu(Action onClosed) {
            fromMenu = true;
            menuClosed = onClosed;
            ShowAll();
        }

        public void Dismiss() {
            if (isOpen) {
                Close();
            }
        }

        private void Close() {
            if (screen != null) {
                screen.SetActive(false);
            }
            isOpen = false;
            caps.Clear();
            if (fromMenu) {
                fromMenu = false;
                var back = menuClosed;
                menuClosed = null;
                back?.Invoke();
            }
            var g = Game.I;
            if (firstTime && g != null) {
                firstTime = false;
                g.ApplySettings(g.Settings.With(helpSeen: true));
                g.Hud.Toast($"조작법은 언제든 {reopenKey} 키로 다시 볼 수 있어요");
            }
        }

        private void NextStep() {
            doneAt = -1f;
            index++;
            if (index >= steps.Count) {
                if (extras.Count == 0) {
                    Close();
                    return;
                }
                summary = true;
            }
            Rebuild();
        }

        // ---------- 매 프레임 ----------
        private void Update() {
            var g = Game.I;
            var kb = Keyboard.current;
            if (!IsOpen) {
                if (kb != null && reopenKey != Key.None && kb[reopenKey].wasPressedThisFrame && g != null && g.Running && !g.Paused) {
                    ShowAll();
                }
                return;
            }
            // 대화 · 메뉴가 열리면 잠시 숨김
            bool blocked = g != null && g.Paused && !fromMenu;
            screen.SetActive(!blocked);
            if (blocked) {
                return;
            }
            if (Kind() != shownKind) {
                Redraw();
            }
            float since = Time.unscaledTime - shownAt;
            if (summary) {
                if (since > 0.6f && AnyPressed()) {
                    Close();
                }
                return;
            }
            if (doneAt >= 0f) {
                if (Time.unscaledTime - doneAt >= checkSeconds) {
                    NextStep();
                }
                return;
            }
            bool skip = kb != null && skipKey != Key.None && kb[skipKey].wasPressedThisFrame;
            bool touchNext = IsTouch() && since > touchAdvanceAfter && Touched();
            if (skip || touchNext || Did(steps[index].action)) {
                MarkDone();
            }
        }

        private void MarkDone() {
            doneAt = Time.unscaledTime;
            foreach (var c in caps) {
                if (c != null) {
                    c.color = UiKit.Theme.good;
                    c.rectTransform.localScale = Vector3.one * 1.15f;
                }
            }
            Game.I?.Sfx.Play("pick");
        }

        // ---------- 그리기 ----------
        /// <summary>안내 화면 조각을 만든다 (씬에 미리 놓을 때와 실행 때 없을 때 같은 모양). 편집 화면에는 견본 키 칸이 보인다.</summary>
        public void CreateLayout(Transform canvasT) {
            var th = UiKit.Theme;
            var c = new Vector2(0.5f, 0.5f);
            var dimImage = UiKit.Fill(canvasT, "Guide", new Color(0f, 0f, 0f, 0.5f));
            dimImage.raycastTarget = false; // 뒤 게임을 그대로 조작할 수 있게
            screen = dimImage.gameObject;

            stepRoot = UiKit.Stretch(screen.transform, "Step").gameObject;
            var s = stepRoot.transform;
            counterText = UiKit.Label(s, "Counter", c, new Vector2(0f, 74f), new Vector2(400f, 20f), 14, TextAnchor.MiddleCenter, th.gold, "조작 익히기  2 / 4");
            labelText = UiKit.Label(s, "Label", c, new Vector2(0f, 40f), new Vector2(560f, 36f), 28, TextAnchor.MiddleCenter, th.paper, "공격 · 말 걸기");
            keysArea = UiKit.Area(s, "Keys", c, new Vector2(0f, -4f), new Vector2(560f, 50f));
            Keycaps(keysArea, "F / 왼클릭", Vector2.zero, keyFontSize, false, null);
            tipText = UiKit.Label(s, "Tip", c, new Vector2(0f, -54f), new Vector2(560f, 22f), 16, TextAnchor.MiddleCenter, th.muted, "나무 · 바위도 캐요");
            howText = UiKit.Label(s, "How", c, new Vector2(0f, -84f), new Vector2(560f, 16f), 12, TextAnchor.MiddleCenter, th.muted, "직접 해 보면 다음으로 · Tab 건너뛰기");

            summaryRoot = UiKit.Stretch(screen.transform, "Summary").gameObject;
            var m = summaryRoot.transform;
            summaryTitleText = UiKit.Label(m, "Title", c, new Vector2(0f, 110f), new Vector2(560f, 36f), 28, TextAnchor.MiddleCenter, th.gold, "이것도 있어요");
            summaryArea = UiKit.Area(m, "Rows", c, new Vector2(0f, 10f), new Vector2(560f, 180f));
            var sample = new List<GuideTile>();
            foreach (var tile in DefaultTiles()) {
                if (!tile.inHintBar) {
                    sample.Add(tile);
                }
            }
            SummaryRows(summaryArea, sample, false);
            summaryHowText = UiKit.Label(m, "How", c, new Vector2(0f, -110f), new Vector2(560f, 16f), 13, TextAnchor.MiddleCenter, th.muted, "아무 키나 누르면 닫기 · H 다시 보기");

            summaryRoot.SetActive(false);
            screen.SetActive(false);
        }

        private void Rebuild() {
            if (canvas == null) {
                canvas = UiKit.MakeCanvas(transform, "GuideCanvas", 120);
                CreateLayout(canvas.transform);
            }
            caps.Clear();
            Clear(keysArea);
            Clear(summaryArea);
            UiKit.SnapHome(screen);   // 편집 화면에서 펼쳐 둔 자리를 실행 때 되돌린다
            screen.SetActive(true);
            isOpen = true;
            shownAt = Time.unscaledTime;
            shownKind = Kind();
            stepRoot.SetActive(!summary);
            summaryRoot.SetActive(summary);
            if (summary) {
                FillSummary();
            } else {
                FillStep(steps[index]);
            }
        }

        // 장치를 바꾸면 키 그림만 다시 그린다 (진행 · 시간은 그대로)
        private void Redraw() {
            shownKind = Kind();
            caps.Clear();
            Clear(keysArea);
            Clear(summaryArea);
            if (summary) {
                FillSummary();
            } else {
                FillStep(steps[index]);
            }
        }

        private InputKind shownKind;

        private static void Clear(RectTransform area) {
            for (int i = area.childCount - 1; i >= 0; i--) {
                var piece = area.GetChild(i).gameObject;
                if (Application.isPlaying) {
                    Destroy(piece);
                } else {
                    DestroyImmediate(piece);   // 편집 모드(테스트)에서는 Destroy 가 막혀 있다
                }
            }
        }

        // 글자와 키 칸만 채운다 (자리 · 글자 크기 · 색은 씬 그대로)
        private void FillStep(GuideTile tile) {
            bool touch = IsTouch();
            counterText.text = $"조작 익히기  {index + 1} / {steps.Count}";
            labelText.text = tile.label;
            Keycaps(keysArea, KeysOf(tile, Kind()), Vector2.zero, keyFontSize, touch, caps);
            tipText.gameObject.SetActive(!string.IsNullOrEmpty(tile.tip));
            tipText.text = tile.tip;
            howText.text = touch ? "해 보거나 화면을 누르면 다음" : $"직접 해 보면 다음으로 · {skipKey} 건너뛰기";
        }

        private void FillSummary() {
            bool touch = IsTouch();
            summaryTitleText.text = steps.Count > 0 ? "이것도 있어요" : "모든 조작";
            SummaryRows(summaryArea, extras, touch);
            summaryHowText.text = touch ? "화면을 누르면 시작" : $"아무 키나 누르면 닫기 · {reopenKey} 다시 보기";
        }

        // 남은 키를 모아 보여 준다. 4개 이하는 한 줄에 하나(크게), 많으면 두 칸으로 나누고 첫 번째 키만. 줄은 area 가운데를 기준으로 늘어선다
        private void SummaryRows(RectTransform area, List<GuideTile> items, bool touch) {
            var c = new Vector2(0.5f, 0.5f);
            var th = UiKit.Theme;
            int cols = items.Count > 4 ? 2 : 1;
            int rows = Mathf.Max(1, (items.Count + cols - 1) / cols);
            float scale = cols == 1 ? 0.7f : rows > 4 ? 0.4f : 0.5f;   // 칸이 많으면 영역 안에 들어오게 줄인다
            int keySize = Mathf.RoundToInt(keyFontSize * scale);
            int nameSize = Mathf.RoundToInt(labelFontSize * (cols == 1 ? 0.7f : 0.55f));
            float rowH = keySize * KeyHeight + (rows > 4 ? SummaryRowGap * 0.5f : SummaryRowGap);
            float top = (rows - 1) * rowH / 2f;
            for (int i = 0; i < items.Count; i++) {
                int col = i / rows, row = i % rows;
                float colX = cols == 1 ? 0f : (col == 0 ? -150f : 150f);
                float y = top - row * rowH;
                string keys = KeysOf(items[i], Kind());
                if (cols == 2) {
                    keys = keys.Split('/')[0].Trim();
                }
                UiKit.Label(area, "Extra " + i, c, new Vector2(colX - (cols == 1 ? 130f : 75f), y), new Vector2(cols == 1 ? 220f : 130f, rowH), nameSize,
                    TextAnchor.MiddleRight, th.paper, items[i].label);
                Keycaps(area, keys, new Vector2(colX + (cols == 1 ? 130f : 60f), y), keySize, touch, null);
            }
        }

        public static string KeysOf(GuideTile tile, InputKind kind) {
            if (kind == InputKind.Touch && !string.IsNullOrEmpty(tile.touch)) {
                return tile.touch;
            }
            if (kind == InputKind.Gamepad && tile.action != GuideAction.None) {
                return ControlHints.Pad(tile.action);
            }
            return tile.keys ?? "";
        }

        // 터치 화면은 누르기 전부터 터치 안내, 그 밖에는 마지막에 쓴 장치
        private static InputKind Kind() {
            if (IsTouch()) {
                return InputKind.Touch;
            }
            return ActiveDevice.Kind == InputKind.Gamepad ? InputKind.Gamepad : InputKind.Keyboard;
        }

        // "W A S D / 방향키" → [W][A][S][D] / [방향키] — 가운데 정렬, 글자 크기에 맞춰 키 칸 크기
        private static void Keycaps(Transform parent, string keys, Vector2 center, int fontSize, bool touch, List<Image> collect) {
            var parts = keys.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            float h = fontSize * KeyHeight, gap = fontSize * 0.15f, orGap = fontSize * 0.8f;
            var widths = new List<float>();
            float total = 0f;
            foreach (var p in parts) {
                float w = p == "/" ? orGap : Mathf.Max(h, TextWidth(p, fontSize) + fontSize * 0.6f);
                widths.Add(w);
                total += w + gap;
            }
            total -= gap;
            float x = center.x - total / 2f;
            var anchor = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < parts.Length; i++) {
                float w = widths[i];
                var pos = new Vector2(x + w / 2f, center.y);
                if (parts[i] == "/") {
                    UiKit.Label(parent, "Or", anchor, pos, new Vector2(w, h), Mathf.RoundToInt(fontSize * 0.5f), TextAnchor.MiddleCenter, UiKit.Theme.muted, "/");
                } else {
                    var cap = UiKit.Box(parent, "Key " + i, anchor, pos, new Vector2(w, h), touch ? UiKit.Theme.accent : UiKit.Theme.paper);
                    cap.raycastTarget = false;
                    var t = UiKit.Label(cap.transform, "Text", anchor, Vector2.zero, new Vector2(w, h), fontSize, TextAnchor.MiddleCenter, touch ? UiKit.Theme.paper : UiKit.Theme.ink, parts[i]);
                    UiKit.SetOutline(t, touch);
                    collect?.Add(cap);
                }
                x += w + gap;
            }
        }

        // 한글은 영문보다 넓게 센다 (키 칸 너비 짐작)
        private static float TextWidth(string s, int fontSize) {
            float w = 0f;
            foreach (char ch in s) {
                w += ch >= 0x1100 ? fontSize : fontSize * 0.6f;
            }
            return w;
        }

        // ---------- 입력 ----------
        private static bool IsTouch() {
            var g = Game.I;
            return g != null && g.TouchControls != null && g.TouchControls.Enabled;
        }

        private static bool Touched() {
            var touch = Touchscreen.current;
            return touch != null && touch.primaryTouch.press.wasPressedThisFrame;
        }

        private static bool AnyPressed() {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            return (kb != null && kb.anyKey.wasPressedThisFrame)
                || (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                || (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame || pad.startButton.wasPressedThisFrame))
                || Touched();
        }

        private static bool Did(GuideAction a) {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            bool K(params Key[] keys) {
                if (kb == null) {
                    return false;
                }
                foreach (var k in keys) {
                    if (kb[k].wasPressedThisFrame) {
                        return true;
                    }
                }
                return false;
            }
            switch (a) {
                case GuideAction.Move:
                    return K(Key.W, Key.A, Key.S, Key.D)
                        || (pad != null && pad.leftStick.ReadValue().magnitude > 0.5f);
                case GuideAction.Attack:
                    return K(Key.F) || (mouse != null && mouse.leftButton.wasPressedThisFrame) || (pad != null && pad.buttonWest.wasPressedThisFrame);
                case GuideAction.Jump:
                    return K(Key.Space) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
                case GuideAction.Roll:
                    return K(Key.C) || (pad != null && pad.buttonEast.wasPressedThisFrame);
                case GuideAction.Magic:
                    return K(Key.V) || (mouse != null && mouse.rightButton.wasPressedThisFrame)
                        || (pad != null && pad.rightTrigger.wasPressedThisFrame);
                case GuideAction.Element:
                    return K(Key.E) || (pad != null && pad.leftShoulder.wasPressedThisFrame);
                case GuideAction.Weapon:
                    return K(Key.Q) || (pad != null && pad.buttonNorth.wasPressedThisFrame);
                case GuideAction.Build:
                    return K(Key.Z) || (pad != null && pad.selectButton.wasPressedThisFrame);
                default:
                    return false;
            }
        }
    }
}
