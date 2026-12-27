using System.Collections.Generic;

namespace Erth.Domain.Model {
    public enum CaveRoomKind { Fight, Gather, Boss }

    /// <summary>방 규칙 이름표 (데이터의 rule 값). Season 칸은 몬스터 목록에서 "그 계절 몬스터"를 뜻한다.</summary>
    public static class CaveRules {
        public const string Narrow = "narrow";
        public const string Trap = "trap";
        public const string Swarm = "swarm";
        public const string Pillars = "pillars";
        public const string Wave = "wave";
        public const string Crossfire = "crossfire";
        public const string Season = "season";
        public const string Spots = "spots";
        public const string Chest = "chest";
        public const string Spring = "spring";
        public const string Boss = "boss";
        public const string SeasonEnemy = "season";
    }

    /// <summary>
    /// 틈새 동굴의 방 하나 (손으로 만든 칸 좌표, 위에서 아래로 y). Land 가 걸을 수 있는 곳, Spawns 는 몬스터가 나오는 자리,
    /// Enemies 는 몬스터 종류(차례로 돈다), Traps 는 가시 칸, Spots 는 채집 · 상자 · 샘 자리, Boss 는 보스 몬스터 id (BossCount 마리).
    /// </summary>
    public sealed record CaveRoomSpec(string Id, string Name, CaveRoomKind Kind, string Rule, int Width, int Height,
        GridPoint Entry, GridPoint Door, IReadOnlyList<GridArea> Land, IReadOnlyList<GridPoint> Spawns,
        IReadOnlyList<string> Enemies, IReadOnlyList<GridArea> Traps, IReadOnlyList<GridPoint> Spots,
        string Boss = "", int BossCount = 1);

    /// <summary>위협도 하나의 동굴 보상: 방당 몬스터 수 · 골드 · 야간 재료(현재 계절) · 가구 도면 여부.</summary>
    public sealed record CaveRewardSpec(ThreatLevel Level, int Monsters, int Gold, int Rare, bool Blueprint);

    /// <summary>동굴 전체 수치. 가시는 TrapOnSeconds 켜지고 TrapOffSeconds 꺼지기를 되풀이하며 켜진 동안 TrapDamage 를 준다.</summary>
    public sealed record CaveSpec(IReadOnlyList<CaveRoomSpec> Rooms, IReadOnlyList<CaveRewardSpec> Rewards,
        float TrapOnSeconds, float TrapOffSeconds, int TrapDamage, float Darkness = 0f) {
        public static CaveSpec None { get; } = new CaveSpec(new CaveRoomSpec[0], new CaveRewardSpec[0], 1f, 2f, 1);

        public CaveRoomSpec Find(string id) {
            return GameConfig.Find(Rooms, r => r.Id == id);
        }

        public CaveRewardSpec RewardOf(ThreatLevel level) {
            return GameConfig.Find(Rewards, r => r.Level == level);
        }
    }

    /// <summary>한 번의 원정: 뽑은 방 id 와 지금 방 번호. 저장하지 않는다.</summary>
    public sealed record CaveRun(IReadOnlyList<string> Rooms, int Index, bool IsRoomCleared) {
        public string Current => Rooms[Index];
        public bool IsLast => Index >= Rooms.Count - 1;

        public CaveRun Clear() => this with { IsRoomCleared = true };

        public CaveRun Next() => this with { Index = Index + 1, IsRoomCleared = false };
    }

    /// <summary>동굴 기록: 한 번의 원정에서 지나간 가장 많은 방 수와 끝까지 간 횟수 (저장).</summary>
    public sealed record CaveRecord(int BestRooms, int Clears) {
        public static CaveRecord None { get; } = new CaveRecord(0, 0);

        public static CaveRecord Restore(int best, int clears) => new CaveRecord(System.Math.Max(0, best), System.Math.Max(0, clears));

        public CaveRecord AfterRoom(int roomsCleared) => this with { BestRooms = System.Math.Max(BestRooms, roomsCleared) };

        public CaveRecord AfterClear() => this with { Clears = Clears + 1 };
    }

    /// <summary>원정을 끝내고 받는 것. Furniture 는 가구 id (없으면 null).</summary>
    public sealed record CaveLoot(int Gold, int Rare, string Furniture);
}
