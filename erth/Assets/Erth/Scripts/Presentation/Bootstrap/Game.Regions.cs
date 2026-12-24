using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Input;
using Erth.Player;
using UnityEngine;

namespace Erth {
    /// <summary>Game 의 지역 이동: 나루터 · 배 · 물때 (명세 add-regions, add-volume-2-sea-story).</summary>
    public sealed partial class Game {
        // 지역마다 이 간격만큼 떨어진 곳에 놓아, 한 화면에 다른 지역이 보이지 않게 한다
        public const float RegionGap = 100f;
        private const float FerryRadius = 24f * Map.Px;
        private const float FerryClickRadius = 1.2f;
        private const float EdgeMargin = 6f * Map.Px;
        private const float TideWarnOnce = TideService.WarnSeconds;
        private const string WoodRes = "wood";

        private RegionState regions = RegionState.Start;
        private bool tideWarned;

        public RegionState Regions => regions;
        public bool IsAway => regions.IsAway;
        public bool IsHighTide { get; private set; }
        public float TideSecondsLeft { get; private set; }
        public RegionSpec CurrentRegion => Data.Regions.Find(regions.CurrentId) ?? Data.Regions.Home;

        /// <summary>도착한 뒤 한 번 쓰는 알림: 물때가 바뀐 것을 화면이 알아채게 한다.</summary>
        public event System.Action TideChanged;

        // 이어하기는 늘 집에서 시작하므로 지금 있는 지역은 저장값을 쓰지 않는다
        private void RestoreRegions(RegionState state) {
            regions = (state ?? RegionState.Start).MoveTo(RegionState.HomeId);
            IsHighTide = false;
            tideWarned = false;
        }

        public void UnlockRegion(string id) {
            regions = RegionService.Unlock(Data.Regions, regions, id);
        }

        public Vector2 RegionOrigin(RegionSpec region) {
            return new Vector2(RegionGap * Mathf.Max(0, IndexOfRegion(region)), 0f);
        }

        /// <summary>그 지역의 칸 좌표(위에서 아래로 y)를 월드 위치로.</summary>
        public Vector2 RegionTile(RegionSpec region, float tx, float ty) {
            return RegionOrigin(region) + new Vector2(tx, region.Height - ty);
        }

        private int IndexOfRegion(RegionSpec region) {
            for (int i = 0; i < Data.Regions.List.Count; i++) {
                if (Data.Regions.List[i].Id == region.Id) {
                    return i;
                }
            }
            return 0;
        }

        /// <summary>집에서는 원래 한계, 다른 지역에서는 그 지역의 가장자리 · 물 · 갯벌 안에서만 움직인다 (막히면 미끄러진다).</summary>
        public Vector2 ClampMove(Vector2 from, Vector2 to) {
            if (!IsAway) {
                return Map.ClampToWorld(to, Village.GateOpen);
            }
            var region = CurrentRegion;
            var origin = RegionOrigin(region);
            var wanted = EdgeClamped(region, to - origin);
            var old = from - origin;
            foreach (var candidate in new[] { wanted, new Vector2(wanted.x, old.y), new Vector2(old.x, wanted.y) }) {
                if (TideService.IsWalkable(region, IsHighTide, candidate.x, region.Height - candidate.y)) {
                    return origin + candidate;
                }
            }
            return from;
        }

        private static Vector2 EdgeClamped(RegionSpec region, Vector2 local) {
            local.x = Mathf.Clamp(local.x, 1f + EdgeMargin, region.Width - 1f - EdgeMargin);
            local.y = Mathf.Clamp(local.y, 1f + EdgeMargin, region.Height - 1f - 8f * Map.Px);
            return local;
        }

        public bool IsPierVisible(RegionSpec region) {
            if (region.Dock == null) {
                return false;
            }
            return region.Id == regions.CurrentId && (IsAway || Story.Stage == StoryStage.Done || regions.Unlocked.Count > 0);
        }

