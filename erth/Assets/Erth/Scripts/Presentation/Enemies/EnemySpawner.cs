using Erth.Combat;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.World;
using UnityEngine;

namespace Erth.Enemies {
    /// <summary>균열에서 괴물이 나온다. 균열이 닫히면 숲 아무 데서나 조금만.</summary>
    public sealed class EnemySpawner : MonoBehaviour {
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

        public void ClearNearVillage() {
            foreach (var e in Enemy.All.ToArray()) {
                if (!e.IsBoss && e.Position.x < 24f) {
                    Destroy(e.gameObject);
                }
            }
            EnemyBullet.ClearAll();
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
            if (g == null || !g.Running || g.Paused || g.Over) {
                return;
            }
            if ((timer -= Time.deltaTime) > 0f) {
                return;
            }
            var rules = g.Data.Rules;
            timer = rules.SpawnInterval;
            int alive = 0;
            foreach (var e in Enemy.All) {
                if (!e.IsBoss) {
                    alive++;
                }
            }
            bool riftsOpen = g.Story.RiftsOpen;
            if (alive >= CombatService.SpawnCap(rules, riftsOpen, g.DayNight.IsNight)) {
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
            Enemy.Spawn(g.Data.FindEnemy(red ? "red" : "slime"), pos);
            g.Fx.Play("spawn", pos);
        }
    }
}
