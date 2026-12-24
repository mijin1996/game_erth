using System.Collections.Generic;

namespace Erth.Domain.Model {
    /// <summary>지역 하나. Landing 은 이 지역에 도착해 서는 칸 좌표.</summary>
    public sealed record RegionSpec(string Id, string Name, int Width, int Height, GridPoint Landing);

    /// <summary>지역 목록. 첫 지역이 집(숲 섬)이다.</summary>
    public sealed record RegionsSpec(IReadOnlyList<RegionSpec> List) {
        public RegionSpec Home => List[0];

        public RegionSpec Find(string id) {
            foreach (var r in List) {
                if (r.Id == id) {
                    return r;
                }
            }
            return null;
        }
    }

    /// <summary>지금 있는 지역과 열린 지역. 집은 늘 열려 있어 Unlocked 에 적지 않는다. 저장하는 것은 Unlocked 뿐이다.</summary>
    public sealed record RegionState(string CurrentId, IReadOnlyList<string> Unlocked) {
        public const string HomeId = "island";

        public static RegionState Start { get; } = new RegionState(HomeId, new string[0]);

        public bool IsAway => CurrentId != HomeId;

        public RegionState Unlock(string id) {
            if (id == HomeId || Contains(id)) {
                return this;
            }
            var list = new List<string>(Unlocked) { id };
            return this with { Unlocked = list };
        }

        public RegionState MoveTo(string id) => this with { CurrentId = id };

        public bool Contains(string id) {
            foreach (var u in Unlocked) {
                if (u == id) {
                    return true;
                }
            }
            return false;
        }
    }
}
