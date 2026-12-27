using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Enemies;
using UnityEngine;

namespace Erth {
    /// <summary>Game 의 밤: 침공 · 파손 · 위협도 · 둘 다 쓰러짐.</summary>
    public sealed partial class Game {
        private readonly List<Enemy> invaders = new List<Enemy>();
        private int invasionDay, warnedDay;
        private string nightResult = "";

        public Invasion Invasion { get; private set; }
        public ThreatLevel Threat { get; private set; }
        public DayPhase Phase => DayClockService.Phase(DayNight.Clock, Data.DayNight.Clock);
        /// <summary>1권 3페이지를 끝낸 다음 밤부터 침공이 있다.</summary>
        public bool InvasionUnlocked => Story.Stage == StoryStage.Done || Story.IsPageDone(2);

        public static string ThreatName(ThreatLevel level) {
            return level == ThreatLevel.Calm ? "잔잔" : level == ThreatLevel.Normal ? "보통" : "거셈";
        }

        private void ResetNight(ThreatLevel threat) {
            Invasion = new Invasion(Data.Invasion);
            Threat = threat;
            invaders.Clear();
            invasionDay = 0;
            warnedDay = 0;
            nightResult = "";
        }

        /// <summary>위협도는 끝낸 이야기 페이지 수에서 계산한다 (새 위협도는 다음 밤부터).</summary>
        public ThreatLevel CurrentThreat => ThreatRules.ForCompletedPages(Story.CompletedCount + VolumeService.CompletedPages(Data.Volumes, volumes));

        private void UpdateThreat() {
            if (!Invasion.IsActive) {
                Threat = CurrentThreat;
            }
        }

        private void UpdateNight(float dt) {
            UpdateThreat();
            int day = DayNight.Clock.Day;
            if (Phase == DayPhase.Dusk && warnedDay != day && InvasionUnlocked) {
                warnedDay = day;
                Hud.Toast("균열이 술렁여요 — 밤에 침공이 와요! 마을 앞을 지켜요");
                Sfx.Play(Erth.Fx.Sfx.InvasionWarning);
            }
            if (Phase == DayPhase.Night && invasionDay != day) {
                invasionDay = day;
                if (InvasionUnlocked) {
                    Invasion.Start(Threat);
                }
            }
            if (!Invasion.IsActive) {
                return;
            }
            invaders.RemoveAll(e => e == null || e.Hp <= 0);
            var wave = Invasion.Tick(dt, invaders.Count);
            if (wave != null) {
                invaders.AddRange(Spawner.SpawnWave(wave, Data.Invasion.EliteHpMultiplier));
                Hud.Toast($"침공 {Invasion.WaveNumber}/{Invasion.TotalWaves} 웨이브!");
            }
            if (Invasion.State == InvasionState.Won) {
                nightResult = $"침공을 막았어요! 골드 +{Invasion.Reward}";
                Wallet.Add("gold", Invasion.Reward);
                GainNightMaterial(CurrentSeason, SeasonMonsterService.InvasionMaterials(Threat), Players[0].Position);
                Sfx.Play(Erth.Fx.SoundBank.InvasionWon);
                DayNight.Sleep();
            }
        }

        private void FailInvasion() {
            Invasion.Fail();
            Sfx.Play(Erth.Fx.SoundBank.InvasionLost);
            var damaged = Village.DamageNearest(Data.World.Rifts,
                DifficultyService.DamagedCount(DifficultyRule, Data.Invasion.DamagedCount));
            var names = new List<string>();
            foreach (var b in damaged) {
                names.Add(Data.FindBuilding(b.Id).Name);
            }
            nightResult = names.Count == 0 ? "침공을 막지 못했어요" : $"침공을 막지 못했어요 — 파손: {string.Join(", ", names)}";
        }

        private void ClearInvaders() {
            foreach (var e in invaders) {
                if (e != null) {
                    Destroy(e.gameObject);
                }
            }
            invaders.Clear();
            Combat.EnemyBullet.ClearAll();
        }

        /// <summary>둘 다 쓰러져도 게임은 끝나지 않는다.</summary>
        private void WipeOut() {
            ResetSpringZones();
            if (Invasion.IsActive) {
                FailInvasion();
                RespawnAll(true);
                DayNight.Sleep();
            } else if (IsInCave) {
                EndCaveByWipe();   // 동굴에서 쓰러지면 마을에서 일어나고 골드 10%를 잃는다 (얻은 재료는 남는다)
                RespawnAll(true);
            } else if (IsFinalFight) {
                RetryFinal();
            } else if (IsRegionBossFight) {
                RetryRegionBoss();
            } else if (BossFight()) {
                RespawnAll(false);
                Spawner.RestartBoss();
                var retry = Map.Tile(Data.World.BossX - 1f, Data.World.Height / 2f);
                foreach (var p in Players) {
                    p.transform.position = retry;
                }
            } else {
                RespawnAll(!IsPracticing);
                if (IsPracticing) {
                    ResetPractice();   // 처음부터 다시 (목표는 그대로라 잠시 뒤 다시 온다)
                    Combat.EnemyBullet.ClearAll();
                }
            }
        }

        private void RespawnAll(bool losesGold) {
            ReturnHomeState();
            int lost = losesGold ? Wallet.LoseFraction("gold", GoldLossFraction) : 0;
            foreach (var p in Players) {
                p.RespawnAtVillage(false);
            }
            Hud.Toast(losesGold ? $"할머니의 결계가 데려다줬어요 (골드 -{lost})" : "다시 일어나 도전해요!");
        }

        // 집(체력)처럼 누적해 둔 효과는 파손 · 수리 때 차이만큼 되돌린다
        private void ApplyDamageEffect(PlacedBuilding b, int sign) {
            var spec = Data.FindBuilding(b.Id);
            if (spec.Effect == BuildingEffect.MaxHp) {
                int full = Mathf.RoundToInt(spec.Value) * b.Level;
                int loss = full - full / 2;
                foreach (var p in Players) {
                    p.SetMaxHp(p.MaxHp - sign * loss, false);
                }
            }
            if (spec.Effect == BuildingEffect.Magic) {
                RefreshMagic(false);
            }
        }

        private void OnDamaged(PlacedBuilding b) {
            ApplyDamageEffect(b, 1);
            Sfx.Play(Erth.Fx.SoundBank.Damage);
        }

        private void OnRepaired(PlacedBuilding b) {
            ApplyDamageEffect(b, -1);
            Sfx.Play(Erth.Fx.SoundBank.Repair);
            Hud.Toast($"{Data.FindBuilding(b.Id).Name}을(를) 고쳤어요");
            Save();
        }
    }
}
