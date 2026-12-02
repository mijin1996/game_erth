using Erth.Domain.Model;
using Erth.Enemies;
using UnityEngine;

namespace Erth.Magic {
    /// <summary>속성 모양(SpellShape)에 맞는 마법을 만들어 쏜다 (팩토리 메서드).</summary>
    public static class SpellCaster {
        public static void Cast(ElementSpec el, int owner, Vector2 from, Vector2 dir, int damage) {
            var g = Game.I;
            var pal = g.Fx.PaletteOf(el.Colors);
            Vector2 hand = from + Vector2.up * (4f * Map.Px) + dir * (8f * Map.Px);
            g.Fx.MagicCast(hand, pal, SoundOf(el.Shape));
            if (el.Shape == SpellShape.Strike) {
                Strike(el, owner, from, dir, damage, pal);
                return;
            }
            var go = new GameObject("Spell_" + el.Id);
            SpellProjectile p = el.Shape switch {
                SpellShape.Wave => go.AddComponent<WaveSpell>(),
                SpellShape.Shard => go.AddComponent<ShardSpell>(),
                _ => go.AddComponent<BoltSpell>()
            };
            p.Init(el, owner, damage, hand, dir);
        }

        /// <summary>낙뢰: 사거리 안 가장 가까운 적에게 바로 떨어진다 (없으면 앞쪽 바닥).</summary>
        private static void Strike(ElementSpec el, int owner, Vector2 from, Vector2 dir, int damage, Color[] pal) {
            Enemy best = null;
            float bd = el.Range * Map.Px;
            foreach (var e in Enemy.All) {
                float d = Vector2.Distance(e.Position, from);
                if (d < bd) {
                    bd = d;
                    best = e;
                }
            }
            Vector2 at = best != null ? best.Position : from + dir * (44f * Map.Px);
            Game.I.Fx.MagicStrike(at, pal);
            MagicResolver.Area(el, at, el.Radius, damage, owner);
        }

        private static string SoundOf(SpellShape shape) {
            return shape switch {
                SpellShape.Bolt => "fireball",
                SpellShape.Wave => "windcut",
                SpellShape.Shard => "frost",
                _ => "spark"
            };
        }
    }
}
