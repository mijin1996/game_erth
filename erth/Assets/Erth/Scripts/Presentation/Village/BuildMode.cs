using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Player;
using UnityEngine;

namespace Erth.Village {
    /// <summary>
    /// 건설 모드(화면): 건물 미리보기를 상하좌우 키로 칸 단위로 옮기고(캐릭터는 제자리), 공격 키로 설치/강화, 무기 키로 다음 항목.
    /// "지을 수 있나?" 판단은 VillageService(도메인)가 Result로 돌려준다.
    /// </summary>
    public sealed class BuildMode : MonoBehaviour {
        private PlayerController owner;
        private SpriteRenderer ghost;
        private int index;
        private int targetX, targetY;
        private float repeat;
        private Vector2Int lastStep;
        private const float FirstDelay = 0.28f;
        private const float RepeatDelay = 0.09f;

        public int Index => index;
        public bool IsOpen => owner != null;

        public bool IsActiveFor(PlayerController p) {
            return owner != null && owner == p;
        }

        private void Awake() {
            var go = new GameObject("Ghost");
            go.transform.SetParent(transform, false);
            ghost = go.AddComponent<SpriteRenderer>();
            ghost.sortingOrder = 25000;
            ghost.enabled = false;
        }

        public void Toggle(PlayerController p) {
            var g = Game.I;
            if (owner == p) {
                Close();
                return;
            }
            if (!g.Map.InVillage(p.Position)) {
                g.Hud.Toast("마을(황토색 땅) 안에서 건설할 수 있어요");
                return;
            }
            owner = p;
            Locate(p, g.Data.Buildings[index]);   // 처음엔 플레이어 앞 칸에서 시작
            repeat = 0f;
            lastStep = Vector2Int.zero;
            ghost.enabled = true;
            g.Hud.ShowBuildBar(true);
            g.Hud.Toast("건설 모드: 방향키 = 자리 옮기기, 공격 = 설치/강화, 무기 = 다음 항목, Z = 닫기");
        }

        public void Close() {
            owner = null;
            ghost.enabled = false;
            if (Game.I != null) {
                Game.I.Hud.ShowBuildBar(false);
            }
        }

        /// <summary>건물을 놓을 자리의 화면 위치 (카메라가 따라간다).</summary>
        public Vector2 CursorWorld {
            get {
                var g = Game.I;
                int size = g.Data.Buildings[index].Size;
                return g.Map.Tile(targetX + size / 2f, targetY + size / 2f);
            }
        }

        /// <summary>방향 입력으로 놓을 자리를 한 칸씩 옮긴다 (누르고 있으면 반복).</summary>
        public void Steer(Vector2 move, float dt) {
            Vector2Int step = Vector2Int.zero;
            if (move.sqrMagnitude > 0.25f) {
                step = Mathf.Abs(move.x) >= Mathf.Abs(move.y)
                    ? new Vector2Int(move.x > 0f ? 1 : -1, 0)
                    : new Vector2Int(0, move.y > 0f ? -1 : 1);   // 칸 번호는 아래로 커진다
            }
            if (step == Vector2Int.zero) {
                lastStep = step;
                repeat = 0f;
                return;
            }
            repeat -= dt;
            if (step != lastStep || repeat <= 0f) {
                bool first = step != lastStep;
                targetX = Mathf.Clamp(targetX + step.x, 0, Game.I.Map.Width - 1);
                targetY = Mathf.Clamp(targetY + step.y, 0, Game.I.Map.Height - 1);
                repeat = first ? FirstDelay : RepeatDelay;
                lastStep = step;
            }
        }

        public void NextItem() {
            Select((index + 1) % Game.I.Data.Buildings.Count);
        }

        public void Select(int i) {
            index = Mathf.Clamp(i, 0, Game.I.Data.Buildings.Count - 1);
            Game.I.Hud.RefreshBuildBar();
        }

        private Result<BuildPlan, BuildRejection> CurrentPlan(PlayerController p) {
            var g = Game.I;
            var spec = g.Data.Buildings[index];
            return g.Village.Plan(spec.Id, targetX, targetY, g.Wallet);
        }

        public void Confirm(PlayerController p) {
            var g = Game.I;
            var plan = CurrentPlan(p);
            if (plan is Result<BuildPlan, BuildRejection>.Success ok) {
                g.Village.Build(ok.Data.Id, ok.Data.X, ok.Data.Y, g.Wallet);
            } else if (plan is Result<BuildPlan, BuildRejection>.Failure fail) {
                g.Hud.Toast(Message(fail.Error, g.Data.Buildings[index]));
                g.Sfx.Play("nomana");
            }
            g.Hud.RefreshBuildBar();
        }

