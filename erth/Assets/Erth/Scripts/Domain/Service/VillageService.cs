using System;
using System.Collections.Generic;
using Erth.Domain.Common;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    /// <summary>지을 수 있을 때의 계획: 새로 짓기 또는 강화.</summary>
    public sealed record BuildPlan(string Id, int X, int Y, PlacedBuilding Target, IReadOnlyList<Cost> Cost) {
        public bool IsUpgrade => Target != null;
    }

    /// <summary>지을 수 없을 때의 이유. 강화 대상이 있으면 함께 알려 준다 (예: 재료 부족한 강화).</summary>
    public sealed record BuildRejection(BuildError Error, PlacedBuilding Target);

    /// <summary>결계 안 마을의 칸 배치·강화 규칙 (도메인 Service: "지을 수 있는가?"를 판단하는 두뇌).</summary>
    public sealed class VillageService {
        private readonly GameConfig config;
        private readonly List<PlacedBuilding> buildings = new List<PlacedBuilding>();

        /// <summary>건물이 지어지거나(false) 강화될 때(true) 알린다.</summary>
        public event Action<PlacedBuilding, bool> Built;

        public VillageService(GameConfig config) {
            this.config = config;
        }

        public IReadOnlyList<PlacedBuilding> Buildings => buildings;

        public int VillageLevel {
            get {
                int sum = 0;
                foreach (var b in buildings) {
                    var spec = config.FindBuilding(b.Id);
                    if (spec != null && !spec.IsDeco) {
                        sum += b.Level;
                    }
                }
                return sum;
            }
        }

        public int Charm {
            get {
                int sum = 0;
                foreach (var b in buildings) {
                    var spec = config.FindBuilding(b.Id);
                    if (spec != null && spec.IsDeco) {
                        sum += spec.Charm;
                    }
                }
                return sum;
            }
        }

        public bool GateOpen => VillageLevel >= config.World.GateVillageLevel;

        public int Count(string id) {
            return buildings.FindAll(b => b.Id == id).Count;
        }

        public int LevelOf(string id) {
            var b = Find(id);
            return b == null ? 0 : b.Level;
        }

        public PlacedBuilding Find(string id) {
            return buildings.Find(x => x.Id == id);
        }

        public PlacedBuilding Overlapping(int x, int y, int size) {
            foreach (var b in buildings) {
                int s = SizeOf(b.Id);
                if (x < b.X + s && x + size > b.X && y < b.Y + s && y + size > b.Y) {
                    return b;
                }
            }
            return null;
        }

        /// <summary>짓지 않고 판정만 한다 (미리보기용).</summary>
        public Result<BuildPlan, BuildRejection> Plan(string id, int x, int y, WalletService wallet) {
            var spec = config.FindBuilding(id);
            if (spec == null) {
                return Reject(BuildError.Unknown);
            }
            if (CoversFire(x, y, spec.Size)) {
                return Reject(BuildError.Overlap);
            }
            var hit = Overlapping(x, y, spec.Size);
            var hitSpec = hit == null ? null : config.FindBuilding(hit.Id);
            if (hitSpec != null && !hitSpec.IsDeco) {
                if (!hit.CanUpgrade) {
                    return Reject(BuildError.MaxLevel, hit);
                }
                var upCost = hitSpec.CostAt(hit.Level);
                return wallet.CanAfford(upCost)
                    ? Result<BuildPlan, BuildRejection>.Ok(new BuildPlan(hit.Id, hit.X, hit.Y, hit, upCost))
                    : Reject(BuildError.NotEnough, hit);
            }
            if (!config.World.Village.Contains(x, y, spec.Size)) {
                return Reject(BuildError.OutOfVillage);
            }
            if (hit != null) {
                return Reject(BuildError.Overlap);
            }
            if (!spec.IsDeco && Find(id) != null) {
                return Reject(BuildError.AlreadyBuilt);
            }
            var cost = spec.CostAt(0);
            return wallet.CanAfford(cost)
                ? Result<BuildPlan, BuildRejection>.Ok(new BuildPlan(id, x, y, null, cost))
                : Reject(BuildError.NotEnough);
        }

        /// <summary>판정이 통과하면 비용을 내고 짓거나 강화한다.</summary>
        public Result<BuildPlan, BuildRejection> Build(string id, int x, int y, WalletService wallet) {
            var plan = Plan(id, x, y, wallet);
            if (plan is not Result<BuildPlan, BuildRejection>.Success ok) {
                return plan;
            }
            var p = ok.Data;
            wallet.Spend(p.Cost);
            if (p.IsUpgrade) {
                p.Target.Upgrade();
                Built?.Invoke(p.Target, true);
            } else {
                var spec = config.FindBuilding(id);
                var placed = new PlacedBuilding(id, x, y, 1, spec.MaxLevel);
                buildings.Add(placed);
                Built?.Invoke(placed, false);
            }
            return plan;
        }

        public void Restore(IEnumerable<PlacedBuildingState> saved) {
            buildings.Clear();
            if (saved == null) {
                return;
            }
            foreach (var b in saved) {
                var spec = config.FindBuilding(b.Id);
                if (spec != null) {
                    buildings.Add(new PlacedBuilding(b.Id, b.X, b.Y, b.Level, spec.MaxLevel));
                }
            }
        }

        public IReadOnlyList<PlacedBuildingState> Snapshot() {
            return buildings.ConvertAll(b => b.ToState());
        }

        private static Result<BuildPlan, BuildRejection> Reject(BuildError error, PlacedBuilding target = null) {
            return Result<BuildPlan, BuildRejection>.Fail(new BuildRejection(error, target));
        }

        private int SizeOf(string id) {
            var spec = config.FindBuilding(id);
            return spec == null ? 1 : spec.Size;
        }

        private bool CoversFire(int x, int y, int size) {
            int fx = (int)config.World.Fire.X, fy = (int)config.World.Fire.Y;
            return fx >= x && fx < x + size && fy >= y && fy < y + size;
        }
    }
}
