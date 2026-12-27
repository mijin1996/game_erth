using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Service;
using UnityEngine;

namespace Erth.Combat {
    /// <summary>괴물이 쏜 탄. 맞으면 폭발, 아슬아슬하게 스치면 그레이즈 골드.</summary>
    public sealed class EnemyBullet : MonoBehaviour {
        public static readonly List<EnemyBullet> All = new List<EnemyBullet>();

        private const float DefaultLife = 5f;
        private readonly bool[] grazed = new bool[2];
        private Vector2 velocity;
        private float life;
        private int palette;

        public Vector2 Position => transform.position;

        private static int spawned;

        /// <param name="art">데이터가 고른 탄 그림 종류. 비면 기본 탄.</param>
        public static void Spawn(Vector2 pos, Vector2 velocity, int palette, string art = "", float life = DefaultLife) {
            var go = new GameObject("EnemyBullet");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = FileArt.Bullet(art, spawned++) ?? WorldArt.Bullet(Mathf.Clamp(palette, 0, 2));
            sr.sortingOrder = 20000;
            var b = go.AddComponent<EnemyBullet>();
            b.velocity = velocity * Game.I.DifficultyRule.BulletSpeedScale * EarlyProtectionService.BulletScale(Game.I.IsEarlyProtected);
            b.palette = palette;
            b.life = life;
        }

        private void OnEnable() {
            All.Add(this);
        }

        private void OnDisable() {
            All.Remove(this);
        }

        private void Update() {
            var g = Game.I;
            if (g == null || g.Paused) {
                return;
            }
            float dt = Time.deltaTime;
            transform.position = Position + velocity * dt;
            life -= dt;
            if (Random.value < 0.5f) {
                g.Fx.Trail(Position, palette);
            }
            for (int i = 0; i < g.Players.Length; i++) {
                var p = g.Players[i];
                if (p == null || p.Hidden || p.IsDown) {
                    continue;
                }
                float distPx = Vector2.Distance(Position, p.Position + Vector2.up * (3f * Map.Px)) / Map.Px;
                var contact = CombatService.Contact(distPx, g.Data.Rules, p.Invulnerable, grazed[i], !p.RecentlyHit);
                if (contact == BulletContact.Hit) {
                    g.Fx.Play("explode", Position);
                    p.TakeDamage(1, Position);
                    Destroy(gameObject);
                    return;
                }
                if (contact == BulletContact.Graze) {
                    grazed[i] = true;
                    bool night = g.DayNight.IsNight;
                    g.Wallet.Add("gold", CombatService.GrazeGold(g.Data.Rules, night));
                    g.CountGraze();
                    g.Fx.Play("graze", p.Position + Vector2.up * 0.25f, 0f, night ? "GRAZE x2" : "GRAZE");
                }
            }
            var m = g.Map;
            float originX = g.RegionOrigin(g.CurrentRegion).x;
            bool outside = Position.x < originX + 1f || Position.y < 1f || Position.x > originX + m.Width - 1f || Position.y > m.Height - 1f;
            if (life <= 0f || outside) {
                if (life <= 0f) {
                    g.Fx.Play("poof", Position);
                }
                Destroy(gameObject);
            }
        }

        public static void ClearAll() {
            foreach (var b in All.ToArray()) {
                Destroy(b.gameObject);
            }
        }
    }
}
