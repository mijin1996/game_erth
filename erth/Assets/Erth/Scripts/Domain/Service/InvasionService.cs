using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public enum InvasionState { Idle, Waiting, Fighting, Won, Lost }

    public sealed record Wave(int Count, bool HasElite);

    /// <summary>밤 침공 한 번: 대기 → 웨이브 → (처치) → 대기 … → 성공 | 실패. 몬스터 생성은 화면 계층이 한다.</summary>
    public sealed class Invasion {
        private readonly InvasionSpec spec;
        private ThreatSpec threat;
        private float timer;

        public InvasionState State { get; private set; }
        public int WaveNumber { get; private set; }
        public int TotalWaves => threat == null ? 0 : threat.Waves;
        public int Reward => threat == null ? 0 : threat.Reward;
        public bool IsActive => State == InvasionState.Waiting || State == InvasionState.Fighting;
        public bool HasStarted => IsActive && WaveNumber > 0;

        public Invasion(InvasionSpec spec) {
            this.spec = spec;
        }

        public void Start(ThreatLevel level) {
            threat = spec.Threats[(int)level];
            WaveNumber = 0;
            timer = spec.FirstWaveDelay;
            State = InvasionState.Waiting;
        }

        /// <summary>alive: 살아 있는 침공 몬스터 수. 새 웨이브를 내보낼 때만 값을 돌려준다.</summary>
        public Wave Tick(float dt, int alive) {
            if (State == InvasionState.Waiting) {
                if ((timer -= dt) > 0f) {
                    return null;
                }
                WaveNumber++;
                State = InvasionState.Fighting;
                return new Wave(threat.PerWave, WaveNumber > threat.Waves - threat.EliteWaves);
            }
            if (State == InvasionState.Fighting && alive == 0) {
                if (WaveNumber >= threat.Waves) {
                    State = InvasionState.Won;
                } else {
                    State = InvasionState.Waiting;
                    timer = spec.WaveGap;
                }
            }
            return null;
        }

        public void Fail() {
            State = InvasionState.Lost;
        }

        public void Abort() {
            State = InvasionState.Idle;
            WaveNumber = 0;
        }
    }

    /// <summary>연습 침공: 밤 침공과 같은 흐름을 한 웨이브 · 엘리트 없이 쓴다.</summary>
    public static class PracticeRaid {
        public static Invasion StartPractice(this InvasionSpec spec) {
            var p = spec.Practice;
            var raid = new Invasion(spec with {
                FirstWaveDelay = p.Delay,
                Threats = new[] { new ThreatSpec(1, p.Count, 0, p.Reward) }
            });
            raid.Start(ThreatLevel.Calm);
            return raid;
        }
    }

    /// <summary>위협도는 고르지 않고 끝낸 이야기 페이지 수로 정해진다 (전체 16페이지, 내려가지 않는다).</summary>
    public static class ThreatRules {
        public const int NormalFromPages = 8;
        public const int FierceFromPages = 12;

        public static ThreatLevel ForCompletedPages(int completedPages) {
            if (completedPages >= FierceFromPages) {
                return ThreatLevel.Fierce;
            }
            return completedPages >= NormalFromPages ? ThreatLevel.Normal : ThreatLevel.Calm;
        }
    }
}
