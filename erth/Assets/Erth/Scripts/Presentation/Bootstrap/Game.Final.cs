using System.Collections.Generic;
using System.Linq;
using Erth.Art;
using Erth.Domain.Model;
using Erth.Domain.Repository;
using Erth.Domain.Service;
using Erth.Enemies;
using UnityEngine;

namespace Erth {
    /// <summary>Game 의 마지막 장: 열림 · 재의 왕국 웨이브 · 불씨 · 잿빛 왕 · 엔딩 (명세 add-final-chapter).</summary>
    public sealed partial class Game {
        private enum FinalPhase { Idle, Waves, King }

        private const float WaveSpawnEvery = 1.2f;
        private const float WaveSpawnAwayFromPlayers = 5f;
        private const float KingRetreatSpeed = 6f;
        private const float EmberStandReach = 1.6f;
        private const float EmberRestartDelay = 0.2f;

        private FinalPhase finalPhase;
        private int waveIndex, waveSpawned;
        private float waveTimer;
        private readonly List<Enemy> waveEnemies = new List<Enemy>();
        private EmberState ember;
        private ShieldState shield = ShieldState.Start;
        private KingWalkState kingWalk = KingWalkState.Start;
        private GameObject emberObject;
        private TextMesh emberText;

        public bool IsFinalOpen => FinalService.IsOpen(Data.Volumes, volumes, IsBookOneDone);
        public bool IsFinalCleared => FinalService.IsCleared(regions);
        public bool IsFinalFight => IsAway && regions.CurrentId == FinalService.RegionId && finalPhase != FinalPhase.Idle;
        /// <summary>왕의 방어막이 켜져 있어 지금은 맞지 않는다.</summary>
        public bool IsKingShielded => finalPhase == FinalPhase.King && ShieldService.IsOn(shield);

        private Vector2 EmberWorld => RegionTile(Data.Regions.Find(FinalService.RegionId), Data.Finale.Ember.X, Data.Finale.Ember.Y);

        /// <summary>네 이야기를 모두 끝낸 순간 재의 왕국 나루터를 연다.</summary>
        private void UpdateFinalOpen() {
            if (Dialogue.IsOpen || !IsFinalOpen || regions.Contains(FinalService.RegionId)) {
                return;
            }
            UnlockRegion(FinalService.RegionId);
            Fx.Play("page", Players[0].Position, 0f, "LAST CHAPTER");
            SayDialogue("finalOpen", Save);
        }

        /// <summary>왼쪽 위 목표 창: 마지막 장이 열렸고 아직 안 끝났을 때.</summary>
        public bool TryFinalQuest(out (string title, string objective) quest) {
            quest = default;
            if (!IsFinalOpen || IsFinalCleared) {
                return false;
            }
            quest = ("마지막 장", finalPhase == FinalPhase.King ? "잿빛 왕 정화 (불씨 앞에 3초 서면 방어막이 꺼져요)"
                : finalPhase == FinalPhase.Waves ? $"불씨 지키기 {waveIndex + 1}/{Data.Finale.Waves.Count}" : "재의 왕국 나루터에서 배 타기");
            return true;
        }

        private void UpdateFinal(float dt) {
            bool isHere = regions.CurrentId == FinalService.RegionId && !IsFinalCleared;
            if (!isHere) {
                if (finalPhase != FinalPhase.Idle) {
                    ResetFinal();
                }
                return;
            }
            if (Dialogue.IsOpen) {
                return;
            }
            EnsureEmberObject();
            if (finalPhase == FinalPhase.Idle) {
                StartWaves();
            }
            if (finalPhase == FinalPhase.Waves) {
                UpdateWaves(dt);
            } else {
                UpdateKing(dt);
            }
        }

        private void StartWaves() {
            ClearWave();
            finalPhase = FinalPhase.Waves;
            waveIndex = 0;
            waveSpawned = 0;
            waveTimer = 1f;
            ember = EmberService.Start(Data.Finale);
            Hud.Toast("불씨를 지켜요! 웨이브 1/" + Data.Finale.Waves.Count);
        }

