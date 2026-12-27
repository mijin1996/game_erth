using System.Collections.Generic;
using Erth.Combat;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.World;
using UnityEngine;

namespace Erth.Enemies {
    /// <summary>균열에서 괴물이 나온다. 균열이 닫히면 숲 아무 데서나 조금만.</summary>
    public sealed class EnemySpawner : MonoBehaviour {
        private const float SeasonalShare = 0.35f;   // 낮 출현 중 계절 몬스터 비율
        private float timer = 2f;
        private Enemy boss;
        private uint seed = 7;

        private float Rnd() {
            seed = (uint)((seed * 16807UL) % 2147483647UL);
            return seed / 2147483647f;
        }

        public void Clear() {
            Enemy.ClearAll(false);
            EnemyBullet.ClearAll();
            Projectile.ClearAll();
            boss = null;
            timer = 2f;
        }

        /// <summary>침공 웨이브: 균열을 돌아가며, 잿방울과 불잿방울 절반씩. 엘리트는 첫 마리.</summary>
        public List<Enemy> SpawnWave(Wave wave, float eliteHpMultiplier) {
            var g = Game.I;
            var rifts = g.Data.World.Rifts;
            var spawned = new List<Enemy>();
            for (int i = 0; i < wave.Count; i++) {
                var r = rifts[i % rifts.Count];
                Vector2 pos = g.Map.Tile(r.X, r.Y) + new Vector2(Random.Range(-18f, 18f), Random.Range(-18f, 10f)) * Map.Px;
                var e = Enemy.Spawn(g.Data.FindEnemy(SeasonMonsterService.InvasionEnemyId(g.CurrentSeason, i)), pos);
                e.MakeInvader();
                if (i == 0 && wave.HasElite) {
                    e.MakeElite(eliteHpMultiplier);
                }
                g.Fx.Play("spawn", pos);
                spawned.Add(e);
            }
            return spawned;
        }

        /// <summary>연습 침공: 마을 동쪽 밖에 잿방울만.</summary>
        public List<Enemy> SpawnPractice(int count, float shootRate) {
            var g = Game.I;
            var village = g.Data.World.Village;
            var spawned = new List<Enemy>();
            for (int i = 0; i < count; i++) {
                Vector2 pos = g.Map.Tile(village.X1 + 3f, (village.Y0 + village.Y1) / 2f + (i - (count - 1) / 2f) * 2f);
                var e = Enemy.Spawn(g.Data.FindEnemy("slime"), pos);
                e.MakePractice(shootRate);
                g.Fx.Play("spawn", pos);
                spawned.Add(e);
            }
            return spawned;
        }

        /// <summary>보스전에서 둘 다 쓰러지면 보스는 처음부터.</summary>
        public void RestartBoss() {
            if (boss != null) {
                Destroy(boss.gameObject);
                boss = null;
            }
            EnemyBullet.ClearAll();
            EnsureBoss();
        }

        public void EnsureBoss() {
            var g = Game.I;
            if (boss != null || !g.Village.GateOpen || g.Story.GuardianPurified || g.Story.Stage == StoryStage.Done) {
                return;
            }
            // 수호자 자리는 플레이 씬 MapPreview 의 표식(옮기면 그대로), 없으면 기본 자리
            boss = Enemy.Spawn(g.Data.FindEnemy("boss"), MapMarker.PositionOr(MapMarkerKind.BossSpawn, g.Map.Tile(44f, 16f)));
            g.Hud.Toast("바위문이 무너졌어요! 동쪽 끝에 수호자가 있어요");
        }

        private void Update() {
            var g = Game.I;
            if (g == null || !g.Running || g.Paused || g.Invasion.IsActive || g.IsAway) {
                return;
            }
            if ((timer -= Time.deltaTime) > 0f) {
                return;
            }
            var rules = g.Data.Rules;
            timer = EarlyProtectionService.SpawnInterval(rules.SpawnInterval, g.IsEarlyProtected);
            int alive = 0;
            foreach (var e in Enemy.All) {
                if (!e.IsBoss) {
                    alive++;
                }
            }
            bool riftsOpen = g.Story.RiftsOpen;
            if (alive >= EarlyProtectionService.Cap(CombatService.SpawnCap(rules, riftsOpen, g.DayNight.IsNight), g.IsEarlyProtected)) {
                return;
            }
            bool red = Rnd() < CombatService.RedChance(rules, g.Village.VillageLevel);
            Vector2 pos;
            var rifts = g.Data.World.Rifts;
            if (riftsOpen && rifts.Count > 0) {
                var r = rifts[Mathf.Min(rifts.Count - 1, Mathf.FloorToInt(Rnd() * rifts.Count))];
                pos = g.Map.Tile(r.X, r.Y) + new Vector2(Random.Range(-18f, 18f), Random.Range(-18f, 10f)) * Map.Px;
            } else {
                pos = g.Map.Tile(20f + Rnd() * 15f, 3f + Rnd() * 26f);
            }
            foreach (var p in g.ActivePlayers()) {
                if (Vector2.Distance(p.Position, pos) < 110f * Map.Px) {
                    return;
                }
            }
            if (g.IsZoneCleared(pos)) {
                return;
            }
            bool golden = g.IsGoldenWaiting && !Enemy.All.Exists(e => e.IsGolden);
            string id = red && !golden ? "red" : "slime";
            if (!golden && !g.IsEarlyProtected && Rnd() < SeasonalShare) {
                id = SeasonMonsterService.MonsterId(g.CurrentSeason);   // 낮 숲에서도 계절 몬스터가 섞여 나온다
            }
            var spawned = Enemy.Spawn(g.Data.FindEnemy(EarlyProtectionService.EnemyId(id, g.IsEarlyProtected)), pos);
            if (golden) {
                spawned.MakeGolden(g.Data.Events.GoldenHpRate);
            }
            g.Fx.Play("spawn", pos);
        }
    }
}
