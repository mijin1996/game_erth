using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>창은 화면 전체를 어둡게 덮지 않고 가운데 패널로 연다 — 바탕 딤 상한 · 패널 크기 상한.</summary>
    public static class WindowPanel {
        public const float MaxDim = 0.35f;     // 바탕은 뒤 화면이 비칠 만큼만
        public const float MaxShare = 0.8f;    // 패널이 화면에서 차지하는 최대 비율
        public const string FrameName = "Window Frame";

        /// <summary>패널 크기를 화면(기준 해상도)의 80% 안으로 줄인다.</summary>
        public static Vector2 Fit(Vector2 size, Vector2 screen) {
            return new Vector2(Mathf.Min(size.x, screen.x * MaxShare), Mathf.Min(size.y, screen.y * MaxShare));
        }

        /// <summary>바탕 이미지의 불투명도를 상한까지 낮춘다 (더 옅은 것은 그대로, 색도 그대로).</summary>
        public static void CapDim(GameObject window) {
            if (window != null && window.TryGetComponent<Image>(out var image) && image.color.a > MaxDim) {
                var c = image.color;
                c.a = MaxDim;
                image.color = c;
            }
        }

        /// <summary>자기 틀(가운데 패널)이 있는 창만 바탕을 옅게 — 틀 없는 창은 글자가 떠 보이지 않게 둔다.</summary>
        public static void CapDimIfFramed(GameObject window) {
            if (window != null && window.transform.Find(FrameName) != null) {
                CapDim(window);
            }
        }
    }
}
