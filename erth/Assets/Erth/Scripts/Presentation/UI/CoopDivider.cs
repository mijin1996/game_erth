using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>둘이서 플레이에서 화면이 갈라졌을 때 가운데에 세로 선을 긋는다 (화면 위 맨 위층).</summary>
    public sealed class CoopDivider : MonoBehaviour {
        private const int CanvasOrder = 45;
        private const float LineWidth = 3f;
        private GameObject line;

        public void Show(bool on) {
            if (line == null) {
                Build();
            }
            line.SetActive(on);
        }

        private void Build() {
            var canvas = UiKit.MakeCanvas(transform, "CoopDividerCanvas", CanvasOrder);
            canvas.GetComponent<GraphicRaycaster>().enabled = false;
            var image = UiKit.Area(canvas.transform, "Divider", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(LineWidth, 0f)).gameObject.AddComponent<Image>();
            image.color = Color.white;
            image.raycastTarget = false;
            var r = image.rectTransform;
            r.anchorMin = new Vector2(0.5f, 0f);
            r.anchorMax = new Vector2(0.5f, 1f);
            r.sizeDelta = new Vector2(LineWidth, 0f);
            line = image.gameObject;
            line.SetActive(false);
        }
    }
}
