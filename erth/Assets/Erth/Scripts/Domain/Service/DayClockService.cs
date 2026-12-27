using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public enum DayPhase { Morning, Noon, Dusk, Night }

    /// <summary>게임 시계: 흐른 실제 시간을 일차 · 구간 · 게임 시각 · 계절로 바꾼다 (순수 함수).</summary>
    public static class DayClockService {
        private const int DAYS_PER_SEASON = 7;
        private const float HOURS_PER_DAY = 24f;
        private static readonly string[] SEASONS = { "봄", "여름", "가을", "겨울" };

        public static ClockState Advance(ClockState state, float deltaSeconds, DayClockSpec spec) {
            if (deltaSeconds <= 0f) {
                return state;
            }
            float seconds = state.Seconds + deltaSeconds;
            int day = state.Day;
            while (seconds >= spec.DaySeconds) {
                seconds -= spec.DaySeconds;
                day++;
            }
            return new ClockState(day, seconds);
        }

        public static ClockState Sleep(ClockState state) {
            return new ClockState(state.Day + 1, 0f);
        }

        public static DayPhase Phase(ClockState state, DayClockSpec spec) {
            float t = state.Seconds;
            if (t < spec.MorningSeconds) {
                return DayPhase.Morning;
            }
            t -= spec.MorningSeconds;
            if (t < spec.NoonSeconds) {
                return DayPhase.Noon;
            }
            return t - spec.NoonSeconds < spec.DuskSeconds ? DayPhase.Dusk : DayPhase.Night;
        }

        public static float Hour(ClockState state, DayClockSpec spec) {
            float t = state.Seconds;
            if (t < spec.MorningSeconds) {
                return Between(spec.MorningHour, spec.NoonHour, t / spec.MorningSeconds);
            }
            t -= spec.MorningSeconds;
            if (t < spec.NoonSeconds) {
                return Between(spec.NoonHour, spec.DuskHour, t / spec.NoonSeconds);
            }
            t -= spec.NoonSeconds;
            if (t < spec.DuskSeconds) {
                return Between(spec.DuskHour, spec.NightHour, t / spec.DuskSeconds);
            }
            t -= spec.DuskSeconds;
            return Between(spec.NightHour, spec.MorningHour + HOURS_PER_DAY, t / spec.NightSeconds) % HOURS_PER_DAY;
        }

        public static string PhaseName(DayPhase phase) {
            switch (phase) {
                case DayPhase.Morning:
                    return "아침";
                case DayPhase.Noon:
                    return "낮";
                case DayPhase.Dusk:
                    return "노을";
                default:
                    return "밤";
            }
        }

        /// <summary>계절 번호(0 봄 ~ 3 겨울)의 이름.</summary>
        public static string SeasonNameOfIndex(int season) {
            return SEASONS[((season % SEASONS.Length) + SEASONS.Length) % SEASONS.Length];
        }

        public static string SeasonName(int day) {
            return SEASONS[(day - 1) / DAYS_PER_SEASON % SEASONS.Length];
        }

        /// <summary>0 봄 · 1 여름 · 2 가을 · 3 겨울 (해가 바뀌면 다시 0).</summary>
        public static int SeasonIndex(int day) {
            return (day - 1) / DAYS_PER_SEASON % SEASONS.Length;
        }

        public static int DayOfSeason(int day) {
            return (day - 1) % DAYS_PER_SEASON + 1;
        }

        private static float Between(float from, float to, float k) {
            return from + (to - from) * k;
        }
    }
}
