using Erth.Input;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 모바일 화면 조작: 왼쪽 가상 스틱 + 오른쪽 버튼. 누른 값은 Game.Touch(TouchSource)로 들어가
    /// 키보드·패드와 똑같은 PlayerCommands가 된다. PC에서는 꺼져 있다.
    /// </summary>
    public sealed class TouchControls : MonoBehaviour {
        public static bool ForceInEditor;

        private Canvas canvas;

        public bool Enabled => Application.isMobilePlatform || ForceInEditor || (Touchscreen.current != null && Mouse.current == null);

        private void Awake() {
            canvas = UiKit.MakeCanvas(transform, "TouchCanvas", 20);
            var t = canvas.transform;
            var th = UiKit.Theme;
            var stickBase = UiKit.Circle(t, "Stick", new Vector2(0f, 0f), new Vector2(24f, 24f), 96f, new Color(1f, 1f, 1f, 0.16f));
            var knob = UiKit.Circle(stickBase.transform, "Knob", new Vector2(0.5f, 0.5f), Vector2.zero, 40f, new Color(1f, 1f, 1f, 0.45f));
            stickBase.gameObject.AddComponent<TouchStick>().Bind(knob.rectTransform);
            Btn(t, "attack", "공격", new Vector2(-24f, 24f), 52f, th.touchAttack);
            Btn(t, "jump", "점프", new Vector2(-84f, 30f), 40f, th.touchJump);
            Btn(t, "roll", "구르기", new Vector2(-30f, 84f), 40f, th.touchRoll);
            Btn(t, "cast", "마법", new Vector2(-84f, 80f), 40f, th.touchMagic);
            Btn(t, "element", "속성", new Vector2(-132f, 54f), 34f, th.touchElement);
            Btn(t, "swap", "무기", new Vector2(-132f, 14f), 34f, th.touchWeapon);
            Btn(t, "build", "건설", new Vector2(-24f, 140f), 34f, th.touchBuild);
            var pause = UiKit.MakeButton(t, "Pause", new Vector2(1f, 1f), new Vector2(-6f, -52f), new Vector2(52f, 22f), "일시정지", () => Game.I.Overlays.TogglePause());
            pause.GetComponentInChildren<Text>().fontSize = 10;
            UiKit.Ghost(pause);
            Show(false);
        }

        private static void Btn(Transform parent, string id, string label, Vector2 pos, float size, Color color) {
            var img = UiKit.Circle(parent, id, new Vector2(1f, 0f), pos, size, color);
            UiKit.Label(img.transform, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size), 11, TextAnchor.MiddleCenter, Color.white, label);
            img.gameObject.AddComponent<TouchButton>().Id = id;
        }

        public void Show(bool on) {
            canvas.gameObject.SetActive(on && Enabled);
        }

        /// <summary>누르는 동안 TouchSource에 알리는 버튼.</summary>
        private sealed class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler {
            public string Id;

            public void OnPointerDown(PointerEventData e) {
                Game.I.Touch.Press(Id);
                transform.localScale = Vector3.one * 0.9f;
            }

            public void OnPointerUp(PointerEventData e) {
                Game.I.Touch.Release(Id);
                transform.localScale = Vector3.one;
            }
        }

        /// <summary>끌면 방향이 되는 가상 스틱.</summary>
        private sealed class TouchStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler {
            private RectTransform knob;
            private RectTransform area;

            public void Bind(RectTransform knobRect) {
                knob = knobRect;
                area = (RectTransform)transform;
            }

            public void OnPointerDown(PointerEventData e) {
                OnDrag(e);
            }

            public void OnDrag(PointerEventData e) {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out var local);
                float radius = area.rect.width * 0.5f;
                var v = Vector2.ClampMagnitude((local - area.rect.center) / radius, 1f);
                knob.anchoredPosition = v * (radius - 16f);
                Game.I.Touch.Stick = v;
            }

            public void OnPointerUp(PointerEventData e) {
                knob.anchoredPosition = Vector2.zero;
                Game.I.Touch.Stick = Vector2.zero;
            }
        }
    }
}
