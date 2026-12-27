using System.Collections.Generic;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Enemies;
using Erth.Input;
using Erth.Player;
using Erth.UI;
using Erth.World;
using UnityEngine;

namespace Erth {
    /// <summary>Game 의 틈새 동굴: 입구 · 방 5개 · 가시 · 채집 · 보스 · 보상 (명세 add-rift-cave). 규칙은 CaveService.</summary>
    public sealed partial class Game {
        private const float CaveEntranceRadius = 1.8f;
        private const float CaveHintRadius = 3.5f;
        private const float CaveHintGap = 25f;
        private const float CaveClickRadius = 1.4f;
        private const float CaveDoorReach = 1.1f;
        private const float CaveSpotReach = 0.9f;
        private const float CaveSpawnGap = 0.35f;
        private const float CaveWaveDelay = 1.2f;
        private const float CaveTrapWarn = 0.6f;
        private const float CaveChestGold = 12f;
        private const int CaveChestCoins = 6;
        private const float CaveExitFromHomeTiles = 2.5f;

        private CaveRun caveRun;
        private CaveRoomView caveView;
        private readonly List<Enemy> caveEnemies = new List<Enemy>();
        private readonly List<bool> caveSpotsUsed = new List<bool>();
        private IReadOnlyList<int> caveWaves;
        private int caveWaveIndex, caveSpawned;
        private float caveSeconds, caveSpawnTimer, caveHintTimer;
        private bool caveLooted;
        private CaveRecord caveLog = CaveRecord.None;

        public CaveRecord CaveLog => caveLog;

        /// <summary>동굴 입구가 열려 있나 — 이야기책 1권을 끝냈고 방 데이터가 있을 때.</summary>
        public bool IsCaveOpen => IsBookOneDone && Data.Cave.Rooms.Count > 0;

        private bool caveTrapWasOn;

        public bool IsInCave => IsAway && CaveService.IsRoom(regions.CurrentId);

        /// <summary>동굴 안에서는 본섬 시계가 멈춘다.</summary>
        public bool IsClockRunning => CaveService.IsClockRunning(regions.CurrentId);

        private CaveRoomSpec CaveRoom => Data.Cave.Find(regions.CurrentId);

        private Vector2 CaveEntranceWorld => Map.Tile(Data.World.Cave.X, Data.World.Cave.Y);

        /// <summary>쓰러진 주인공이 일어날 자리: 동굴 안이면 그 방 입구, 아니면 마을.</summary>
        public Vector2 RespawnSpot(int playerIndex) {
            float side = playerIndex == 0 ? -1f : 1f;
            if (IsInCave) {
                var room = CaveRoom;
                return RegionTile(CurrentRegion, room.Entry.X + side * 0.6f, room.Entry.Y);
            }
            return Map.Fire + new Vector2(side * 14f * Map.Px, -20f * Map.Px);
        }

        /// <summary>공격 키(클릭): 섬에서는 동굴 입구, 동굴에서는 나가는 문.</summary>
        public bool TryCaveInteract(PlayerController p, Vector2? click) {
            if (!IsAway) {
                var at = CaveEntranceWorld;
                if (!IsBookOneDone || Data.Cave.Rooms.Count == 0 || Vector2.Distance(p.Position, at) > CaveEntranceRadius
                    || !PointerTarget.Hits(click, at + new Vector2(0f, 0.4f), CaveClickRadius)) {
                    return false;
                }
                EnterCave();
                return true;
            }
            if (IsInCave && caveView != null && Vector2.Distance(p.Position, caveView.ExitPosition) <= CaveEntranceRadius
                && PointerTarget.Hits(click, caveView.ExitPosition + new Vector2(0f, 0.4f), CaveClickRadius)) {
                LeaveCave("동굴에서 나왔어요");
                return true;
            }
            return false;
        }

