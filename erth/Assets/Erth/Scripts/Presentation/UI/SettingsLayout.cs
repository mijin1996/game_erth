using Erth.Domain.Model;
using UnityEngine;

namespace Erth.UI {
    /// <summary>설정 창의 칸 나누기 — 한 줄에 설정 하나, 줄마다 이름 · 조절 · 값.</summary>
    public static class SettingsLayout {
        public const int RowCount = 6;   // 음악 · 효과음 · 화면 흔들림 · 전체 화면 · 난이도 · 조작 안내
        public const float RowWidth = 360f;
        public const float RowHeight = 34f;
        public const float RowGap = 6f;
        public const float HeadingSpace = 50f;
        public const int PipCount = 10;
        public const float PipWidth = 8f;
        public const float PipGap = 2f;
        public const float StepSize = 24f;

        public const float NameX = -130f;
        public const float NameWidth = 80f;
        public const float DownX = -62f;
        public const float PipsX = 18f;
        public const float UpX = 98f;
        public const float PercentX = 140f;
        public const float PercentWidth = 44f;

        public const float ValueWidth = 100f;
        public const float ValueRight = PercentX + PercentWidth * 0.5f;   // 값 글자의 오른쪽 끝은 음량 퍼센트와 같은 선

        private const float FirstRow = 60f;

        /// <summary>줄 가운데의 y (위에서 아래로).</summary>
        public static float[] Rows() {
            var ys = new float[RowCount];
            for (int i = 0; i < RowCount; i++) {
                ys[i] = FirstRow - i * (RowHeight + RowGap);
            }
            return ys;
        }

        /// <summary>난이도 줄 오른쪽 값 — 괄호 없이 짧게, 어려움은 경험치 보너스만 덧붙인다.</summary>
        public static string DifficultyValue(DifficultySpec d) {
            return d.XpScale > 1f ? $"{d.Name} +{Mathf.RoundToInt((d.XpScale - 1f) * 100f)}%" : d.Name;
        }

        /// <summary>0~1 음량이 열 칸 중 몇 칸을 채우는지 (반올림, 범위 밖은 자른다).</summary>
        public static int FilledPips(float value) {
            return Mathf.Clamp(Mathf.RoundToInt(value * PipCount), 0, PipCount);
        }

        public static float PipX(int index) {
            return PipsX - (PipCount * PipWidth + (PipCount - 1) * PipGap) * 0.5f + PipWidth * 0.5f + index * (PipWidth + PipGap);
        }
    }
}
