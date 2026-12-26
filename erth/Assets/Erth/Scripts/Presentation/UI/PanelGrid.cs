using System.Collections.Generic;
using UnityEngine;

namespace Erth.UI {
    /// <summary>편집 화면에 펼쳐 둔 창들 옆에 새 창을 놓을 자리 — 가장 오른쪽 한 칸 더, 맨 윗줄.</summary>
    public static class PanelGrid {
        public const float FallbackStep = 800f;

        public static Vector2 NextColumn(IReadOnlyList<Vector2> placed) {
            if (placed.Count == 0) {
                return Vector2.zero;
            }
            float minX = placed[0].x, maxX = placed[0].x, top = placed[0].y;
            foreach (var p in placed) {
                minX = Mathf.Min(minX, p.x);
                maxX = Mathf.Max(maxX, p.x);
                top = Mathf.Max(top, p.y);
            }
            float step = maxX > minX ? maxX - minX : FallbackStep;
            return new Vector2(maxX + step, top);
        }
    }
}
