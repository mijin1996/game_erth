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

    /// <summary>현실 시각(0~24시)을 밝기로 바꾼다. 웹 미리보기와 같은 곡선 (순수 함수).</summary>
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

        public static bool IsNight(LightState s, float nightDarkness) {
            return s.Darkness > nightDarkness * 0.6f;
        }

        public static string PhaseName(float hour, DayNightSpec dn) {
            if (hour < dn.DawnStart) {
                return "밤";
            }
            if (hour < dn.DayStart) {
                return "새벽";
            }
            if (hour < dn.DuskStart) {
                return "낮";
            }
            return hour < dn.NightStart ? "노을" : "밤";
        }

        private static float Smooth(float k) {
            k = Math.Max(0f, Math.Min(1f, k));
            return k * k * (3f - 2f * k);
        }
    }
}
