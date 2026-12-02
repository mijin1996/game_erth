using System.Collections.Generic;
using Erth.Enemies;
using UnityEngine;

namespace Erth.Magic {
    /// <summary>화염구: 처음 닿은 곳에서 터져 범위 안 모두에게 피해·표식.</summary>
    public sealed class BoltSpell : SpellProjectile {
        protected override float Lifetime => 0.9f;
        protected override float HitRadiusPx => 7f;

        protected override bool OnHitEnemy(Enemy e) {
            Explode();
            return true;
        }

        protected override void OnExpire() {
            Explode();
        }

        private void Explode() {
            Game.I.Fx.MagicBlast(transform.position, Palette, Element.Radius);
            MagicResolver.Area(Element, transform.position, Element.Radius, Damage, Owner);
        }
    }

    /// <summary>관통 마법의 공통: 한 번 맞힌 적은 기억한다.</summary>
    public abstract class PiercingSpell : SpellProjectile {
        private readonly HashSet<Enemy> hit = new HashSet<Enemy>();

        protected override bool AlreadyHit(Enemy e) {
            return hit.Contains(e);
        }

        protected override bool OnHitEnemy(Enemy e) {
            hit.Add(e);
            MagicResolver.Hit(e, Element, Damage, transform.position - (Vector3)Velocity.normalized, Owner);
            return false;
        }
    }

    /// <summary>바람 칼날: 넓게 베며 밀쳐 낸다.</summary>
    public sealed class WaveSpell : PiercingSpell {
        protected override float Lifetime => 0.42f;
        protected override float HitRadiusPx => Element.Radius;
    }

    /// <summary>서리 창: 빠르게 꿰뚫고 맞은 적을 느리게 한다 (둔화는 데이터의 slow).</summary>
    public sealed class ShardSpell : PiercingSpell {
        protected override float Lifetime => 0.7f;
        protected override float HitRadiusPx => Element.Radius;
    }
}
