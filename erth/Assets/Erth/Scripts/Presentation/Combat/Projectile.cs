using System.Collections.Generic;
using Erth.Art;
using Erth.Domain.Model;
using Erth.Enemies;
using UnityEngine;

namespace Erth.Combat {
    /// <summary>플레이어의 화살과 궁수탑 화살.</summary>
    public sealed class Projectile : MonoBehaviour {
        private static readonly List<Projectile> Live = new List<Projectile>();

        private Vector2 velocity;
        private int damage;
        private float life;
        private bool fromPlayer;

        private const float ArrowShake = 0.1f;

        public static void Spawn(Vector2 pos, Vector2 velocity, int damage, bool fromPlayer) {
            var go = new GameObject(fromPlayer ? "Arrow" : "TowerArrow");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = WorldArt.Arrow();
            sr.sortingOrder = 20000;
            var p = go.AddComponent<Projectile>();
            p.velocity = velocity;
            p.damage = damage;
            p.life = fromPlayer ? 0.7f : 0.8f;
            p.fromPlayer = fromPlayer;
        }

        private void OnEnable() {
            Live.Add(this);
        }

        private void OnDisable() {
            Live.Remove(this);
        }

        private void Update() {
            var g = Game.I;
            if (g == null || g.Paused) {
                return;
            }
            float dt = Time.deltaTime;
            Vector2 pos = (Vector2)transform.position + velocity * dt;
            transform.position = pos;
            life -= dt;
            if (Random.value < 0.5f) {
                g.Fx.Sparkle(pos, new Color(0.75f, 0.91f, 1f));
            }
            foreach (var e in Enemy.All.ToArray()) {
                if (Vector2.Distance(e.Position, pos) < (e.IsBoss ? 16f : 8f) * Map.Px) {
                    e.TakeDamage(damage, pos - velocity.normalized, 7f, fromPlayer ? TalentId.Bow : null);
                    if (fromPlayer) {
                        g.Cam.Shake(ArrowShake);
                    }
                    life = 0f;
                    break;
                }
            }
            if (life <= 0f) {
                Destroy(gameObject);
            }
        }

        public static void ClearAll() {
            foreach (var p in Live.ToArray()) {
                Destroy(p.gameObject);
            }
        }
    }
}
