using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Player;
using Erth.UI;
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

        public SpriteRenderer[] arrows;   // 놓을 자리 둘레의 ↑ ↓ ← →
        private const float ArrowGap = 0.3f, ArrowReach = 0.6f;   // 칸 단위
        private const float ArrowGapShare = 0.25f;   // 큰 건물은 긴 변의 4분의 1만큼 띄운다
        private const float ViewMargin = 0.4f;
        private const int ArrowOrder = 32500;   // 주민 말풍선(30000) · 글자(31000)보다 위 — 주민에 가려지지 않게
        private const float DragPixels = 8f;
        private string lastWarning;
        private bool pressing, dragged, confirmOnTap;
        private Vector2 pressScreen, focusAtPress;
        private Vector2Int startTarget, startTile;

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
            EnsureArrows();
            HideArrows();
        }

        public void Toggle(PlayerController p) {
            var g = Game.I;
            if (owner == p) {
                Close();
                return;
            }
            if (!g.Map.InVillage(p.Position)) {
                g.Hud.Toast("마을(황토색 땅) 안에서 건설할 수 있어요", ToastKind.Warn);
                return;
            }
            owner = p;
            Locate(p, g.Data.Buildings[index]);   // 처음엔 플레이어 앞 칸에서 시작
            repeat = 0f;
            lastStep = Vector2Int.zero;
            ghost.enabled = true;
            g.Hud.ShowBuildBar(true);
            bool touch = g.TouchControls.Enabled;
            g.Hud.Toast("끌거나 화살표로 자리를 옮겨요 · "
                + $"{ControlHints.Name(GuideAction.Attack, touch, "F", "공격")} = 설치/강화 · "
                + $"{ControlHints.Name(GuideAction.Build, touch, "Z", "건설")} = 닫기");
        }

        public void Close() {
            owner = null;
            moving = null;
            pressing = false;
            ghost.enabled = false;
            HideArrows();
            if (Game.I != null) {
                Game.I.Hud.ShowBuildBar(false);
            }
        }

        /// <summary>건물을 놓을 자리의 화면 위치 (카메라가 따라간다).</summary>
        public Vector2 CursorWorld {
            get {
                if (pressing) {
                    return focusAtPress;
                }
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

        /// <summary>건설 막대의 건물 칸에서 옮기기: 그 종류의 건물 중 커서에 가장 가까운 것을 집어 든다. 들고 있으면 내려놓고 취소.</summary>
        public void MoveBuilding(string id) {
            if (owner == null) {
                return;
            }
            var g = Game.I;
            if (moving != null) {
                moving = null;
                g.Hud.RefreshBuildBar();
                return;
            }
            var found = Nearest(g.Village.Buildings, id, targetX, targetY);
            if (found == null) {
                g.Hud.Toast("옮길 건물이 아직 없어요", ToastKind.Warn);
                return;
            }
            moving = found;
            targetX = found.X;
            targetY = found.Y;
            for (int i = 0; i < g.Data.Buildings.Count; i++) {
                if (g.Data.Buildings[i].Id == id) {
                    Select(i);
                    break;
                }
            }
        }

        /// <summary>같은 종류의 지은 건물 중 (x, y) 에 가장 가까운 것 (없으면 null).</summary>
        public static PlacedBuilding Nearest(IReadOnlyList<PlacedBuilding> placed, string id, int x, int y) {
            PlacedBuilding best = null;
            int bestDistance = int.MaxValue;
            foreach (var b in placed) {
                if (b.Id != id) {
                    continue;
                }
                int distance = (b.X - x) * (b.X - x) + (b.Y - y) * (b.Y - y);
                if (distance < bestDistance) {
                    bestDistance = distance;
                    best = b;
                }
            }
            return best;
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
                    g.Hud.Toast("옮길 건물 위에 커서를 올려 주세요", ToastKind.Warn);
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
        /// 맵을 누름: 화살표는 한 칸 이동. 지은 건물을 누르면 집어 든다. 누른 채 끌면 따라온다.
        /// 빈 곳은 한 번 누르면 커서가 가고, 같은 자리를 다시 누르면 짓는다.
        /// </summary>
        public void Press(Vector2 world) {
            if (owner == null) {
                return;
            }
            int arrow = ArrowAt(world, DrawnBounds(ghost));
            if (arrow >= 0) {
                Step(Steps[arrow]);
                return;
            }
            var g = Game.I;
            var tile = g.Map.ToTile(world);
            focusAtPress = CursorWorld;   // 끄는 동안 카메라는 그대로
            pressing = true;
            dragged = false;
            confirmOnTap = true;
            // 지붕은 바닥 칸보다 위로 올라와 있어 한 칸 아래도 본다
            var hit = moving != null ? null : g.Village.Overlapping(tile.x, tile.y, 1) ?? g.Village.Overlapping(tile.x, tile.y + 1, 1);
            if (hit != null) {
                moving = hit;
                targetX = hit.X;
                targetY = hit.Y;
                confirmOnTap = false;   // 집기만 한 것
                g.Hud.RefreshBuildBar();
            } else if (!ghost.bounds.Contains(new Vector3(world.x, world.y, ghost.bounds.center.z))) {
                int oldX = targetX, oldY = targetY;
                AimAt(world, moving != null ? g.Data.FindBuilding(moving.Id).Size : g.Data.Buildings[index].Size);
                confirmOnTap = moving != null || oldX == targetX && oldY == targetY;
                g.Hud.RefreshBuildBar();
            }
            startTarget = new Vector2Int(targetX, targetY);
            startTile = new Vector2Int(tile.x, tile.y);
        }

        public void Drag(Vector2 world) {
            if (!pressing) {
                return;
            }
            var map = Game.I.Map;
            var tile = map.ToTile(world);
            targetX = Mathf.Clamp(startTarget.x + tile.x - startTile.x, 0, map.Width - 1);
            targetY = Mathf.Clamp(startTarget.y + tile.y - startTile.y, 0, map.Height - 1);
        }

        /// <summary>손을 뗌: 옮기던 건물은 끌어다 놓으면 그 자리에 놓는다. 짓기는 끈 것만으로는 하지 않는다.</summary>
        public void Release() {
            if (!pressing) {
                return;
            }
            pressing = false;
            if (dragged ? moving != null : confirmOnTap) {
                Confirm(owner);
            } else {
                Game.I.Hud.RefreshBuildBar();
            }
        }

        private void Step(Vector2Int step) {
            targetX = Mathf.Clamp(targetX + step.x, 0, Game.I.Map.Width - 1);
            targetY = Mathf.Clamp(targetY + step.y, 0, Game.I.Map.Height - 1);
            Game.I.Hud.RefreshBuildBar();
        }

        // ---------- 방향 화살표 ----------
        private static readonly string[] ArrowNames = { "Arrow Up", "Arrow Down", "Arrow Left", "Arrow Right" };
        private static readonly Vector2[] Sides = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        private static readonly float[] Angles = { 0f, 180f, 90f, -90f };
        private static readonly Vector2Int[] Steps = { new Vector2Int(0, -1), new Vector2Int(0, 1), new Vector2Int(-1, 0), new Vector2Int(1, 0) };   // 칸 번호는 아래로 커진다

        private static readonly Dictionary<Sprite, Rect> PaintedCache = new Dictionary<Sprite, Rect>();
        private const byte PaintedAlpha = 25;

        /// <summary>건물 그림에서 실제로 칠해진 곳(투명하지 않은 픽셀)의 세계 좌표 사각형 — 그림 위쪽 빈 여백과 아래 빈 줄 때문에 화살표 기준이 어긋나지 않게.</summary>
        public static Bounds DrawnBounds(SpriteRenderer picture) {
            var sprite = picture.sprite;
            var painted = PaintedPixels(sprite);
            float ppu = sprite.pixelsPerUnit;
            var min = picture.transform.TransformPoint(new Vector3((painted.xMin - sprite.pivot.x) / ppu, (painted.yMin - sprite.pivot.y) / ppu, 0f));
            var max = picture.transform.TransformPoint(new Vector3((painted.xMax - sprite.pivot.x) / ppu, (painted.yMax - sprite.pivot.y) / ppu, 0f));
            var bounds = new Bounds();
            bounds.SetMinMax(min, max);
            return bounds;
        }

        // 그림 안(그림 칸 왼쪽 아래 기준 픽셀)에서 칠해진 사각형. 읽을 수 없는 그림이면 그림 전체
        private static Rect PaintedPixels(Sprite sprite) {
            if (PaintedCache.TryGetValue(sprite, out var cached)) {
                return cached;
            }
            var whole = new Rect(0f, 0f, sprite.rect.width, sprite.rect.height);
            var found = whole;
            if (sprite.texture.isReadable) {
                var pixels = sprite.texture.GetPixels32();
                int stride = sprite.texture.width;
                int x0 = (int)sprite.rect.xMin, y0 = (int)sprite.rect.yMin;
                int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
                for (int y = 0; y < (int)sprite.rect.height; y++) {
                    for (int x = 0; x < (int)sprite.rect.width; x++) {
                        if (pixels[(y0 + y) * stride + x0 + x].a > PaintedAlpha) {
                            minX = Mathf.Min(minX, x);
                            maxX = Mathf.Max(maxX, x);
                            minY = Mathf.Min(minY, y);
                            maxY = Mathf.Max(maxY, y);
                        }
                    }
                }
                if (maxX >= 0) {
                    found = Rect.MinMaxRect(minX, minY, maxX + 1, maxY + 1);
                }
            }
            PaintedCache[sprite] = found;
            return found;
        }

        /// <summary>건물 그림 바깥, 네 방향의 화살표 가운데 — 칠해진 사각형 네 변의 가운데에서 같은 간격(큰 쪽 변의 4분의 1, 작은 건물은 최소 간격).</summary>
        public static Vector2 ArrowCenter(Bounds building, int side) {
            var dir = Sides[side];
            float gap = Mathf.Max(ArrowGap, Mathf.Max(building.size.x, building.size.y) * ArrowGapShare);
            return (Vector2)building.center + Vector2.Scale(dir, new Vector2(building.extents.x + gap, building.extents.y + gap));
        }

        /// <summary>화면에서 건설 막대에 가리지 않는 부분 (막대가 아래에 붙으면 위쪽, 위에 붙은 터치 화면이면 아래쪽).</summary>
        public static Rect VisibleArea(Rect screen, Rect bar, Rect topNotice = default) {
            var visible = screen;
            if (bar.width > 0f && bar.height > 0f) {
                visible = bar.center.y < screen.center.y
                    ? Rect.MinMaxRect(screen.xMin, Mathf.Max(screen.yMin, bar.yMax), screen.xMax, screen.yMax)
                    : Rect.MinMaxRect(screen.xMin, screen.yMin, screen.xMax, Mathf.Min(screen.yMax, bar.yMin));
            }
            // 위쪽 안내 한 줄이 떠 있는 동안은 그 아래까지만 (화살표에 글자가 겹치지 않게)
            if (topNotice.width > 0f && topNotice.height > 0f && topNotice.yMin > visible.yMin) {
                visible = Rect.MinMaxRect(visible.xMin, visible.yMin, visible.xMax, Mathf.Min(visible.yMax, topNotice.yMin));
            }
            return visible;
        }

        /// <summary>보이는 영역 안(가장자리에서 margin 안쪽)으로 점을 민다. 이미 보이면 그대로.</summary>
        public static Vector2 KeepInView(Vector2 point, Rect view, float margin) {
            return new Vector2(Mathf.Clamp(point.x, view.xMin + margin, view.xMax - margin), Mathf.Clamp(point.y, view.yMin + margin, view.yMax - margin));
        }

        /// <summary>누른 곳의 화살표 (0 위 · 1 아래 · 2 왼쪽 · 3 오른쪽), 없으면 -1.</summary>
        public static int ArrowAt(Vector2 world, Bounds building) {
            for (int i = 0; i < Sides.Length; i++) {
                if (Vector2.Distance(world, ArrowCenter(building, i)) <= ArrowReach) {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>화살표가 없으면 만든다 (씬에 있으면 그대로 — 크기 · 색 · 그림은 하이어라키에서). 새로 만들었으면 true.</summary>
        public bool EnsureArrows() {
            bool made = false;
            if (arrows == null || arrows.Length != ArrowNames.Length) {
                arrows = new SpriteRenderer[ArrowNames.Length];
            }
            for (int i = 0; i < ArrowNames.Length; i++) {
                if (arrows[i] != null) {
                    continue;
                }
                var found = transform.Find(ArrowNames[i]);
                if (found == null) {
                    found = new GameObject(ArrowNames[i]).transform;
                    found.SetParent(transform, false);
                    var renderer = found.gameObject.AddComponent<SpriteRenderer>();
                    renderer.sprite = WorldArt.BuildArrow();
                    renderer.sortingOrder = ArrowOrder;
                    renderer.color = new Color(1f, 1f, 1f, 0.7f);   // 반투명
                    renderer.enabled = false;
                }
                arrows[i] = found.GetComponent<SpriteRenderer>();
                made = true;
            }
            return made;
        }

        private void PlaceArrows() {
            var bounds = DrawnBounds(ghost);
            var view = VisibleWorld();
            for (int i = 0; i < arrows.Length; i++) {
                var a = arrows[i];
                if (a.sprite == null) {
                    a.sprite = WorldArt.BuildArrow();
                }
                var turn = Quaternion.Euler(0f, 0f, Angles[i]);
                var center = Vector3.Scale(a.sprite.bounds.center, a.transform.localScale);
                a.transform.rotation = turn;
                a.transform.position = (Vector3)KeepInView(ArrowCenter(bounds, i), view, ViewMargin) - turn * center;
                a.enabled = true;
            }
        }

        // 카메라가 보는 세계 영역에서 건설 막대에 가리는 부분을 뺀 곳
        private static Rect VisibleWorld() {
            var cam = Camera.main;
            var g = Game.I;
            if (cam == null) {
                return Rect.MinMaxRect(float.MinValue * 0.5f, float.MinValue * 0.5f, float.MaxValue * 0.5f, float.MaxValue * 0.5f);
            }
            var screen = new Rect(0f, 0f, Screen.width, Screen.height);
            var barRect = g != null ? g.Hud.BuildBarScreenRect() : default;
            var visible = VisibleArea(screen, barRect, g != null ? g.Hud.ToastScreenRect() : default);
            var min = cam.ScreenToWorldPoint(new Vector3(visible.xMin, visible.yMin, 10f));
            var max = cam.ScreenToWorldPoint(new Vector3(visible.xMax, visible.yMax, 10f));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void HideArrows() {
            foreach (var a in arrows) {
                a.enabled = false;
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
                pressing = false;
                return;
            }
            bool down = pointer.press.wasPressedThisFrame;
            if (!down && !pressing) {
                return;   // 마우스를 움직이기만 해서는 따라오지 않는다
            }
            Vector2 screen = pointer.position.ReadValue();
            Vector2 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
            if (down) {
                if (!OverUi(screen)) {
                    pressScreen = screen;
                    Press(world);
                }
            } else if (pointer.press.isPressed) {
                dragged |= Vector2.Distance(screen, pressScreen) > DragPixels;
                if (dragged) {
                    Drag(world);
                }
            } else {
                Release();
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
                    g.Sfx.Play(Erth.Fx.SoundBank.Place);
                    g.Save();
                } else {
                    g.Hud.Toast("거기에는 놓을 수 없어요", ToastKind.Warn);
                    g.Sfx.Play("nomana");
                }
                g.Hud.RefreshBuildBar();
                return;
            }
            var plan = CurrentPlan(p);
            if (plan is Result<BuildPlan, BuildRejection>.Success ok) {
                g.Village.Build(ok.Data.Id, ok.Data.X, ok.Data.Y, g.Wallet);
            } else if (plan is Result<BuildPlan, BuildRejection>.Failure fail) {
                g.Hud.Toast(Message(fail.Error, g.Data.Buildings[index]), ToastKind.Warn);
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
                return $"{g.Data.FindBuilding(moving.Id).Name} 옮기는 중 · 끌어다 놓기 · 옮기기 = 취소";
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
                default:
                    return $"{spec.Name} 짓기 · {CostText(spec.CostAt(0))}";   // 못 짓는 까닭은 가운데 붉은 경고(WarningOf)로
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
            // 못 놓는 까닭은 바뀔 때만 가운데에 붉게 (막대에는 지을 것과 비용만)
            string warning = plan is Result<BuildPlan, BuildRejection>.Failure { Error: { Error: BuildError.OutOfVillage or BuildError.Overlap } bad }
                ? Message(bad, g.Data.Buildings[index]) : null;
            if (warning != null && warning != lastWarning) {
                g.Hud.Toast(warning, ToastKind.Warn);
            }
            lastWarning = warning;
            ShowGhost(showSpec.Id, x, y, showSpec.Size, plan.IsSuccess);
        }

        private void ShowGhost(string id, int x, int y, int size, bool ok) {
            var g = Game.I;
            ghost.sprite = WorldArt.Building(id, 1);
            ghost.transform.position = g.Map.Tile(x, y + size);
            float pulse = 0.45f + Mathf.Sin(Time.unscaledTime * 8f) * 0.1f;
            ghost.color = ok ? new Color(0.55f, 1f, 0.55f, pulse) : new Color(1f, 0.45f, 0.45f, pulse);
            PlaceArrows();
            g.Hud.SetBuildInfo(Describe());
        }
    }
}
