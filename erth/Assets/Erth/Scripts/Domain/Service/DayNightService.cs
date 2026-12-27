using System;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public readonly struct LightState {
        public readonly float Darkness;
        public readonly float Warmth;

        public LightState(float darkness, float warmth) {
            Darkness = darkness;
            Warmth = warmth;
        }
    }

    /// <summary>게임 시각(0~24시)을 밝기로 바꾼다. 웹 미리보기와 같은 곡선 (순수 함수).</summary>
    public static class DayNightService {
        public static LightState Evaluate(float hour, DayNightSpec dn, float nightDarkness) {
            if (hour < dn.DawnStart || hour >= dn.NightStart) {
                return new LightState(nightDarkness, 0f);
            }
            if (hour < dn.DayStart) {
                float k = (hour - dn.DawnStart) / (dn.DayStart - dn.DawnStart);
                return new LightState(nightDarkness * (1f - Smooth(k)), (float)Math.Sin(k * Math.PI) * 0.7f);
            }
            if (hour >= dn.DuskStart) {
                float k = (hour - dn.DuskStart) / (dn.NightStart - dn.DuskStart);
                return new LightState(nightDarkness * Smooth(k), (float)Math.Sin(k * Math.PI) * 0.9f);
            }
            return new LightState(0f, 0f);
        }

        /// <summary>동굴 안 어둠 바닥 — 낮에도 이만큼은 어둡다. 밤 어둠의 CaveMaxShare 배를 넘지 않아 동굴이 밤보다 밝다.</summary>
        public const float CaveMaxShare = 0.8f;

        public static LightState InCave(LightState outside, float caveDarkness, float nightDarkness) {
            float floor = Math.Min(Math.Max(0f, caveDarkness), nightDarkness * CaveMaxShare);
            return new LightState(Math.Max(outside.Darkness, floor), outside.Warmth);
        }

        public static bool IsNight(LightState s, float nightDarkness) {
            return s.Darkness > nightDarkness * 0.6f;
        }

        private static float Smooth(float k) {
            k = Math.Max(0f, Math.Min(1f, k));
            return k * k * (3f - 2f * k);
        }
    }
}