        private void EnterCave() {
            var result = CaveService.CanEnter(Data.Cave, IsBookOneDone, Phase, Invasion.IsActive || IsPracticing);
            if (result is Result<Unit, CaveError>.Failure fail) {
                Hud.Toast(CaveNotice(fail.Error), ToastKind.Warn);
                return;
            }
            caveRun = CaveService.Start(CaveService.Plan(Data.Cave, DayNight.Clock.Day));
            if (caveRun.Rooms.Count == 0) {
                return;
            }
            caveLooted = false;
            Sfx.Play("page");
            GoToCaveRoom(caveRun.Current, "틈새 동굴에 들어왔어요 — 시계가 멈춰요");
        }

        private static string CaveNotice(CaveError error) {
            switch (error) {
                case CaveError.NotDaytime:
                    return "아침에 가요";
                case CaveError.Invasion:
                    return "지금은 마을을 지켜야 해요";
                case CaveError.DoorClosed:
                    return "문이 아직 닫혀 있어요";
                default:
                    return "아직 들어갈 수 없어요";
            }
        }

        private void GoToCaveRoom(string roomId, string notice) {
            var room = Data.Cave.Find(roomId);
            MoveToRegion(regions.MoveTo(roomId), room.Entry, notice);
            BuildCaveRoom(room);
        }

        private void BuildCaveRoom(CaveRoomSpec room) {
            if (caveView != null) {
                Destroy(caveView.gameObject);
            }
            caveView = CaveRoomView.Build(RegionView.transform, this, room, CurrentRegion);
            caveEnemies.Clear();
            caveSpotsUsed.Clear();
            foreach (var _ in room.Spots) {
                caveSpotsUsed.Add(false);
            }
            caveSeconds = 0f;
            caveTrapWasOn = false;
            caveSpawned = 0;
            caveWaveIndex = 0;
            caveSpawnTimer = CaveWaveDelay;
            int total = room.Kind == CaveRoomKind.Fight ? EarlyProtectionService.Cap(CaveService.Monsters(Data.Cave, CurrentThreat), IsEarlyProtected) : 0;
            caveWaves = room.Kind == CaveRoomKind.Fight ? CaveService.Waves(room, total) : new int[0];
            if (room.Kind == CaveRoomKind.Boss) {
                Sfx.Play(Erth.Fx.SoundBank.CaveBoss);
                SpawnCaveBosses(room);
            }
            if (room.Kind == CaveRoomKind.Fight && total == 0 || room.Kind == CaveRoomKind.Gather && room.Spots.Count == 0) {
                OpenCaveDoor();
            }
        }

        private void SpawnCaveBosses(CaveRoomSpec room) {
            var def = Data.FindEnemy(room.Boss);
            for (int i = 0; i < room.BossCount && i < room.Spawns.Count; i++) {
                var at = room.Spawns[i];
                caveEnemies.Add(Enemy.Spawn(def, RegionTile(CurrentRegion, at.X, at.Y)));
            }
        }

        private void LeaveCave(string notice) {
            ClearCaveRoom();
            caveRun = null;
            MoveToRegion(regions.MoveTo(RegionState.HomeId), new GridPoint(Data.World.Cave.X, Data.World.Cave.Y + CaveExitFromHomeTiles), notice);
            Save();
        }

        private void ClearCaveRoom() {
            foreach (var e in caveEnemies) {
                if (e != null) {
                    Destroy(e.gameObject);
                }
            }
            caveEnemies.Clear();
            if (caveView != null) {
                Destroy(caveView.gameObject);
                caveView = null;
            }
        }

        /// <summary>둘 다 쓰러졌다: 원정을 끝낸다 (골드와 마을로 돌아가는 일은 부르는 쪽).</summary>
        private void EndCaveByWipe() {
            Spawner.Clear();
            ClearCaveRoom();
            caveRun = null;
        }

