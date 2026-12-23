using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.Domain.Service;
using UnityEngine;

namespace Erth.Village {
    /// <summary>VillageService(도메인)를 보고 건물 오브젝트를 만들고 고친다.</summary>
    public sealed class VillageView : MonoBehaviour {
        private readonly Dictionary<PlacedBuilding, BuildingRuntime> views = new Dictionary<PlacedBuilding, BuildingRuntime>();
        private VillageService grid;

        public void Bind(VillageService newGrid) {
            if (grid != null) {
                grid.Built -= OnBuilt;
                grid.Moved -= OnMoved;
            }
            grid = newGrid;
            grid.Built += OnBuilt;
            grid.Moved += OnMoved;
            RebuildAll();
        }

        public void RebuildAll() {
            foreach (var v in views.Values) {
                if (v != null) {
                    Destroy(v.gameObject);
                }
            }
            views.Clear();
            foreach (var b in grid.Buildings) {
                Create(b, false);
            }
        }

        private void Create(PlacedBuilding b, bool animate) {
            var go = new GameObject("Building_" + b.Id);
            go.transform.SetParent(transform, false);
            var rt = go.AddComponent<BuildingRuntime>();
            rt.Setup(b, Game.I.Data.FindBuilding(b.Id), animate);
            views[b] = rt;
        }

        // 자리 · 그리기 순서를 새로 잡도록 그 건물만 다시 만든다
        private void OnMoved(PlacedBuilding b, int oldX, int oldY) {
            if (views.TryGetValue(b, out var rt) && rt != null) {
                Destroy(rt.gameObject);
            }
            Create(b, true);
        }

        private void OnBuilt(PlacedBuilding b, bool upgraded) {
            var g = Game.I;
            var def = g.Data.FindBuilding(b.Id);
            if (views.TryGetValue(b, out var rt) && rt != null) {
                rt.Refresh(true);
            } else {
                Create(b, true);
            }
            Vector2 center = g.Map.Tile(b.X + def.Size / 2f, b.Y + def.Size / 2f);
            g.Fx.Play("build", center);
            g.Hud.Toast(upgraded ? $"{def.Name} Lv {b.Level}! 마을 Lv {grid.VillageLevel}/{g.Data.World.GateVillageLevel}"
                : $"{def.Name} 완공! 마을 Lv {grid.VillageLevel}/{g.Data.World.GateVillageLevel}");
        }
    }
}
