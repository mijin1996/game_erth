using System.Collections.Generic;

namespace Erth.Domain.Model {
    /// <summary>
    /// 지역 하나. Landing 은 도착해 서는 칸 좌표, Dock 은 나루터(배를 타는 곳), RepairWood 는 나루터를 고치는 나무.
    /// TideHours 가 0보다 크면 그 게임 시간마다 밀물 · 썰물이 바뀐다. Land(뭍)가 있으면 그 밖은 물이라 못 걷고,
    /// BossEnemy 는 보스 몬스터 id, BossPage 는 이 쪽(0부터)을 끝낸 뒤 보스가 나온다. HomeDock 은 섬에서 이 지역으로 가는 나루터 자리(없으면 섬의 기본 나루터). Flats(갯벌)는 썰물에만 걷는다. IsDark 이면 어두운 지역(등불을 켠 곳만 보인다), Ground 는 바닥 종류("snow" · "ash" · "market", 비면 모래), Props 는 장식. Land 가 없는 지역은 어디든 걷는다.
    /// </summary>
    public sealed record RegionSpec(string Id, string Name, int Width, int Height, GridPoint Landing,
        float TideHours = 0f, IReadOnlyList<GridArea> Land = null, IReadOnlyList<GridArea> Flats = null,
        GridPoint Dock = null, int RepairWood = 0, string SpawnEnemy = "", int SpawnCap = 0,
        GridPoint BossSpawn = null, GridArea BossArena = null, GridPoint Npc = null, GridPoint HomeDock = null,
        string BossEnemy = "", int BossPage = 2, IReadOnlyList<RegionNpc> Npcs = null,
        bool IsDark = false, string Ground = "", IReadOnlyList<RegionProp> Props = null);

    /// <summary>지역에 놓는 장식 하나 (시장 가판 · 축제 천막). Id 는 그림 이름, At 은 발 닿는 칸 좌표.</summary>
    public sealed record RegionProp(string Id, GridPoint At);

    /// <summary>지역에 사는 주민 한 명. HomeAt 이 있으면 구해야 하는 주민이고(구하면 섬 HomeAt 에서 산다), 없으면 늘 그 지역에 있다.</summary>
    public sealed record RegionNpc(string Id, GridPoint At, GridPoint HomeAt = null);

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
    public sealed record RegionState(string CurrentId, IReadOnlyList<string> Unlocked, IReadOnlyList<string> Cleared = null) {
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

        /// <summary>지역에서 끝낸 일의 표식 (바다 보스 "sea", 수 구출 "sue").</summary>
        public RegionState Clear(string id) {
            if (HasCleared(id)) {
                return this;
            }
            var list = new List<string>(Cleared ?? new string[0]) { id };
            return this with { Cleared = list };
        }

        public bool HasCleared(string id) {
            foreach (var c in Cleared ?? new string[0]) {
                if (c == id) {
                    return true;
                }
            }
            return false;
        }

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