        private void UpdateWaves(float dt) {
            var wave = Data.Finale.Waves[waveIndex];
            waveEnemies.RemoveAll(e => e == null || e.Hp <= 0);
            if (waveSpawned < wave.Count && (waveTimer -= dt) <= 0f) {
                waveTimer = WaveSpawnEvery;
                SpawnWaveEnemy(wave);
            }
            var emberAt = EmberWorld;
            int near = waveEnemies.Count(e => Vector2.Distance(e.Position, emberAt) <= Data.Finale.EmberReach);
            ember = EmberService.Tick(Data.Finale, ember, near, dt);
            RefreshEmberText();
            if (EmberService.IsOut(ember)) {
                Hud.Toast("불씨가 꺼졌어요 — 처음부터 다시!");
                StartWaves();
                return;
            }
            if (FinalService.IsWaveDone(waveSpawned, wave.Count, waveEnemies.Count)) {
                if (FinalService.IsLastWave(Data.Finale, waveIndex)) {
                    StartKing();
                } else {
                    waveIndex++;
                    waveSpawned = 0;
                    waveTimer = 2f;
                    ember = EmberService.Start(Data.Finale);
                    Sfx.Play(Erth.Fx.SoundBank.EmberGlow);   // 웨이브를 막아 낸 불씨
                    Hud.Toast($"웨이브 {waveIndex + 1}/{Data.Finale.Waves.Count}");
                }
            }
        }

        private void SpawnWaveEnemy(WaveSpec wave) {
            var region = CurrentRegion;
            var spot = RegionService.SpawnPoint(region, Random.value, Random.value);
            var pos = RegionTile(region, spot.X, spot.Y);
            foreach (var p in ActivePlayers()) {
                if (Vector2.Distance(p.Position, pos) < WaveSpawnAwayFromPlayers) {
                    return;   // 다음 틱에 다시 고른다
                }
            }
            var e = Enemy.Spawn(Data.FindEnemy(wave.Enemy), pos);
            Fx.Play("spawn", pos);
            waveEnemies.Add(e);
            waveSpawned++;
        }

        private void StartKing() {
            ClearWave();
            finalPhase = FinalPhase.King;
            shield = ShieldState.Start;
            kingWalk = KingWalkState.Start;
            SpawnKing();
            RefreshEmberText();
            Hud.Toast("잿빛 왕이 나타났어요! 불씨 앞에 3초 서면 방어막이 꺼져요");
        }

        private void SpawnKing() {
            var region = CurrentRegion;
            regionBoss = Enemy.Spawn(Data.FindEnemy(region.BossEnemy), RegionTile(region, region.BossSpawn.X, region.BossSpawn.Y));
        }

        private void UpdateKing(float dt) {
            if (regionBoss == null || regionBoss.Hp <= 0) {
                return;
            }
            var emberAt = EmberWorld;
            bool isStanding = ActivePlayers().Any(p => !p.IsDown && Vector2.Distance(p.Position, emberAt) <= EmberStandReach);
            bool wasOn = ShieldService.IsOn(shield);
            shield = ShieldService.Tick(Data.Finale, shield, isStanding, dt);
            if (wasOn && !ShieldService.IsOn(shield)) {
                Fx.Play("page", emberAt, 0f, "SHIELD OFF");
                Hud.Toast("방어막이 꺼졌어요 — 지금이에요!");
            } else if (!wasOn && ShieldService.IsOn(shield)) {
                Hud.Toast("방어막이 다시 켜졌어요");
            }
            var step = KingWalkService.Tick(Data.Finale, kingWalk, ShieldService.IsOn(shield), dt);
            kingWalk = step.State;
            var region = CurrentRegion;
            var home = RegionTile(region, region.BossSpawn.X, region.BossSpawn.Y);
            regionBoss.transform.position = kingWalk.IsWalking
                ? Vector2.Lerp(home, emberAt, kingWalk.Progress)
                : Vector2.MoveTowards(regionBoss.Position, home, KingRetreatSpeed * dt);
            if (step.Reached) {
                Hud.Toast("왕이 불씨에 닿았어요 — 처음부터!");
                RetryFinalKing();
            }
        }