        /// <summary>섬에서 동굴 입구에 다가가면 안내 (낮 · 이야기 뒤에만).</summary>
        private void UpdateCaveHint(float dt) {
            if ((caveHintTimer -= dt) > 0f || !IsBookOneDone || Data.Cave.Rooms.Count == 0 || Dialogue.IsOpen) {
                return;
            }
            var p = NearestActive(CaveEntranceWorld);
            if (p != null && Vector2.Distance(p.Position, CaveEntranceWorld) < CaveHintRadius) {
                caveHintTimer = CaveHintGap;
                Hud.Toast("틈새 동굴 — 공격 키로 들어가요 (낮에만)");
            }
        }

        private void UpdateCave(float dt) {
            if (caveRun == null || caveView == null) {
                return;
            }
            var room = CaveRoom;
            caveSeconds += dt;
            UpdateCaveTraps(room);
            UpdateCaveSpawns(room, dt);
            caveEnemies.RemoveAll(e => e == null);
            if (!caveRun.IsRoomCleared) {
                UpdateCaveSpots(room);
                if (IsCaveRoomDone(room)) {
                    OpenCaveDoor();
                }
            } else {
                UpdateCaveDoor();
            }
        }

        private void UpdateCaveTraps(CaveRoomSpec room) {
            if (room.Traps.Count == 0) {
                return;
            }
            bool isOn = CaveService.IsTrapOn(Data.Cave, caveSeconds);
            bool isWarn = !isOn && CaveService.IsTrapOn(Data.Cave, caveSeconds + CaveTrapWarn);
            caveView.SetTrap(isOn ? 2 : isWarn ? 1 : 0);
            if (isOn && !caveTrapWasOn) {
                Sfx.Play(Erth.Fx.SoundBank.CaveSpike);   // 가시가 솟는 순간
            }
            caveTrapWasOn = isOn;
            if (!isOn) {
                return;
            }
            foreach (var p in ActivePlayers()) {
                var local = RegionLocal(p.Position);
                if (!p.IsDown && CaveService.IsOnTrap(room, local.X, local.Y)) {
                    p.TakeDamage(Data.Cave.TrapDamage, p.Position);
                }
            }
        }

        // 전투 방: 첫 물결은 바로, 다음 물결은 앞 물결을 모두 쓰러뜨린 뒤 잠깐 있다가
        private void UpdateCaveSpawns(CaveRoomSpec room, float dt) {
            if (room.Kind != CaveRoomKind.Fight || caveWaveIndex >= caveWaves.Count || Dialogue.IsOpen) {
                return;
            }
            if (caveWaveIndex > 0 && caveEnemies.Exists(e => e != null)) {
                return;
            }
            if ((caveSpawnTimer -= dt) > 0f) {
                return;
            }
            if (caveWaveIndex > 0) {
                Hud.Toast("다음 물결이 와요!");
            }
            string season = SeasonMonsterService.MonsterId(CurrentSeason);
            for (int i = 0; i < caveWaves[caveWaveIndex]; i++) {
                var at = room.Spawns[caveSpawned % room.Spawns.Count];
                var def = Data.FindEnemy(CaveService.EnemyAt(room, caveSpawned, season));
                var pos = RegionTile(CurrentRegion, at.X, at.Y) + new Vector2((i % 3 - 1) * CaveSpawnGap, 0f);
                caveEnemies.Add(Enemy.Spawn(def, pos));
                Fx.Play("spawn", pos);
                caveSpawned++;
            }
            caveWaveIndex++;
            caveSpawnTimer = CaveWaveDelay;
        }

        private bool IsCaveRoomDone(CaveRoomSpec room) {
            switch (room.Kind) {
                case CaveRoomKind.Gather:
                    return !caveSpotsUsed.Contains(false);
                default:
                    return caveWaveIndex >= caveWaves.Count && caveEnemies.Count == 0 && (room.Kind != CaveRoomKind.Boss || caveSeconds > CaveWaveDelay);
            }
        }

