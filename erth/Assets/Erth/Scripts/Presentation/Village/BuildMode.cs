using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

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
        private PlacedBuilding moving;   // 옮기는 중인 건물
        public bool IsMoving => moving != null;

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
            g.Hud.Toast("지은 건물을 누르면 옮겨요 · F = 설치/강화 · Z = 닫기");
        }

        public void Close() {
            owner = null;
            moving = null;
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

        /// <summary>커서 아래 건물을 집어 든다. 들고 있으면 내려놓고 취소.</summary>
        public void ToggleMove() {
            if (owner == null) {
                return;
            }
            if (moving != null) {
                moving = null;
            } else {
                var g = Game.I;
                moving = g.Village.Overlapping(targetX, targetY, 1) ?? g.Village.Overlapping(targetX, targetY, g.Data.Buildings[index].Size);
                if (moving == null) {
                    g.Hud.Toast("옮길 건물 위에 커서를 올려 주세요");
                    return;
                }
                targetX = moving.X;
                targetY = moving.Y;
            }
            Game.I.Hud.RefreshBuildBar();
        }

        private Result<BuildPlan, BuildRejection> CurrentPlan(PlayerController p) {
            var g = Game.I;
            var spec = g.Data.Buildings[index];
            return g.Village.Plan(spec.Id, targetX, targetY, g.Wallet);
        }

        // ---------- 마우스 클릭 · 터치 ----------
        /// <summary>
        /// 맵을 누름: 들고 있으면 그 자리에 놓고, 지은 건물을 누르면 집어 든다.
        /// 빈 곳은 한 번 누르면 커서가 가고, 같은 자리를 다시 누르면 짓는다.
        /// </summary>
        public void Click(Vector2 world) {
            if (owner == null) {
                return;
            }
            var g = Game.I;
            var tile = g.Map.ToTile(world);
            if (moving != null) {
                AimAt(world, g.Data.FindBuilding(moving.Id).Size);
                Confirm(owner);
                return;
            }
            // 지붕은 바닥 칸보다 위로 올라와 있어 한 칸 아래도 본다
            var hit = g.Village.Overlapping(tile.x, tile.y, 1) ?? g.Village.Overlapping(tile.x, tile.y + 1, 1);
            if (hit != null) {
                moving = hit;
                targetX = hit.X;
                targetY = hit.Y;
                g.Hud.RefreshBuildBar();
                return;
            }
            int oldX = targetX, oldY = targetY;
            AimAt(world, g.Data.Buildings[index].Size);
            if (oldX == targetX && oldY == targetY) {
                Confirm(owner);
            } else {
                g.Hud.RefreshBuildBar();
            }
        }

        // 누른 곳이 건물 가운데가 되게 왼쪽 위 칸을 정한다
        private void AimAt(Vector2 world, int size) {
            var map = Game.I.Map;
            targetX = Mathf.Clamp(Mathf.FloorToInt(world.x - size / 2f + 0.5f), 0, map.Width - 1);
            targetY = Mathf.Clamp(Mathf.FloorToInt(map.Height - world.y - size / 2f + 0.5f), 0, map.Height - 1);
        }

        private void ReadPointer() {
            var pointer = Pointer.current;
            var cam = Camera.main;
            if (pointer == null || cam == null || Game.I.Paused) {
                return;
            }
            bool pressed = pointer.press.wasPressedThisFrame;
            // 들고 있는 건물은 마우스를 따라온다
            bool hover = moving != null && pointer is Mouse mouse && mouse.delta.ReadValue().sqrMagnitude > 0f;
            if (!pressed && !hover) {
                return;
            }
            Vector2 screen = pointer.position.ReadValue();
            if (OverUi(screen)) {
                return;
            }
            Vector2 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
            if (pressed) {
                Click(world);
            } else {
                AimAt(world, Game.I.Data.FindBuilding(moving.Id).Size);
            }
        }

        private static bool OverUi(Vector2 screen) {
            if (EventSystem.current == null) {
                return false;
            }
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screen }, hits);
            return hits.Count > 0;
        }

        public void Confirm(PlayerController p) {
            var g = Game.I;
            if (moving != null) {
                if (g.Village.Move(moving, targetX, targetY).IsSuccess) {
                    moving = null;
                    g.Sfx.Play("coin");
                    g.Save();
                } else {
                    g.Hud.Toast("거기에는 놓을 수 없어요");
                    g.Sfx.Play("nomana");
                }
                g.Hud.RefreshBuildBar();
                return;
            }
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
            if (moving != null) {
                return $"{g.Data.FindBuilding(moving.Id).Name} 옮기는 중 · 놓을 곳을 누르기 · 옮기기 = 취소";
            }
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
            ReadPointer();
            if (moving != null) {
                var movingSpec = g.Data.FindBuilding(moving.Id);
                ShowGhost(moving.Id, targetX, targetY, movingSpec.Size, g.Village.CanMove(moving, targetX, targetY).IsSuccess);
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
            ShowGhost(showSpec.Id, x, y, showSpec.Size, plan.IsSuccess);
        }

        private void ShowGhost(string id, int x, int y, int size, bool ok) {
            var g = Game.I;
            ghost.sprite = WorldArt.Building(id, 1);
            ghost.transform.position = g.Map.Tile(x, y + size);
            float pulse = 0.45f + Mathf.Sin(Time.unscaledTime * 8f) * 0.1f;
            ghost.color = ok ? new Color(0.55f, 1f, 0.55f, pulse) : new Color(1f, 0.45f, 0.45f, pulse);
            g.Hud.SetBuildInfo(Describe());
        }
    }
}
