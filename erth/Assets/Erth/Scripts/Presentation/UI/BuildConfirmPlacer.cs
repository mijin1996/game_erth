using System.Collections.Generic;
using UnityEngine;

namespace Erth.UI {
    /// <summary>
    /// 건물 옆에 붙는 ✓ 짓기 · ✗ 취소 단추의 자리 계산 (화면 픽셀, y 는 위로 커진다). 화면 · 건물 사각형만 받는 순수 계산이라 테스트로 고정한다.
    /// 오른쪽 → 왼쪽 → 아래 → 위 순서로 시험해, 화면 안이고 피할 자리(위 안내 글 · 모서리 단추)와 건물에 안 겹치는 첫 자리를 쓴다.
    /// </summary>
    public static class BuildConfirmPlacer {
        /// <summary>손가락으로 누르는 단추 한 변의 최소 크기(기준 단위, 약 9mm).</summary>
        public const float MinUnits = 44f;

        public enum Side { Right, Left, Below, Above }

        public readonly struct Spot {
            public readonly Rect Confirm, Cancel;
            public readonly Side Side;

            public Spot(Rect confirm, Rect cancel, Side side) {
                Confirm = confirm;
                Cancel = cancel;
                Side = side;
            }
        }

        /// <summary>단추 한 변의 픽셀 — 기준 단위를 44 아래로 줄이지 않고 화면 배율을 곱한다.</summary>
        public static float SidePixels(float units, float scale) {
            return Mathf.Max(units, MinUnits) * scale;
        }

        public static Spot Place(Rect building, float side, float gap, Rect safe, IReadOnlyList<Rect> avoid) {
            var candidates = new List<Spot>(4);
            foreach (Side s in new[] { Side.Right, Side.Left, Side.Below, Side.Above }) {
                candidates.Add(Candidate(building, side, gap, safe, s));
            }
            foreach (var c in candidates) {
                if (FitsSafe(c, safe) && !Hits(c, building) && !HitsAny(c, avoid)) {
                    return c;
                }
            }
            foreach (var c in candidates) {
                if (FitsSafe(c, safe) && !Hits(c, building)) {
                    return c;   // 피할 곳이 모든 쪽을 막으면 화면 안에 건물만 안 가리게
                }
            }
            foreach (var c in candidates) {
                if (FitsSafe(c, safe)) {
                    return c;
                }
            }
            return candidates[0];
        }

        private static Spot Candidate(Rect building, float side, float gap, Rect safe, Side where) {
            if (where == Side.Right || where == Side.Left) {
                float x = where == Side.Right ? building.xMax + gap : building.xMin - gap - side;
                float stack = side * 2f + gap;
                float bottom = Mathf.Clamp(building.center.y - stack * 0.5f, safe.yMin, Mathf.Max(safe.yMin, safe.yMax - stack));
                return new Spot(new Rect(x, bottom + side + gap, side, side), new Rect(x, bottom, side, side), where);
            }
            float pair = side * 2f + gap;
            float left = Mathf.Clamp(building.center.x - pair * 0.5f, safe.xMin, Mathf.Max(safe.xMin, safe.xMax - pair));
            float y = where == Side.Below ? building.yMin - gap - side : building.yMax + gap;
            return new Spot(new Rect(left, y, side, side), new Rect(left + side + gap, y, side, side), where);
        }

        private static bool FitsSafe(Spot c, Rect safe) {
            return Inside(safe, c.Confirm) && Inside(safe, c.Cancel);
        }

        private static bool Inside(Rect outer, Rect inner) {
            return inner.xMin >= outer.xMin - 0.01f && inner.xMax <= outer.xMax + 0.01f && inner.yMin >= outer.yMin - 0.01f && inner.yMax <= outer.yMax + 0.01f;
        }

        private static bool Hits(Spot c, Rect other) {
            return c.Confirm.Overlaps(other) || c.Cancel.Overlaps(other);
        }

        private static bool HitsAny(Spot c, IReadOnlyList<Rect> rects) {
            foreach (var r in rects) {
                if (r.width > 0f && r.height > 0f && Hits(c, r)) {
                    return true;
                }
            }
            return false;
        }
    }
}
