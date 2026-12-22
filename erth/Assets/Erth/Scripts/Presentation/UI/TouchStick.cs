using UnityEngine;
using UnityEngine.EventSystems;

namespace Erth.UI {
    /// <summary>끌면 방향이 되는 가상 스틱 (조이스틱 프리팹이 없을 때 쓰는 기본 스틱).</summary>
    public sealed class TouchStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler {
        [Tooltip("스틱 가운데 둥근 손잡이")]
        public RectTransform knob;

        private RectTransform area;

        private void Awake() {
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
