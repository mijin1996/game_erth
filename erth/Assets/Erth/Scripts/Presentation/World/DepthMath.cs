using UnityEngine;

namespace Erth.World {
    /// <summary>입체 효과 계산 (add-depth-look). 낮밤 값 night: 0 = 낮, 1 = 밤 — 범위 밖은 자른다.</summary>
    public static class DepthMath {
        public const float VignetteMax = 0.5f;
        public const int MinBandPixels = 2;
        public const float MinShadowWidth = 0.2f;
        private const float NightStep = 0.02f;
        private const float NightBottomScale = 0.5f;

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

        /// <summary>아랫면 그늘 투명도: 낮에 가장 세고 밤에는 절반 (밤은 전체가 어두워 대비가 덜 필요하다).</summary>
        public static float BottomAlpha(float night, float strength) {
            return strength * Mathf.Lerp(1f, NightBottomScale, Mathf.Clamp01(night));
        }

        /// <summary>불빛 깜빡임 배율 (1 ± amount 안): 느린 두 물결을 섞어 불꽃처럼 흔들리되 폭은 아주 작게. seed 로 불빛마다 어긋나게.</summary>
        public static float Flicker(float time, float amount, float seed) {
            float wave = 0.6f * Mathf.Sin(time * 7.3f + seed * 3.1f) + 0.4f * Mathf.Sin(time * 12.9f + seed * 1.7f);
            return 1f + Mathf.Max(0f, amount) * wave;
        }

        /// <summary>메모리가 모자란 기기(저사양)는 부가 효과(아랫면 그늘 · 불빛 보강)를 끈다. 메모리를 모르면(0 이하) 켠다.</summary>
        public static bool UseExtras(int systemMemoryMb, int minMemoryMb) {
            return systemMemoryMb <= 0 || systemMemoryMb >= minMemoryMb;
        }

        /// <summary>점 불빛 세기 배율: 보강(boost)은 부가 효과가 켜졌을 때만, 꺼지면 원래 밝기(1). 불빛 자체는 등불 안전 지대라 끄지 않는다.</summary>
        public static float LightScale(bool extras, float boost) {
            return extras ? Mathf.Max(0f, boost) : 1f;
        }

        /// <summary>비네트 세기: 상한(0.5) 안에서 밤에는 nightScale 배로 줄인다.</summary>
        public static float VignetteIntensity(float strength, float night, float nightScale) {
            float capped = Mathf.Clamp(strength, 0f, VignetteMax);
            return capped * Mathf.Lerp(1f, Mathf.Clamp01(nightScale), Mathf.Clamp01(night));
        }

        /// <summary>시간대 색: 따뜻함(0~1, 새벽 · 저녁에 커진다)만큼 아침색 · 저녁색 쪽으로 흰색에서 옮긴다. 세기는 0~1 로 자른다.</summary>
        public static Color WarmTint(float warmth, bool isMorning, Color morning, Color dusk, float strength) {
            float k = Mathf.Clamp01(warmth * Mathf.Clamp01(strength));
            return Color.Lerp(Color.white, isMorning ? morning : dusk, k);
        }

        /// <summary>어둠 값을 0.02 단위로 끊는다 — 같은 값이면 다시 칠하지 않으려고.</summary>
        public static float Step(float night) {
            return Mathf.Round(Mathf.Clamp01(night) / NightStep) * NightStep;
        }
    }
}