        private static string Message(BuildRejection r, BuildingSpec spec) {
            return r.Error switch {
                BuildError.MaxLevel => "최대 레벨이에요",
                BuildError.AlreadyBuilt => $"{spec.Name}은(는) 이미 있어요 — 그 건물 앞에서 강화하세요",
                BuildError.NotEnough => "재료가 부족해요",
                BuildError.OutOfVillage => "마을 땅 안에만 지을 수 있어요",
                BuildError.Overlap => "자리가 겹쳐요",
                _ => "여기는 지을 수 없어요"
            };
        }

        /// <summary>웹 미리보기와 같은 규칙으로 플레이어 앞 칸을 고른다.</summary>
        private void Locate(PlayerController p, BuildingSpec spec) {
            var g = Game.I;
            float wx = p.Position.x * 16f;
            float wy = (g.Map.Height - p.Position.y) * 16f;
            float fx = p.Facing.x;
            float fy = -p.Facing.y;
            targetX = Mathf.FloorToInt((wx + fx * 18f) / 16f) - (spec.Size == 2 && fx < 0f ? 1 : 0);
            targetY = Mathf.FloorToInt((wy + fy * 14f) / 16f) - (spec.Size == 2 && fy < -0.3f ? 1 : 0);
        }

        /// <summary>건설 막대 위 안내 문구 (패턴 매칭으로 모든 경우를 처리).</summary>
        public string Describe() {
            var g = Game.I;
            if (owner == null) {
                return "";
            }
            var spec = g.Data.Buildings[index];
            switch (CurrentPlan(owner)) {
                case Result<BuildPlan, BuildRejection>.Success { Data: { IsRepair: true } plan }:
                    return $"{g.Data.FindBuilding(plan.Id).Name} 수리 · {CostText(plan.Cost)}";
                case Result<BuildPlan, BuildRejection>.Success { Data: { IsUpgrade: true } plan }:
                    return $"{g.Data.FindBuilding(plan.Id).Name} Lv{plan.Target.Level} → {plan.Target.Level + 1} 강화 · {CostText(plan.Cost)}";
                case Result<BuildPlan, BuildRejection>.Success { Data: var plan }:
                    return $"{spec.Name} 짓기 · {CostText(plan.Cost)}";
                case Result<BuildPlan, BuildRejection>.Failure { Error: { Target: { } target } r }:
                    var tSpec = g.Data.FindBuilding(target.Id);
                    return r.Error == BuildError.MaxLevel
                        ? $"{tSpec.Name}: 최대 레벨이에요"
                        : $"{tSpec.Name} Lv{target.Level} → {target.Level + 1} 강화 · {CostText(tSpec.CostAt(target.Level))} (재료 부족)";
                case Result<BuildPlan, BuildRejection>.Failure { Error: { Error: BuildError.NotEnough } }:
                    return $"{spec.Name} 짓기 · {CostText(spec.CostAt(0))} (재료 부족)";
                case Result<BuildPlan, BuildRejection>.Failure { Error: { Error: BuildError.AlreadyBuilt } }:
                    return $"{spec.Name}은(는) 이미 있어요 — 그 건물 앞에서 공격 키로 강화";
                case Result<BuildPlan, BuildRejection>.Failure { Error: { Error: BuildError.OutOfVillage } }:
                    return "마을 땅 안에만 지을 수 있어요";
                default:
                    return "자리가 겹쳐요";
            }
        }

        public static string CostText(IReadOnlyList<Cost> cost) {
            var parts = new string[cost.Count];
            for (int i = 0; i < cost.Count; i++) {
                parts[i] = $"{ResName(cost[i].Res)} {cost[i].Amount}";
            }
            return string.Join(" · ", parts);
        }

        public static string ResName(string res) {
            return res == "wood" ? "나무" : res == "stone" ? "돌" : res == "gold" ? "골드" : res;
        }

        private void Update() {
            var g = Game.I;
            if (owner == null || g == null) {
                return;
            }
            if (!g.Map.InVillage(owner.Position) || owner.IsDown) {
                Close();
                return;
            }
            var plan = CurrentPlan(owner);
            PlacedBuilding target = plan switch {
                Result<BuildPlan, BuildRejection>.Success s => s.Data.Target,
                Result<BuildPlan, BuildRejection>.Failure f => f.Error.Target,
                _ => null
            };
            int x = target != null ? target.X : targetX;
            int y = target != null ? target.Y : targetY;
            var showSpec = target != null ? g.Data.FindBuilding(target.Id) : g.Data.Buildings[index];
            ghost.sprite = WorldArt.Building(showSpec.Id, 1);
            ghost.transform.position = g.Map.Tile(x, y + showSpec.Size);
            float pulse = 0.45f + Mathf.Sin(Time.unscaledTime * 8f) * 0.1f;
            ghost.color = plan.IsSuccess ? new Color(0.55f, 1f, 0.55f, pulse) : new Color(1f, 0.45f, 0.45f, pulse);
            g.Hud.SetBuildInfo(Describe());
        }
    }
}