        /// <summary>나루터 앞에서 공격 키(클릭): 고치거나 배를 탄다. 나루터 앞이 아니면 false.</summary>
        public bool TryFerry(PlayerController p, Vector2? click) {
            var here = CurrentRegion;
            if (!IsPierVisible(here)) {
                return false;
            }
            var dock = RegionTile(here, here.Dock.X, here.Dock.Y);
            if (Vector2.Distance(p.Position, dock) > FerryRadius
                || !PointerTarget.Hits(click, dock + new Vector2(0f, 0.5f), FerryClickRadius)) {
                return false;
            }
            string target = IsAway ? RegionState.HomeId : FirstOtherRegionId();
            if (target == null) {
                return false;
            }
            var spec = Data.Regions.Find(target);
            if (!RegionService.IsUnlocked(Data.Regions, regions, target)) {
                RepairPier(spec);
                return true;
            }
            var result = RegionService.Travel(Data.Regions, regions, target, Phase, Invasion.IsActive || IsPracticing);
            if (result is Result<RegionState, TravelError>.Success ok) {
                MoveToRegion(ok.Data, spec.Landing, IsAway ? "섬으로 돌아왔어요" : spec.Name + "에 도착했어요");
            } else if (result is Result<RegionState, TravelError>.Failure fail) {
                Hud.Toast(RegionService.Notice(fail.Error));
            }
            return true;
        }

        private string FirstOtherRegionId() {
            foreach (var r in Data.Regions.List) {
                if (r.Id != RegionState.HomeId) {
                    return r.Id;
                }
            }
            return null;
        }

        private void RepairPier(RegionSpec spec) {
            var cost = new[] { new Cost(WoodRes, spec.RepairWood) };
            if (Wallet.Spend(cost) is Result<Unit, WalletError>.Failure) {
                Hud.Toast($"나루터를 고치려면 나무 {spec.RepairWood}개가 필요해요");
                return;
            }
            UnlockRegion(spec.Id);
            Hud.Toast("나루터를 고쳤어요! 다시 누르면 배를 타요");
            Save();
        }

        private void MoveToRegion(RegionState next, GridPoint landing, string notice) {
            Spawner.Clear();
            regions = next;
            var spot = RegionTile(CurrentRegion, landing.X, landing.Y);
            Players[0].PlaceAt(spot);
            if (!Players[1].Hidden) {
                Players[1].PlaceAt(spot + new Vector2(14f * Map.Px, 0f));
            }
            tideWarned = false;
            RefreshTide();
            Cam.SnapTo(Players[0].transform.position);
            Hud.Toast(notice);
        }

        /// <summary>쓰러져 마을로 돌아올 때처럼 위치는 따로 옮기고, 지역 상태만 집으로.</summary>
        private void ReturnHomeState() {
            regions = regions.MoveTo(RegionState.HomeId);
        }

        private void UpdateRegions() {
            if (!IsAway) {
                return;
            }
            if (RegionService.MustReturn(regions, Phase)) {
                MoveToRegion(regions.MoveTo(RegionState.HomeId), Data.Regions.Home.Landing, "노을이 져요 — 배가 섬으로 데려다 줘요");
                return;
            }
            bool wasHigh = IsHighTide;
            RefreshTide();
            if (IsHighTide != wasHigh) {
                tideWarned = false;
                Hud.Toast(IsHighTide ? "밀물이에요 — 갯벌 길이 물에 잠겨요" : "썰물이에요 — 갯벌 길이 드러나요");
                TideChanged?.Invoke();
            } else if (!tideWarned && TideSecondsLeft <= TideWarnOnce) {
                tideWarned = true;
                Hud.Toast(IsHighTide ? "곧 썰물이 와요" : "곧 밀물이 와요 — 갯벌에서 나와요");
            }
            if (IsHighTide) {
                MoveOffFlats();
            }
        }

        private void RefreshTide() {
            var region = CurrentRegion;
            var tide = TideService.Evaluate(DayNight.Clock, Data.DayNight.Clock, region.TideHours);
            IsHighTide = tide.IsHigh;
            TideSecondsLeft = tide.SecondsToChange;
        }

        // 잠긴 길 위에 서 있으면 가까운 뭍으로 옮긴다 (체력은 줄지 않는다)
        private void MoveOffFlats() {
            var region = CurrentRegion;
            foreach (var p in Players) {
                if (p == null || p.Hidden) {
                    continue;
                }
                var local = p.Position - RegionOrigin(region);
                float tx = local.x, ty = region.Height - local.y;
                if (!TideService.IsWalkable(region, true, tx, ty)) {
                    var dry = TideService.NearestDry(region, tx, ty);
                    p.PlaceAt(RegionTile(region, dry.X, dry.Y));
                }
            }
        }
    }
}
