using Erth.Domain.Model;
using Erth.Enemies;
using UnityEngine;

namespace Erth.Magic {
    /// <summary>화염 회오리(적을 따라가며 빨아들임) · 눈보라(범위 둔화). 0.4초마다 피해.</summary>
    public sealed class ComboField : MonoBehaviour {
        private ComboSpec combo;
        private int damage;
        private float life, tick;
        private Color[] palette;

        public static void Spawn(ComboSpec combo, Vector2 at, int damage) {
            var go = new GameObject("Combo_" + combo.Id);
            go.transform.position = at;
            var f = go.AddComponent<ComboField>();
            f.combo = combo;
            f.damage = damage;
            f.life = Mathf.Max(0.5f, combo.Seconds);
            f.palette = Game.I.Fx.PaletteOf(combo.Colors);
        }

        private void Update() {
            var g = Game.I;
            if (g == null || g.Paused) {
                return;
            }
            float dt = Time.deltaTime;
            float r = combo.Radius * Map.Px;
            Vector2 p = transform.position;
            bool tornado = combo.Shape == ComboShape.Tornado;
            if (tornado) {
                var target = Nearest(p, 90f * Map.Px);
                if (target != null) {
                    p = Vector2.MoveTowards(p, target.Position, 34f * Map.Px * dt);
                    transform.position = p;
                }
                g.Fx.Swirl(p, palette);
            } else {
                g.Fx.Snow(p, combo.Radius, palette);
            }
            foreach (var e in Enemy.All.ToArray()) {
                if (e == null || Vector2.Distance(e.Position, p) > r + (e.IsBoss ? 12f * Map.Px : 0f)) {
                    continue;
                }
                if (tornado && !e.IsBoss) {
                    e.transform.position = Vector2.MoveTowards(e.Position, p, 46f * Map.Px * dt);
                } else if (!tornado) {
                    e.Slow(0.4f, 0.75f);
                }
            }
            if ((tick -= dt) <= 0f) {
                tick = 0.4f;
                foreach (var e in Enemy.All.ToArray()) {
                    if (e != null && Vector2.Distance(e.Position, p) < r + (e.IsBoss ? 12f * Map.Px : 0f)) {
                        e.TakeDamage(damage, p, 0f, TalentId.Magic);
                    }
                }
            }
            if ((life -= dt) <= 0f) {
                Destroy(gameObject);
            }
        }

        private static Enemy Nearest(Vector2 p, float range) {
            Enemy best = null;
            foreach (var e in Enemy.All) {
                float d = Vector2.Distance(e.Position, p);
                if (d < range) {
                    range = d;
                    best = e;
                }
            }
            return best;
        }

        public static void ClearAll() {
            foreach (var f in FindObjectsByType<ComboField>()) {
                Destroy(f.gameObject);
            }
        }
    }
}
