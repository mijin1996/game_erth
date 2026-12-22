using UnityEngine;
using UnityEngine.EventSystems;

namespace Erth.UI {
    /// <summary>누르는 동안 TouchSource에 알리는 화면 버튼 (하이어라키에서 id · 위치 · 색을 고친다).</summary>
    public sealed class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler {
        [Tooltip("조작 이름: attack · jump · roll · cast · element · swap · build")]
        public string id;

        public void OnPointerDown(PointerEventData e) {
            Game.I.Touch.Press(id);
            transform.localScale = Vector3.one * 0.9f;
        }

        public void OnPointerUp(PointerEventData e) {
            Game.I.Touch.Release(id);
            transform.localScale = Vector3.one;
        }
    }
}