        // 왕이 닿거나 둘 다 쓰러지면: 왕을 처음부터 (웨이브는 다시 하지 않는다), 골드는 그대로
        private void RetryFinalKing() {
            if (regionBoss != null) {
                Destroy(regionBoss.gameObject);
                regionBoss = null;
            }
            Combat.EnemyBullet.ClearAll();
            shield = ShieldState.Start;
            kingWalk = KingWalkState.Start;
            var region = CurrentRegion;
            var front = RegionTile(region, Data.Finale.Ember.X - 4f, Data.Finale.Ember.Y);
            foreach (var p in Players) {
                if (p.IsDown) {
                    p.RespawnAtVillage(false);
                }
                p.PlaceAt(front + new Vector2(p.Index == 0 ? -0.4f : 0.4f, 0f));
            }
            SpawnKing();
        }

        /// <summary>쓰러졌을 때: 웨이브 중이면 웨이브를 처음부터, 왕과 싸우는 중이면 왕을 처음부터.</summary>
        private void RetryFinal() {
            if (finalPhase == FinalPhase.King) {
                RetryFinalKing();
                Hud.Toast("다시 일어나 도전해요!");
                return;
            }
            ClearWave();
            Combat.EnemyBullet.ClearAll();
            var region = CurrentRegion;
            foreach (var p in Players) {
                p.RespawnAtVillage(false);
                p.PlaceAt(RegionTile(region, region.Landing.X, region.Landing.Y));
            }
            finalPhase = FinalPhase.Idle;   // 다음 틱에 1웨이브부터
            Hud.Toast("다시 일어나 도전해요!");
        }

        private void ClearWave() {
            foreach (var e in waveEnemies) {
                if (e != null) {
                    Destroy(e.gameObject);
                }
            }
            waveEnemies.Clear();
            waveSpawned = 0;
        }

        private void ResetFinal() {
            ClearWave();
            if (finalPhase == FinalPhase.King && regionBoss != null) {
                Destroy(regionBoss.gameObject);
                regionBoss = null;
            }
            finalPhase = FinalPhase.Idle;
            if (emberObject != null) {
                Destroy(emberObject);
                emberObject = null;
            }
        }

        // ---------- 불씨 그림 ----------
        private void EnsureEmberObject() {
            if (emberObject != null) {
                return;
            }
            emberObject = new GameObject("Ember");
            emberObject.transform.position = EmberWorld;
            var sr = emberObject.AddComponent<SpriteRenderer>();
            var picture = FileArt.Ember();
            sr.sprite = picture != null ? picture : WorldArt.Campfire(0);
            sr.color = picture != null ? Color.white : new Color(1f, 0.75f, 0.45f);
            if (picture != null) {
                emberObject.transform.position += Vector3.up * -picture.bounds.min.y;
            }
            emberObject.AddComponent<Erth.World.YSort>().isStatic = true;
            var label = new GameObject("Label");
            label.transform.SetParent(emberObject.transform, false);
            label.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            emberText = label.AddComponent<TextMesh>();
            emberText.font = Font;
            label.GetComponent<MeshRenderer>().sharedMaterial = Font.material;
            label.GetComponent<MeshRenderer>().sortingOrder = 31000;
            emberText.fontSize = 48;
            emberText.characterSize = 0.035f;
            emberText.anchor = TextAnchor.MiddleCenter;
            emberText.color = new Color(1f, 0.82f, 0.25f);
        }

        private void RefreshEmberText() {
            if (emberText == null) {
                return;
            }
            emberText.text = finalPhase == FinalPhase.King
                ? (ShieldService.IsOn(shield) ? $"방어막  {Mathf.Min(3, Mathf.FloorToInt(shield.Stand))}/3초" : "방어막 꺼짐!")
                : $"불씨 {ember.Hp}/{Data.Finale.EmberHp}  웨이브 {waveIndex + 1}/{Data.Finale.Waves.Count}";
        }

        // ---------- 엔딩 ----------
        /// <summary>잿빛 왕을 정화한 뒤: 대사가 끝나면 섬으로 돌아와 엔딩 화면, 그 뒤로 계속 플레이한다.</summary>
        private void PlayEnding() {
            Achieve(AchievementIds.Ending);
            Sfx.Play(Erth.Fx.SoundBank.EmberGlow);   // 불씨를 나눠 주는 엔딩
            ResetFinal();
            MoveToRegion(regions.MoveTo(RegionState.HomeId), Data.Regions.Home.Landing, "섬으로 돌아왔어요");
            Save();
            Overlays.ShowChapterClear(true);
        }
    }
}
