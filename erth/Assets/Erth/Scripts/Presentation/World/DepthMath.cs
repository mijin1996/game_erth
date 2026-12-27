using UnityEngine;

namespace Erth.World {
    /// <summary>입체 효과 계산 (add-depth-look). 낮밤 값 night: 0 = 낮, 1 = 밤 — 범위 밖은 자른다.</summary>
    public static class DepthMath {
        public const float VignetteMax = 0.5f;
        public const int MinBandPixels = 2;
        public const float MinShadowWidth = 0.2f;
        private const float NightStep = 0.02f;

        public static float ShadowAlpha(float night, float dayAlpha, float nightAlpha) {
            return Mathf.Lerp(dayAlpha, nightAlpha, Mathf.Clamp01(night));
        }

        /// <summary>왼쪽 위 빛: 낮에는 그림자가 오른쪽으로 너비의 dayShift 만큼 밀리고, 밤에는 제자리.</summary>
        public static float ShadowShift(float width, float night, float dayShift) {
            return width * dayShift * (1f - Mathf.Clamp01(night));
        }

        public static float ShadowStretch(float night, float dayStretch) {
            return Mathf.Lerp(dayStretch, 1f, Mathf.Clamp01(night));
        }

        public static float ShadowWidth(float bodyWidth, float ratio) {
            return Mathf.Max(MinShadowWidth, bodyWidth * ratio);
        }

        /// <summary>윗면 띠 높이(픽셀): 비율대로, 최소 2, 그림 높이를 넘지 않는다.</summary>
        public static int BandPixels(int spriteHeightPx, float ratio) {
            int px = Mathf.Max(MinBandPixels, Mathf.RoundToInt(spriteHeightPx * ratio));
            return Mathf.Min(px, Mathf.Max(0, spriteHeightPx));
        }

        public static float BandAlpha(float night, float strength) {
            return strength * (1f - Mathf.Clamp01(night));
        }

        /// <summary>비네트 세기: 상한(0.5) 안에서 밤에는 nightScale 배로 줄인다.</summary>
        public static float VignetteIntensity(float strength, float night, float nightScale) {
            float capped = Mathf.Clamp(strength, 0f, VignetteMax);
            return capped * Mathf.Lerp(1f, Mathf.Clamp01(nightScale), Mathf.Clamp01(night));
        }

        /// <summary>어둠 값을 0.02 단위로 끊는다 — 같은 값이면 다시 칠하지 않으려고.</summary>
        public static float Step(float night) {
            return Mathf.Round(Mathf.Clamp01(night) / NightStep) * NightStep;
        }
    }
}
