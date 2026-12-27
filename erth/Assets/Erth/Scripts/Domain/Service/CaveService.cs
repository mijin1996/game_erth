using System;
using System.Collections.Generic;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    public enum CaveError { NotReady, NotDaytime, Invasion, NoRooms, DoorClosed, NoNextRoom }

    /// <summary>틈새 동굴 규칙 (순수 함수, 명세 add-rift-cave). 시각 · 침공 · 위협도는 부르는 쪽이 넘겨 준다.</summary>
    public static class CaveService {
        public const string RoomPrefix = "cave_";
        public const int FightRooms = 3;
        public const int RunLength = FightRooms + 2;   // 전투 3 + 채집 1 + 보스 1
        private const long SeedMul = 2654435761L;
        private const long SeedAdd = 97L;

        public static bool IsRoom(string regionId) => regionId != null && regionId.StartsWith(RoomPrefix, StringComparison.Ordinal);

        /// <summary>동굴 안에서는 본섬 시계가 멈춘다.</summary>
        public static bool IsClockRunning(string regionId) => !IsRoom(regionId);

        public static Result<Unit, CaveError> CanEnter(CaveSpec cave, bool isStoryDone, DayPhase phase, bool isInvasion) {
            if (cave.Rooms.Count == 0 || !isStoryDone) {
                return Result<Unit, CaveError>.Fail(CaveError.NotReady);
            }
            if (phase == DayPhase.Dusk || phase == DayPhase.Night) {
                return Result<Unit, CaveError>.Fail(CaveError.NotDaytime);
            }
            return isInvasion ? Result<Unit, CaveError>.Fail(CaveError.Invasion) : Result<Unit, CaveError>.Ok(Unit.Value);
        }

        /// <summary>그날의 방 5개: 전투 3 → 채집 1 → 보스 1. 같은 날 같은 순서. 방이 모자라면 빈 목록.</summary>
        public static IReadOnlyList<string> Plan(CaveSpec cave, int day) {
            var fights = Of(cave, CaveRoomKind.Fight);
            var gathers = Of(cave, CaveRoomKind.Gather);
            var bosses = Of(cave, CaveRoomKind.Boss);
            if (fights.Count < FightRooms || gathers.Count == 0 || bosses.Count == 0) {
                return new string[0];
            }
            long state = day * SeedMul + SeedAdd;
            int Next(int below) {
                state = (state * 1103515245L + 12345L) & 0x7fffffffL;
                return (int)((state >> 8) % below);
            }
            var plan = new List<string>();
            for (int i = 0; i < FightRooms; i++) {
                int pick = Next(fights.Count);
                plan.Add(fights[pick]);
                fights.RemoveAt(pick);
            }
            plan.Add(gathers[Next(gathers.Count)]);
            plan.Add(bosses[Next(bosses.Count)]);
            return plan;
        }

        private static List<string> Of(CaveSpec cave, CaveRoomKind kind) {
            var list = new List<string>();
            foreach (var r in cave.Rooms) {
                if (r.Kind == kind) {
                    list.Add(r.Id);
                }
            }
            return list;
        }

        public static CaveRun Start(IReadOnlyList<string> plan) => new CaveRun(plan, 0, false);

        /// <summary>문으로 간다: 방을 끝내야 열리고, 마지막 방 다음은 없다.</summary>
        public static Result<CaveRun, CaveError> Advance(CaveRun run) {
            if (!run.IsRoomCleared) {
                return Result<CaveRun, CaveError>.Fail(CaveError.DoorClosed);
            }
            return run.IsLast ? Result<CaveRun, CaveError>.Fail(CaveError.NoNextRoom) : Result<CaveRun, CaveError>.Ok(run.Next());
        }

        /// <summary>전투 방 하나의 몬스터 수 (위협도 표).</summary>
        public static int Monsters(CaveSpec cave, ThreatLevel level) => cave.RewardOf(level)?.Monsters ?? 0;

        /// <summary>몬스터를 몇 번에 나눠 내보내나: 나눠 오는 방은 절반씩(앞이 많다), 나머지는 한 번에.</summary>
        public static IReadOnlyList<int> Waves(CaveRoomSpec room, int total) {
            if (room.Rule != CaveRules.Wave || total < 2) {
                return new[] { total };
            }
            int first = (total + 1) / 2;
            return new[] { first, total - first };
        }

        /// <summary>i번째 몬스터 종류. 목록 칸 "season" 은 그 계절 몬스터로 바뀐다.</summary>
        public static string EnemyAt(CaveRoomSpec room, int index, string seasonEnemy) {
            string id = room.Enemies[index % room.Enemies.Count];
            return id == CaveRules.SeasonEnemy ? seasonEnemy : id;
        }

        /// <summary>가시가 켜져 있나 (방에 들어온 뒤 흐른 초).</summary>
        public static bool IsTrapOn(CaveSpec cave, float seconds) {
            float cycle = cave.TrapOnSeconds + cave.TrapOffSeconds;
            return cycle > 0f && seconds % cycle < cave.TrapOnSeconds;
        }

        public static bool IsOnTrap(CaveRoomSpec room, float tx, float ty) {
            foreach (var a in room.Traps) {
                if (tx >= a.X0 && tx < a.X1 && ty >= a.Y0 && ty < a.Y1) {
                    return true;
                }
            }
            return false;
        }

        /// <summary>원정을 끝낸 보상. 가구 도면은 가진 적 없는 첫 가구, 모두 가졌으면 null.</summary>
        public static CaveLoot Reward(CaveSpec cave, ThreatLevel level, IReadOnlyList<FurnitureSpec> furniture, HomeState home) {
            var r = cave.RewardOf(level);
            if (r == null) {
                return new CaveLoot(0, 0, null);
            }
            return new CaveLoot(r.Gold, r.Rare, r.Blueprint ? NewFurniture(furniture, home) : null);
        }

        private static string NewFurniture(IReadOnlyList<FurnitureSpec> furniture, HomeState home) {
            foreach (var f in furniture) {
                if (home.StockOf(f.Id) > 0 || IsPlaced(home, f.Id)) {
                    continue;
                }
                return f.Id;
            }
            return null;
        }

        private static bool IsPlaced(HomeState home, string id) {
            foreach (var p in home.Placed) {
                if (p.Id == id) {
                    return true;
                }
            }
            return false;
        }
    }
}
