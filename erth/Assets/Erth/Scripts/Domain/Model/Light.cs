using System.Collections.Generic;

namespace Erth.Domain.Model {
    /// <summary>
    /// 어둠과 불빛 수치 (칸 단위). LanternRadius 안은 환하고 안전, HeroRadius 는 주인공 곁 작은 빛(안전 아님),
    /// MinGap 안에는 등불을 또 못 켜고, MaxPerRegion 이 한 지역의 최대 개수다.
    /// </summary>
    public sealed record LightSpec(float LanternRadius, float HeroRadius, float MinGap, int MaxPerRegion) {
        public static LightSpec Default { get; } = new LightSpec(4.5f, 1.6f, 3f, 12);
    }

    /// <summary>켜 둔 등불 하나. At 은 지역 칸 좌표(위에서 아래로 y).</summary>
    public sealed record Lantern(string RegionId, GridPoint At);

    /// <summary>켠 등불 모음. 한 번 켠 것은 남는다 (저장).</summary>
    public sealed record LanternState(IReadOnlyList<Lantern> Lanterns) {
        public static LanternState None { get; } = new LanternState(new Lantern[0]);

        public LanternState With(Lantern lantern) {
            var list = new List<Lantern>(Lanterns) { lantern };
            return this with { Lanterns = list };
        }

        public int CountIn(string regionId) {
            int n = 0;
            foreach (var l in Lanterns) {
                n += l.RegionId == regionId ? 1 : 0;
            }
            return n;
        }
    }
}
