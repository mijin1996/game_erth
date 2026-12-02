using Erth.Art;
using Erth.Domain.Model;
using Erth.Enemies;
using Erth.World;
using UnityEngine;

namespace Erth.Magic {
    /// <summary>
    /// 날아가는 마법의 공통 부모 (추상 클래스: is-a). 이동·수명·충돌 검사는 여기서,
    /// "맞았을 때 무엇을 하는가"는 자식(Bolt·Wave·Shard)이 정한다 (다형성).
    /// </summary>
    public abstract class SpellProjectile : MonoBehaviour {
        protected ElementSpec Element { get; private set; }
        protected int Owner { get; private set; }
        protected int Damage { get; private set; }
        protected Vector2 Velocity { get; private set; }

        private float life;
        private SpriteRenderer sr;
        private Color[] palette;

        public void Init(ElementSpec element, int owner, int damage, Vector2 origin, Vector2 dir) {
            Element = element;
            Owner = owner;
            Damage = damage;
            Velocity = dir.normalized * element.Speed * Map.Px;
            life = Lifetime;
            transform.position = origin;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = SpellArt.Projectile(element);
            sr.sortingOrder = 27000;
            palette = Game.I.Fx.PaletteOf(element.Colors);
            gameObject.AddComponent<YSort>();
        }

        /// <summary>날아가는 시간(초).</summary>
        protected abstract float Lifetime { get; }

        /// <summary>맞는 거리(픽셀).</summary>
        protected abstract float HitRadiusPx { get; }

        /// <summary>적에 닿았을 때. true를 돌려주면 이 마법은 사라진다.</summary>
        protected abstract bool OnHitEnemy(Enemy e);

        /// <summary>아무것도 못 맞히고 끝났을 때.</summary>
        protected virtual void OnExpire() {
        }

        protected Color[] Palette => palette;

        private void Update() {
            var g = Game.I;
            if (g == null || g.Paused) {
                return;
            }
            float dt = Time.deltaTime;
            transform.position = (Vector2)transform.position + Velocity * dt;
            if (Random.value < 0.8f) {
                g.Fx.MagicTrail(transform.position, palette, -Velocity);
            }
            foreach (var e in Enemy.All.ToArray()) {
                if (e == null || e.Hp <= 0 || AlreadyHit(e)) {
                    continue;
                }
                float r = (HitRadiusPx + (e.IsBoss ? 12f : 0f)) * Map.Px;
                if (Vector2.Distance(e.Position + Vector2.up * (2f * Map.Px), transform.position) < r && OnHitEnemy(e)) {
                    Destroy(gameObject);
                    return;
                }
            }
            if ((life -= dt) <= 0f || !InWorld(g)) {
                OnExpire();
                Destroy(gameObject);
            }
        }

        /// <summary>관통 마법은 같은 적을 두 번 맞히지 않는다.</summary>
        protected virtual bool AlreadyHit(Enemy e) {
            return false;
        }

        private bool InWorld(Game g) {
            Vector2 p = transform.position;
            return p.x > 1f && p.y > 1f && p.x < g.Map.Width - 1f && p.y < g.Map.Height - 1f;
        }

        public static void ClearAll() {
            foreach (var s in FindObjectsByType<SpellProjectile>()) {
                Destroy(s.gameObject);
            }
        }
    }
}
