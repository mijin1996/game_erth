using System.Linq;
using Erth.Fx;
using Erth.Input;
using Erth.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    public class MobileInputFeelTests {
        // 48dp: 높이 360dp 휴대폰에서 화면 조각 1단위 ≈ 1.15dp
        private const float MinTouchSize = 42f;

        private static Rect ScreenRect(RectTransform r) {
            // 앵커가 한 점인 버튼: 그 모서리 기준의 차지 칸
            var min = r.anchoredPosition - Vector2.Scale(r.pivot, r.sizeDelta);
            return new Rect(min, r.sizeDelta);
        }

        private static void AssertTouchSizes(TouchControls touch) {
            var buttons = touch.canvas.GetComponentsInChildren<TouchButton>(true)
                .Select(b => (RectTransform)b.transform).ToList();
            foreach (var r in buttons.Append((RectTransform)touch.pauseButton.transform)) {
                Assert.GreaterOrEqual(Mathf.Min(r.sizeDelta.x, r.sizeDelta.y), MinTouchSize, r.name);
            }
            if (touch.recordButton != null) {
                var record = (RectTransform)touch.recordButton.transform;
                var pause = (RectTransform)touch.pauseButton.transform;
                Assert.GreaterOrEqual(Mathf.Min(record.sizeDelta.x, record.sizeDelta.y), MinTouchSize, "기록 버튼 크기");
                Assert.IsFalse(ScreenRect(record).Overlaps(ScreenRect(pause)), "기록 / 일시정지");
                foreach (var b in buttons) {
                    Assert.IsFalse(ScreenRect(record).Overlaps(ScreenRect(b)), "기록 / " + b.name);
                }
            }
            for (int i = 0; i < buttons.Count; i++) {
                for (int j = i + 1; j < buttons.Count; j++) {
                    Assert.IsFalse(ScreenRect(buttons[i]).Overlaps(ScreenRect(buttons[j])), buttons[i].name + " / " + buttons[j].name);
                }
            }
        }

        [Test]
        public void 코드로_만든_터치_버튼은_48dp_이상이고_겹치지_않는다() {
            var go = new GameObject("touch");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var touch = go.AddComponent<TouchControls>();
                touch.canvas = canvas.AddComponent<Canvas>();
                touch.CreateLayout(canvas.transform);

                AssertTouchSizes(touch);
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 터치_화면의_기록_버튼은_일시정지_버튼_왼쪽_같은_줄에_있다() {
            var go = new GameObject("touch");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var touch = go.AddComponent<TouchControls>();
                touch.canvas = canvas.AddComponent<Canvas>();
                touch.CreateLayout(canvas.transform);

                var record = (RectTransform)touch.recordButton.transform;
                var pause = (RectTransform)touch.pauseButton.transform;
                Assert.AreEqual(TouchControls.RecordButtonName, record.name);
                Assert.AreEqual(pause.anchoredPosition.y, record.anchoredPosition.y, 0.001f);
                Assert.Less(record.anchoredPosition.x, pause.anchoredPosition.x - pause.sizeDelta.x + 0.001f, "일시정지 버튼 왼쪽");
                Assert.IsFalse(touch.EnsureRecordButton(), "두 번 만들지 않는다");
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 씬의_터치_버튼은_48dp_이상이고_겹치지_않는다() {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Play.unity", OpenSceneMode.Additive);
            try {
                var touch = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<TouchControls>(true)).First();

                AssertTouchSizes(touch);
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void 꺼진_터치_캔버스에서도_기록_버튼을_오류_없이_만든다() {
            // 터치 컨트롤이 꺼진 PC 에서는 캔버스가 꺼진 채 만들어진다 (Awake 가 늦어 Graphic 이 비던 곳)
            var go = new GameObject("touch");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var touch = go.AddComponent<TouchControls>();
                canvas.SetActive(false);
                touch.CreateLayout(canvas.transform);
                var old = canvas.transform.Find(TouchControls.RecordButtonName);
                Object.DestroyImmediate(old.gameObject);
                touch.recordButton = null;

                bool made = false;
                Assert.DoesNotThrow(() => made = touch.EnsureRecordButton());

                Assert.IsTrue(made);
                Assert.IsNotNull(touch.recordButton.image);
            } finally {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 씬에_기록_버튼이_없어도_PC에서_Play_때_오류_없이_만든다() {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Play.unity", OpenSceneMode.Additive);
            try {
                var touch = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<TouchControls>(true)).First();
                var existing = touch.pauseButton.transform.parent.Find(TouchControls.RecordButtonName);
                if (existing != null) {
                    Object.DestroyImmediate(existing.gameObject);
                }
                touch.recordButton = null;

                Assert.DoesNotThrow(() => touch.EnsureRecordButton());

                Assert.IsNotNull(touch.recordButton.image);
            } finally {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void 그림이_빈_버튼도_강조_표시가_오류를_내지_않는다() {
            var go = new GameObject("button", typeof(RectTransform));
            try {
                var button = go.AddComponent<Button>();

                Assert.DoesNotThrow(() => UiKit.Highlight(button, true));
                Assert.DoesNotThrow(() => UiKit.Ghost(button));
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 터치_캔버스도_기기_UI_배율을_따른다() {
            var before = UiKit.ReferenceResolution;
            var go = new GameObject("touch");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var scaler = canvas.AddComponent<CanvasScaler>();
                var touch = go.AddComponent<TouchControls>();
                touch.canvas = canvas.GetComponent<Canvas>();
                touch.CreateLayout(canvas.transform);
                UiKit.ReferenceResolution = new Vector2(556f, 313f);

                touch.Build();

                Assert.AreEqual(new Vector2(556f, 313f), scaler.referenceResolution);
                Assert.AreEqual(CanvasScaler.ScreenMatchMode.Expand, scaler.screenMatchMode);
            } finally {
                UiKit.ReferenceResolution = before;
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void HUD_캔버스도_기기_UI_배율을_따른다() {
            var before = UiKit.ReferenceResolution;
            var go = new GameObject("hud");
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                var scaler = canvas.AddComponent<CanvasScaler>();
                var hud = go.AddComponent<Hud>();
                hud.canvas = canvas.GetComponent<Canvas>();
                UiKit.ReferenceResolution = new Vector2(556f, 313f);

                hud.FitCanvas();

                Assert.AreEqual(new Vector2(556f, 313f), scaler.referenceResolution);
                Assert.AreEqual(CanvasScaler.ScreenMatchMode.Expand, scaler.screenMatchMode);
            } finally {
                UiKit.ReferenceResolution = before;
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void 안전_영역만큼_앵커가_안쪽으로_옮겨진다() {
            var screen = new Vector2(2400f, 1080f);
            var safe = new Rect(120f, 0f, 2280f, 1080f);

            Assert.AreEqual(new Vector2(0.05f, 0f), SafeAreaFitter.Anchor(Vector2.zero, safe, screen));
            Assert.AreEqual(new Vector2(1f, 1f), SafeAreaFitter.Anchor(Vector2.one, safe, screen));
        }

        [Test]
        public void 안전_영역을_다시_적용해도_같은_자리이고_크기는_그대로다() {
            var root = new GameObject("canvas", typeof(RectTransform));
            try {
                var child = new GameObject("button", typeof(RectTransform)).GetComponent<RectTransform>();
                child.SetParent(root.transform, false);
                child.anchorMin = child.anchorMax = Vector2.zero;
                child.sizeDelta = new Vector2(42f, 42f);
                var fitter = root.AddComponent<SafeAreaFitter>();
                var screen = new Vector2(2400f, 1080f);
                var safe = new Rect(120f, 60f, 2160f, 1020f);

                fitter.Apply(safe, screen);
                fitter.Apply(safe, screen);

                Assert.AreEqual(0.05f, child.anchorMin.x, 0.0001f);
                Assert.AreEqual(new Vector2(42f, 42f), child.sizeDelta);
                Assert.AreEqual(Vector3.one, child.localScale);
            } finally {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void 빈_묶음은_안쪽으로_옮기고_게임이_바꾼_앵커를_따른다() {
            var root = new GameObject("canvas", typeof(RectTransform));
            try {
                var group = new GameObject("group", typeof(RectTransform)).GetComponent<RectTransform>();
                group.SetParent(root.transform, false);
                group.anchorMin = Vector2.zero;
                group.anchorMax = Vector2.one;
                var fitter = root.AddComponent<SafeAreaFitter>();
                var screen = new Vector2(2400f, 1080f);
                var safe = new Rect(120f, 0f, 2160f, 1080f);

                fitter.Apply(safe, screen);
                Assert.AreEqual(0.05f, group.anchorMin.x, 0.0001f);
                group.anchorMin = group.anchorMax = new Vector2(0.5f, 0f);
                fitter.Apply(safe, screen);

                Assert.AreEqual(0.5f, group.anchorMin.x, 0.0001f);
                Assert.AreEqual(0.5f, group.anchorMax.x, 0.0001f);
            } finally {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void 흔들림_번쩍임을_끄면_번쩍임이_없다() {
            var go = new GameObject("fx");
            try {
                var fx = go.AddComponent<FxSystem>();
                fx.IsFlashAllowed = () => true;
                fx.Flash(Vector2.zero, 8f, 0.1f, new[] { Color.white });
                int shown = go.transform.childCount;
                fx.IsFlashAllowed = () => false;

                fx.Flash(Vector2.zero, 8f, 0.1f, new[] { Color.white });

                Assert.AreEqual(1, shown);
                Assert.AreEqual(1, go.transform.childCount);
            } finally {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 긴_히트스톱은_짧은_것에_끊기지_않는다() {
            Assert.IsFalse(CameraRig.ShouldRestartStop(10f, 10.12f, 0.035f));
            Assert.IsTrue(CameraRig.ShouldRestartStop(10f, 10.035f, 0.12f));
            Assert.IsTrue(CameraRig.ShouldRestartStop(10f, 0f, 0.035f));
        }

        [Test]
        public void 창을_닫은_직후에는_이동만_통한다() {
            var gate = new InputGate();
            var pressed = new PlayerCommands { Move = Vector2.right, Jump = true, Attack = true, AttackHeld = true };

            gate.Block(10);
            var next = gate.Filter(pressed, 11);
            var later = gate.Filter(pressed, 12);

            Assert.AreEqual(Vector2.right, next.Move);
            Assert.IsFalse(next.Jump || next.Attack || next.AttackHeld);
            Assert.IsTrue(later.Jump && later.Attack);
        }

        [Test]
        public void 터치를_쓰면_마지막_장치가_터치가_된다() {
            ActiveDevice.Use(InputKind.Gamepad);
            var source = new TouchSource();
            source.Press("jump");
            var c = new PlayerCommands();

            source.Read(ref c);

            Assert.AreEqual(InputKind.Touch, ActiveDevice.Kind);
            ActiveDevice.Use(InputKind.Keyboard);
        }

        [Test]
        public void 안내_글자는_마지막_장치를_따른다() {
            var attack = ControlsGuide.DefaultTiles().First(t => t.action == GuideAction.Attack);

            Assert.AreEqual("F / 왼클릭", ControlsGuide.KeysOf(attack, InputKind.Keyboard));
            Assert.AreEqual("X", ControlsGuide.KeysOf(attack, InputKind.Gamepad));
            Assert.AreEqual("공격 버튼", ControlsGuide.KeysOf(attack, InputKind.Touch));
        }

        [Test]
        public void 패드_버튼_이름은_배치와_같다() {
            var labels = new[] {
                GuideAction.Jump, GuideAction.Roll, GuideAction.Magic, GuideAction.Element, GuideAction.Weapon, GuideAction.Build
            }.Select(ControlHints.Pad).ToArray();

            CollectionAssert.AreEqual(new[] { "A", "B", "RT", "LB", "Y", "Select" }, labels);
        }
    }
}
