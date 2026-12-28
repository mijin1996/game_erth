using UnityEngine;

namespace Erth.UI {
    /// <summary>카드 · 칸 공통 규격 — 수집 · 마법 도감 카드가 기준. 색과 막대 계산을 한 곳에 둔다.</summary>
    public static class UiCard {
        public static readonly Color Back = new Color(0.17f, 0.19f, 0.31f, 1f);      // 얻은 · 기본 칸
        public static readonly Color BackDim = new Color(0.1f, 0.11f, 0.19f, 1f);    // 못 얻은 칸 · 막대의 빈 눈금
        public static readonly Color BarOn = new Color(1f, 0.82f, 0.25f, 1f);        // 막대의 찬 눈금

        /// <summary>0~1 값을 눈금 칸 수로. 범위를 넘으면 끝으로 붙인다 (UiBar 눈금 막대 공용).</summary>
        public static int FilledCells(float value, int cellCount) {
            return Mathf.Clamp(Mathf.RoundToInt(value * cellCount), 0, cellCount);
        }

        /// <summary>눈금 i 번째가 찼는지 색으로.</summary>
        public static Color CellColor(int index, int filled) {
            return index < filled ? BarOn : BackDim;
        }
    }
}
