using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Input;
using Erth.Enemies;
using Erth.Player;
using Erth.UI;
using Erth.World;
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

        /// <summary>place 에 있는 나루터 중 target 으로 가는 것이 보이는가: 섬에서는 열린 권의 지역만, 밖에서는 집으로 가는 것만.</summary>
        public bool IsPierVisible(RegionSpec place, RegionSpec target) {
            if (place.Id != regions.CurrentId || place.Id == target.Id || RegionService.DockFor(Data.Regions, place, target) == null) {
                return false;
            }
            return IsAway ? target.Id == RegionState.HomeId : (target.Id == FinalService.RegionId ? IsFinalOpen : IsVolumeOpen(target.Id));
        }

        /// <summary>나루터 앞에서 공격 키(클릭): 고치거나 배를 탄다. 나루터 앞이 아니면 false.</summary>
        public bool TryFerry(PlayerController p, Vector2? click) {
            var here = CurrentRegion;
            foreach (var spec in Data.Regions.List) {
                if (!IsPierVisible(here, spec)) {
                    continue;
                }
                var point = RegionService.DockFor(Data.Regions, here, spec);
                var dock = RegionTile(here, point.X, point.Y);
                if (Vector2.Distance(p.Position, dock) <= FerryRadius
                    && PointerTarget.Hits(click, dock + new Vector2(0f, 0.5f), FerryClickRadius)) {
                    Board(spec);
                    return true;
                }
            }
            return false;
        }

        private void Board(RegionSpec spec) {
            if (!RegionService.IsUnlocked(Data.Regions, regions, spec.Id)) {
                RepairPier(spec);
                return;
            }
            var result = RegionService.Travel(Data.Regions, regions, spec.Id, Phase, Invasion.IsActive || IsPracticing);
            if (result is Result<RegionState, TravelError>.Success ok) {
                Sfx.Play(Erth.Fx.SoundBank.Boat);
                MoveToRegion(ok.Data, spec.Landing, IsAway ? "섬으로 돌아왔어요" : spec.Name + "에 도착했어요");
            } else if (result is Result<RegionState, TravelError>.Failure fail) {
                Hud.Toast(RegionService.Notice(fail.Error), ToastKind.Warn);
            }
        }

        private void RepairPier(RegionSpec spec) {
            var cost = new[] { new Cost(WoodRes, spec.RepairWood) };
            if (Wallet.Spend(cost) is Result<Unit, WalletError>.Failure) {
                Hud.Toast($"나루터를 고치려면 나무 {spec.RepairWood}개가 필요해요", ToastKind.Warn);
                return;
            }
            UnlockRegion(spec.Id);
            Hud.Toast("나루터를 고쳤어요! 다시 누르면 배를 타요");
            Save();
        }

        private void MoveToRegion(RegionState next, GridPoint landing, string notice) {
            ResetFinal();
            Spawner.Clear();
            regionBoss = null;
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
                UpdateCaveHint(Time.deltaTime);
                return;
            }
            if (RegionService.MustReturn(regions, Phase)) {
                MoveToRegion(regions.MoveTo(RegionState.HomeId), Data.Regions.Home.Landing, "노을이 져요 — 배가 섬으로 데려다 줘요");
                return;
            }
            if (IsInCave) {
                UpdateCave(Time.deltaTime);
                return;
            }
            UpdateSeaMonsters(CurrentRegion);
            UpdateLight(Time.deltaTime);
            UpdateFinal(Time.deltaTime);
            bool wasHigh = IsHighTide;
            RefreshTide();
            if (IsHighTide != wasHigh) {
                tideWarned = false;
                Sfx.Play(Erth.Fx.SoundBank.TideWave);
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


        // ---------- 바다 괴물 · 보스 · 수 · 낚시터 ----------
        private const string SeaId = "sea";
        private const string SueId = "sue";
        private const float SpawnEvery = 3.2f;
        private const float SpawnAwayFromPlayers = 6f;
        private const float WipeFrontTiles = 1f;
        private float seaSpawnTimer;
        private Enemy regionBoss;

        public IReadOnlyList<string> RegionsCleared => regions.Cleared;
        public bool IsSueRescued => regions.HasCleared(SueId);
        public bool IsRegionCleared(string id) => regions.HasCleared(id);
        public bool IsRegionBossFight => IsAway && regionBoss != null && regionBoss.Hp > 0;

        /// <summary>칸 좌표 기준 경기장 안인가 (거북이 싸우기 시작하는 곳).</summary>
        public bool IsInBossArena(Vector2 pos) {
            var region = CurrentRegion;
            if (region.BossArena == null) {
                return false;
            }
            var local = pos - RegionOrigin(region);
            float tx = local.x, ty = region.Height - local.y;
            var a = region.BossArena;
            return tx >= a.X0 && tx < a.X1 && ty >= a.Y0 && ty < a.Y1;
        }

        /// <summary>날아다니는 괴물(도깨비불)은 가장자리 안이면 물 위도 지난다.</summary>
        public Vector2 ClampFlying(Vector2 pos) {
            var region = CurrentRegion;
            var origin = RegionOrigin(region);
            return origin + EdgeClamped(region, pos - origin);
        }

        /// <summary>낚시할 물 위의 자리. 물가가 아니면 null.</summary>
        private Vector2? SeaWaterSpot(Vector2 pos) {
            if (!IsAway || CurrentRegion.TideHours <= 0f) {
                return null;   // 시장처럼 물이 없는 지역은 낚시터가 아니다
            }
            var region = CurrentRegion;
            var local = pos - RegionOrigin(region);
            var dir = TideService.WaterDirection(region, IsHighTide, local.x, region.Height - local.y);
            return dir == null ? (Vector2?)null : pos + new Vector2(dir.X, -dir.Y) * 1.4f;
        }

        public bool TryRegionInteract(PlayerController p, Vector2? click) {
            return TryFerry(p, click) || TryRegionNpc(p, click) || TryCaveInteract(p, click);
        }

        private bool TryRegionNpc(PlayerController p, Vector2? click) {
            var npc = RegionView.NpcNear(p.Position);
            if (npc == null || !PointerTarget.Hits(click, (Vector2)npc.transform.position + new Vector2(0f, 0.5f), FerryClickRadius)) {
                return false;
            }
            return npc.Id == SueId ? TalkSue() : TalkMarketNpc(npc.Id);
        }

        // ---------- 시장 주민 (도리 · 모리 · 루루) ----------
        private const string DoriId = "dori";
        private const string RuruId = "ruru";
        private const string SoraId = "sora";

        private bool TalkMarketNpc(string id) {
            var spot = Data.Regions.List.SelectMany(r => r.Npcs ?? new RegionNpc[0]).FirstOrDefault(n => n.Id == id);
            if (spot == null) {
                return false;
            }
            string name = Data.Neighbors.FirstOrDefault(n => n.Id == id)?.Name ?? id;
            if (spot.HomeAt != null && !regions.HasCleared(id)) {
                SayDialogue(id + "Meet", () => {
                    regions = regions.Clear(id);
                    Hud.Toast($"{name}이(가) 마을에 살게 되었어요");
                    Save();
                });
                return true;
            }
            if (TryNeighborNews(id)) {
                return true;
            }
            if (TalkFestivalNpc(id)) {
                return true;
            }
            bool isOpen = MarketService.IsShopOpen(regions);
            if (id == DoriId) {
                if (isOpen) {
                    LifeScreen.OpenDori();
                } else {
                    Hud.Toast("도리: 가게는 저울 도깨비를 물리치면 열게!");
                }
            } else if (id == RuruId) {
                if (isOpen) {
                    Wardrobe.OpenTailor();
                } else {
                    Hud.Toast("루루: 시장이 평화로워지면 염색을 시작할게요");
                }
            } else if (id == SoraId) {
                Hud.Toast("소라: 천천히 와도 바다는 기다려 줘요");
            } else {
                Hud.Toast("모리: 나무는 다듬는 만큼 말을 들어요");
            }
            return true;
        }

        private bool TalkSue() {
            if (IsSueRescued) {
                if (!TryNeighborNews(SueId)) {
                    Hud.Toast("수: 오늘도 바다 냄새가 좋아요");
                }
                return true;
            }
            SayDialogue("sueMeet", () => {
                regions = regions.Clear(SueId);
                Hud.Toast("수가 마을에 살게 되었어요");
                Save();
            });
            return true;
        }

        private void SayDialogue(string id, System.Action done) {
            var d = Data.Story.FindDialogue(id);
            Dialogue.Show(d == null ? new DialogueLine[0] : d.Lines, done);
        }

        private void UpdateSeaMonsters(RegionSpec region) {
            if (region.BossSpawn != null && !string.IsNullOrEmpty(region.BossEnemy) && !regions.HasCleared(region.Id)
                && regionBoss == null && IsVolumePageDone(region.Id, region.BossPage)) {
                regionBoss = Enemy.Spawn(Data.FindEnemy(region.BossEnemy), RegionTile(region, region.BossSpawn.X, region.BossSpawn.Y));
            }
            if (string.IsNullOrEmpty(region.SpawnEnemy) || (seaSpawnTimer -= Time.deltaTime) > 0f || Dialogue.IsOpen) {
                return;
            }
            seaSpawnTimer = SpawnEvery;
            int alive = 0;
            foreach (var e in Enemy.All) {
                alive += e.IsBoss ? 0 : 1;
            }
            if (alive >= region.SpawnCap) {
                return;
            }
            var spot = RegionService.SpawnPoint(region, Random.value, Random.value);
            var pos = RegionTile(region, spot.X, spot.Y);
            if (IsInBossArena(pos) || (region.IsDark && IsInLight(pos))) {
                return;   // 등불 안은 안전해서 괴물이 나오지 않는다
            }
            foreach (var p in ActivePlayers()) {
                if (Vector2.Distance(p.Position, pos) < SpawnAwayFromPlayers) {
                    return;
                }
            }
            Enemy.Spawn(Data.FindEnemy(region.SpawnEnemy), pos);
            Fx.Play("spawn", pos);
        }

        /// <summary>지역 보스(거북 · 저울 도깨비)를 정화했다: 그 지역 완료 표식을 남기고 "(보스 id)Done" 대사를 보인다.</summary>
        public void OnRegionBossDefeated(string enemyId) {
            RegionSpec region = null;
            foreach (var r in Data.Regions.List) {
                if (r.BossEnemy == enemyId) {
                    region = r;
                }
            }
            if (region == null) {
                return;
            }
            regions = regions.Clear(region.Id);
            regionBoss = null;
            SayDialogue(enemyId + "Done", () => {
                if (region.Id == FinalService.RegionId) {
                    PlayEnding();
                    return;
                }
                Hud.Toast(region.Id == SeaId ? "쌍단검을 얻었어요 — Q 로 바꿔 들어요"
                    : region.Id == PatternService.RegionId ? "콘의 무늬가 열렸어요 — 콘에게 말을 걸어요" : "도리의 상점과 루루의 재봉이 열렸어요");
                Save();
            });
        }

        /// <summary>돌진하는 보스가 경기장 밖으로 나가지 않게.</summary>
        public Vector2 ClampToBossArena(Vector2 pos) {
            var region = CurrentRegion;
            var a = region.BossArena;
            if (a == null) {
                return pos;
            }
            var lo = RegionTile(region, a.X0 + 1f, a.Y1 - 1f);
            var hi = RegionTile(region, a.X1 - 1f, a.Y0 + 1f);
            return new Vector2(Mathf.Clamp(pos.x, lo.x, hi.x), Mathf.Clamp(pos.y, lo.y, hi.y));
        }

        // 둘 다 쓰러지면 골드를 잃지 않고 보스 앞에서 처음부터 (거북은 체력을 되찾는다)
        private void RetryRegionBoss() {
            var region = CurrentRegion;
            if (regionBoss != null) {
                Destroy(regionBoss.gameObject);
                regionBoss = null;
            }
            Spawner.Clear();
            var front = RegionTile(region, region.BossArena.X0 - WipeFrontTiles, (region.BossArena.Y0 + region.BossArena.Y1) / 2f);
            foreach (var p in Players) {
                p.RespawnAtVillage(false);
                p.PlaceAt(front + new Vector2(p.Index == 0 ? -0.4f : 0.4f, 0f));
            }
            Hud.Toast("다시 일어나 도전해요!");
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