        // 채집 · 상자 · 샘: 가까이 가면 쓴다
        private void UpdateCaveSpots(CaveRoomSpec room) {
            for (int i = 0; i < room.Spots.Count; i++) {
                if (caveSpotsUsed[i]) {
                    continue;
                }
                var at = RegionTile(CurrentRegion, room.Spots[i].X, room.Spots[i].Y);
                var p = NearestActive(at);
                if (p == null || Vector2.Distance(p.Position, at) > CaveSpotReach) {
                    continue;
                }
                caveSpotsUsed[i] = true;
                caveView.RemoveSpot(i);
                UseCaveSpot(room, i, at);
            }
        }

        private void UseCaveSpot(CaveRoomSpec room, int index, Vector2 at) {
            Sfx.Play(room.Rule == CaveRules.Chest ? Erth.Fx.SoundBank.CaveChest : room.Rule == CaveRules.Spring && index == 0 ? Erth.Fx.SoundBank.CaveSpring : "coin");
            if (room.Rule == CaveRules.Chest) {
                for (int c = 0; c < CaveChestCoins; c++) {
                    Pickup.Spawn(at + Random.insideUnitCircle * 0.5f, "gold", Mathf.RoundToInt(CaveChestGold / CaveChestCoins));
                }
                Hud.Toast("보물 상자를 열었어요!");
            } else if (room.Rule == CaveRules.Spring && index == 0) {
                foreach (var p in Players) {
                    if (!p.Hidden) {
                        p.RestoreFull();
                    }
                }
                Fx.Play("revive", at);
                Hud.Toast("샘물을 마시고 기운이 났어요");
            } else {
                GainNightMaterial(CurrentSeason, 1, at);
            }
        }

        private void OpenCaveDoor() {
            caveRun = caveRun.Clear();
            caveLog = caveLog.AfterRoom(caveRun.Index + 1);
            caveView.SetDoorOpen(true);
            Sfx.Play(Erth.Fx.SoundBank.CaveDoor);
            if (caveRun.IsLast) {
                GiveCaveLoot();
                Hud.Toast("방을 모두 지나왔어요! 문으로 나가요");
            } else {
                Hud.Toast("문이 열렸어요");
            }
        }

        private void UpdateCaveDoor() {
            var p = NearestActive(caveView.DoorPosition);
            if (p == null || Vector2.Distance(p.Position, caveView.DoorPosition) > CaveDoorReach) {
                return;
            }
            if (caveRun.IsLast) {
                LeaveCave("동굴에서 나왔어요");
                return;
            }
            var next = CaveService.Advance(caveRun);
            if (next is Result<CaveRun, CaveError>.Success ok) {
                ClearCaveRoom();
                caveRun = ok.Data;
                GoToCaveRoom(caveRun.Current, $"방 {caveRun.Index + 1}/{caveRun.Rooms.Count}");
            }
        }

        // 마지막 방을 끝내면 한 번만: 골드 · 야간 재료 · 가구 도면
        private void GiveCaveLoot() {
            if (caveLooted) {
                return;
            }
            caveLooted = true;
            caveLog = caveLog.AfterClear();
            var loot = CaveService.Reward(Data.Cave, CurrentThreat, Data.Furniture, home);
            var at = Players[0].Position;
            Wallet.Add("gold", loot.Gold);
            string text = $"골드 +{loot.Gold}";
            if (loot.Rare > 0) {
                GainNightMaterial(CurrentSeason, loot.Rare, at);
            }
            if (loot.Furniture != null && HomeService.Craft(Data.Furniture, home, loot.Furniture) is Result<HomeState, HomeError>.Success crafted) {
                Commit(crafted.Data);
                text += $" · 가구 도면: {HomeService.Find(Data.Furniture, loot.Furniture).Name}";
            }
            Fx.Play("page", at, 0f, "CLEAR");
            Hud.Toast(text);
            Save();
        }
    }
}
