namespace Erth.Domain.Model {
    /// <summary>게임 시계의 현재 값: 일차와 그날 흐른 실제 시간(초).</summary>
    public sealed record ClockState(int Day, float Seconds) {
        public static readonly ClockState Start = new ClockState(1, 0f);
    }

    /// <summary>오늘 한 일 (정산 화면).</summary>
    public sealed record DayTally(int Kills, int Gold, int Built) {
        public static readonly DayTally Empty = new DayTally(0, 0, 0);

        public DayTally AddKill() {
            return this with { Kills = Kills + 1 };
        }

        public DayTally AddBuilt() {
            return this with { Built = Built + 1 };
        }

        /// <summary>번 골드만 센다 (쓴 골드는 빼지 않는다).</summary>
        public DayTally AddGold(int change) {
            return change > 0 ? this with { Gold = Gold + change } : this;
        }
    }
}
