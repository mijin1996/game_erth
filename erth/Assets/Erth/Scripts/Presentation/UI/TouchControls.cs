using Erth.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 모바일 화면 조작: 왼쪽 가상 스틱 + 오른쪽 버튼. 누른 값은 Game.Touch(TouchSource)로 들어가
    /// 키보드·패드와 똑같은 PlayerCommands가 된다. PC에서는 꺼져 있다.
    /// </summary>
    public sealed class TouchControls : MonoBehaviour {
        public static bool ForceInEditor;

        [Tooltip("이동 조이스틱 (Joystick Pack). 비우면 코드가 그린 스틱을 쓴다")]
        public global::Joystick joystick;

        [Header("화면 조각 (하이어라키에서 고치기)")]
        public Canvas canvas;
        public Button pauseButton;
        public Button recordButton;
        public const string RecordButtonName = "Record Button";
        private const float RecordGap = 6f;

        private Canvas stickCanvas;
        private bool bound;

        public bool Enabled => Application.isMobilePlatform || ForceInEditor || (Touchscreen.current != null && Mouse.current == null);

        private void Awake() {
            Build();
        }

        public void Build() {
            if (canvas == null) {
                canvas = UiKit.MakeCanvas(transform, "TouchCanvas", 20);
                CreateLayout(canvas.transform);
            }
            if (!bound) {
                bound = true;
                Bind();
            }
            Show(false);
        }

        /// <summary>터치 버튼 조각을 만든다 (씬에 미리 놓을 때와 실행 때 없을 때 같은 모양). 조이스틱 프리팹이 있으면 코드 스틱은 만들지 않는다.</summary>
        public void CreateLayout(Transform t) {
            var th = UiKit.Theme;
            if (joystick == null) {
                var stickBase = UiKit.Circle(t, "Stick", new Vector2(0f, 0f), new Vector2(24f, 24f), 96f, new Color(1f, 1f, 1f, 0.16f));
                var knob = UiKit.Circle(stickBase.transform, "Knob", new Vector2(0.5f, 0.5f), Vector2.zero, 40f, new Color(1f, 1f, 1f, 0.45f));
                stickBase.gameObject.AddComponent<TouchStick>().knob = knob.rectTransform;
            }
            Btn(t, "attack", "공격", new Vector2(-24f, 24f), 52f, th.touchAttack);
            Btn(t, "jump", "점프", new Vector2(-84f, 24f), 42f, th.touchJump);
            Btn(t, "roll", "구르기", new Vector2(-24f, 84f), 42f, th.touchRoll);
            Btn(t, "cast", "마법", new Vector2(-80f, 80f), 42f, th.touchMagic);
            Btn(t, "element", "속성", new Vector2(-134f, 60f), 42f, th.touchElement);
            Btn(t, "swap", "무기", new Vector2(-134f, 10f), 42f, th.touchWeapon);
            Btn(t, "build", "건설", new Vector2(-24f, 134f), 42f, th.touchBuild);
            pauseButton = UiKit.MakeButton(t, "Pause Button", new Vector2(1f, 1f), new Vector2(-6f, -52f), new Vector2(60f, 42f), "일시정지", null);
            pauseButton.GetComponentInChildren<Text>().fontSize = 10;
            UiKit.Ghost(pauseButton);
            EnsureRecordButton();
        }

        /// <summary>일시정지 버튼 바로 왼쪽의 기록 버튼 (같은 크기, 같은 줄 — 막대 · 조이스틱 · 공격 버튼과 안 겹친다). 씬에 있으면 그대로 쓴다. 새로 만들었으면 true.</summary>
        public bool EnsureRecordButton() {
            if (pauseButton == null) {
                return false;
            }
            var parent = pauseButton.transform.parent;
            if (recordButton == null) {
                var found = parent.Find(RecordButtonName);
                recordButton = found != null ? found.GetComponent<Button>() : null;
            }
            if (recordButton != null) {
                return false;
            }
            var pause = (RectTransform)pauseButton.transform;
            recordButton = UiKit.MakeButton(parent, RecordButtonName, pause.anchorMin,
                pause.anchoredPosition - new Vector2(pause.sizeDelta.x + RecordGap, 0f), pause.sizeDelta, "기록", null);
            recordButton.GetComponentInChildren<Text>().fontSize = 10;
            UiKit.Ghost(recordButton);
            return true;
        }

        // 실행 때 코드가 하는 일: 일시정지 단추 잇기, 씬의 조이스틱을 기기 UI 크기에 맞추기
        private void Bind() {
            pauseButton.onClick.AddListener(() => Game.I.Overlays.TogglePause());
            EnsureRecordButton();
            recordButton.onClick.AddListener(() => Game.I.Overlays.TryOpenRecord());
            FitDevice(canvas);
            if (joystick != null) {
                stickCanvas = joystick.GetComponentInParent<Canvas>(true);
                FitDevice(stickCanvas);
            }
        }

        private static void FitDevice(Canvas target) {
            UiKit.FitDevice(target);
            if (Application.isPlaying) {
                SafeAreaFitter.Fit(target);
            }
        }

        private static string ButtonName(string id) {
            return char.ToUpperInvariant(id[0]) + id.Substring(1) + " Button";
        }

        /// <summary>터치 버튼 이름을 "~ Button" 으로. 누름은 TouchButton.id 로 찾으므로 이름과 무관하다.</summary>
        public bool EnsureButtonNames() {
            if (canvas == null) {
                return false;
            }
            bool changed = false;
            foreach (var button in canvas.GetComponentsInChildren<TouchButton>(true)) {
                string name = ButtonName(button.id);
                changed |= button.name != name;
                button.name = name;
            }
            if (pauseButton != null && pauseButton.name != "Pause Button") {
                pauseButton.name = "Pause Button";
                changed = true;
            }
            return changed;
        }

        private static void Btn(Transform parent, string id, string label, Vector2 pos, float size, Color color) {
            var img = UiKit.Circle(parent, ButtonName(id), new Vector2(1f, 0f), pos, size, color);
            UiKit.Label(img.transform, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size), 11, TextAnchor.MiddleCenter, Color.white, label);
            img.gameObject.AddComponent<TouchButton>().id = id;
        }

        /// <summary>대화 중에는 조작 버튼을 가린다 (대화는 Next · Skip 만 쓴다).</summary>
        public void Concentrate(bool on) {
            canvas.enabled = !on;
            if (stickCanvas != null) {
                stickCanvas.enabled = !on;
            }
        }

        public void Show(bool on) {
            canvas.gameObject.SetActive(on && Enabled);
            if (stickCanvas != null) {
                stickCanvas.gameObject.SetActive(on && Enabled);
            }
        }

        private void Update() {
            if (stickCanvas == null || Game.I == null) {
                return;
            }
            bool live = stickCanvas.isActiveAndEnabled && !Game.I.Paused;
            Game.I.Touch.Stick = live ? joystick.Direction : Vector2.zero;
        }
    }
}
