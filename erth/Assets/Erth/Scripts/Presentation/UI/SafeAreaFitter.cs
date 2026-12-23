using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 캔버스 바로 아래 조각들의 앵커를 화면 안전 영역 안으로 옮긴다 (노치 · 둥근 모서리).
    /// 크기 · 배율은 건드리지 않아 도트가 흐려지지 않는다.
    /// </summary>
    public sealed class SafeAreaFitter : MonoBehaviour {
        // 원래 앵커(home)와 마지막에 넣은 앵커(set). 게임이 앵커를 바꾸면 그것이 새 home 이다
        private readonly Dictionary<RectTransform, (Vector2 homeMin, Vector2 homeMax, Vector2 setMin, Vector2 setMax)> moved =
            new Dictionary<RectTransform, (Vector2, Vector2, Vector2, Vector2)>();

        public static void Fit(Component canvasPart) {
            var canvas = canvasPart.GetComponentInParent<Canvas>(true);
            if (canvas != null && !canvas.TryGetComponent<SafeAreaFitter>(out _)) {
                canvas.gameObject.AddComponent<SafeAreaFitter>();
            }
        }

        public static Vector2 Anchor(Vector2 anchor, Rect safe, Vector2 screen) {
            return new Vector2(
                (safe.x + anchor.x * safe.width) / screen.x,
                (safe.y + anchor.y * safe.height) / screen.y);
        }

        public void Apply(Rect safe, Vector2 screen) {
            if (screen.x <= 0f || screen.y <= 0f) {
                return;
            }
            foreach (RectTransform child in transform) {
                // 화면 전체를 덮는 막(그림이 있는 것)은 노치까지 덮어야 한다. 빈 묶음은 안쪽으로
                if (child.anchorMin == Vector2.zero && child.anchorMax == Vector2.one && child.TryGetComponent<Graphic>(out _)) {
                    continue;
                }
                bool isOurs = moved.TryGetValue(child, out var at) && child.anchorMin == at.setMin && child.anchorMax == at.setMax;
                var homeMin = isOurs ? at.homeMin : child.anchorMin;
                var homeMax = isOurs ? at.homeMax : child.anchorMax;
                var min = Anchor(homeMin, safe, screen);
                var max = Anchor(homeMax, safe, screen);
                if (child.anchorMin != min || child.anchorMax != max) {
                    child.anchorMin = min;
                    child.anchorMax = max;
                }
                moved[child] = (homeMin, homeMax, child.anchorMin, child.anchorMax);
            }
        }

        private void LateUpdate() {
            Apply(Screen.safeArea, new Vector2(Screen.width, Screen.height));
        }
    }
}
